namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスが受けた1回の被弾に掛ける倍率。Damageの倍率と、Breakゲージの溜まりの倍率を持つ。
/// </summary>
/// <param name="Damage">受けるDamageへ掛ける倍率</param>
/// <param name="Break">Breakゲージの溜まりへ掛ける倍率</param>
internal readonly record struct BossHitModifier(float Damage, float Break) {

    /// <summary>
    /// 何も変えない倍率を取得する。
    /// </summary>
    internal static BossHitModifier None => new(1.0f, 1.0f);

}

/// <summary>
/// 被弾に対する補正ルール1つ。状況（Breakしている、隙、近距離、空中）ごとのクラスがこの契約を実装し、BossDamageRuleSetに並べる。
/// </summary>
internal interface IBossDamageRule {

    /// <summary>
    /// 被弾の状況を見て、このルールの倍率を返す。当てはまらなければ何も変えない倍率を返す。
    /// </summary>
    /// <param name="owner">被弾したボス</param>
    /// <param name="damage">受けた被弾の情報</param>
    /// <returns>このルールの倍率</returns>
    BossHitModifier Evaluate(BossController owner, in DamageInfo damage);

}

/// <summary>
/// 被弾に対する補正ルールを並べ、倍率をすべて掛け合わせる。
/// </summary>
internal sealed class BossDamageRuleSet {

    /// <summary>
    /// 適用するルールの一覧を保持する。
    /// </summary>
    private readonly IReadOnlyList<IBossDamageRule> _rules;

    /// <summary>
    /// 適用するルールの一覧を受け取る。
    /// </summary>
    /// <param name="rules">適用するルールの一覧</param>
    internal BossDamageRuleSet(IReadOnlyList<IBossDamageRule> rules) {

        _rules = rules;

    }
    /// <summary>
    /// 全ルールの倍率を掛け合わせる。
    /// </summary>
    /// <param name="owner">被弾したボス</param>
    /// <param name="damage">受けた被弾の情報</param>
    /// <returns>掛け合わせた倍率</returns>
    internal BossHitModifier Resolve(BossController owner, in DamageInfo damage) {

        float damageScale = 1.0f;
        float breakScale = 1.0f;
        foreach (IBossDamageRule rule in _rules) {

            BossHitModifier modifier = rule.Evaluate(owner, damage);
            damageScale *= modifier.Damage;
            breakScale *= modifier.Break;

        }

        return new BossHitModifier(damageScale, breakScale);

    }

}

/// <summary>
/// Breakして崩れている間は、受けるDamageを増やす。
/// </summary>
internal sealed class BreakStateDamageRule : IBossDamageRule {

    /// <summary>
    /// 崩れている時だけ、設定のDamage倍率を返す。
    /// </summary>
    /// <param name="owner">被弾したボス</param>
    /// <param name="damage">受けた被弾の情報</param>
    /// <returns>このルールの倍率</returns>
    public BossHitModifier Evaluate(BossController owner, in DamageInfo damage) => new(owner.Defense.DamageMultiplier, 1.0f);

}

/// <summary>
/// 攻撃後の隙（Timelineのopening窓）の間は、受けるDamageを増やす。
/// </summary>
internal sealed class OpeningDamageRule : IBossDamageRule {

    /// <summary>
    /// 隙の間だけ、設定のDamage倍率を返す。
    /// </summary>
    /// <param name="owner">被弾したボス</param>
    /// <param name="damage">受けた被弾の情報</param>
    /// <returns>このルールの倍率</returns>
    public BossHitModifier Evaluate(BossController owner,
        in DamageInfo damage) => owner.Timeline.IsOpening ? new(owner.Profile.Pressure.OpeningDamageMultiplier,
        1.0f) : BossHitModifier.None;

}

/// <summary>
/// 攻撃そのものが持つBreak倍率（満タンの強攻撃など）を、Breakゲージの溜まりへ掛ける。
/// </summary>
internal sealed class AttackBreakRule : IBossDamageRule {

    /// <summary>
    /// 命中情報のBreak倍率をそのまま返す。
    /// </summary>
    /// <param name="owner">被弾したボス</param>
    /// <param name="damage">受けた被弾の情報</param>
    /// <returns>このルールの倍率</returns>
    public BossHitModifier Evaluate(BossController owner, in DamageInfo damage) => new(1.0f, damage.BreakScale);

}

/// <summary>
/// 近距離からの命中は、Breakゲージの溜まりを増やす。
/// </summary>
internal sealed class CloseRangeBreakRule : IBossDamageRule {

    /// <summary>
    /// 攻撃した相手が近距離にいる時だけ、設定のBreak倍率を返す。
    /// </summary>
    /// <param name="owner">被弾したボス</param>
    /// <param name="damage">受けた被弾の情報</param>
    /// <returns>このルールの倍率</returns>
    public BossHitModifier Evaluate(BossController owner, in DamageInfo damage) {

        System.Numerics.Vector3 offset = GameMath.Flat(damage.Source.Position - owner.Position);
        return offset.Length() <= owner.Profile.Pressure.CloseRange ? new(1.0f,
            owner.Profile.Pressure.CloseBreakMultiplier) : BossHitModifier.None;

    }

}

/// <summary>
/// 攻撃した相手が空中にいる時は、DamageとBreakゲージの溜まりを増やす。
/// </summary>
internal sealed class AirborneHitRule : IBossDamageRule {

    /// <summary>
    /// 攻撃した相手が地面にいない時だけ、設定の倍率を返す。
    /// </summary>
    /// <param name="owner">被弾したボス</param>
    /// <param name="damage">受けた被弾の情報</param>
    /// <returns>このルールの倍率</returns>
    public BossHitModifier Evaluate(BossController owner,
        in DamageInfo damage) => damage.Source.Motor.IsGrounded ? BossHitModifier.None : new(owner.Profile.Pressure.AirborneDamageMultiplier,
        owner.Profile.Pressure.AirborneBreakMultiplier);

}
