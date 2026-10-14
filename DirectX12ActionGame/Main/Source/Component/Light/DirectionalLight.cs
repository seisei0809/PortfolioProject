using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// GameObject Rotationを方向として使うDirectional Light Component。
/// </summary>
[SceneComponent("DirectionalLight")]
public sealed class DirectionalLight : LightComponent {

    /// <summary>
    /// Ambient Colorを保持する。
    /// </summary>
    [SerializeField]
    private float[] ambient = [0.05f, 0.05f, 0.05f, 1.0f];

    /// <summary>
    /// Light Typeを取得する。
    /// </summary>
    private protected override CoreLightType LightType => CoreLightType.CoreLightType_Directional;

    /// <summary>
    /// Ambient Colorを取得する。
    /// </summary>
    protected override float[] AmbientColor => ambient;

}
