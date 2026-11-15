namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 飛び移った後に通常着地へつなぐか、回廊専用の姿勢をとるかを指定する。
/// </summary>
internal enum DragonFlightArrival {

    /// <summary>
    /// 降りずにホバーへ戻る。
    /// </summary>
    None,
    /// <summary>
    /// 通常の地上姿勢へ移る。
    /// </summary>
    Center,
    /// <summary>
    /// 回廊専用の火球姿勢へ移る。
    /// </summary>
    Perch

}
