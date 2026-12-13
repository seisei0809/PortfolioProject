using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// GameObject Position・DirectionとCone角度を使うSpot Light Component。
/// </summary>
[SceneComponent("SpotLight")]
public sealed class SpotLight : LightComponent {

    /// <summary>
    /// Light Rangeを保持する。
    /// </summary>
    [SerializeField]
    private float lightRange = 10.0f;
    /// <summary>
    /// 最も明るい範囲の半角（度）を保持する。
    /// </summary>
    [SerializeField]
    private float innerAngle = 20.0f;
    /// <summary>
    /// 光が届く範囲の半角（度）を保持する。
    /// </summary>
    [SerializeField]
    private float outerAngle = 35.0f;

    /// <summary>
    /// 光が届く距離（m）を取得する。
    /// </summary>
    protected override float Range => lightRange;
    /// <summary>
    /// 最も明るい範囲の半角（度）を取得する。
    /// </summary>
    protected override float InnerConeAngleDegrees => innerAngle;
    /// <summary>
    /// 光が届く範囲の半角（度）を取得する。
    /// </summary>
    protected override float OuterConeAngleDegrees => outerAngle;

    /// <summary>
    /// Light Typeを取得する。
    /// </summary>
    private protected override CoreLightType LightType => CoreLightType.CoreLightType_Spot;

}
