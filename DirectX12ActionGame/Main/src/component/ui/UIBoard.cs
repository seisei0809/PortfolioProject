using System.Text.Json.Serialization;

namespace Seisei3DActionGame.UI;

/// <summary>
/// UIAnchorで使用する列挙値を定義する。
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UIAnchor
{
    TopLeft,
    TopCenter,
    TopRight,
    MiddleLeft,
    Center,
    MiddleRight,
    BottomLeft,
    BottomCenter,
    BottomRight
}

/// <summary>
/// Reference ResolutionとAnchorから現在Client SizeのScreen座標へ変換する。
/// </summary>
public sealed class UIBoard
{
    /// <summary>
    /// UIBoardを初期化する。
    /// </summary>
    /// <param name="referenceWidth">UI Reference Resolutionの幅（pixel）</param>
    /// <param name="referenceHeight">UI Reference Resolutionの高さ（pixel）</param>
    public UIBoard(float referenceWidth, float referenceHeight)
    {
        if (!float.IsFinite(referenceWidth) || !float.IsFinite(referenceHeight) ||
            referenceWidth <= 0.0f || referenceHeight <= 0.0f)
        {
            throw new ArgumentOutOfRangeException(nameof(referenceWidth));
        }
        ReferenceWidth = referenceWidth;
        ReferenceHeight = referenceHeight;
    }

    /// <summary>
    /// Reference Widthを取得する。
    /// </summary>
    public float ReferenceWidth { get; }
    /// <summary>
    /// Reference Heightを取得する。
    /// </summary>
    public float ReferenceHeight { get; }

    /// <summary>
    /// Reference ResolutionとAnchorから現在Client SizeのScreen Positionへ変換する。
    /// </summary>
    /// <param name="x">X成分</param>
    /// <param name="y">Y成分</param>
    /// <param name="currentWidth">現在Client領域の幅（pixel）</param>
    /// <param name="currentHeight">現在Client領域の高さ（pixel）</param>
    public (float X, float Y) ScalePosition(
        float x,
        float y,
        float currentWidth,
        float currentHeight) =>
        (x * currentWidth / ReferenceWidth, y * currentHeight / ReferenceHeight);
    /// <summary>
    /// Reference Resolution基準のSizeを現在Client Sizeへ拡縮する。
    /// </summary>
    /// <param name="width">対象の横幅</param>
    /// <param name="height">対象の縦幅</param>
    /// <param name="currentWidth">現在Client領域の幅（pixel）</param>
    /// <param name="currentHeight">現在Client領域の高さ（pixel）</param>
    public (float Width, float Height) ScaleSize(
        float width,
        float height,
        float currentWidth,
        float currentHeight) =>
        (width * currentWidth / ReferenceWidth, height * currentHeight / ReferenceHeight);
    /// <summary>
    /// Reference ResolutionとAnchorから現在Client SizeのScreen Positionへ変換する。
    /// </summary>
    /// <param name="x">X成分</param>
    /// <param name="y">Y成分</param>
    /// <param name="currentWidth">現在Client領域の幅（pixel）</param>
    /// <param name="currentHeight">現在Client領域の高さ（pixel）</param>
    /// <param name="anchor">UI配置の基準Anchor</param>
    public (float X, float Y) ScalePosition(
        float x,
        float y,
        float currentWidth,
        float currentHeight,
        UIAnchor anchor)
    {
        (float scaledX, float scaledY) = ScalePosition(x, y, currentWidth, currentHeight);
        (float anchorX, float anchorY) = GetAnchorOrigin(currentWidth, currentHeight, anchor);
        return (anchorX + scaledX, anchorY + scaledY);
    }

    /// <summary>
    /// Anchor Originを取得する。
    /// </summary>
    /// <param name="currentWidth">現在Client領域の幅（pixel）</param>
    /// <param name="currentHeight">現在Client領域の高さ（pixel）</param>
    /// <param name="anchor">UI配置の基準Anchor</param>
    /// <returns>AnchorOriginの現在値を返す。</returns>
    private static (float X, float Y) GetAnchorOrigin(
        float currentWidth,
        float currentHeight,
        UIAnchor anchor) => anchor switch
        {
            UIAnchor.TopLeft => (0.0f, 0.0f),
            UIAnchor.TopCenter => (currentWidth * 0.5f, 0.0f),
            UIAnchor.TopRight => (currentWidth, 0.0f),
            UIAnchor.MiddleLeft => (0.0f, currentHeight * 0.5f),
            UIAnchor.Center => (currentWidth * 0.5f, currentHeight * 0.5f),
            UIAnchor.MiddleRight => (currentWidth, currentHeight * 0.5f),
            UIAnchor.BottomLeft => (0.0f, currentHeight),
            UIAnchor.BottomCenter => (currentWidth * 0.5f, currentHeight),
            UIAnchor.BottomRight => (currentWidth, currentHeight),
            _ => throw new ArgumentOutOfRangeException(nameof(anchor))
        };
}
