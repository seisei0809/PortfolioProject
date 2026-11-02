using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 飛ぶ斬撃の表示を発射位置から進行方向へ動かす。判定は持たず、通常の攻撃と撃破の演出で同じ表示を共有する。
/// </summary>
internal sealed class FlyingSlashWave {

    /// <summary>
    /// 表示を出すボスを保持する。
    /// </summary>
    private readonly BossController _owner;
    /// <summary>
    /// 表示の大きさ・寿命・高さの設定を保持する。
    /// </summary>
    private readonly BossFlyingSlashSettings _settings;
    /// <summary>
    /// 発射時刻・移動量・判定の寿命を保持するwaveイベント。
    /// </summary>
    private readonly StrikeTimelineEvent _wave;
    /// <summary>
    /// 発射した足元の位置を保持する。
    /// </summary>
    private Vector3 _origin;
    /// <summary>
    /// 進行方向を保持する。
    /// </summary>
    private Vector3 _forward;
    /// <summary>
    /// 発射してから進めた時間（判定の寿命に対する経過）を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 発射済みかを保持する。
    /// </summary>
    private bool _released;
    /// <summary>
    /// 表示中のEffekseer個体を保持する。
    /// </summary>
    private EffekseerInstance? _visual;
    /// <summary>
    /// 斬撃の進む速さの倍率を保持する。通常の攻撃は1、最後の演出だけ1未満にする。
    /// </summary>
    private float _speedScale = 1.0f;

    /// <summary>
    /// 発射位置から進んだ距離（m）を取得する。
    /// </summary>
    internal float Advanced => _wave.Length * _elapsed / _wave.Duration;
    /// <summary>
    /// 表示の全長を進み終えたかを取得する。
    /// </summary>
    internal bool IsFinished => _released && _elapsed >= _wave.Duration;
    /// <summary>
    /// 発射した足元の位置を取得する。
    /// </summary>
    internal Vector3 Origin => _origin;
    /// <summary>
    /// 現在の斬撃の中心（先端の表示位置）を取得する。
    /// </summary>
    internal Vector3 Head => _origin + _forward * Advanced + Vector3.UnitY * _settings.VisualHeight;
    /// <summary>
    /// 表示を生成する担当を接続する。
    /// </summary>
    /// <param name="owner">表示を出すボス</param>
    /// <param name="settings">表示の設定</param>
    /// <param name="wave">発射時刻と移動量を持つwaveイベント</param>
    internal FlyingSlashWave(BossController owner, BossFlyingSlashSettings settings, StrikeTimelineEvent wave) {

        _owner = owner;
        _settings = settings;
        _wave = wave;

    }
    /// <summary>
    /// Timelineの溜めから、判定の発射位置を持つwaveイベントを取り出す。
    /// </summary>
    /// <param name="cast">溜めと発射を含むTimeline</param>
    /// <returns>発射位置を定義するwaveイベント</returns>
    internal static StrikeTimelineEvent FindWave(ActionTimeline cast) => cast.Events.OfType<StrikeTimelineEvent>().Single(e => string.Equals(e.Shape,
        "wave", StringComparison.OrdinalIgnoreCase));
    /// <summary>
    /// 指定した足元と向きから斬撃を発射し、表示のEffekseerを生成する。
    /// </summary>
    /// <param name="origin">発射する足元の位置</param>
    /// <param name="forward">進行方向</param>
    /// <param name="speedScale">斬撃の進む速さの倍率。1で通常の速さ、1未満で遅くする</param>
    internal void Release(Vector3 origin, Vector3 forward, float speedScale = 1.0f) {

        _origin = origin;
        _forward = forward;
        _released = true;
        _speedScale = speedScale;
        // 速さの倍率に合わせて表示の寿命を延ばし、素材の再生速度も同じ倍率で落とす。素材の終了フェードまでの時間は変えない。
        float effectSpeed = _settings.AnimationSpeed * _speedScale * _settings.WaveEffectSeconds / _wave.Duration;
        _visual = _owner.Effects.Spawn(_settings.WaveEffect, _origin + Vector3.UnitY * _settings.VisualHeight,
            Rotation(), scale: _settings.WaveScale, lifetime: _wave.Duration / (_settings.AnimationSpeed * _speedScale),
            speed: effectSpeed);

    }
    /// <summary>
    /// 発射後の表示を進め、全長を進み終えたかを返す。発射前は何もしない。
    /// </summary>
    /// <param name="deltaSeconds">進める時間（ボスの演出時計）</param>
    /// <returns>表示の全長を進み終えたか</returns>
    internal bool Advance(float deltaSeconds) {

        if (!_released) {

            return false;

        }

        _elapsed = Math.Min(_wave.Duration, _elapsed + deltaSeconds * _settings.AnimationSpeed * _speedScale);
        _owner.Effects.Move(_visual, Head, Rotation());
        return IsFinished;

    }
    /// <summary>
    /// 表示を止めて破棄する。
    /// </summary>
    internal void Stop() {

        _owner.Effects.Stop(_visual);
        _visual = null;

    }
    /// <summary>
    /// 斬撃の正面を進行方向へ向ける。
    /// </summary>
    /// <returns>WorldのEuler角</returns>
    private Vector3 Rotation() => new(0.0f, GameMath.YawDegreesOf(_forward), 0.0f);

}
