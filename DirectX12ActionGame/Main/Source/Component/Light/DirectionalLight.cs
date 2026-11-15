using System.Numerics;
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
    /// 環境光のRGBを取得または設定する。変更は次の描画同期で反映する。
    /// </summary>
    public Vector3 Ambient {

        get => new(ambient[0], ambient[1], ambient[2]);
        set {

            if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z) || value.X < 0 || value.Y < 0 || value.Z < 0) {

                throw new ArgumentOutOfRangeException(nameof(value), "環境光には0以上の有限値を指定してください。");

            }

            ambient[0] = value.X;
            ambient[1] = value.Y;
            ambient[2] = value.Z;

        }

    }

    /// <summary>
    /// Ambient Colorを取得する。
    /// </summary>
    protected override float[] AmbientColor => ambient;

    /// <summary>
    /// Light Typeを取得する。
    /// </summary>
    private protected override CoreLightType LightType => CoreLightType.CoreLightType_Directional;

}
