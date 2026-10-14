using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Physics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Player用のCamera。通常時はMouse / Right StickでOrbitし、Lock-on中は敵を画面中央、Playerを左下に置く。 TimelineのCameraイベントから一時的な寄り・画角・揺れを受け取り、壁際ではRaycastで手前へ寄せる。
/// </summary>
[SceneComponent("PlayerCameraRig")]
public sealed class PlayerCameraRig : Component {

    /// <summary>
    /// 追従するPlayerのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? target = null;
    /// <summary>
    /// Camera操作のAction Map名を保持する。
    /// </summary>
    [SerializeField]
    private string actionMap = "Camera";
    /// <summary>
    /// Right StickのLook Action名を保持する。
    /// </summary>
    [SerializeField]
    private string lookAction = "Look";
    /// <summary>
    /// ZoomのAction名を保持する。
    /// </summary>
    [SerializeField]
    private string zoomAction = "Zoom";
    /// <summary>
    /// 足元から注視点までの高さを保持する。
    /// </summary>
    [SerializeField]
    private float pivotHeight = 1.2f;
    /// <summary>
    /// 通常時の初期距離を保持する。
    /// </summary>
    [SerializeField]
    private float distance = 6.0f;
    /// <summary>
    /// Zoomの最小距離を保持する。
    /// </summary>
    [SerializeField]
    private float minDistance = 2.0f;
    /// <summary>
    /// Zoomの最大距離を保持する。
    /// </summary>
    [SerializeField]
    private float maxDistance = 10.0f;
    /// <summary>
    /// 1秒あたりのZoom量を保持する。
    /// </summary>
    [SerializeField]
    private float zoomSpeed = 5.0f;
    /// <summary>
    /// 初期Pitchをdegreeで保持する。正の値で見下ろす。
    /// </summary>
    [SerializeField]
    private float initialPitch = 15.0f;
    /// <summary>
    /// Pitchの下限を保持する。
    /// </summary>
    [SerializeField]
    private float minPitch = -30.0f;
    /// <summary>
    /// Pitchの上限を保持する。
    /// </summary>
    [SerializeField]
    private float maxPitch = 70.0f;
    /// <summary>
    /// Mouse移動量1あたりの回転角度を保持する。
    /// </summary>
    [SerializeField]
    private float mouseSensitivity = 0.1f;
    /// <summary>
    /// Right Stickを倒し切った時の1秒あたりの回転角度を保持する。
    /// </summary>
    [SerializeField]
    private float gamepadLookSpeed = 140.0f;
    /// <summary>
    /// 位置と回転の追従の速さを保持する。大きいほど素早く追う。
    /// </summary>
    [SerializeField]
    private float followSharpness = 14.0f;
    /// <summary>
    /// Lock-on中にPlayerの後方へ置く距離を保持する。
    /// </summary>
    [SerializeField]
    private float lockDistance = 4.5f;
    /// <summary>
    /// Lock-on中に注視点から上へずらす高さを保持する。Playerを画面の下側へ置く。
    /// </summary>
    [SerializeField]
    private float lockHeight = 1.0f;
    /// <summary>
    /// Lock-on中に右へずらす距離を保持する。Playerを画面の左側へ置く。
    /// </summary>
    [SerializeField]
    private float lockSide = 1.4f;
    /// <summary>
    /// Lock-on構図への追従の速さを保持する。
    /// </summary>
    [SerializeField]
    private float lockSharpness = 7.0f;
    /// <summary>
    /// 壁に当たった時に手前へ残す距離を保持する。
    /// </summary>
    [SerializeField]
    private float collisionOffset = 0.3f;

