namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 押し出しや崩れの見た目に使う、0から1の進み具合の曲線をまとめる。
/// </summary>
internal static class EaseCurves {

    /// <summary>
    /// 最初に速く進み、終わりに向けて緩む2次のEase Outの値を求める。
    /// </summary>
    /// <param name = "t">進み具合（0から1）</param>
    /// <returns>曲線の値（0から1）</returns>
    internal static float EaseOutQuadratic(float t) => 1.0f - (1.0f - t) * (1.0f - t);
    /// <summary>
    /// 最初に速く進み、終わりに向けて緩む3次のEase Outの値を求める。
    /// </summary>
    /// <param name="t">進み具合（0から1）</param>
    /// <returns>曲線の値（0から1）</returns>
    internal static float EaseOutCubic(float t) => 1.0f - (1.0f - t) * (1.0f - t) * (1.0f - t);

}
