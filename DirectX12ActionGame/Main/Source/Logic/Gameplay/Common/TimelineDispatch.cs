using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Timelineイベントの実行時情報をまとめた変更不能な値。
/// </summary>
internal readonly record struct TimelineDispatch {

    /// <summary>
    /// 実行する時刻付きイベント定義を取得する。
    /// </summary>
    public required TimelineEvent TimelineEvent { get; init; }
    /// <summary>
    /// 今回の攻撃またはスキルの相手を取得する。
    /// </summary>
    public required Character? Target { get; init; }
    /// <summary>
    /// 妖精のDamage受付結果を返す通知先を取得する。
    /// </summary>
    public Func<Character, Vector3, bool>? OnFairyHit { get; init; } = null;
    /// <summary>
    /// 今回のParticleの拡大倍率を取得する。
    /// </summary>
    public float EffectScale { get; init; } = 1.0f;
    /// <summary>
    /// 対象がいない着弾でも固定する演出中心を取得する。
    /// </summary>
    public Vector3? EffectOrigin { get; init; }
    /// <summary>
    /// Timelineと同期して演出を進める再生速度の倍率を取得する。
    /// </summary>
    public float PlaybackSpeed { get; init; } = 1.0f;
    /// <summary>
    /// Damage・Hit Stop・怯みの倍率を取得する。
    /// </summary>
    public ImpactScale? Impact { get; init; } = null;
    /// <summary>
    /// 発射時に固定したWorld空間の攻撃方向を取得する。
    /// </summary>
    public Vector3? AttackDirection { get; init; } = null;
    /// <summary>
    /// 発射時に固定した属性・Damage・溜め条件を取得する。
    /// </summary>
    public AttackSession? Session { get; init; } = null;

    /// <summary>
    /// 指定を省略した再生・合成項目へ既定値を設定する。
    /// </summary>
    public TimelineDispatch() {

    }

}
