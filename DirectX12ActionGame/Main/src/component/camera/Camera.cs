using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// GameObject TransformとProjection設定をCore Cameraへ同期する。
/// </summary>
[SceneComponent("Camera")]
public sealed class Camera : Component
{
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
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    public override void Render()
    {
        /// <summary>
        /// forwardを保持する。
        /// </summary>
        Vector3 forward = CalculateForward(GameObject.Transform.Rotation);
        /// <summary>
        /// positionを保持する。
        /// </summary>
        Vector3 position = new(
            GameObject.Transform.Position[0],
            GameObject.Transform.Position[1],
            GameObject.Transform.Position[2]);
        Core.SetCamera(position, forward, Vector3.UnitY, fovY, near, far);
    }

    /// <summary>
    /// degree Euler RotationからCamera / Lightの正規化Forward Vectorを計算する。
    /// </summary>
    /// <param name="rotationDegrees">degree単位のEuler Rotation</param>
    /// <returns>入力値から計算した結果を返す。</returns>
    internal static Vector3 CalculateForward(float[] rotationDegrees)
    {
        /// <summary>
        /// pitchを保持する。
        /// </summary>
        float pitch = rotationDegrees[0] * MathF.PI / 180.0f;
        /// <summary>
        /// yawを保持する。
        /// </summary>
        float yaw = rotationDegrees[1] * MathF.PI / 180.0f;
        return Vector3.Normalize(new Vector3(
            MathF.Sin(yaw) * MathF.Cos(pitch),
            -MathF.Sin(pitch),
            MathF.Cos(yaw) * MathF.Cos(pitch)));
    }

}
