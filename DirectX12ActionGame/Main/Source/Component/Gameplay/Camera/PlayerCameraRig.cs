using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Physics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Player用のCamera。通常時はMouse / Right StickでOrbitし、Lock-on中は敵を画面中央、Playerを左下に置く。TimelineのCameraイベントから一時的な寄り・画角・揺れを受け取り、壁際ではRaycastで手前へ寄せる。
/// 入力・Lock-on構図・壁・体の押し出し・演出・書き込みは専用の部品へ委ね、このクラスは順序と受け渡しを担当する。
/// </summary>
[SceneComponent("PlayerCameraRig")]
public sealed class PlayerCameraRig : Component, ICameraImpulseSink, ICombatRestartable {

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
    /// Lock-on中に、Playerと敵の両方を画角へ収めるために、Cameraを後ろへ引ける最大の距離を保持する。0なら引かない。
    /// </summary>
    [SerializeField]
    private float lockMaxPullBack = 0.0f;
    /// <summary>
    /// 後ろへ引いた距離1mあたりに、Cameraを上へ上げる高さを保持する。
    /// </summary>
    [SerializeField]
    private float lockHeightPerPull = 0.0f;
    /// <summary>
    /// Lock-on中に、Playerを画角のどこまで外側へ置いてよいかを、画角の半分に対する割合で保持する。1で画面の端。
    /// </summary>
    [SerializeField]
    private float lockFrameMargin = 0.8f;
    /// <summary>
    /// 敵がPlayerの真上や真横にいる時に、後ろ向きを更新しなくなる水平距離を保持する。
    /// </summary>
    [SerializeField]
    private float lockMinHorizontal = 2.0f;
    /// <summary>
    /// 敵の体の半径の外側に、Cameraを離しておく余白の距離を保持する。体の高さより上へ出ている間は対象外。
    /// </summary>
    [SerializeField]
    private float lockBodyClearance = 0.0f;
    /// <summary>
    /// 敵の頭を画角のどこまで上側へ置いてよいかを、縦画角の半分に対する割合で保持する。1で画面の上端。
    /// </summary>
    [SerializeField]
    private float lockHeadMargin = 1.0f;
    /// <summary>
    /// Lock-on中に、Playerから見た敵の反対側の向きを回してよい最大の速さ（度/秒）を保持する。0なら即座に切り替える。
    /// 敵がPlayerの横を通り抜けた時に、Cameraが敵の体の中を直線で横切らず、Playerの周りを回り込むようにする。
    /// </summary>
    [SerializeField]
    private float lockTurnSpeed = 0.0f;
    /// <summary>
    /// 壁に当たった時に手前へ残す距離を保持する。
    /// </summary>
    [SerializeField]
    private float collisionOffset = 0.3f;
    /// <summary>
    /// Lock-on中に後ろへ壁があった時、壁に沿って回り込む最大の角度（度）を保持する。
    /// </summary>
    [SerializeField]
    private float lockWallSwingMaxDegrees = 120.0f;
    /// <summary>
    /// 壁沿いの回り込み角を探す刻み（度）を保持する。
    /// </summary>
    [SerializeField]
    private float lockWallSwingStepDegrees = 15.0f;
    /// <summary>
    /// 壁沿いの回り込み角を目標へ近づける速さを保持する。大きいほど速い。
    /// </summary>
    [SerializeField]
    private float lockWallSwingSharpness = 4.0f;
    /// <summary>
    /// 壁沿いに反対側へ切り替えるために必要な、空き距離の差（m）を保持する。左右のパタつきを防ぐ。
    /// </summary>
    [SerializeField]
    private float lockWallSideHysteresis = 2.0f;
    /// <summary>
    /// 今の側の空き距離が必要距離の何割以上あれば、壁沿いの左右の切替を行わないかを保持する。
    /// </summary>
    [SerializeField]
    private float lockWallSwitchGateRatio = 0.7f;
    /// <summary>
    /// 壁で寄せたCameraの距離が、壁から離れた時に戻る速さを保持する。大きいほど速く戻る。
    /// </summary>
    [SerializeField]
    private float obstructionReturnSharpness = 6.0f;
    /// <summary>
    /// カメラの揺れに合わせてGamepadを振動させるかを保持する。実行中はRumbleEnabledで切り替える。
    /// </summary>
    [SerializeField]
    private bool rumbleEnabled = true;
    /// <summary>
    /// この揺れの振幅（m）未満は振動させず、ここから振動の強さを立ち上げる値を保持する。rumbleFullAmplitudeより小さくする。
    /// </summary>
    [SerializeField]
    private float rumbleMinimumAmplitude = 0.0f;
    /// <summary>
    /// この揺れの振幅（m）で振動の強さが最大（1）になる値を保持する。
    /// </summary>
    [SerializeField]
    private float rumbleFullAmplitude = 0.15f;
    /// <summary>
    /// 高周波モーターの強さを、低周波モーターの強さに対して掛ける割合を保持する。
    /// </summary>
    [SerializeField]
    private float rumbleHighRatio = 0.6f;

