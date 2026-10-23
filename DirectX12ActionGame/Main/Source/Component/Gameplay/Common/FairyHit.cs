using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の到着時に適用する命中情報をまとめた変更不能な値。
/// </summary>
internal readonly record struct FairyHit {

    /// <summary>
    /// 実行する時刻付きイベント定義を取得する。
    /// </summary>
    public required FairyTimelineEvent TimelineEvent { get; init; }
    /// <summary>
    /// 今回の攻撃またはスキルの相手を取得する。
    /// </summary>
    public required Character? Target { get; init; }
    /// <summary>
    /// World空間の発生位置を取得する。
    /// </summary>
    public required Vector3 Position { get; init; }
    /// <summary>
    /// 今回の発射予定の最後の妖精かを取得する。
    /// </summary>
    public required bool IsLast { get; init; }
    /// <summary>
    /// 妖精のDamage受付結果を返す通知先を取得する。
    /// </summary>
    public required Func<Character, Vector3, bool>? OnFairyHit { get; init; }
    /// <summary>
    /// 今回の妖精1体へ配分する基準Damageを取得する。
    /// </summary>
    public required float BaseDamage { get; init; }
    /// <summary>
    /// 今回のParticleの拡大倍率を取得する。
    /// </summary>
    public required float EffectScale { get; init; }
    /// <summary>
    /// Damage・Hit Stop・怯みの倍率を取得する。
    /// </summary>
    public required ImpactScale Impact { get; init; }
    /// <summary>
    /// 発射時に固定したWorld空間の攻撃方向を取得する。
    /// </summary>
    public required Vector3 AttackDirection { get; init; }
    /// <summary>
    /// 発射元の属性とスキルの追加倍率を固定した攻撃情報を取得する。
    /// </summary>
    public AttackSession? Session { get; init; } = null;

    /// <summary>
    /// 省略可能な項目（攻撃の固定情報）をnullにした命中情報を作る。
    /// </summary>
    public FairyHit() {

    }

}
