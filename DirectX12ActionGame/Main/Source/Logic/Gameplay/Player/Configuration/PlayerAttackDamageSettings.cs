namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 通常・強攻撃の1段を、妖精へ分配する基準Damage。
/// </summary>
public sealed class PlayerAttackDamageSettings {

    /// <summary>
    /// 全命中時に1体の敵へ与える1段の合計Damageを取得または設定する。
    /// </summary>
    public float Total { get; set; } = float.NaN;

}
