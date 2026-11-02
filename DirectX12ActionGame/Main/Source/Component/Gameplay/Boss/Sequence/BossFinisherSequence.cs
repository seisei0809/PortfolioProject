namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 撃破の演出を担う部品の基底。勝利の確定（HPを0にする）は状態の中で行う。
/// 付いていないボスは、共通の撃破状態（BossDefeatState）で倒れる。
/// </summary>
public abstract class BossFinisherSequence : BossSequence {

}
