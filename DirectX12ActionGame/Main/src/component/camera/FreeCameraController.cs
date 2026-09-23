using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// KeyboardとMouse入力からCamera GameObjectの移動・回転を更新する。
/// </summary>
[SceneComponent("FreeCameraController")]
public sealed class FreeCameraController : Component
{
    /// <summary>
    /// 移動速度を保持する。
    /// </summary>
    [SerializeField]
    private float moveSpeed = 3.0f;
    /// <summary>
    /// 視点回転速度を保持する。
    /// </summary>
    [SerializeField]
    private float lookSpeed = 0.1f;

    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start()
    {
        if (GameObject.GetComponent<Camera>() is null)
        {
            throw new InvalidOperationException("FreeCameraController needs a Camera Component.");
        }
    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds)
    {
        /// <summary>
        /// forwardを保持する。
        /// </summary>
        Vector3 forward = Camera.CalculateForward(GameObject.Transform.Rotation);
        /// <summary>
        /// rightを保持する。
        /// </summary>
        Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, forward));
        /// <summary>
        /// movementを保持する。
        /// </summary>
        Vector3 movement = Vector3.Zero;
        if (Input.IsKeyDown(KeyCode.W))
        {
            movement += forward;
        }
        if (Input.IsKeyDown(KeyCode.S))
        {
            movement -= forward;
        }
        if (Input.IsKeyDown(KeyCode.D))
        {
            movement += right;
        }
        if (Input.IsKeyDown(KeyCode.A))
        {
            movement -= right;
        }
        if (Input.IsKeyDown(KeyCode.E))
        {
            movement += Vector3.UnitY;
        }
        if (Input.IsKeyDown(KeyCode.Q))
        {
            movement -= Vector3.UnitY;
        }
        if (movement.LengthSquared() > 0.0f)
        {
            movement = Vector3.Normalize(movement) * moveSpeed * deltaSeconds;
            GameObject.Transform.Position[0] += movement.X;
            GameObject.Transform.Position[1] += movement.Y;
            GameObject.Transform.Position[2] += movement.Z;
        }

        /// <summary>
        /// mouseDeltaを保持する。
        /// </summary>
        Vector2 mouseDelta = Input.MouseDelta;
        GameObject.Transform.Rotation[0] = Math.Clamp(
            GameObject.Transform.Rotation[0] + mouseDelta.Y * lookSpeed,
            -89.0f,
            89.0f);
        GameObject.Transform.Rotation[1] += mouseDelta.X * lookSpeed;
    }

}
