using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerを中心にMouse / Right Stickで周回し、ZoomできるThird Person Cameraを制御する。
/// </summary>
[SceneComponent("FollowCameraController")]
public sealed class FollowCameraController : Component {

    /// <summary>
    /// Cameraが追従するGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? target = null;
    /// <summary>
    /// Camera Actionを含むAction Map名を保持する。
    /// </summary>
    [SerializeField]
    private string actionMap = "Camera";
    /// <summary>
    /// Zoom Action名を保持する。
    /// </summary>
    [SerializeField]
    private string zoomAction = "Zoom";
    /// <summary>
    /// Look Action名を保持する。
    /// </summary>
    [SerializeField]
    private string lookAction = "Look";
    /// <summary>
    /// TargetからOrbit中心までのOffsetを保持する。
    /// </summary>
    [SerializeField]
    private float[] pivotOffset = [0.0f, 1.0f, 0.0f];
    /// <summary>
    /// Orbit中心からCameraまでの初期Offsetを保持する。
    /// </summary>
    [SerializeField]
    private float[] offset = [0.0f, 2.0f, -7.0f];
    /// <summary>
    /// 最小Camera距離を保持する。
    /// </summary>
    [SerializeField]
    private float minDistance = 3.0f;
    /// <summary>
    /// 最大Camera距離を保持する。
    /// </summary>
    [SerializeField]
    private float maxDistance = 12.0f;
    /// <summary>
    /// Zoom速度を保持する。
    /// </summary>
    [SerializeField]
    private float zoomSpeed = 5.0f;
    /// <summary>
    /// Mouse Look感度を保持する。
    /// </summary>
    [SerializeField]
    private float mouseSensitivity = 0.1f;
    /// <summary>
    /// Gamepad Look速度を保持する。
    /// </summary>
    [SerializeField]
    private float gamepadLookSpeed = 120.0f;
    /// <summary>
    /// 最小Pitch角度を保持する。
    /// </summary>
    [SerializeField]
    private float minPitch = -45.0f;
    /// <summary>
    /// 最大Pitch角度を保持する。
    /// </summary>
    [SerializeField]
    private float maxPitch = 75.0f;
    /// <summary>
    /// Hit SurfaceからCameraを手前へ離す距離を保持する。
    /// </summary>
    [SerializeField]
    private float collisionOffset = 0.3f;

    /// <summary>
    /// 解決済みZoom Actionを保持する。
    /// </summary>
    private InputAction? _zoomAction;
    /// <summary>
    /// 解決済みLook Actionを保持する。
    /// </summary>
    private InputAction? _lookAction;
    /// <summary>
    /// 現在のCamera距離を保持する。
    /// </summary>
    private float _distance;
    /// <summary>
    /// 現在のPitch角度を保持する。
    /// </summary>
    private float _pitch;
    /// <summary>
    /// 現在のYaw角度を保持する。
    /// </summary>
    private float _yaw;
    /// <summary>
    /// Camera Collisionに使用するRaycastを保持する。
    /// </summary>
    private Raycast? _raycast;
    /// <summary>
    /// QTE中などCamera Mapを停止した時のMouse入力抑止に使う。
    /// </summary>
    private InputActionMap? cameraActions;

    /// <summary>
    /// Follow / Orbit / Zoom設定と初期Camera角度を準備する。
    /// </summary>
    public override void Start() {

        if (target is null) {

            throw new InvalidDataException("FollowCameraController.target must reference a GameObject.");

        }

        if (string.IsNullOrWhiteSpace(actionMap) || string.IsNullOrWhiteSpace(zoomAction) || string.IsNullOrWhiteSpace(lookAction) || pivotOffset.Length != 3 || offset.Length != 3 || pivotOffset.Any(value => !float.IsFinite(value)) || offset.Any(value => !float.IsFinite(value)) || !float.IsFinite(minDistance) || minDistance <= 0.0f || !float.IsFinite(maxDistance) || maxDistance < minDistance || !float.IsFinite(zoomSpeed) || zoomSpeed < 0.0f || !float.IsFinite(mouseSensitivity) || mouseSensitivity < 0.0f || !float.IsFinite(gamepadLookSpeed) || gamepadLookSpeed < 0.0f || !float.IsFinite(minPitch) || !float.IsFinite(maxPitch) || minPitch >= maxPitch || !float.IsFinite(collisionOffset) || collisionOffset < 0.0f) {

            throw new InvalidDataException("FollowCameraController settings are invalid.");

        }

        _raycast = GameObject.GetComponent<Raycast>() ?? throw new InvalidDataException("FollowCameraController requires a Raycast component on the same GameObject.");
        Vector3 offsetVector = new(offset[0], offset[1], offset[2]);
        float offsetDistance = offsetVector.Length();
        if (!float.IsFinite(offsetDistance) || offsetDistance <= float.Epsilon) {

            throw new InvalidDataException("FollowCameraController.offset must have a non-zero length.");

        }

        // Scene設定のoffsetから、初期距離とOrbitのPitch / Yawを逆算する。
        _distance = Math.Clamp(offsetDistance, minDistance, maxDistance);
        Vector3 forward = -offsetVector / offsetDistance;
        _pitch = Math.Clamp(MathF.Asin(Math.Clamp(-forward.Y, -1.0f, 1.0f)) * 180.0f / MathF.PI, minPitch, maxPitch);
        _yaw = MathF.Atan2(forward.X, forward.Z) * 180.0f / MathF.PI;
        cameraActions = Input.GetActionMap(actionMap);
        _zoomAction = cameraActions.GetAction(zoomAction);
        _lookAction = cameraActions.GetAction(lookAction);
        ApplyCameraTransform();

    }
    /// <summary>
    /// Mouse / Right StickのLookとZoomをCamera角度へ反映する。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_zoomAction is null || _lookAction is null) {

