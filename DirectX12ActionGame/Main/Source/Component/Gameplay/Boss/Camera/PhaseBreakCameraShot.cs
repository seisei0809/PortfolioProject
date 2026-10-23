using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 膝つき後の決めの一撃の構図。構えの間はPlayerのほぼ正面・少し左寄りの低い位置から、首元を見上げて構えを寄せ、アッパーの開始で右拳を主役に、Playerの左側から寄せた構図へ切り替える。
/// 命中の瞬間は画角を一瞬狭めて揺らし、保持の後はボスとPlayerの中間を見せるように引く。
/// </summary>
internal sealed class PhaseBreakCameraShot : ICameraDirector {

    /// <summary>
    /// 構図と揺れの設定を保持する。
    /// </summary>
    private readonly BossPhaseBreakSettings _settings;
    /// <summary>
    /// 構図の位置を読むボスを保持する。
    /// </summary>
    private readonly BossController _owner;
    /// <summary>
    /// 現在の構図の段階を保持する。
    /// </summary>
    private CameraPhase _phase = CameraPhase.Crouch;
    /// <summary>
    /// 開始からの実秒数を保持する。揺れの位相に使う。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 溜めの構図に入ってからの実秒数を保持する。画角を寄せる進みに使う。
    /// </summary>
    private float _crouchElapsed;
    /// <summary>
    /// 命中してからの実秒数を保持する。画角の戻しと保持から引きへの補間に使う。
    /// </summary>
    private float _impactElapsed;
    /// <summary>
    /// 打ち上げの構図の位置を、右拳の横の目標へ追従させた値を保持する。
    /// </summary>
    private Vector3 _launchPosition;
    /// <summary>
    /// 打ち上げの構図の注視点を、右拳とあごの間へ追従させた値を保持する。
    /// </summary>
    private Vector3 _launchLook;
    /// <summary>
    /// 打ち上げの構図が追従を始めているかを保持する。切り替えの最初のFrameは即時に合わせる。
    /// </summary>
    private bool _launchTracking;
    /// <summary>
    /// 踏み切った瞬間のPlayerからボスへの水平方向を左へ回した、引きの方向を保持する。
    /// </summary>
    private Vector3 _strikeDirection;
    /// <summary>
    /// 命中の揺れが続く残り秒数を保持する。
    /// </summary>
    private float _shakeRemaining;
    /// <summary>
    /// このFrameに加えた揺れの振幅（m）を保持する。
    /// </summary>
    private float _shakeAmplitude;

    /// <summary>
    /// このFrameに加えた揺れの振幅（m）を取得する。揺れのない時は0。
    /// </summary>
    public float ShakeAmplitude => _shakeAmplitude;

    /// <summary>
    /// 構図の設定と、位置を読むボスを受け取る。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">接近と叩き込みの構図と揺れの設定</param>
    internal PhaseBreakCameraShot(BossController owner, BossPhaseBreakSettings settings) {

        _owner = owner;
        _settings = settings;

    }
    /// <summary>
    /// 段階に応じた構図を返し、命中の直後だけ画角を狭めて揺らす。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの実時間</param>
    /// <returns>現在のカメラの構図</returns>
    public CameraView Evaluate(float deltaSeconds) {

        _elapsed += deltaSeconds;
        // 打ち上げの構図の追従は、Frameごとに1回だけ進める。
        if (_phase != CameraPhase.Crouch) {

            TrackLaunch(deltaSeconds);

        }
        CameraView view;
        switch (_phase) {

            case CameraPhase.Crouch:
                _crouchElapsed += deltaSeconds;
                view = CrouchView();
                break;
            case CameraPhase.Launch:
                view = LaunchView();
                break;
            default:
                _impactElapsed += deltaSeconds;
                view = ImpactView();
                break;

        }

        // 命中の瞬間に画角を一瞬狭め、設定の秒数で元へ戻す。
        if (_phase == CameraPhase.Impact) {

            float punchProgress = _impactElapsed / _settings.Camera.ImpactFovPunchSeconds;
            if (punchProgress < 1.0f) {

                view = new CameraView(view.Position, view.LookAt, view.FieldOfView - _settings.Camera.ImpactFovPunch * MathF.Sin(MathF.PI * punchProgress));

            }

        }

        _shakeAmplitude = 0.0f;
        if (_shakeRemaining > 0.0f) {

            _shakeRemaining -= deltaSeconds;
            // 揺れは命中の直後が最も強く、時間とともに弱まる。
            _shakeAmplitude = _settings.ShakeAmplitude * Math.Clamp(_shakeRemaining / _settings.ShakeSeconds, 0.0f, 1.0f);
            view = BossCameraShake.Apply(view, _elapsed, _shakeAmplitude, _settings.ShakeFrequency);

        }

        return view;

    }
    /// <summary>
    /// 構えからアッパーを始める瞬間に、右拳を寄せる打ち上げの構図へ切り替える。
    /// </summary>
    internal void Takeoff() {

        _phase = CameraPhase.Launch;
        _launchTracking = false;
        // 引きの方向は踏み切りの瞬間の向きで固定し、以後Playerが跳んでも構図を揺らさない。
        _strikeDirection = RotateLeft(ToBossDirection(), _settings.Camera.ReleaseYawDegrees);

    }
    /// <summary>
    /// 命中の瞬間に、画角を狭める演出と揺れを始め、保持から引きへの計時を始める。
    /// </summary>
    internal void Impact() {

        _phase = CameraPhase.Impact;
        _impactElapsed = 0.0f;
        _shakeRemaining = _settings.ShakeSeconds;

    }

