namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避成立時の独立した反応。
/// </summary>
internal interface IJustDodgeReaction {

    /// <summary>
    /// 回避された攻撃者を受けて反応する。
    /// </summary>
    /// <param name = "attacker">攻撃を発生させたCharacter</param>
    void Apply(Character attacker);

}
