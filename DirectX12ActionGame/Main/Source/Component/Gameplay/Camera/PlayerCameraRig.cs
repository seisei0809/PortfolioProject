using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 入力・ロックオン構図・演出の部品を順に更新し、プレイヤー用の視点をCameraへ渡す。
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
    private float minDistance = 1.5f;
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
    /// 台本の演出から通常の追従へ戻る時に、追従の速さを弱めた状態から通常へ戻すまでの秒数を保持する。
    /// 演出の最後の構図から一気に跳ばず、滑らかに背後へ回り込ませる。
    /// </summary>
    [SerializeField]
    private float releaseBlendSeconds = 1.0f;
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
    private PlayerCameraRigBindings? _bound;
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
    /// 操作で動かせない間の視点と、その固定を解除できる所有者を保持する。
    /// </summary>
    private (object Owner, CameraView View)? _heldView;
    /// <summary>
    /// 任意地点への注視を要求した所有者を保持する。
    /// </summary>
    private object? _pointFocusOwner;
    /// <summary>
    /// 所有者が指定したWorld空間の注視位置を保持する。
    /// </summary>
    private Vector3? _pointFocus;
    /// <summary>
    /// 壁の距離補正を掛ける前の平滑化したCamera位置を保持する。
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
    /// 台本の演出から戻った後、追従の速さを弱めておく残り秒数を保持する。
    /// </summary>
    private float _releaseBlend;
    /// <summary>
    /// 直前のFrameがLock-onか地点の注視の構図だったかを保持する。始めたFrameで前回の後ろ向きを捨てる。
    /// </summary>
    private bool _wasFraming;

    /// <summary>
    /// 移動入力の基準にする、現在のCamera Forwardを取得する。
    /// </summary>
    public Vector3 Forward => GameMath.DirectionFromEuler(_smoothPitch, _smoothYaw);

    /// <summary>
    /// Playerの準備後に最初の視点を決め終え、演出を受け付けられるかを取得する。
    /// </summary>
    internal bool ViewReady => _initialized;
    /// <summary>
    /// 描画に使うカメラを取得する。開始前はnull。
    /// </summary>
    internal Camera? ViewCamera => _bound?.ViewCamera;
    /// <summary>
    /// 演出へ引き継ぐ、実際に表示中の位置・向き・画角を取得する。
    /// </summary>
    internal CameraView CurrentView => new(GameObject.Transform.GetPosition(),
        GameObject.Transform.GetPosition() + Forward, _bound is { } bound ? bound.ViewCamera.FieldOfView : _baseFieldOfView);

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

        SettingsValidation.NotNull(target, "PlayerCameraRig.target", "対象を指定してください。");
        SettingsValidation.Finite(distance, "PlayerCameraRig.distance");
        SettingsValidation.Number(minDistance, "PlayerCameraRig.minDistance", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Number(maxDistance, "PlayerCameraRig.maxDistance", minDistance);
        SettingsValidation.Require(!(minPitch >= maxPitch), "PlayerCameraRig.minPitch", "maxPitchより小さい値を指定してください。");
        SettingsValidation.Require(!(followSharpness <= 0.0f), "PlayerCameraRig.followSharpness", "0より大きい値を指定してください。");
        SettingsValidation.Number(releaseBlendSeconds, "PlayerCameraRig.releaseBlendSeconds", 0.0f);
        SettingsValidation.Require(!(lockSharpness <= 0.0f), "PlayerCameraRig.lockSharpness", "0より大きい値を指定してください。");
        SettingsValidation.Require(!(lockDistance <= 0.0f), "PlayerCameraRig.lockDistance", "0より大きい値を指定してください。");
        SettingsValidation.Number(lockMaxPullBack, "PlayerCameraRig.lockMaxPullBack");
        SettingsValidation.Number(lockHeightPerPull, "PlayerCameraRig.lockHeightPerPull");
        SettingsValidation.Number(lockFrameMargin, "PlayerCameraRig.lockFrameMargin", 0.0f, 1.0f, false);
        SettingsValidation.Number(lockMinHorizontal, "PlayerCameraRig.lockMinHorizontal");
        SettingsValidation.Number(lockHeadMargin, "PlayerCameraRig.lockHeadMargin", 0.0f, 1.0f, false);
        SettingsValidation.Number(lockTurnSpeed, "PlayerCameraRig.lockTurnSpeed");
        SettingsValidation.Number(rumbleMinimumAmplitude, "PlayerCameraRig.rumbleMinimumAmplitude");
        SettingsValidation.Number(rumbleFullAmplitude, "PlayerCameraRig.rumbleFullAmplitude", 0.0f, float.PositiveInfinity, false);
        SettingsValidation.Require(!(rumbleMinimumAmplitude >= rumbleFullAmplitude),
            "PlayerCameraRig.rumbleMinimumAmplitude", "rumbleFullAmplitudeより小さい値を指定してください。");
        SettingsValidation.Number(rumbleHighRatio, "PlayerCameraRig.rumbleHighRatio", 0.0f, 1.0f, true);

        PlayerController player = target.RequireComponent<PlayerController>("PlayerCameraRig.targetにはPlayerControllerが必要です。");
        Camera camera = GameObject.RequireComponent<Camera>("PlayerCameraRigと同じGameObjectへCameraを付けてください。");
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
            () => Core.CursorLocked && !Core.DebugUiVisible ? map.GetAction(lookAction).ReadVector2(InputDevice.Mouse) : Vector2.Zero,
            distance);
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
                TurnSpeed = lockTurnSpeed

            },
            camera,
            _baseFieldOfView,
            () => Core.GetClientSize());
        _bound = new PlayerCameraRigBindings {
            Player = player,
            ViewCamera = camera,
            Orbit = orbit,
            LockOn = lockOn,
            PoseWriter = new CameraPoseWriter(camera),
            Rumble = new CameraRumble(Input, new CameraRumbleSettings(rumbleEnabled, rumbleMinimumAmplitude,
                rumbleFullAmplitude, rumbleHighRatio))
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
    /// <param name="active">新しい実効Active状態</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active && _bound is { } bound) {

            bound.Rumble.Stop();

        }

    }
    /// <summary>
    /// 通常時の視点操作とZoomを読む。Lock-on中は向きをLock構図に任せる。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Update(float deltaSeconds) {

        if (_bound is not { } bound || _heldView is not null) {

            return;

        }

        bound.Orbit.Read(deltaSeconds, bound.Player.LockOnTarget is not null || _pointFocus is not null);

    }
    /// <summary>
    /// Playerの移動後に構図を決め、演出と壁判定を加えてTransformへ反映する。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (!_initialized) {

            // 最初の初期化はPlayerの準備待ちで遅れることがある。その間に始まった演出（読み込みが速い2回目の登場など）は消さない。
            ResetView(keepDirector: true);

        }

        if (_bound is not { } bound) {

            return;

        }

        if (_director is not null) {

            ApplyDirectedView(bound, _director.Evaluate(deltaSeconds), _director.UsePositionConstraints, deltaSeconds);
            if (_director.RumbleStrength is float strength) {

                bound.Rumble.Apply(_director.RumbleFromTimeline ? _impulses.RumbleAmplitude : 0.0f, deltaSeconds,
                    MathF.Max(strength, _director.RumbleFromTimeline ? _impulses.RumbleStrength : 0.0f));

            }
            else {

                bound.Rumble.Apply(MathF.Max(_impulses.RumbleAmplitude, _director.ShakeAmplitude), deltaSeconds, _impulses.RumbleStrength);

            }
            return;

        }

        if (_heldView is { } held) {

            // 表示中の視点を保存しているので、壁による位置補正をもう一度掛けない。
            ApplyDirectedView(bound, held.View, useConstraints: false, deltaSeconds: deltaSeconds);
            bound.Rumble.Apply(_impulses.RumbleAmplitude, deltaSeconds, _impulses.RumbleStrength);
            return;

        }

        Vector3 pivot = bound.Player.Position + Vector3.UnitY * pivotHeight;
        LockOnTarget? lockTarget = bound.Player.LockOnTarget;
        // Lock-on中は敵の狙い位置を注視し、Playerの後ろ・右上から見て敵を中央、Playerを左下に置く。
        Vector3 desiredPosition;
        float desiredYaw;
        float desiredPitch;
        float sharpness;
        bool framing = _pointFocus is not null || lockTarget is not null;
        // Lock-onを始めるたびに前回のLock-onの向きを捨て、毎回1回目と同じく今の位置から構図を作る。
        if (framing && !_wasFraming) {

            bound.LockOn.Reset();

        }
        _wasFraming = framing;
        if (_pointFocus is Vector3 focus) {

            (desiredPosition, desiredYaw, desiredPitch) = bound.LockOn.Frame(pivot, focus, focus, bound.Player.Forward, deltaSeconds);
            sharpness = lockSharpness;
            bound.Orbit.Yaw = _smoothYaw;
            bound.Orbit.Pitch = bound.Orbit.ClampPitch(_smoothPitch);

        }
        else if (lockTarget is not null) {

            (desiredPosition, desiredYaw, desiredPitch) = bound.LockOn.Frame(pivot, lockTarget.Character,
                bound.Player.Forward, deltaSeconds);
            sharpness = lockSharpness;
            // Lock解除時に視点が飛ばないよう、通常時の角度もLock構図へ合わせておく。
            bound.Orbit.Yaw = _smoothYaw;
            bound.Orbit.Pitch = bound.Orbit.ClampPitch(_smoothPitch);

        }
        else {

            desiredYaw = bound.Orbit.Yaw;
            desiredPitch = bound.Orbit.Pitch;
            desiredPosition = pivot - GameMath.DirectionFromEuler(bound.Orbit.Pitch, bound.Orbit.Yaw) * bound.Orbit.Distance;
            sharpness = followSharpness;

        }

        // 台本の演出から戻った直後は追従を弱め、徐々に通常の速さへ戻す。
        if (_releaseBlend > 0.0f) {

            float k = 1.0f - _releaseBlend / releaseBlendSeconds;
            sharpness *= 0.15f + 0.85f * k * k;
            _releaseBlend = MathF.Max(0.0f, _releaseBlend - deltaSeconds);

        }

        // 壁で縮める前の位置と視線を追従させる。壁補正は最後に1回だけ掛け、補正位置を次の構図へ戻さない。
        float blend = GameMath.ExpBlend(sharpness, deltaSeconds);
        _position = Vector3.Lerp(_position, desiredPosition, blend);
        _smoothYaw += MathF.IEEERemainder(desiredYaw - _smoothYaw, 360.0f) * blend;
        _smoothPitch += (desiredPitch - _smoothPitch) * blend;
        if (lockTarget is not null || _pointFocus is not null) {

            // 追従の途中でも、Playerが画角の外へ出ないよう視線を寄せる。
            (_smoothYaw, _smoothPitch) = bound.LockOn.KeepPlayerInFrame(_position, pivot, _smoothYaw, _smoothPitch);

        }

        Vector3 forward = GameMath.DirectionFromEuler(_smoothPitch, _smoothYaw);
        Vector3 cameraRight = Vector3.Normalize(GameMath.RightOf(forward));
        Vector3 finalPosition = _position + _impulses.Evaluate(deltaSeconds, forward, cameraRight, out float fieldOfViewOffset);
        finalPosition = bound.ViewCamera.ResolvePosition(pivot, finalPosition, deltaSeconds);
        bound.PoseWriter.Write(finalPosition, _smoothPitch, _smoothYaw, _baseFieldOfView + fieldOfViewOffset);
        bound.Rumble.Apply(_impulses.RumbleAmplitude, deltaSeconds, _impulses.RumbleStrength);

    }
    /// <summary>
    /// TimelineのCameraイベントを一時的な演出として追加する。
    /// </summary>
    /// <param name="timelineEvent">実行する時刻付きイベント定義</param>
    public void Play(ICameraEventData timelineEvent) => _impulses.Play(timelineEvent);
    /// <summary>
    /// Playerの後ろへ視点を戻し、演出を消す。再戦時にも使う。
    /// </summary>
    public void ResetView() => ResetView(keepDirector: false);
    /// <summary>
    /// Playerの後ろへ視点を戻す。keepDirectorがtrueなら、設定済みの演出は残す。
    /// </summary>
    /// <param name="keepDirector">設定済みの演出を残すならtrue</param>
    private void ResetView(bool keepDirector) {

        if (_bound is not { } bound || !bound.Player.IsRuntimeReady) {

            return;

        }

        bound.Orbit.Yaw = bound.Player.Yaw;
        bound.Orbit.Pitch = bound.Orbit.ClampPitch(initialPitch);
        bound.ViewCamera.ResetPositionConstraints();
        _smoothYaw = bound.Orbit.Yaw;
        _smoothPitch = bound.Orbit.Pitch;
        _position = bound.Player.Position + Vector3.UnitY * pivotHeight - GameMath.DirectionFromEuler(bound.Orbit.Pitch, bound.Orbit.Yaw) * bound.Orbit.Distance;
        _impulses.Clear();
        if (!keepDirector) {

            _director = null;
            _heldView = null;

        }
        _releaseBlend = 0.0f;
        _pointFocus = null;
        _pointFocusOwner = null;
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
    /// 現在表示中の視点を固定し、視点操作を止める。
    /// </summary>
    /// <param name="owner">固定を解除できる要求元</param>
    internal void HoldView(object owner) => _heldView = (owner, CurrentView);
    /// <summary>
    /// 自分が固定した視点だけを解除する。
    /// </summary>
    /// <param name="owner">固定を要求した所有者</param>
    internal void ReleaseHeldView(object owner) {

        if (_heldView is { } held && ReferenceEquals(held.Owner, owner)) {

            _heldView = null;

        }

    }

    /// <summary>
    /// 所有者を指定して任意の地点へ注視する。地点の切り替え時には前の追従方向を解除する。
    /// </summary>
    /// <param name="owner">解除権限を持つ要求元</param>
    /// <param name="point">注視するWorld位置</param>
    internal void SetPointFocus(object owner, Vector3 point) {

        ArgumentValidation.NotNull(owner);
        SettingsValidation.Finite(point.X, "camera.focus.x");
        SettingsValidation.Finite(point.Y, "camera.focus.y");
        SettingsValidation.Finite(point.Z, "camera.focus.z");
        if (!ReferenceEquals(_pointFocusOwner, owner) || _pointFocus != point) {

            _bound?.LockOn.Reset();

        }
        _pointFocusOwner = owner;
        _pointFocus = point;

    }
    /// <summary>
    /// 自分が要求した地点注視だけを解除する。
    /// </summary>
    /// <param name="owner">注視を要求した所有者</param>
    internal void ReleasePointFocus(object owner) {

        if (ReferenceEquals(_pointFocusOwner, owner)) {

            _pointFocus = null;
            _pointFocusOwner = null;
            _bound?.LockOn.Reset();

        }

    }
    /// <summary>
    /// 通常の追従の代わりにCameraを動かす演出を設定する。nullを渡すと通常の追従へ戻り、演出が終わった時の位置と向きから滑らかに合流する。
    /// </summary>
    /// <param name="director">Cameraの位置・注視点・画角を毎Frame決める演出。nullで解除</param>
    internal void SetDirector(ICameraDirector? director) {

        // 台本の演出（位置補正を掛けない構図）が終わる時は、演出の最後の上下の向き（足元から見上げる構図など）を追従へ持ち越さず、
        // 通常の高さの向きへ戻して、弱めた追従で滑らかに背後へ回り込ませる。
        if (director is null && _director is { UsePositionConstraints: false } && _bound is { } bound) {

            bound.Orbit.Pitch = bound.Orbit.ClampPitch(initialPitch);
            _releaseBlend = releaseBlendSeconds;

        }

        _director = director;

    }
    /// <summary>
    /// 自分が設定した演出だけを解除し、後から設定された演出を消さない。
    /// </summary>
    /// <param name="director">解放する演出の所有者</param>
    internal void ReleaseDirector(ICameraDirector director) {

        if (ReferenceEquals(_director, director)) {

            SetDirector(null);

        }

    }
    /// <summary>
    /// 構図計算に使う現在の画面比を取得する。
    /// </summary>
    internal float ViewAspect {

        get {

            (uint width, uint height) = Core.GetClientSize();
            return (float)width / Math.Max(1u, height);

        }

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
    /// <param name="bound">開始時に解決したカメラ制御の参照</param>
    /// <param name="view">演出が決めたCameraの視点</param>
    /// <param name="useConstraints">Cameraの位置補正（壁や柱での押し出し）を掛けるか</param>
    /// <param name="deltaSeconds">このFrameで進める実時間の秒数</param>
    private void ApplyDirectedView(PlayerCameraRigBindings bound, CameraView view, bool useConstraints, float deltaSeconds) {

        // 揺れを含む希望の構図を渡し、付けられた補正だけを共通Cameraで適用する。
        (float yaw, float pitch) = CameraAngles.LookAngles(view.LookAt - view.Position);
        Vector3 forward = GameMath.DirectionFromEuler(pitch, yaw);
        Vector3 right = Vector3.Normalize(GameMath.RightOf(forward));
        Vector3 shake = _impulses.Evaluate(deltaSeconds, forward, right, out float fieldOfViewOffset);
        float fieldOfView = Math.Clamp(view.FieldOfView + fieldOfViewOffset, 20.0f, 100.0f);
        Vector3 resolved = view.Position + shake;
        if (useConstraints) {

            resolved = bound.ViewCamera.SetView(resolved, view.LookAt + shake, fieldOfView, deltaSeconds);

        } else {

            // 台本の構図はそのまま使い、位置補正の履歴は演出の後へ持ち越さない
            (float lookYaw, float lookPitch) = CameraAngles.LookAngles(view.LookAt - view.Position);
            bound.ViewCamera.SetPose(resolved, lookPitch, lookYaw, fieldOfView);
            bound.ViewCamera.ResetPositionConstraints();

        }
        _position = resolved;
        _smoothYaw = GameObject.Transform.Rotation[1];
        _smoothPitch = GameObject.Transform.Rotation[0];
        bound.Orbit.Yaw = _smoothYaw;
        bound.Orbit.Pitch = bound.Orbit.ClampPitch(_smoothPitch);

    }

}
