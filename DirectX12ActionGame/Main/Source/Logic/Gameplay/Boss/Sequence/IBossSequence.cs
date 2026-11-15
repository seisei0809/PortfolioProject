namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスが演出を選ぶ際に使う共通の接続口。
/// </summary>
internal interface IBossSequence {

    /// <summary>
    /// 対象と部品が有効で、演出を選択できるかを取得する。
    /// </summary>
    bool CanRun { get; }
    /// <summary>
    /// 演出を開始する状態を取得する。
    /// </summary>
    IBossState State { get; }

}
