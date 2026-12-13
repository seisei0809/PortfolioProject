namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 最後のHPの区切りで、QTEより先に一度だけ挟む演出を提供する（ピンチの回復など）。Pendingの間だけ使う。
/// </summary>
internal interface IBossLastStandSequence : IBossSequence {

    /// <summary>
    /// まだ挟む必要があるかを取得する。falseならQTEへ進む。
    /// </summary>
    bool Pending { get; }

}
