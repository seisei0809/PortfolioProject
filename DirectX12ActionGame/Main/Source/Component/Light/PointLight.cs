using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// GameObject PositionとRangeを使うPoint Light Component。
/// </summary>
[SceneComponent("PointLight")]
public sealed class PointLight : LightComponent {

    /// <summary>
    /// Light Rangeを保持する。
    /// </summary>
    [SerializeField]
    private float lightRange = 10.0f;

    /// <summary>
    /// 光が届く距離（m）を取得する。
    /// </summary>
    protected override float Range => lightRange;

    /// <summary>
    /// Light Typeを取得する。
    /// </summary>
    private protected override CoreLightType LightType => CoreLightType.CoreLightType_Point;

}
