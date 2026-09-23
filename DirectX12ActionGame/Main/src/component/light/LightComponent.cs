using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Light共通のColor、Intensity、AmbientとNative Light HandleのLifecycleを管理する。
/// </summary>
public abstract class LightComponent : Component
{
    /// <summary>
    /// Light Colorを保持する。
    /// </summary>
    [SerializeField]
    private float[] color = [1.0f, 1.0f, 1.0f, 1.0f];
    /// <summary>
    /// Light Intensityを保持する。
    /// </summary>
    [SerializeField]
    private float intensity = 1.0f;

    /// <summary>
    /// Native Lightを保持する。
    /// </summary>
    private NativeLight? _nativeLight;

    /// <summary>
    /// Light Typeを取得する。
    /// </summary>
    private protected abstract CoreLightType LightType { get; }
    /// <summary>
    /// Ambient Colorを取得する。
    /// </summary>
    protected virtual float[] AmbientColor => [0.0f, 0.0f, 0.0f, 1.0f];
    /// <summary>
    /// Rangeを取得する。
    /// </summary>
    protected virtual float Range => 1.0f;
    /// <summary>
    /// Inner Cone Angle Degreesを取得する。
    /// </summary>
    protected virtual float InnerConeAngleDegrees => 0.0f;
    /// <summary>
    /// Outer Cone Angle Degreesを取得する。
    /// </summary>
    protected virtual float OuterConeAngleDegrees => 0.0f;

    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start()
    {
        _nativeLight = Core.CreateLight(CreateNativeData());
    }
    /// <summary>
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    public override void Render()
    {
        _nativeLight?.SetData(CreateNativeData());
    }
    /// <summary>
    /// Component破棄時に所有Resourceを解放する。
    /// </summary>
    public override void OnDestroy()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        _nativeLight?.Dispose();
        _nativeLight = null;
    }
    /// <summary>
    /// GameObject.ActiveまたはEnabled変更をScene照明への参加状態へ同期する。
    /// LightのColor等は保持され、再有効化時に同じNative Resourceを再利用する。
    /// </summary>
    protected override void OnActiveStateChanged(bool active)
    {
        _nativeLight?.SetEnabled(active);
    }

    /// <summary>
    /// Native Dataを生成する。
    /// </summary>
    private CoreLightData CreateNativeData()
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        ValidateColor(color, "Color");
        /// <summary>
        /// ambientを保持する。
        /// </summary>
        float[] ambient = AmbientColor;
        ValidateColor(ambient, nameof(AmbientColor));
        if (!float.IsFinite(intensity) || intensity < 0.0f)
        {
            throw new InvalidDataException("Light intensity must be finite and zero or greater.");
        }

        /// <summary>
        /// directionを保持する。
        /// </summary>
        Vector3 direction = Camera.CalculateForward(GameObject.Transform.Rotation);
        /// <summary>
        /// positionを保持する。
        /// </summary>
        float[] position = GameObject.Transform.Position;
        /// <summary>
        /// dataを保持する。
        /// </summary>
        CoreLightData data = new()
        {
            type = LightType,
            range = Range,
            innerConeAngleDegrees = InnerConeAngleDegrees,
            outerConeAngleDegrees = OuterConeAngleDegrees
        };
        data.position[0] = position[0];
        data.position[1] = position[1];
        data.position[2] = position[2];
        data.direction[0] = direction.X;
        data.direction[1] = direction.Y;
        data.direction[2] = direction.Z;
        data.color[0] = color[0] * intensity;
        data.color[1] = color[1] * intensity;
        data.color[2] = color[2] * intensity;
        data.color[3] = color[3];
        data.ambientColor[0] = ambient[0];
        data.ambientColor[1] = ambient[1];
        data.ambientColor[2] = ambient[2];
        data.ambientColor[3] = ambient[3];
        return data;
    }
    /// <summary>
    /// Colorの設定値を検証する。
    /// </summary>
    /// <param name="color">RGBA Color 4成分</param>
    /// <param name="name">ValidateColorで検索・設定する名前</param>
    private static void ValidateColor(float[] color, string name)
    {
        if (color.Length != 4 || color.Any(value => !float.IsFinite(value)))
        {
            throw new InvalidDataException($"{name} must contain four finite values.");
        }
    }
}
