using System.Numerics;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 既存の炎の流れを使い、連射が進むにつれてブレスの先端を口元へ押し戻す。
/// </summary>
internal sealed class DragonFinisherBreath : IDisposable {

    /// <summary>
    /// 炎の流れを所有する。
    /// </summary>
    private readonly DragonBeamStream<EffekseerInstance> _stream;
    /// <summary>
    /// ブレスの設定を保持する。
    /// </summary>
    private readonly DragonFinisherBreathSettings _settings;
    /// <summary>
    /// 最初と最後の命中時刻を保持する。
    /// </summary>
    private readonly (float Start, float End) _window;
    /// <summary>
    /// 直前の台本時刻を保持する。
    /// </summary>
    private float _previousTime;

    /// <summary>
    /// ボスの演出生成口と、連射に対応する時間を接続する。
    /// </summary>
    /// <param name="owner">演出を所有するボス</param>
    /// <param name="settings">ブレスの設定</param>
    /// <param name="start">先頭の命中時刻</param>
    /// <param name="end">最後の命中時刻</param>
    internal DragonFinisherBreath(BossController owner, DragonFinisherBreathSettings settings, float start, float end) {

        _settings = settings;
        _window = (start, end);
        _stream = new DragonBeamStream<EffekseerInstance>(
            position => owner.Effects.Spawn(settings.Effect, position, Vector3.Zero, settings.Scale),
            (effect, position) => owner.Effects.Move(effect, position, Vector3.Zero),
            effect => owner.Effects.Stop(effect), settings.Interval, settings.Speed);

    }

    /// <summary>
    /// 炎の小片をすべて停止する。
    /// </summary>
    public void Dispose() => _stream.Dispose();

    /// <summary>
    /// 口の現在位置から、押し戻された先端まで炎を流す。攻撃判定は作らない。
    /// </summary>
    /// <param name="owner">演出を所有するボス</param>
    /// <param name="time">台本の時刻</param>
    internal void Tick(BossController owner, float time) {

        float delta = Math.Max(0.0f, time - _previousTime);
        _previousTime = time;
        if (time < _window.Start || time >= _window.End) {

            _stream.Dispose();
            return;

        }
        Vector3 mouth = EffekseerSpawner.TryGetBoneWorldPosition(owner, _settings.MouthBone, out Vector3 point) ? point : owner.AimPoint;
        float pressure = GameMath.SmoothStep((time - _window.Start) / (_window.End - _window.Start));
        Vector3 tip = Vector3.Lerp(mouth, owner.Player.AimPoint, _settings.ReachRatio * (1.0f - pressure));
        _stream.Tick(mouth, tip, delta);

    }

}
