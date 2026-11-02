using System.Numerics;

namespace Seisei3DActionGame.UI;

/// <summary>
/// 解決済みの基準解像度上の座標と寸法を、現在のClient座標へ変換する。
/// </summary>
public sealed class UIBoard {

    /// <summary>
    /// Reference Widthを取得する。
    /// </summary>
    public float ReferenceWidth { get; }
    /// <summary>
    /// Reference Heightを取得する。
    /// </summary>
    public float ReferenceHeight { get; }
    /// <summary>
    /// UIBoardを初期化する。
    /// </summary>
    /// <param name = "referenceWidth">UI Reference Resolutionの幅（pixel）</param>
    /// <param name = "referenceHeight">UI Reference Resolutionの高さ（pixel）</param>
    public UIBoard(float referenceWidth, float referenceHeight) {

        if (!float.IsFinite(referenceWidth) || !float.IsFinite(referenceHeight) || referenceWidth <= 0.0f || referenceHeight <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(referenceWidth), "指定された値が許容範囲外です。");

        }

        ReferenceWidth = referenceWidth;
        ReferenceHeight = referenceHeight;

    }
    /// <summary>
    /// 基準解像度上の座標を現在のClient座標へ変換する。
    /// </summary>
    /// <param name = "x">X成分</param>
    /// <param name = "y">Y成分</param>
    /// <param name = "currentWidth">現在Client領域の幅（pixel）</param>
    /// <param name = "currentHeight">現在Client領域の高さ（pixel）</param>
    public (float X, float Y) ScalePosition(float x, float y, float currentWidth,
        float currentHeight) => (x * currentWidth / ReferenceWidth, y * currentHeight / ReferenceHeight);
    /// <summary>
    /// Reference Resolution基準のSizeを現在Client Sizeへ拡縮する。
    /// </summary>
    /// <param name = "width">対象の横幅</param>
    /// <param name = "height">対象の縦幅</param>
    /// <param name = "currentWidth">現在Client領域の幅（pixel）</param>
    /// <param name = "currentHeight">現在Client領域の高さ（pixel）</param>
    public (float Width, float Height) ScaleSize(float width, float height, float currentWidth,
        float currentHeight) => (width * currentWidth / ReferenceWidth, height * currentHeight / ReferenceHeight);
    /// <summary>
    /// 現在のClient座標をUI基準座標へ戻し、必要なら画面中央を原点にする。
    /// </summary>
    /// <param name="position">Client領域内のPixel座標</param>
    /// <param name="currentWidth">現在Client領域の幅</param>
    /// <param name="currentHeight">現在Client領域の高さ</param>
    /// <param name="centered">中央原点で返す場合はtrue</param>
    /// <returns>UIの基準解像度上の座標</returns>
    public Vector2 ToReferencePosition(Vector2 position, float currentWidth, float currentHeight, bool centered = false) {

        if (!float.IsFinite(currentWidth) || !float.IsFinite(currentHeight) || currentWidth <= 0 || currentHeight <= 0) {

            throw new ArgumentOutOfRangeException(nameof(currentWidth), "クライアント領域の大きさには正の有限値を指定してください。");

        }
        Vector2 origin = centered ? new Vector2(currentWidth * 0.5f, currentHeight * 0.5f) : Vector2.Zero;
        return new Vector2((position.X - origin.X) * ReferenceWidth / currentWidth,
            (position.Y - origin.Y) * ReferenceHeight / currentHeight);

    }

}
