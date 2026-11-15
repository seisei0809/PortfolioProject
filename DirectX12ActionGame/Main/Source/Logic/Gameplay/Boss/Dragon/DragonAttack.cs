namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴン専用の攻撃へ、生成時に確定した所有者と移動設定を渡す。
/// </summary>
internal abstract class DragonAttack : BossAttack {

    /// <summary>
    /// この攻撃を生成したドラゴン。攻撃の終了まで同じ対象を使う。
    /// </summary>
    protected DragonBossController Dragon { get; }
    /// <summary>
    /// 周回と離着陸の設定を取得する。
    /// </summary>
    protected DragonFlightSettings Flight => Dragon.Flight;
    /// <summary>
    /// 通常移動と共有する床の接続・着地点・移動制限を取得する。
    /// </summary>
    protected DragonFooting Footing => Dragon.Footing;

    /// <summary>
    /// 専用の所有者と技の設定を受け取る。
    /// </summary>
    /// <param name="owner">攻撃を生成したドラゴン</param>
    /// <param name="settings">使用する技の設定</param>
    protected DragonAttack(DragonBossController owner, BossAttackSettings settings) : base(owner, settings) {

        Dragon = owner;

    }

}
