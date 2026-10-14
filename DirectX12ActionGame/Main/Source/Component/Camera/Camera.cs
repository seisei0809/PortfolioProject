using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// GameObject TransformとProjection設定をCore Cameraへ同期する。
/// </summary>
[SceneComponent("Camera")]
public sealed class Camera : Component {

    /// <summary>
    /// Vertical FOVをdegree単位で保持する。
    /// </summary>
    [SerializeField]
    private float fovY = 50.0f;
    /// <summary>
    /// Near Clip Planeを保持する。
    /// </summary>
    [SerializeField]
    private float near = 0.1f;
    /// <summary>
    /// Far Clip Planeを保持する。
    /// </summary>
    [SerializeField]
    private float far = 100.0f;

    /// <summary>
    /// Vertical FOVをdegree単位で取得または設定する。Camera演出で一時的に画角を変える時に使う。
    /// </summary>
    public float FieldOfView { get => fovY; set => fovY = float.IsFinite(value) && value > 1.0f && value < 170.0f ? value : throw new ArgumentOutOfRangeException(nameof(value), "Field of view must be between 1 and 170 degrees."); }

    /// <summary>
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    public override void Render() {

        Vector3 forward = CalculateForward(GameObject.Transform.Rotation);
        Vector3 position = new(GameObject.Transform.Position[0], GameObject.Transform.Position[1], GameObject.Transform.Position[2]);
        Core.SetCamera(position: position, forward: forward, up: Vector3.UnitY, fovYDegrees: fovY, nearZ: near, farZ: far);

    }
    /// <summary>
    /// World位置を、このCameraで描いた時のClient領域上のPixel位置へ変換する。左上が原点で、Yは下向き。
    /// RendererのLookAtLH / PerspectiveFovLHと同じ計算をC#側で行う。
    /// </summary>
    /// <param name = "world">変換するWorld位置</param>
    /// <param name = "screen">Client領域上のPixel位置</param>
    /// <returns>Cameraの前方（Near面より奥）にある場合はtrueを返す。</returns>
    public bool TryWorldToScreen(Vector3 world, out Vector2 screen) {

        screen = Vector2.Zero;
        (uint width, uint height) = Core.GetClientSize();
        if (width == 0 || height == 0) {

            return false;

        }

        // View空間の右・上・前の軸を、LookAtLHと同じく前方向と上方向の外積で作る。
        Vector3 eye = new(GameObject.Transform.Position[0], GameObject.Transform.Position[1], GameObject.Transform.Position[2]);
        Vector3 forward = CalculateForward(GameObject.Transform.Rotation);
        Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, forward));
        Vector3 up = Vector3.Cross(forward, right);
        Vector3 relative = world - eye;
        float depth = Vector3.Dot(relative, forward);
        if (depth <= near) {

            return false;

        }

        // 透視投影で-1〜1の正規化座標へ直し、Pixel座標へ広げる。
        float tanHalf = MathF.Tan(fovY * MathF.PI / 360.0f);
        float aspect = (float)width / height;
        float ndcX = Vector3.Dot(relative, right) / (depth * tanHalf * aspect);
        float ndcY = Vector3.Dot(relative, up) / (depth * tanHalf);
        screen = new Vector2((ndcX + 1.0f) * 0.5f * width, (1.0f - ndcY) * 0.5f * height);
        return true;

    }
    /// <summary>
    /// 指定位置の横方向Pixel移動を、透視投影に対応したWorld距離へ変換する。
    /// </summary>
    /// <param name = "position">深度を計るWorld位置</param>
    /// <param name = "pixels">画面右方向のPixel距離</param>
    /// <returns>同じ深度平面上のWorld Offset。Camera後方や最小化中は0</returns>
    public Vector3 ScreenHorizontalOffset(Vector3 position, float pixels) {

        if (!float.IsFinite(pixels)) {

            throw new ArgumentOutOfRangeException(nameof(pixels));

        }

        (_, uint height) = Core.GetClientSize();
        Vector3 eye = new(GameObject.Transform.Position[0], GameObject.Transform.Position[1], GameObject.Transform.Position[2]);
        Vector3 forward = CalculateForward(GameObject.Transform.Rotation);
        float depth = Vector3.Dot(position - eye, forward);
        if (height == 0 || depth <= near) {

            return Vector3.Zero;

        }

        Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, forward));
        return right * (pixels * 2.0f * depth * MathF.Tan(fovY * MathF.PI / 360.0f) / height);

    }

    /// <summary>
    /// degree Euler RotationからCamera / Lightの正規化Forward Vectorを計算する。
    /// </summary>
    /// <param name = "rotationDegrees">degree単位のEuler Rotation</param>
    /// <returns>入力値から計算した結果を返す。</returns>
    internal static Vector3 CalculateForward(float[] rotationDegrees) {

        float pitch = rotationDegrees[0] * MathF.PI / 180.0f;
        float yaw = rotationDegrees[1] * MathF.PI / 180.0f;
        return Vector3.Normalize(new Vector3(MathF.Sin(yaw) * MathF.Cos(pitch), -MathF.Sin(pitch), MathF.Cos(yaw) * MathF.Cos(pitch)));

    }

}
