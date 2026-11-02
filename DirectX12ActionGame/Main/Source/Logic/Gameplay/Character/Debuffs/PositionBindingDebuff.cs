namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 紫の効果などで、一定時間の間Characterの位置を固定するデバフ。
/// </summary>
internal sealed class PositionBindingDebuff : PositionHoldDebuff {

    /// <summary>
    /// 付与者・定義・位置拘束を受け取る。
    /// </summary>
    /// <param name = "source">付与元</param>
    /// <param name = "definition">デバフの定義</param>
    /// <param name = "hold">このデバフが所有する位置拘束</param>
    internal PositionBindingDebuff(object source, DebuffDefinition definition,
        CharacterMotor.PositionHold hold) : base(source, definition, hold) {

    }

}