    /// <summary>
    /// Start時に解決した参照と部品をまとめて保持する。Start前はnullのまま。
    /// </summary>
    private CameraRigBound? _bound;
    /// <summary>
    /// 演出を加える前の縦画角（度）を保持する。
    /// </summary>
    private float _baseFieldOfView;
    /// <summary>
    /// Timelineの寄り・画角・揺れの演出を重ねる部品を保持する。Startより前にPlayされてもよいよう初期化する。
    /// </summary>
    private readonly CameraImpulseMixer _impulses = new();
    /// <summary>
    /// 通常の追従の代わりにCameraの位置と向きを決める演出を保持する。nullなら通常の追従。
    /// </summary>
    private ICameraDirector? _director;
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
    /// 演出へ引き継ぐ、実際に表示中の位置・向き・画角を取得する。
    /// </summary>
    internal CameraView CurrentView => new(_position, _position + Forward, _bound is { } bound ? bound.ViewCamera.FieldOfView : _baseFieldOfView);

    /// <summary>
    /// カメラの揺れに合わせたGamepadの振動を送るかを取得または設定する。falseにすると送っている振動をすぐ止める。カメラの揺れ自体は止めない。
    /// </summary>
    public bool RumbleEnabled {

        get => rumbleEnabled;
        set {

            rumbleEnabled = value;
            // 開始後は振動を送る部品へも即座に反映する。
            if (_bound is { } bound) {

                bound.Rumble.Enabled = value;

            }

        }

    }

