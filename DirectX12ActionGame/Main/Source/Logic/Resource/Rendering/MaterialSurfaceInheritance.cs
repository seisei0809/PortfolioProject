namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 演出Materialが元Slotの質感をどこまで引き継ぐかを表す。
/// </summary>
public enum MaterialSurfaceInheritance {

    // 引き継がない
    None = 0,
    // Base TextureとDiffuse色だけを引き継ぐ
    BaseColor = 1,
    // Base Colorに加え、影色・反射・発光・Normal MapのTextureと照明定数も引き継ぐ
    Lighting = 2

}
