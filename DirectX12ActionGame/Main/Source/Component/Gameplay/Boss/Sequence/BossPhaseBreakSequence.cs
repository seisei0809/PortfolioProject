namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 最後以外のHPの区切りに達した時の演出を担う部品の基底。
/// 状態の終わりで段階（BossController.StageIndex）を進めて戦闘へ戻すのは部品の責任とする。
/// 付いていないボスは、区切りに達した時点で段階を進めてそのまま戦闘を続ける。
/// </summary>
public abstract class BossPhaseBreakSequence : BossSequence {

}