            throw new InvalidOperationException("FollowCameraController has not started.");

        }

        float zoom = _zoomAction.ReadValue<float>();
        _distance = Math.Clamp(_distance + zoom * zoomSpeed * deltaSeconds, minDistance, maxDistance);
        // MouseはFrameごとの移動量、Right Stickは秒あたりの回転速度として扱う。
        // Cursor解放中はMouse移動でCameraを回さない。
        Vector2 gamepadLook = _lookAction.ReadValue<Vector2>();
        Vector2 mouseLook = Core.CursorLocked && cameraActions?.Enabled == true ? Input.MouseDelta : Vector2.Zero;
        _yaw += mouseLook.X * mouseSensitivity + gamepadLook.X * gamepadLookSpeed * deltaSeconds;
        _pitch = Math.Clamp(_pitch + mouseLook.Y * mouseSensitivity - gamepadLook.Y * gamepadLookSpeed * deltaSeconds, minPitch, maxPitch);
        ApplyCameraRotation();

    }
    /// <summary>
    /// Player移動後の位置へCameraを追従させる。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        ApplyCameraTransform();

    }

    /// <summary>
    /// 現在のOrbit角度・距離からCamera Position / Rotationを更新する。
    /// </summary>
    private void ApplyCameraTransform() {

        if (target is null || _raycast is null) {

            throw new InvalidOperationException("FollowCameraController has not started.");

        }

        Vector3 pivot = new(target.Transform.Position[0] + pivotOffset[0], target.Transform.Position[1] + pivotOffset[1], target.Transform.Position[2] + pivotOffset[2]);
        // Pivotを中心とした球面上の位置を、Pitch / Yawと距離から求める。
        float pitchRadians = _pitch * MathF.PI / 180.0f;
        float yawRadians = _yaw * MathF.PI / 180.0f;
        float horizontalDistance = MathF.Cos(pitchRadians) * _distance;
        Vector3 cameraOffset = new(-MathF.Sin(yawRadians) * horizontalDistance, MathF.Sin(pitchRadians) * _distance, -MathF.Cos(yawRadians) * horizontalDistance);
        Vector3 cameraPosition = pivot + cameraOffset;
        // PivotからCamera位置までに壁などのColliderがあれば、Hit位置の手前へCameraを寄せる。
        float desiredDistance = cameraOffset.Length();
        if (desiredDistance > float.Epsilon) {

            Vector3 rayDirection = cameraOffset / desiredDistance;
            if (_raycast.Cast(pivot, rayDirection, desiredDistance, out RaycastHit hit)) {

                float safeDistance = Math.Max(hit.Distance - collisionOffset, 0.0f);
                cameraPosition = pivot + rayDirection * safeDistance;

            }

        }

        float[] position = GameObject.Transform.Position;
        position[0] = cameraPosition.X;
        position[1] = cameraPosition.Y;
        position[2] = cameraPosition.Z;
        ApplyCameraRotation();

    }
    /// <summary>
    /// 現在のOrbit角度をCamera Rotationへ反映する。
    /// </summary>
    private void ApplyCameraRotation() {

        float[] rotation = GameObject.Transform.Rotation;
        rotation[0] = _pitch;
        rotation[1] = _yaw;
        rotation[2] = 0.0f;

    }

}
