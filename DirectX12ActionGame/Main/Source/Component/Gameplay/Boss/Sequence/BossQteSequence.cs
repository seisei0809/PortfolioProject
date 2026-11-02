namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 最後のHPの区切りに達した時のQTEを担う部品の基底。成功したらBossController.EnterFinisherで撃破へ進める。
/// 付いていないボスは、最後の区切りでそのまま撃破へ進む。
/// </summary>
public abstract class BossQteSequence : BossSequence {

    /// <summary>
    /// 最後の区切りで残すHPを取得する。QTEの間だけボスを生かしておくための値で、ボスの開始時に一度だけ読む。
    /// </summary>
    internal abstract float FinalHealth { get; }

}