    /// <summary>
    /// Playerのほぼ正面・少し左寄りの低い位置から、首元を見上げる溜めの構図を作る。ボスの体の中へ入る時は、溜めの間だけボスを隠して映す。
    /// </summary>
    /// <returns>溜めの構図</returns>
    private CameraView CrouchView() {

        BossPhaseBreakCameraSettings camera = _settings.Camera;
        Vector3 forward = GameMath.FlatDirection(_owner.Target.Forward, 1.0e-4f, Vector3.UnitZ);
        Vector3 left = GameMath.LeftOf(forward);
        Vector3 foot = _owner.Target.Position;

        // 正面と左寄りの低い位置へ置く。闘技場の内側へ収めるだけで、ボスの体の外へは押し出さない。
        Vector3 position = foot + forward * camera.CrouchFrontDistance + left * camera.CrouchSideOffset + Vector3.UnitY * camera.CrouchEyeHeight;
        position = ClashGeometry.ClampToArena(_owner, position);

        // 注視点は首元とし、足元から見上げる高さに置く。
        Vector3 neck = foot + Vector3.UnitY * camera.CrouchLookHeight;

        // 溜めの間に画角を寄せ、踏み切りの時に打ち上げの構図へ切り替える。
        float duration = _settings.ReadySeconds;
        float progress = Math.Clamp(_crouchElapsed / duration, 0.0f, 1.0f);
        float fieldOfView = camera.CrouchFieldOfViewStart + (camera.CrouchFieldOfViewEnd - camera.CrouchFieldOfViewStart) * progress;
        return new CameraView(position, neck, fieldOfView);

    }
    /// <summary>
    /// 追従中の打ち上げの構図を返す。位置は闘技場の内側へ収める。
    /// </summary>
    /// <returns>打ち上げの構図</returns>
    private CameraView LaunchView() {

        return new CameraView(ClashGeometry.ClampToArena(_owner, _launchPosition), _launchLook, _settings.Camera.LaunchFieldOfView);

    }
    /// <summary>
    /// 右拳の左横から、ボスから離れる側へ下げた位置を目標とし、注視点は右拳とあごの間へ置いて追従させる。最初のFrameは即時に合わせる。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの実時間</param>
    private void TrackLaunch(float deltaSeconds) {

        BossPhaseBreakCameraSettings camera = _settings.Camera;
        Vector3 fist = PhaseBreakPoints.RightHand(_owner);
        Vector3 chin = PhaseBreakPoints.Chin(_owner, _settings);

        // Playerからボスへの水平方向の左側へ右拳を寄せ、ボスから離れる側へ下げて体の手前を空ける。
        Vector3 toBoss = ToBossDirection();
        Vector3 side = GameMath.LeftOf(toBoss);
        Vector3 target = fist + side * camera.LaunchDistance - toBoss * camera.LaunchBackOffset + Vector3.UnitY * camera.LaunchHeightOffset;
        Vector3 look = Vector3.Lerp(fist, chin, camera.LaunchLookBlend);

        // 切り替えの最初のFrameは目標へ合わせ、以後は指数的に追従させる。
        if (!_launchTracking) {

            _launchPosition = target;
            _launchLook = look;
            _launchTracking = true;
            return;

        }

        float blend = GameMath.ExpBlend(camera.LaunchFollowSharpness, deltaSeconds);
        _launchPosition = Vector3.Lerp(_launchPosition, target, blend);
        _launchLook = Vector3.Lerp(_launchLook, look, blend);

    }
    /// <summary>
    /// 命中の構図を保持し、保持の後はボスとPlayerの中間を見せる引きの構図へSmoothStepで移す。
    /// </summary>
    /// <returns>命中の後の構図</returns>
    private CameraView ImpactView() {

        BossPhaseBreakCameraSettings camera = _settings.Camera;
        CameraView launch = LaunchView();

        // 保持時間の間は命中した構図のまま見せる。
        if (_impactElapsed <= camera.ReleaseHoldSeconds) {

            return launch;

        }

        float progress = Math.Clamp((_impactElapsed - camera.ReleaseHoldSeconds) / camera.ReleasePullSeconds, 0.0f, 1.0f);
        float eased = GameMath.SmoothStep(progress);
        CameraView pull = PullView();
        return new CameraView(Vector3.Lerp(launch.Position, pull.Position, eased), Vector3.Lerp(launch.LookAt, pull.LookAt, eased), launch.FieldOfView + (pull.FieldOfView - launch.FieldOfView) * eased);

    }
    /// <summary>
    /// ボスの狙い位置とPlayerの狙い位置の中間を注視し、踏み切りと同じ方向から水平に引いた構図を作る。
    /// </summary>
    /// <returns>引きの構図</returns>
    private CameraView PullView() {

        BossPhaseBreakCameraSettings camera = _settings.Camera;
        Vector3 look = (_owner.Target.AimPoint + _owner.AimPoint) * 0.5f;
        Vector3 position = ClashGeometry.ClampToArena(_owner, look + _strikeDirection * camera.PullDistance + Vector3.UnitY * camera.PullHeightOffset);

        return new CameraView(position, look, camera.PullFieldOfView);

    }
    /// <summary>
    /// Playerの狙い位置からボスの狙い位置へ向かう水平方向を返す。重なる時はPlayerの正面を使う。
    /// </summary>
    /// <returns>水平の単位方向</returns>
    private Vector3 ToBossDirection() {

        return GameMath.FlatDirection(_owner.AimPoint - _owner.Target.AimPoint, 1.0e-4f, GameMath.FlatDirection(_owner.Target.Forward, 1.0e-4f, Vector3.UnitZ));

    }
    /// <summary>
    /// 水平方向を、上から見て左へ指定の角度だけ回す。負の角度では右へ回す。
    /// </summary>
    /// <param name="forward">回す前の水平の単位方向</param>
    /// <param name="degrees">左へ回す角度（度）</param>
    /// <returns>回した後の水平の単位方向</returns>
    private static Vector3 RotateLeft(Vector3 forward, float degrees) {

        Vector3 left = GameMath.LeftOf(forward);
        float radians = GameMath.DegreesToRadians(degrees);
        return forward * MathF.Cos(radians) + left * MathF.Sin(radians);

    }

    /// <summary>
    /// 構図の段階を保持する。溜めは構えの間まで、打ち上げは命中まで、命中の後は保持から引きまで。
    /// </summary>
    private enum CameraPhase {

        /// <summary>
        /// 構えの間、Playerのほぼ正面・少し左寄りの低い位置から首元を見上げて寄せる。
        /// </summary>
        Crouch,
        /// <summary>
        /// アッパーの開始から命中まで、右拳の左横から拳を主役に寄せて見る。
        /// </summary>
        Launch,
        /// <summary>
        /// 命中の後、保持してから引く。
        /// </summary>
        Impact

    }

}
