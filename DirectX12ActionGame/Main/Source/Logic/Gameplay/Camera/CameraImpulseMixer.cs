using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// TimelineのCameraイベントを重ね、位置・画角とController専用振動を更新する。
/// </summary>
internal sealed class CameraImpulseMixer {

    /// <summary>
    /// 同時に保持するCamera演出の上限を保持する。
    /// </summary>
    private const int MaxImpulses = 8;
    /// <summary>
    /// 寄り・画角が素早く効くまでの速さを保持する。値が大きいほど早く最大に達する。
    /// </summary>
    private const float ImpulseRiseSpeed = 4.0f;
    /// <summary>
    /// 揺れの向きを決める乱数の種を保持する。同じ入力なら同じ揺れになる。
    /// </summary>
    private const int RandomSeed = 1234;
    /// <summary>
    /// 再生中のCamera演出を保持する。
    /// </summary>
    private readonly List<CameraImpulse> _impulses = [];
    /// <summary>
    /// 揺れの向きを決める乱数を保持する。
    /// </summary>
    private readonly Random _random = new(RandomSeed);
    /// <summary>
    /// このFrameに加えた揺れの振幅の合計（m）を保持する。
    /// </summary>
    private float _shakeAmplitude;
    /// <summary>
    /// このFrameのController専用振動の最大強度を保持する。
    /// </summary>
    private float _rumbleStrength;
    /// <summary>
    /// 小さい揺れの加算で振動が発生しないよう、単独の衝撃の最大振幅を保持する。
    /// </summary>
    private float _rumbleAmplitude;

    /// <summary>
    /// このFrameに加えた揺れの振幅の合計（m）を取得する。
    /// </summary>
    internal float ShakeAmplitude => _shakeAmplitude;
    /// <summary>
    /// Controller専用振動の強さを取得する。
    /// </summary>
    internal float RumbleStrength => _rumbleStrength;
    /// <summary>
    /// Controllerへの換算に使う単独の衝撃の最大振幅を取得する。
    /// </summary>
    internal float RumbleAmplitude => _rumbleAmplitude;

    /// <summary>
    /// Camera演出を再生中の一覧へ追加する。上限を超える時は最も古い演出を捨てる。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    internal void Play(ICameraEventData timelineEvent) {

        ArgumentValidation.NotNull(timelineEvent);
        if (_impulses.Count >= MaxImpulses) {

            _impulses.RemoveAt(0);

        }

        _impulses.Add(new CameraImpulse(timelineEvent));

    }
    /// <summary>
    /// 再生中の演出をすべて止める。
    /// </summary>
    internal void Clear() {

        _impulses.Clear();
        _shakeAmplitude = 0.0f;
        _rumbleStrength = 0.0f;
        _rumbleAmplitude = 0.0f;

    }
    /// <summary>
    /// 再生中の演出を進め、位置Offsetと画角Offsetを合計する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <param name = "forward">World空間の正面単位方向</param>
    /// <param name = "right">Cameraの右方向の単位ベクトル</param>
    /// <param name = "fieldOfViewOffset">このFrameの縦画角の変化量（度）の出力先</param>
    /// <returns>合計した位置Offset</returns>
    internal Vector3 Evaluate(float deltaSeconds, Vector3 forward, Vector3 right, out float fieldOfViewOffset) {

        Vector3 offset = Vector3.Zero;
        fieldOfViewOffset = 0.0f;
        _shakeAmplitude = 0.0f;
        _rumbleStrength = 0.0f;
        _rumbleAmplitude = 0.0f;
        for (int index = _impulses.Count - 1; index >= 0; --index) {

            CameraImpulse impulse = _impulses[index];
            impulse.Elapsed += deltaSeconds;
            float t = impulse.Elapsed / impulse.Event.Duration;
            if (t >= 1.0f) {

                _impulses.RemoveAt(index);
                continue;

            }

            // 寄り・画角は素早く効いてゆっくり戻る山型の重みで掛け、揺れは時間とともに弱まる乱数で加える。
            float weight = MathF.Sin(MathF.Min(t * ImpulseRiseSpeed, 1.0f) * MathF.PI * 0.5f) * (1.0f - t) * (1.0f - t);
            offset += -forward * impulse.Event.Distance * weight;
            offset += Vector3.UnitY * impulse.Event.Height * weight;
            offset += right * impulse.Event.Side * weight;
            fieldOfViewOffset += impulse.Event.Fov * weight;
            _rumbleStrength = MathF.Max(_rumbleStrength, impulse.Event.Rumble * (1.0f - t));
            if (impulse.Event.Shake > 0.0f) {

                float amplitude = impulse.Event.Shake * (1.0f - t);
                _shakeAmplitude += amplitude;
                _rumbleAmplitude = MathF.Max(_rumbleAmplitude, amplitude);
                offset += right * ((float)_random.NextDouble() * 2.0f - 1.0f) * amplitude;
                offset += Vector3.UnitY * ((float)_random.NextDouble() * 2.0f - 1.0f) * amplitude;

            }

        }

        return offset;

    }

    /// <summary>
    /// 再生中のCamera演出1件と経過秒数。
    /// </summary>
    private sealed class CameraImpulse {

        /// <summary>
        /// 演出の内容を取得する。
        /// </summary>
        internal ICameraEventData Event { get; }
        /// <summary>
        /// 再生開始からの秒数を取得または設定する。
        /// </summary>
        internal float Elapsed { get; set; }

        /// <summary>
        /// CameraImpulseをTimelineイベントから作る。
        /// </summary>
        /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
        internal CameraImpulse(ICameraEventData timelineEvent) {

            Event = timelineEvent;

        }

    }

}