    /// <summary>
    /// 参照と入力を解決し、各部品を作って初期の向きを決める。
    /// </summary>
    public override void Start() {

        SettingsValidation.NotNull(target, "PlayerCameraRig.target", "target required");
        SettingsValidation.Finite(distance, "PlayerCameraRig.distance");
        SettingsValidation.Number(minDistance, "PlayerCameraRig.minDistance", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Number(maxDistance, "PlayerCameraRig.maxDistance", minDistance);
        SettingsValidation.Require(!(minPitch >= maxPitch), "PlayerCameraRig.minPitch", "must be less than maxPitch");
        SettingsValidation.Require(!(followSharpness <= 0.0f), "PlayerCameraRig.followSharpness", "must be greater than 0");
        SettingsValidation.Require(!(lockSharpness <= 0.0f), "PlayerCameraRig.lockSharpness", "must be greater than 0");
        SettingsValidation.Require(!(lockDistance <= 0.0f), "PlayerCameraRig.lockDistance", "must be greater than 0");
        SettingsValidation.Number(lockMaxPullBack, "PlayerCameraRig.lockMaxPullBack");
        SettingsValidation.Number(lockHeightPerPull, "PlayerCameraRig.lockHeightPerPull");
        SettingsValidation.Number(lockFrameMargin, "PlayerCameraRig.lockFrameMargin", 0.0f, 1.0f, false);
        SettingsValidation.Number(lockMinHorizontal, "PlayerCameraRig.lockMinHorizontal");
        SettingsValidation.Number(lockBodyClearance, "PlayerCameraRig.lockBodyClearance");
        SettingsValidation.Number(lockHeadMargin, "PlayerCameraRig.lockHeadMargin", 0.0f, 1.0f, false);
        SettingsValidation.Number(lockTurnSpeed, "PlayerCameraRig.lockTurnSpeed");
        SettingsValidation.Require(!(collisionOffset < 0.0f), "PlayerCameraRig.collisionOffset", "must be 0 or more");
        SettingsValidation.Number(lockWallSwingStepDegrees, "PlayerCameraRig.lockWallSwingStepDegrees", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Number(lockWallSwingMaxDegrees, "PlayerCameraRig.lockWallSwingMaxDegrees", lockWallSwingStepDegrees);
        SettingsValidation.Number(lockWallSwingSharpness, "PlayerCameraRig.lockWallSwingSharpness", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Number(lockWallSideHysteresis, "PlayerCameraRig.lockWallSideHysteresis");
        SettingsValidation.Number(lockWallSwitchGateRatio, "PlayerCameraRig.lockWallSwitchGateRatio", 0.0f, 1.0f, true);
        SettingsValidation.Number(obstructionReturnSharpness, "PlayerCameraRig.obstructionReturnSharpness", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Number(rumbleMinimumAmplitude, "PlayerCameraRig.rumbleMinimumAmplitude");
        SettingsValidation.Number(rumbleFullAmplitude, "PlayerCameraRig.rumbleFullAmplitude", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Require(!(rumbleMinimumAmplitude >= rumbleFullAmplitude), "PlayerCameraRig.rumbleMinimumAmplitude", "must be less than rumbleFullAmplitude");
        SettingsValidation.Number(rumbleHighRatio, "PlayerCameraRig.rumbleHighRatio", 0.0f, 1.0f, true);

        PlayerController player = target.RequireComponent<PlayerController>("PlayerCameraRig.target must implement PlayerController.");
        Camera camera = GameObject.RequireComponent<Camera>("PlayerCameraRig requires a Camera on the same GameObject.");
        Raycast raycast = GameObject.RequireComponent<Raycast>("PlayerCameraRig requires a Raycast on the same GameObject.");
        InputActionMap map = Input.GetActionMap(actionMap);
        _baseFieldOfView = camera.FieldOfView;
        CameraOrbitInput orbit = new CameraOrbitInput(
            new CameraOrbitSettings {
                ZoomSpeed = zoomSpeed,
                MinDistance = minDistance,
                MaxDistance = maxDistance,
                MouseSensitivity = mouseSensitivity,
                GamepadLookSpeed = gamepadLookSpeed,
                MinPitch = minPitch,
                MaxPitch = maxPitch
            },
            map.GetAction(lookAction),
            map.GetAction(zoomAction),
            () => Core.CursorLocked ? Input.MouseDelta : Vector2.Zero,
            distance);
        CameraObstruction obstruction = new CameraObstruction(raycast, collisionOffset, obstructionReturnSharpness);
        CameraBodyClearance bodies = new CameraBodyClearance(lockBodyClearance);
        LockOnFramer lockOn = new LockOnFramer(
            new LockOnSettings {
                Distance = lockDistance,
                Height = lockHeight,
                Side = lockSide,
                HeightPerPull = lockHeightPerPull,
                MaxPullBack = lockMaxPullBack,
                FrameMargin = lockFrameMargin,
                MinHorizontal = lockMinHorizontal,
                HeadMargin = lockHeadMargin,
                TurnSpeed = lockTurnSpeed,
                WallSwing = new LockOnWallSwingSettings {
                    MaxDegrees = lockWallSwingMaxDegrees,
                    StepDegrees = lockWallSwingStepDegrees,
                    Sharpness = lockWallSwingSharpness,
                    SideHysteresis = lockWallSideHysteresis,
                    SwitchGateRatio = lockWallSwitchGateRatio
                }
            },
            obstruction,
            bodies,
            _baseFieldOfView,
            () => Core.GetClientSize());
        _bound = new CameraRigBound {
            Player = player,
            ViewCamera = camera,
            Orbit = orbit,
            Obstruction = obstruction,
            Bodies = bodies,
            LockOn = lockOn,
            PoseWriter = new CameraPoseWriter(GameObject, camera),
            Rumble = new CameraRumble(Input, new CameraRumbleSettings(rumbleEnabled, rumbleMinimumAmplitude, rumbleFullAmplitude, rumbleHighRatio))
        };
        ResetView();
        CombatRegistry.For(Scene).AddRestartable(this);

    }
    /// <summary>
    /// 再戦に備えて、再戦時の視点戻しの登録を解除する。
    /// </summary>
    public override void OnDestroy() {

        CombatRegistry.For(Scene).RemoveRestartable(this);
        // 破棄後に振動が残らないよう、送っている振動を止める。
        if (_bound is { } bound) {

            bound.Rumble.Stop();

        }

    }
    /// <summary>
    /// Cameraが無効になった時に、送っている振動を止める。
    /// </summary>
    /// <param name = "active">新しい実効Active状態</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active && _bound is { } bound) {

            bound.Rumble.Stop();

        }

    }
    /// <summary>
    /// 通常時の視点操作とZoomを読む。Lock-on中は向きをLock構図に任せる。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Update(float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        bound.Orbit.Read(deltaSeconds, bound.Player.LockOnTarget is not null);

    }
    /// <summary>
    /// Playerの移動後に構図を決め、演出と壁判定を加えてTransformへ反映する。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (!_initialized) {

            ResetView();

        }

        if (_bound is not { } bound) {

            return;

        }

        if (_director is not null) {

            ApplyDirectedView(bound, _director.Evaluate(deltaSeconds), deltaSeconds);
            if (_director.RumbleStrength is float strength) {

                bound.Rumble.Apply(_director.RumbleFromTimeline ? _impulses.ShakeAmplitude : 0.0f, deltaSeconds, strength);

            }
            else {

                bound.Rumble.Apply(_impulses.ShakeAmplitude + _director.ShakeAmplitude, deltaSeconds);

            }
            return;

        }

        Vector3 pivot = bound.Player.Position + Vector3.UnitY * pivotHeight;
        LockOnTarget? lockTarget = bound.Player.LockOnTarget;
        // Lock-on中は敵の狙い位置を注視し、Playerの後ろ・右上から見て敵を中央、Playerを左下に置く。
        Vector3 desiredPosition;
        float desiredYaw;
        float desiredPitch;
        float sharpness;
        if (lockTarget is not null) {

            (desiredPosition, desiredYaw, desiredPitch) = bound.LockOn.Frame(pivot, lockTarget.Character, bound.Player.Forward, deltaSeconds);
            sharpness = lockSharpness;
            // Lock解除時に視点が飛ばないよう、通常時の角度もLock構図へ合わせておく。
            bound.Orbit.Yaw = _smoothYaw;
            bound.Orbit.Pitch = bound.Orbit.ClampPitch(_smoothPitch);

        }
        else {

            // Lock-onを外したら、壁沿いの回り込み角を0へ戻しておく。
            bound.LockOn.ReleaseWallSwing();
            desiredYaw = bound.Orbit.Yaw;
            desiredPitch = bound.Orbit.Pitch;
            desiredPosition = pivot - Camera.CalculateForward([bound.Orbit.Pitch, bound.Orbit.Yaw, 0.0f]) * bound.Orbit.Distance;
            sharpness = followSharpness;

        }

        // 指数関数的に目標へ近づけ、Frame Rateに依存しない滑らかな追従にする。
        float blend = GameMath.ExpBlend(sharpness, deltaSeconds);
        _position = Vector3.Lerp(_position, desiredPosition, blend);
        _smoothYaw += MathF.IEEERemainder(desiredYaw - _smoothYaw, 360.0f) * blend;
        _smoothPitch += (desiredPitch - _smoothPitch) * blend;
        // 平滑化の途中でも、Cameraが敵の体の中へ入り込まないよう、体の外側へ沿わせて押し出す。壁は最終位置で扱う。
        _position = PushOutOfBodies(bound, _position);
        if (lockTarget is not null) {

            // 追従の途中でも、Playerが画角の外へ出ないよう視線を寄せる。
            (_smoothYaw, _smoothPitch) = bound.LockOn.KeepPlayerInFrame(_position, pivot, _smoothYaw, _smoothPitch);

        }

        Vector3 forward = Camera.CalculateForward([_smoothPitch, _smoothYaw, 0.0f]);
        Vector3 cameraRight = Vector3.Normalize(GameMath.RightOf(forward));
        Vector3 finalPosition = _position + _impulses.Evaluate(deltaSeconds, forward, cameraRight, out float fieldOfViewOffset);
        finalPosition = ConstrainFinalPosition(bound, pivot, finalPosition, deltaSeconds);
        bound.PoseWriter.Write(finalPosition, _smoothPitch, _smoothYaw, _baseFieldOfView + fieldOfViewOffset);
        bound.Rumble.Apply(_impulses.ShakeAmplitude, deltaSeconds);

    }
    /// <summary>
    /// TimelineのCameraイベントを一時的な演出として追加する。
    /// </summary>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    public void Play(ICameraEventData timelineEvent) => _impulses.Play(timelineEvent);
    /// <summary>
    /// Playerの後ろへ視点を戻し、演出を消す。再戦時にも使う。
    /// </summary>
    public void ResetView() {

        if (_bound is not { } bound || !bound.Player.IsRuntimeReady) {

            return;

        }

        bound.Orbit.Yaw = bound.Player.Yaw;
        bound.Orbit.Pitch = bound.Orbit.ClampPitch(initialPitch);
        bound.Obstruction.ResetPull();
        _smoothYaw = bound.Orbit.Yaw;
        _smoothPitch = bound.Orbit.Pitch;
        _position = bound.Player.Position + Vector3.UnitY * pivotHeight - Camera.CalculateForward([bound.Orbit.Pitch, bound.Orbit.Yaw, 0.0f]) * bound.Orbit.Distance;
        _impulses.Clear();
        _director = null;
        bound.LockOn.Reset();
        _initialized = true;

    }