    // 同時に重ねられるCamera演出の最大数。
    /// <summary>
    /// 同時に保持するCamera演出の上限。
    /// </summary>
    private const int MaxImpulses = 8;
    /// <summary>
    /// 再生中のCamera演出を保持する。
    /// </summary>
    private readonly List<CameraImpulse> _impulses = [];
    /// <summary>
    /// 揺れの向きを決める乱数を保持する。
    /// </summary>
    private readonly Random _random = new(1234);
    /// <summary>
    /// 追従するPlayerを保持する。
    /// </summary>
    private PlayerController? _player;
    /// <summary>
    /// 描画Cameraを保持する。
    /// </summary>
    private Camera? _camera;
    /// <summary>
    /// 壁判定に使うRaycastを保持する。
    /// </summary>
    private Raycast? _raycast;
    /// <summary>
    /// 解決済みLook Actionを保持する。
    /// </summary>
    private InputAction? _look;
    /// <summary>
    /// 解決済みZoom Actionを保持する。
    /// </summary>
    private InputAction? _zoom;
    /// <summary>
    /// 演出を加える前の縦画角を保持する。
    /// </summary>
    private float _baseFieldOfView;
    /// <summary>
    /// 通常時のYawを保持する。
    /// </summary>
    private float _yaw;
    /// <summary>
    /// 通常時のPitchを保持する。
    /// </summary>
    private float _pitch;
    /// <summary>
    /// 平滑化したCamera位置を保持する。
    /// </summary>
    private Vector3 _position;
    /// <summary>
    /// 平滑化したYawを保持する。
    /// </summary>
    private float _smoothYaw;
    /// <summary>
    /// 平滑化したPitchを保持する。
    /// </summary>
    private float _smoothPitch;
    /// <summary>
    /// 平滑化した値を初期化済みかを保持する。
    /// </summary>
    private bool _initialized;

    /// <summary>
    /// 移動入力の基準にする、現在のCamera Forwardを取得する。
    /// </summary>
    public Vector3 Forward => Camera.CalculateForward([_smoothPitch, _smoothYaw, 0.0f]);

    /// <summary>
    /// 参照と入力を解決し、初期の向きを決める。
    /// </summary>
    public override void Start() {

        if (target is null || !float.IsFinite(distance) || !float.IsFinite(minDistance) || !float.IsFinite(maxDistance) || minDistance <= 0.0f || maxDistance < minDistance || minPitch >= maxPitch || followSharpness <= 0.0f || lockSharpness <= 0.0f || lockDistance <= 0.0f || collisionOffset < 0.0f) {

            throw new InvalidDataException("PlayerCameraRig settings are invalid.");

        }

        _player = target.GetComponents<Component>().OfType<PlayerController>().SingleOrDefault() ?? throw new InvalidDataException("PlayerCameraRig.target must implement PlayerController.");
        _camera = GameObject.GetComponent<Camera>() ?? throw new InvalidDataException("PlayerCameraRig requires a Camera on the same GameObject.");
        _raycast = GameObject.GetComponent<Raycast>() ?? throw new InvalidDataException("PlayerCameraRig requires a Raycast on the same GameObject.");
        InputActionMap map = Input.GetActionMap(actionMap);
        _look = map.GetAction(lookAction);
        _zoom = map.GetAction(zoomAction);
        _baseFieldOfView = _camera.FieldOfView;
        distance = Math.Clamp(distance, minDistance, maxDistance);
        ResetView();

    }
    /// <summary>
    /// 通常時の視点操作とZoomを読む。Lock-on中は向きをLock構図に任せる。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Update(float deltaSeconds) {

        distance = Math.Clamp(distance + _zoom!.ReadValue<float>() * zoomSpeed * deltaSeconds, minDistance, maxDistance);
        if (_player!.LockOnTarget is not null) {

            return;

        }

