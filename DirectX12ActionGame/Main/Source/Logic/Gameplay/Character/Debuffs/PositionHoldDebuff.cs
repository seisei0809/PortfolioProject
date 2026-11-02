namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Characterの位置を所有者の拘束で固定するデバフの共通基底。拘束が失効した時は効果も失効し、解除時に拘束を手放す。
/// </summary>
internal abstract class PositionHoldDebuff : CharacterDebuff {

    /// <summary>
    /// このデバフが所有する位置拘束を保持する。
    /// </summary>
    private readonly CharacterMotor.PositionHold _hold;

    /// <summary>
    /// 所有する位置拘束を取得する。派生側が引き寄せなどの操作に使う。
    /// </summary>
    protected CharacterMotor.PositionHold Hold => _hold;

    /// <summary>
    /// 位置拘束が生きている間は効果が有効。
    /// </summary>
    internal override bool IsActive => base.IsActive && _hold.IsActive;
    /// <summary>
    /// 位置を固定するため、移動を伴う行動を制限する。
    /// </summary>
    internal override bool RestrictsMovement => true;

    /// <summary>
    /// 付与者・定義・所有する位置拘束を受け取って保持する。
    /// </summary>
    /// <param name = "source">付与元</param>
    /// <param name = "definition">デバフの定義</param>
    /// <param name = "hold">このデバフが所有する位置拘束</param>
    protected PositionHoldDebuff(object source, DebuffDefinition definition, CharacterMotor.PositionHold hold) : base(source, definition) {

        _hold = hold;

    }
    /// <summary>
    /// 解除時に位置拘束の所有権を手放す。
    /// </summary>
    protected override void OnRemoved() => _hold.Dispose();

}