    /// <summary>
    /// 再戦の順序の先頭として、Playerの後ろへ視点を戻す。
    /// </summary>
    int ICombatRestartable.RestartOrder => 0;
    /// <summary>
    /// 再戦時にPlayerの後ろへ視点を戻し、演出を消す。
    /// </summary>
    void ICombatRestartable.RestartCombat() => ResetView();

    /// <summary>
    /// 通常の追従の代わりにCameraを動かす演出を設定する。nullを渡すと通常の追従へ戻り、演出が終わった時の位置と向きから滑らかに合流する。
    /// </summary>
    /// <param name="director">Cameraの位置・注視点・画角を毎Frame決める演出。nullで解除</param>
    internal void SetDirector(ICameraDirector? director) {

        _director = director;

    }
    /// <summary>
    /// 通常の追従の向きを、Playerの背後から指定位置を見る向きへ合わせる。演出が終わった直後に、敵が画角の外へ残らないようにする。
    /// 現在のCameraからは通常の追従の滑らかさで合流する。
    /// </summary>
    /// <param name="lookAt">見る対象のWorld位置</param>
    internal void AlignBehindPlayerTowards(Vector3 lookAt) {

        if (_bound is not { } bound || !bound.Player.IsRuntimeReady) {

            return;

        }

        (float yaw, _) = CameraAngles.LookAngles(lookAt - bound.Player.Position);
        bound.Orbit.Yaw = yaw;
        bound.Orbit.Pitch = bound.Orbit.ClampPitch(initialPitch);

    }