        // MouseはFrameごとの移動量、Right Stickは秒あたりの回転速度として扱う。Cursor解放中はMouseで回さない。
        Vector2 mouse = Core.CursorLocked ? Input.MouseDelta : Vector2.Zero;
        Vector2 stick = _look!.ReadValue<Vector2>();
        _yaw += mouse.X * mouseSensitivity + stick.X * gamepadLookSpeed * deltaSeconds;
        _pitch = Math.Clamp(_pitch + mouse.Y * mouseSensitivity - stick.Y * gamepadLookSpeed * deltaSeconds, minPitch, maxPitch);

    }
    /// <summary>
    /// Playerの移動後に構図を決め、演出と壁判定を加えてTransformへ反映する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (!_initialized) {

            ResetView();

        }

        Vector3 pivot = _player!.Position + Vector3.UnitY * pivotHeight;
        LockOnTarget? lockTarget = _player.LockOnTarget;
        // Lock-on中は敵の狙い位置を注視し、Playerの後ろ・右上から見て敵を中央、Playerを左下に置く。
        Vector3 desiredPosition;
        float desiredYaw;
        float desiredPitch;
        float sharpness;
        if (lockTarget is not null) {

            Vector3 aim = lockTarget.Character.AimPoint;
            Vector3 back = pivot - aim;
            back.Y = 0.0f;
            back = back.LengthSquared() > float.Epsilon ? Vector3.Normalize(back) : -_player.Forward;
            Vector3 right = new(-back.Z, 0.0f, back.X);
            desiredPosition = pivot + back * lockDistance + right * lockSide + Vector3.UnitY * lockHeight;
            (desiredYaw, desiredPitch) = LookAngles(aim - desiredPosition);
            sharpness = lockSharpness;
            // Lock解除時に視点が飛ばないよう、通常時の角度もLock構図へ合わせておく。
            _yaw = _smoothYaw;
            _pitch = Math.Clamp(_smoothPitch, minPitch, maxPitch);

        }
        else {

            desiredYaw = _yaw;
            desiredPitch = _pitch;
            desiredPosition = pivot - Camera.CalculateForward([_pitch, _yaw, 0.0f]) * distance;
            sharpness = followSharpness;

        }

        // 指数関数的に目標へ近づけ、Frame Rateに依存しない滑らかな追従にする。
        float blend = 1.0f - MathF.Exp(-sharpness * deltaSeconds);
        _position = Vector3.Lerp(_position, desiredPosition, blend);
        _smoothYaw += MathF.IEEERemainder(desiredYaw - _smoothYaw, 360.0f) * blend;
        _smoothPitch += (desiredPitch - _smoothPitch) * blend;
        Vector3 forward = Camera.CalculateForward([_smoothPitch, _smoothYaw, 0.0f]);
        Vector3 cameraRight = Vector3.Normalize(new Vector3(forward.Z, 0.0f, -forward.X));
        Vector3 finalPosition = _position + EvaluateImpulses(deltaSeconds, forward, cameraRight, out float fieldOfViewOffset);
        finalPosition = ResolveCollision(pivot, finalPosition);
        float[] position = GameObject.Transform.Position;
        position[0] = finalPosition.X;
        position[1] = finalPosition.Y;
        position[2] = finalPosition.Z;
        float[] rotation = GameObject.Transform.Rotation;
        rotation[0] = _smoothPitch;
        rotation[1] = _smoothYaw;
        rotation[2] = 0.0f;
        _camera!.FieldOfView = Math.Clamp(_baseFieldOfView + fieldOfViewOffset, 20.0f, 100.0f);

    }
    /// <summary>
    /// TimelineのCameraイベントを一時的な演出として追加する。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    public void Play(ICameraEventData timelineEvent) {

        ArgumentNullException.ThrowIfNull(timelineEvent);
        if (_impulses.Count >= MaxImpulses) {

            _impulses.RemoveAt(0);

        }

        _impulses.Add(new CameraImpulse(timelineEvent));

    }
    /// <summary>
    /// Playerの後ろへ視点を戻し、演出を消す。再戦時にも使う。
    /// </summary>
    public void ResetView() {

        if (_player is null || !_player.IsRuntimeReady) {

            return;

        }

        _yaw = _player.Yaw;
        _pitch = Math.Clamp(initialPitch, minPitch, maxPitch);
        _smoothYaw = _yaw;
        _smoothPitch = _pitch;
        _position = _player.Position + Vector3.UnitY * pivotHeight - Camera.CalculateForward([_pitch, _yaw, 0.0f]) * distance;
        _impulses.Clear();
        _initialized = true;

    }

    /// <summary>
    /// 視線ベクトルからYawとPitchを求める。
    /// </summary>
    /// <param name = "direction">今回の行動で固定するWorld空間の移動方向</param>
    /// <returns>Yaw、Pitch（degree）</returns>
    /// <param name = "Yaw">World座標のY軸回転角</param>
    private static (float Yaw, float Pitch) LookAngles(Vector3 direction) {

        float length = direction.Length();
        if (length <= float.Epsilon) {

            return (0.0f, 0.0f);

        }

        float yaw = MathF.Atan2(direction.X, direction.Z) * 180.0f / MathF.PI;
        float pitch = MathF.Asin(Math.Clamp(-direction.Y / length, -1.0f, 1.0f)) * 180.0f / MathF.PI;
        return (yaw, pitch);

    }
    /// <summary>
    /// 再生中の演出を進め、位置Offsetと画角Offsetを合計する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <param name = "forward">World空間の正面単位方向</param>
    /// <param name = "right">Camera基準または払い基準の右方向</param>
    /// <param name = "fieldOfViewOffset">このFrameのFOV変化量の出力先</param>
    /// <returns>合計した位置Offset</returns>
    private Vector3 EvaluateImpulses(float deltaSeconds, Vector3 forward, Vector3 right, out float fieldOfViewOffset) {

        Vector3 offset = Vector3.Zero;
        fieldOfViewOffset = 0.0f;
        for (int index = _impulses.Count - 1; index >= 0; --index) {

            CameraImpulse impulse = _impulses[index];
            impulse.Elapsed += deltaSeconds;
            float t = impulse.Elapsed / impulse.Event.Duration;
            if (t >= 1.0f) {

                _impulses.RemoveAt(index);
                continue;

            }

            // 寄り・画角は素早く効いてゆっくり戻る山型、揺れは時間とともに弱まる乱数で加える。
            float weight = MathF.Sin(MathF.Min(t * 4.0f, 1.0f) * MathF.PI * 0.5f) * (1.0f - t) * (1.0f - t);
            offset += -forward * impulse.Event.Distance * weight;
            offset += Vector3.UnitY * impulse.Event.Height * weight;
            offset += right * impulse.Event.Side * weight;
            fieldOfViewOffset += impulse.Event.Fov * weight;
            if (impulse.Event.Shake > 0.0f) {

                float amplitude = impulse.Event.Shake * (1.0f - t);
                offset += right * ((float)_random.NextDouble() * 2.0f - 1.0f) * amplitude;
                offset += Vector3.UnitY * ((float)_random.NextDouble() * 2.0f - 1.0f) * amplitude;

            }

        }

        return offset;

    }
    /// <summary>
    /// 注視点からCameraまでに壁があれば、Hit位置の手前へ寄せる。
    /// </summary>
    /// <param name = "pivot">Cameraの注視基準のWorld座標</param>
    /// <param name = "desired">遮蔽補正前に求めたCameraのWorld座標</param>
    /// <returns>壁判定後のCamera位置</returns>
    private Vector3 ResolveCollision(Vector3 pivot, Vector3 desired) {

        Vector3 toCamera = desired - pivot;
        float length = toCamera.Length();
        if (length <= float.Epsilon || !_raycast!.Cast(pivot, toCamera, length, out RaycastHit hit)) {

            return desired;

        }

        return pivot + toCamera / length * Math.Max(hit.Distance - collisionOffset, 0.0f);

    }

    /// <summary>
    /// 再生中のCamera演出1件と経過秒数。
    /// </summary>
    private sealed class CameraImpulse {

        /// <summary>
        /// 演出の内容を取得する。
        /// </summary>
        internal ICameraEventData Event { get; }
        /// <summary>
        /// 再生開始からの秒数を取得または設定する。
        /// </summary>
        internal float Elapsed { get; set; }

        /// <summary>
        /// CameraImpulseをTimelineイベントから作る。
        /// </summary>
        /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
        internal CameraImpulse(ICameraEventData timelineEvent) {

            Event = timelineEvent;

        }

    }

}
