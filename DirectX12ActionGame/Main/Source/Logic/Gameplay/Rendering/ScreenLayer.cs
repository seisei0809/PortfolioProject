using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// このゲームでModelのパスやデカールを描く時点を定義する。設定（JSON）では名前で書く。
/// </summary>
public enum ScreenLayer {

    // 場面の中で描く。
    Scene = 0,
    // 画面全体の効果を掛けた後に、場面の深度で遮って重ねる（GameLayers.Overlay）。
    Overlay = 1

}

/// <summary>
/// ScreenLayerをModelのパス・デカールのレイヤーへ反映する。
/// </summary>
internal static class ScreenLayerExtensions {

    /// <summary>
    /// パスを描く時点を設定する。重ねる時点では深度を書かず、場面の深度で遮って描く。
    /// </summary>
    /// <param name="pass">設定するパス</param>
    /// <param name="layer">描く時点</param>
    internal static void SetScreenLayer(this ModelPass pass, ScreenLayer layer) {

        bool overlay = layer == ScreenLayer.Overlay;
        pass.Layers = overlay ? GameLayers.Overlay : 0u;
        pass.WritesDepth = !overlay;

    }
    /// <summary>
    /// デカールを画面全体の効果の後に、人物を除いた面へ投影するようにする。
    /// </summary>
    /// <param name="decal">設定するデカール</param>
    internal static void SetOverlay(this Decal decal) {

        decal.Layers = GameLayers.Overlay;
        decal.UseLayerDepth = true;

    }

}