    /// <summary>
    /// 演出が決めた位置・注視点・画角をTransformとCameraへ反映し、演出が終わった時に滑らかに戻れるよう通常側の状態も同期する。
    /// </summary>
    /// <param name="view">演出が決めたCameraの視点</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    private void ApplyDirectedView(CameraRigBound bound, CameraView view, float deltaSeconds) {

        // 演出のカメラも壁の向こうへ回り込まないよう、注視点から壁までの手前へ寄せる。
        Vector3 resolved = bound.Obstruction.Resolve(view.LookAt, view.Position);
        (float yaw, float pitch) = CameraAngles.LookAngles(view.LookAt - resolved);
        // 演出中もTimelineのCameraイベント（揺れなど）を重ねる。
        Vector3 forward = Camera.CalculateForward([pitch, yaw, 0.0f]);
        Vector3 right = Vector3.Normalize(GameMath.RightOf(forward));
        Vector3 shaken = resolved + _impulses.Evaluate(deltaSeconds, forward, right, out float fieldOfViewOffset);
        bound.PoseWriter.Write(shaken, pitch, yaw, view.FieldOfView + fieldOfViewOffset);
        _position = resolved;
        _smoothYaw = yaw;
        _smoothPitch = pitch;
        bound.Orbit.Yaw = yaw;
        bound.Orbit.Pitch = bound.Orbit.ClampPitch(pitch);

    }
    /// <summary>
    /// Cameraの位置が戦闘中の体へ入らないよう押し出す。押し出し時の後ろ向きは、Lock-on中の記録か、Playerの背後にする。
    /// </summary>
    /// <param name = "bound">Start時に解決した部品と参照</param>
    /// <param name = "position">押し出す前のCameraのWorld座標</param>
    /// <returns>体の外へ出したCameraのWorld座標</returns>
    private Vector3 PushOutOfBodies(CameraRigBound bound, Vector3 position) => bound.Bodies.PushOut(position, CombatRegistry.For(Scene).Targets, bound.LockOn.BackOr(-bound.Player.Forward));
    /// <summary>
    /// Cameraの最終位置を、体の押し出しの後に壁の寄せ込みで決める。壁は最後に掛け、壁の外へ出さない。
    /// </summary>
    /// <param name = "bound">Start時に解決した部品と参照</param>
    /// <param name = "pivot">Cameraの注視基準のWorld座標</param>
    /// <param name = "position">演出の揺れを加えた、制約前のCameraのWorld座標</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>体と壁の制約を掛けたCameraのWorld座標</returns>
    private Vector3 ConstrainFinalPosition(CameraRigBound bound, Vector3 pivot, Vector3 position, float deltaSeconds) => bound.Obstruction.ResolveSmoothed(pivot, PushOutOfBodies(bound, position), deltaSeconds);

    /// <summary>
    /// Start時に解決した追従対象・Camera・部品をまとめる。
    /// </summary>
    private sealed class CameraRigBound {

        /// <summary>
        /// 追従するPlayerを取得または設定する。
        /// </summary>
        internal required PlayerController Player { get; init; }
        /// <summary>
        /// 描画Cameraを取得または設定する。
        /// </summary>
        internal required Camera ViewCamera { get; init; }
        /// <summary>
        /// 通常時のYaw・Pitch・距離の目標値と、Zoom・回転の入力を担当する部品を取得または設定する。
        /// </summary>
        internal required CameraOrbitInput Orbit { get; init; }
        /// <summary>
        /// 壁の手前への寄せ込みを担当する部品を取得または設定する。
        /// </summary>
        internal required CameraObstruction Obstruction { get; init; }
        /// <summary>
        /// 敵の体の押し出しを担当する部品を取得または設定する。
        /// </summary>
        internal required CameraBodyClearance Bodies { get; init; }
        /// <summary>
        /// Lock-on構図を決める部品を取得または設定する。
        /// </summary>
        internal required LockOnFramer LockOn { get; init; }
        /// <summary>
        /// 位置・向き・画角をTransformとCameraへ書き込む部品を取得または設定する。
        /// </summary>
        internal required CameraPoseWriter PoseWriter { get; init; }
        /// <summary>
        /// カメラの揺れを振動へ変えて送る部品を保持する。
        /// </summary>
        internal required CameraRumble Rumble { get; init; }

    }

}
