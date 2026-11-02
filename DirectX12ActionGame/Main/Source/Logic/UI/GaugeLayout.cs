using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.UI;

/// <summary>
/// 横ゲージの満タン寸法を親の矩形から読み、塗りの割合をアンカー範囲へ反映する。
/// </summary>
public static class GaugeLayout {

    /// <summary>
    /// 左端と高さを親へ合わせ、横幅だけを指定した割合にする。
    /// </summary>
    /// <param name="fill">背景を親に持つゲージの塗り</param>
    /// <param name="ratio">残量の割合。0から1へ制限する</param>
    public static void SetRatio(SpriteRenderer fill, float ratio) {

        ArgumentValidation.NotNull(fill);
        if (!float.IsFinite(ratio)) {

            throw new ArgumentOutOfRangeException(nameof(ratio), "指定された値が許容範囲外です。");

        }
        RectTransform layout = fill.Layout;
        if (layout.Parent is null) {

            throw new InvalidOperationException("ゲージの塗りには、ゲージ全体の大きさを持つ親の矩形が必要です。");

        }
        layout.SetAnchors(Vector2.Zero, new Vector2(Math.Clamp(ratio, 0, 1), 1));
        layout.Pivot = Vector2.Zero;
        layout.Position = Vector2.Zero;
        layout.SizeDelta = Vector2.Zero;

    }

}
