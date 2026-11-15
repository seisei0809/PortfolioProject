using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// CharacterのTransformを、水平移動・旋回・重力落下・接地でまとめて動かす。
/// 足元の接地Queryと水平の地形Queryを組み合わせるKinematic移動として扱う。
/// </summary>
internal sealed class CharacterMotor {

    /// <summary>
    /// 真後ろの方向をAtan2へ変換した時の浮動小数点誤差を吸収する角度。操作感の調整値ではない。
    /// </summary>
    private const float HalfTurnEpsilonDegrees = 0.001f;
    /// <summary>
    /// 動かす対象のTransformを保持する。
    /// </summary>
    private readonly Transform _transform;
    /// <summary>
    /// Modelの見た目の正面と論理ForwardのYaw差を保持する。
    /// </summary>
    private readonly float _modelForwardOffset;
    /// <summary>
    /// AIや配置計算で参照するArena半径を保持する。移動座標の制限には使わない。
    /// </summary>
    private readonly float _arenaRadius;
    /// <summary>
    /// 重力加速度（m/s²）を保持する。
    /// </summary>
    private readonly float _gravity;
    /// <summary>
    /// TransformのY座標から足元までの距離を保持する。
    /// </summary>
    private readonly float _footOffset;
    /// <summary>
    /// 原点から下向きにRayを撃ち、当たった地面の高さを返す処理を保持する。nullなら重力を使わない。
    /// </summary>
    private readonly Func<Vector3, float, float?>? _groundProbe;
    /// <summary>
    /// 実際の地形Colliderを使って水平移動を解決する処理を保持する。
    /// </summary>
    private readonly Func<Vector3, Vector3, Vector3>? _horizontalResolver;
    /// <summary>
    /// 地形との重なりから水平位置を戻す処理を保持する。未指定なら補正しない。
    /// </summary>
    private readonly Func<Vector3, Vector3>? _wallRecovery;
    /// <summary>
    /// 直接配置の時に位置補正側の移動履歴を破棄する通知先を保持する。
    /// </summary>
    private readonly Action? _resetWallRecovery;
    /// <summary>
    /// 接地中に段差やわずかな下り坂へ吸着させる最大距離（m）を保持する。
    /// </summary>
    private readonly float _groundSnapDistance;
    /// <summary>
    /// 足元のどれだけ上からRayを撃つか（m）を保持する。
    /// </summary>
    private readonly float _probeStartHeight;
    /// <summary>
    /// 地上の移動で崖を避ける時に使う、共通の床の問い合わせ先を保持する。
    /// </summary>
    private readonly GroundSupportQuery? _groundSupport;
    /// <summary>
    /// 現在の論理Yawをdegreeで保持する。
    /// </summary>
    private float _yaw;
    /// <summary>
    /// 移動・接地の計算に使う論理World位置を保持する。TransformにはこれへVisualOffsetを足して書き込む。
    /// </summary>
    private Vector3 _position;
    /// <summary>
    /// 表示だけをずらすOffsetを保持する。
    /// </summary>
    private Vector3 _visualOffset;
    /// <summary>
    /// 回転するアニメーションの中心を合わせるための、一時的な表示位置補正を保持する。
    /// </summary>
    private Vector3 _animationOffset;
    /// <summary>
    /// 所有者ごとに解除できる位置拘束を保持する。
    /// </summary>
    private readonly CharacterPositionHolds _positionHolds = new();
    /// <summary>
    /// 動く足場に運ばれた速度と、離れた後の空中の慣性を保持する。
    /// </summary>
    private readonly PlatformCarry _carry = new();
    /// <summary>
    /// 表示の向き（degree）を保持する。論理の向きへ遅れて追従する。
    /// </summary>
    private float _visualYaw;
    /// <summary>
    /// 表示の向きが回っている速さ（度/秒）を保持する。
    /// </summary>
    private float _visualYawVelocity;
    /// <summary>
    /// アニメーションが正面を回している間かを保持する。この間は表示の向きを動かさない。
    /// </summary>
    private bool _animatedFacing;
    /// <summary>
    /// Clipの切り替えで論理位置を移した直後に、表示へ残す位置の差を保持する。
    /// </summary>
    private Vector3 _handoffOffset;
    /// <summary>
    /// 位置の差を0へ戻すまでの秒数を保持する。
    /// </summary>
    private float _handoffSeconds;
    /// <summary>
    /// 位置の差を戻し始めてからの秒数を保持する。
    /// </summary>
    private float _handoffElapsed;

    /// <summary>
    /// AIや配置計算で参照するArena半径を取得する。
    /// </summary>
    public float ArenaRadius => _arenaRadius;
    /// <summary>
    /// 地面に立っているかを取得する。
    /// </summary>
    public bool IsGrounded { get; private set; }
    /// <summary>
    /// 上向きの踏み切りが実行された時に、直前の接地状態を通知する。
    /// </summary>
    public event Action<bool>? Launched;
    /// <summary>
    /// 上向きを正とする縦速度を取得する。
    /// </summary>
    public float VerticalVelocity { get; private set; }
    /// <summary>
    /// 空中の足場上で重力を停止するかを取得または設定する。
    /// </summary>
    public bool SuspendGravity { get; set; }
    /// <summary>
    /// 専用演出が位置を所有する間、壁との重なりの補正を停止するかを取得または設定する。
    /// </summary>
    public bool SuspendWallRecovery { get; set; }

    /// <summary>
    /// 論理World位置を取得する。表示用のOffsetは含まない。
    /// </summary>
    internal Vector3 Position => _position;
    /// <summary>
    /// 表示だけをずらすOffsetを取得または設定する。足の高さやAnimationの横ずれを見た目上で補正する時に使う。
    /// </summary>
    internal Vector3 VisualOffset {

        get => _visualOffset;
        set {

            _visualOffset = value;
            SetPosition(_position);

        }

    }
    /// <summary>
    /// 論理Yawをdegreeで取得する。
    /// </summary>
    internal float Yaw => _yaw;
    /// <summary>
    /// 表示の向きが論理の向きへ追いつくまでのおよその秒数を取得または設定する。0なら即座に合わせる。
    /// </summary>
    internal float FacingSmoothSeconds { get; set; }
    /// <summary>
    /// 論理ForwardのXZ方向を取得する。
    /// </summary>
    internal Vector3 Forward => GameMath.DirectionFromYaw(_yaw);
    /// <summary>
    /// 縦移動に掛ける重力倍率を取得または設定する。
    /// </summary>
    internal float GravityScale { get; set; } = 1.0f;
    /// <summary>
    /// 位置固定の所有権が残っているかを取得する。時間付きの制限はCharacterのデバフで管理する。
    /// </summary>
    internal bool IsMovementRestricted => _positionHolds.Any;
    /// <summary>
    /// 足元の高さと論理中心の差を取得する。
    /// </summary>
    internal float FootOffset => _footOffset;
    /// <summary>
    /// 接地中に地面へ吸着する距離を取得する。
    /// </summary>
    internal float GroundSnapDistance => _groundSnapDistance;

    /// <summary>
    /// 検証済みBuilderの値を、このCharacterMotorへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private CharacterMotor(Builder builder) {

        Transform transform = builder.Transform;
        float modelForwardOffset = builder.ModelForwardOffset;
        float arenaRadius = builder.ArenaRadius;
        float gravity = builder.Gravity;
        float footOffset = builder.FootOffset;
        Func<Vector3, float, float?>? groundProbe = builder.GroundProbe;
        float groundSnapDistance = builder.GroundSnapDistance;
        float probeStartHeight = builder.ProbeStartHeight;
        _transform = transform ?? throw new ArgumentNullException(nameof(transform), "参照にはnullを指定できません。");
        RequireFinite(modelForwardOffset, nameof(modelForwardOffset));
        RequireFinite(arenaRadius, nameof(arenaRadius));
        RequireNotNegative(gravity, nameof(gravity));
        RequireFinite(footOffset, nameof(footOffset));
        RequireNotNegative(groundSnapDistance, nameof(groundSnapDistance));
        if (!float.IsFinite(probeStartHeight) || probeStartHeight <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(probeStartHeight), "地面を調べ始める高さには正の有限値を指定してください。");

        }

        _modelForwardOffset = modelForwardOffset;
        _arenaRadius = arenaRadius;
        _gravity = gravity;
        _footOffset = footOffset;
        _groundSnapDistance = groundSnapDistance;
        _probeStartHeight = probeStartHeight;
        _groundProbe = groundProbe;
        _groundSupport = groundProbe is null ? null : new GroundSupportQuery(ProbeGroundHeightAt);
        _horizontalResolver = builder.HorizontalResolver;
        _wallRecovery = builder.WallRecovery;
        _resetWallRecovery = builder.ResetWallRecovery;
        _yaw = NormalizeAngle(_transform.Rotation[1] - modelForwardOffset);
        _position = _transform.GetPosition();
        IsGrounded = groundProbe is null;

    }

    /// <summary>
    /// 指定方向へ最短の角度差でYawを近づける。180度反転は負のYaw方向へ統一する。
    /// </summary>
    /// <param name = "direction">向きたいWorld方向。XZ成分だけを使う</param>
    /// <param name = "maximumDegrees">今回回せる最大角度</param>
    public void Face(Vector3 direction, float maximumDegrees) {

        if (direction.X * direction.X + direction.Z * direction.Z <= float.Epsilon) {

            return;

        }

        float targetYaw = GameMath.YawDegreesOf(direction);
        float delta = NormalizeAngle(targetYaw - _yaw);
        // 真後ろでは左右が等距離なので、同じ向きの表現差や丸め誤差で回り方が変わらないようにする。
        if (MathF.Abs(delta) >= 180.0f - HalfTurnEpsilonDegrees) {

            delta = -180.0f;

        }

        _yaw = NormalizeAngle(_yaw + Math.Clamp(delta, -MathF.Max(maximumDegrees, 0.0f), MathF.Max(maximumDegrees, 0.0f)));
        ApplyYaw();

    }
    /// <summary>
    /// 指定方向へYawを即座に合わせる。
    /// </summary>
    /// <param name = "direction">向きたいWorld方向。XZ成分だけを使う</param>
    public void FaceImmediately(Vector3 direction) {

        Face(direction, 360.0f);

    }
    /// <summary>
    /// 水平方向へ移動し、地形Colliderがある場合は接触面へ沿わせる。
    /// </summary>
    /// <param name = "displacement">World移動量。Y成分は無視する</param>
    public void MoveHorizontal(Vector3 displacement) {

        SetPosition(ResolveMovementPosition(Position, displacement));

    }
    /// <summary>
    /// 地形との重なりを解消する。位置を固定する演出中は所有者の配置を優先する。
    /// </summary>
    internal void RecoverWallPenetration() {

        if (!_positionHolds.Any && !SuspendWallRecovery && _wallRecovery is not null) {

            SetPosition(_wallRecovery(Position));

        }

    }
    /// <summary>
    /// 水平の壁判定と床の連続性を調べ、崖へ出ない範囲だけ地上を移動する。
    /// </summary>
    /// <param name="displacement">希望する水平移動量</param>
    /// <param name="edgeMargin">縁から離す距離</param>
    /// <returns>実際に移動した水平距離のベクトル</returns>
    internal Vector3 MoveHorizontalOnGround(Vector3 displacement, float edgeMargin) {

        Vector3 from = Position;
        if (_groundSupport is null) {

            return Vector3.Zero;

        }
        Vector3 offset = Vector3.UnitY * _footOffset;
        Vector3 to = ResolveMovementPosition(from, displacement);
        Vector3 supported = _groundSupport.Limit(from - offset, to - offset, edgeMargin, _groundSnapDistance) + offset;
        SetPosition(supported);
        return GameMath.Flat(Position - from);

    }
    /// <summary>
    /// 地形への水平Queryを通さず論理位置を直接設定する。空中の放物線や登場演出に使い、縦速度を0へ戻す。接地は次のStepVerticalで確かめる。
    /// </summary>
    /// <param name="position">設定する論理World位置</param>
    public void Teleport(Vector3 position) {

        _resetWallRecovery?.Invoke();
        SetPosition(position);
        VerticalVelocity = 0.0f;
        IsGrounded = false;
        _carry.Clear();

    }
    /// <summary>
    /// 上向き速度を設定し、上昇中の接地吸着を解除する。
    /// </summary>
    /// <param name = "velocity">上向き初速。足場で停止する時は0</param>
    public void Launch(float velocity) {

        if (!float.IsFinite(velocity) || velocity < 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(velocity), "指定された値が許容範囲外です。");

        }

        bool fromGround = IsGrounded;
        VerticalVelocity = velocity;
        IsGrounded = false;
        if (fromGround) {

            // 動く足場からの踏み切りでは、足場の速度を慣性として持って飛ぶ。
            _carry.LeaveGround();

        }
        if (velocity > 0) {

            Launched?.Invoke(fromGround);

        }

    }
    /// <summary>
    /// 接地中だけ、足場の回転と同じ角度で中心の周りへ運び、向きも同じだけ回す。空中では何もしない。
    /// </summary>
    /// <param name="pivot">足場の回転中心のWorld位置</param>
    /// <param name="yawDegrees">今回足場が回ったYaw（degree）</param>
    /// <param name="deltaSeconds">今回の経過秒数。離れた時の慣性の計算に使う</param>
    public void CarryAround(Vector3 pivot, float yawDegrees, float deltaSeconds) {

        if (!IsGrounded || deltaSeconds <= 0.0f || !float.IsFinite(yawDegrees) || yawDegrees == 0.0f) {

            return;

        }

        Vector3 displacement = PlatformCarry.RotationDisplacement(Position, pivot, yawDegrees);
        MoveHorizontal(displacement);
        CarryFacing(yawDegrees);
        _carry.Carried(displacement, deltaSeconds);

    }

    /// <summary>
    /// 足場の回転を論理と表示の正面へ同時に加え、アニメーションの表示位置補正も同じだけ回す。
    /// </summary>
    /// <param name="yawDegrees">足場が回った角度（度）</param>
    internal void CarryFacing(float yawDegrees) {

        RequireFinite(yawDegrees, nameof(yawDegrees));
        _yaw = NormalizeAngle(_yaw + yawDegrees);
        _visualYaw = NormalizeAngle(_visualYaw + yawDegrees);
        if (_animationOffset != Vector3.Zero) {

            _animationOffset = Vector3.Transform(_animationOffset,
                Quaternion.CreateFromAxisAngle(Vector3.UnitY, GameMath.DegreesToRadians(yawDegrees)));
            SetPosition(_position);

        }
        WriteYaw();

    }
    /// <summary>
    /// アニメーションが表示上で回した方向を論理の正面へ反映する。TransformはClip自身の回転を使うため変更しない。
    /// Clipを切り替える際はEndAnimatedFacingで、回転済みの論理姿勢をTransformへ引き渡す。
    /// </summary>
    /// <param name="direction">現在のアニメーションが向いているWorld方向</param>
    /// <param name="visualOffset">アニメーションの回転中心を合わせるWorld位置補正</param>
    internal void FollowAnimatedFacing(Vector3 direction, Vector3 visualOffset) {

        if (GameMath.Flat(direction).LengthSquared() > float.Epsilon) {

            _yaw = NormalizeAngle(GameMath.YawDegreesOf(direction));

        }

        _animationOffset = visualOffset;
        _animatedFacing = true;
        SetPosition(_position);

    }
    /// <summary>
    /// アニメーションが回した正面をTransformへ引き渡し、一時的な表示位置補正を解除する。
    /// </summary>
    internal void EndAnimatedFacing() {

        _animationOffset = Vector3.Zero;
        _animatedFacing = false;
        SnapFacing();
        SetPosition(_position);

    }
    /// <summary>
    /// Clipの切り替えと同時に論理位置を移した時に、表示の位置をその場へ残し、切り替えの補間と同じ秒数で論理位置へ寄せる。
    /// 元のClipが体を持ち上げていた分を論理位置へ移す飛び立ち・着地で、補間の間だけ体が跳ぶのを防ぐ。
    /// </summary>
    /// <param name="offset">移す前の論理位置から、移した後の論理位置を引いた差</param>
    /// <param name="seconds">Clipの切り替えの補間秒数</param>
    internal void HandOffPosition(Vector3 offset, float seconds) {

        _handoffOffset = seconds > 0.0f ? offset : Vector3.Zero;
        _handoffSeconds = MathF.Max(seconds, 0.0f);
        _handoffElapsed = 0.0f;
        SetPosition(_position);

    }
    /// <summary>
    /// 表示の向きを論理の向きへ即座に合わせる。登場・瞬間移動など、回る途中を見せない切り替えで使う。
    /// </summary>
    internal void SnapFacing() {

        _visualYaw = _yaw;
        _visualYawVelocity = 0.0f;
        WriteYaw();

    }
    /// <summary>
    /// 表示だけの追従（向きの遅れ・切り替え時の位置の差）を進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    internal void UpdatePresentation(float deltaSeconds) {

        if (_handoffSeconds > 0.0f) {

            _handoffElapsed += deltaSeconds;
            if (_handoffElapsed >= _handoffSeconds) {

                _handoffSeconds = 0.0f;
                _handoffOffset = Vector3.Zero;

            }

            SetPosition(_position);

        }

        if (FacingSmoothSeconds <= 0.0f || _animatedFacing || deltaSeconds <= 0.0f) {

            return;

        }

        float target = _visualYaw + NormalizeAngle(_yaw - _visualYaw);
        _visualYaw = NormalizeAngle(GameMath.SmoothDamp(_visualYaw, target, ref _visualYawVelocity, FacingSmoothSeconds, deltaSeconds));
        WriteYaw();

    }
    /// <summary>
    /// 現在位置を固定し、この所有権だけを解除できるTokenを返す。
    /// </summary>
    /// <returns>位置拘束の所有権</returns>
    internal PositionHold HoldPosition() {

        PositionHold hold = new(this, _positionHolds, Position);
        _positionHolds.Add(hold);
        VerticalVelocity = 0;
        return hold;

    }
    /// <summary>
    /// 死亡・無効化・再戦で全拘束の所有権を失効させる。
    /// </summary>
    internal void ClearPositionHolds() {

        _positionHolds.Clear();

    }
    /// <summary>
    /// 位置拘束が動かした位置へ置き、縦速度を消して接地を設定する。
    /// </summary>
    /// <param name="position">拘束が決めた論理位置</param>
    /// <param name="grounded">床の上に立っているか</param>
    internal void PlaceHeld(Vector3 position, bool grounded) {

        SetPosition(position);
        VerticalVelocity = 0;
        IsGrounded = grounded;

    }
    /// <summary>
    /// 実際には移動せず、指定位置から壁判定を通した水平移動先を求める。
    /// </summary>
    /// <param name="position">問い合わせる論理中心位置</param>
    /// <param name="displacement">水平変位。Y成分は無視する</param>
    /// <returns>地形との接触を解決した論理中心位置</returns>
    internal Vector3 ResolveHorizontalPosition(Vector3 position, Vector3 displacement) {

        Vector3 horizontal = GameMath.Flat(displacement);
        return _horizontalResolver?.Invoke(position, horizontal) ?? position + horizontal;

    }
    /// <summary>
    /// Camera基準のMove入力をWorldのXZ方向へ変換する。長さは入力の倒し量（0～1）を保つ。
    /// </summary>
    /// <param name = "input">Move入力。Xが右、Yが前</param>
    /// <param name = "cameraForward">CameraのForward</param>
    /// <returns>World方向の移動入力</returns>
    internal static Vector3 CameraRelative(Vector2 input, Vector3 cameraForward) {

        float magnitude = Math.Clamp(input.Length(), 0.0f, 1.0f);
        Vector3 forward = GameMath.Flat(cameraForward);
        if (magnitude <= float.Epsilon || forward.LengthSquared() <= float.Epsilon) {

            return Vector3.Zero;

        }

        // CameraのForwardをXZ平面へ倒し、右方向はY軸との外積から作る。
        forward = Vector3.Normalize(forward);
        Vector3 right = GameMath.RightOf(forward);
        Vector3 direction = Vector3.Normalize(right * input.X + forward * input.Y);
        return direction * magnitude;

    }
    /// 重力で落下させ、足元のRaycastで見つけた地面へ着地させる。
    /// </summary>
    /// <param name = "deltaSeconds">経過秒数</param>
    internal void StepVertical(float deltaSeconds) {

        if (_positionHolds.Any) {

            VerticalVelocity = 0;
            return;

        }

        if (_groundProbe is null || deltaSeconds <= 0.0f || SuspendGravity) {

            return;

        }

        // 足場から引き継いだ慣性は空中の間だけ水平に進める。足場そのものはもう追わない。
        bool wasGrounded = IsGrounded;
        if (!wasGrounded && _carry.AirInertia != Vector3.Zero) {

            SetPosition(ResolveMovementPosition(Position, _carry.AirInertia * deltaSeconds));

        }

        // 速度を先に更新し、このFrameで落ちる距離だけ足元の下まで地面を探す。
        float previousVelocity = VerticalVelocity;
        VerticalVelocity -= _gravity * GravityScale * deltaSeconds;
        float verticalStep = (previousVelocity + VerticalVelocity) * 0.5f * deltaSeconds;
        Vector3 position = Position;
        float fall = Math.Max(0.0f, -verticalStep);
        float feet = position.Y - _footOffset;
        float probeLength = _probeStartHeight + fall + (IsGrounded ? _groundSnapDistance : 0.0f);
        float? groundHeight = ProbeGroundAt(position.X, feet, position.Z, probeLength);
        float nextFeet = feet + verticalStep;
        if (groundHeight is float ground && VerticalVelocity <= 0.0f && nextFeet <= ground + (IsGrounded ? _groundSnapDistance : 0.0f)) {

            position.Y = ground + _footOffset;
            VerticalVelocity = 0.0f;
            IsGrounded = true;

        }
        else {

            position.Y = nextFeet + _footOffset;
            IsGrounded = false;

        }

        SetPosition(position);
        _carry.EndStep(IsGrounded, wasGrounded);

    }
    /// <summary>
    /// 現在位置の真下にある地面の高さを調べる。地面を探す部品が無い、または見つからない場合はnullを返す。
    /// </summary>
    /// <param name = "searchDistance">足元から下へ探す最大距離</param>
    /// <returns>地面のWorld高さ</returns>
    internal float? ProbeGroundHeight(float searchDistance) {

        if (_groundProbe is null) {

            return null;

        }

        Vector3 position = Position;
        return ProbeGroundAt(position.X, position.Y - _footOffset, position.Z, _probeStartHeight + searchDistance);

    }
    /// <summary>
    /// 指定した足元の真下にある地面の高さを調べる。地面を探す部品が無い、または見つからない場合はnullを返す。
    /// </summary>
    /// <param name = "feet">調べる足元のWorld位置</param>
    /// <param name = "searchDistance">足元から下へ探す最大距離</param>
    /// <returns>地面のWorld高さ</returns>
    internal float? ProbeGroundHeightAt(Vector3 feet, float searchDistance) => ProbeGroundAt(feet.X, feet.Y, feet.Z,
        _probeStartHeight + searchDistance);
    /// <summary>
    /// 位置とYawを指定値へ戻し、落下速度を消す。
    /// </summary>
    /// <param name = "position">World位置</param>
    /// <param name = "yaw">論理Yaw（degree）</param>
    internal void Reset(Vector3 position, float yaw) {

        ClearPositionHolds();
        _resetWallRecovery?.Invoke();
        _animationOffset = Vector3.Zero;
        SetPosition(position);
        _yaw = NormalizeAngle(yaw);
        VerticalVelocity = 0.0f;
        SuspendGravity = false;
        SuspendWallRecovery = false;
        GravityScale = 1.0f;
        IsGrounded = _groundProbe is null;
        _carry.Clear();
        _animatedFacing = false;
        _handoffSeconds = 0.0f;
        _handoffOffset = Vector3.Zero;
        SnapFacing();

    }

    /// <summary>
    /// 足元の高さを基準に、接地Rayを始める高さから真下へ地面を探す。地面を探す部品が無ければnullを返す。
    /// </summary>
    /// <param name = "x">Rayを撃つ位置のX座標</param>
    /// <param name = "feetY">足元のY座標</param>
    /// <param name = "z">Rayを撃つ位置のZ座標</param>
    /// <param name = "searchLength">Rayを伸ばす長さ</param>
    /// <returns>見つかった地面のWorld高さ。見つからなければnull</returns>
    private float? ProbeGroundAt(float x, float feetY, float z,
        float searchLength) => _groundProbe?.Invoke(new Vector3(x, feetY + _probeStartHeight, z), searchLength);
    /// <summary>
    /// 角度を-180度以上180度未満へ正規化し、180度と-180度を同じ表現にそろえる。
    /// </summary>
    /// <param name = "degrees">角度</param>
    /// <returns>正規化した角度</returns>
    private static float NormalizeAngle(float degrees) {

        float wrapped = degrees % 360.0f;
        if (wrapped >= 180.0f) {

            return wrapped - 360.0f;

        }

        if (wrapped < -180.0f) {

            return wrapped + 360.0f;

        }

        return wrapped;

    }
    /// <summary>
    /// 数値が有限であることを検証する。
    /// </summary>
    /// <param name = "value">検証する数値</param>
    /// <param name = "name">例外に載せる引数名</param>
    private static void RequireFinite(float value, string name) {

        if (!float.IsFinite(value)) {

            throw new ArgumentOutOfRangeException(name, $"{name}には有限値を指定してください。");

        }

    }
    /// <summary>
    /// 数値が有限で、0以上であることを検証する。
    /// </summary>
    /// <param name = "value">検証する数値</param>
    /// <param name = "name">例外に載せる引数名</param>
    private static void RequireNotNegative(float value, string name) {

        if (!float.IsFinite(value) || value < 0.0f) {

            throw new ArgumentOutOfRangeException(name, $"{name}には0以上の有限値を指定してください。");

        }

    }
    /// <summary>
    /// 論理位置を更新し、表示用のOffsetを足してTransformへ書き込む。
    /// </summary>
    /// <param name = "position">論理World位置</param>
    private void SetPosition(Vector3 position) {

        // 追跡・攻撃移動・押し戻し・ノックバックを同じ位置更新口で止める。
        if (_positionHolds.Any) {

            position = _positionHolds.Anchor;

        }

        _position = position;
        float[] values = _transform.Position;
        Vector3 handoff = _handoffSeconds > 0.0f ? _handoffOffset * (1.0f - _handoffElapsed / _handoffSeconds) : Vector3.Zero;
        values[0] = position.X + _visualOffset.X + _animationOffset.X + handoff.X;
        values[1] = position.Y + _visualOffset.Y + _animationOffset.Y + handoff.Y;
        values[2] = position.Z + _visualOffset.Z + _animationOffset.Z + handoff.Z;

    }
    /// <summary>
    /// 論理の向きをTransformへ反映する。向きの追従を使う時は、表示の向きをUpdatePresentationが進める。
    /// </summary>
    private void ApplyYaw() {

        if (FacingSmoothSeconds > 0.0f) {

            WriteYaw();
            return;

        }

        SnapFacing();

    }
    /// <summary>
    /// 実際の移動にだけ位置補正を適用し、配置の予測Queryへ移動履歴を持ち込まない。
    /// </summary>
    /// <param name="position">現在の論理中心</param>
    /// <param name="displacement">今回の水平移動量</param>
    /// <returns>地形への侵入を補正した移動先</returns>
    private Vector3 ResolveMovementPosition(Vector3 position, Vector3 displacement) {

        bool recover = !SuspendWallRecovery && !_positionHolds.Any && _wallRecovery is not null;
        Vector3 from = recover ? _wallRecovery!(position) : position;
        Vector3 result = ResolveHorizontalPosition(from, displacement);
        return recover ? _wallRecovery!(result) : result;

    }
    /// <summary>
    /// 表示の向きをTransformへ書き込む。
    /// </summary>
    private void WriteYaw() {

        _transform.Rotation[1] = NormalizeAngle(_visualYaw + _modelForwardOffset);

    }

    /// <summary>
    /// CharacterMotorの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 位置・回転・Scaleを持つScene Transformを保持する。
        /// </summary>
        private Transform? _transform;
        /// <summary>
        /// ModelForwardOffsetを保持する。未指定ならnull。
        /// </summary>
        private float? _modelForwardOffset;
        /// <summary>
        /// ArenaRadiusを保持する。未指定ならnull。
        /// </summary>
        private float? _arenaRadius;
        /// <summary>
        /// Gravityを保持する。未指定ならnull。
        /// </summary>
        private float? _gravity;
        /// <summary>
        /// FootOffsetを保持する。未指定ならnull。
        /// </summary>
        private float? _footOffset;
        /// <summary>
        /// 地面の高さを問い合わせる関数を保持する。
        /// </summary>
        private Func<Vector3, float, float?>? _groundProbe;
        /// <summary>
        /// GroundSnapDistanceを保持する。未指定ならnull。
        /// </summary>
        private float? _groundSnapDistance;
        /// <summary>
        /// ProbeStartHeightを保持する。未指定ならnull。
        /// </summary>
        private float? _probeStartHeight;

        /// <summary>
        /// 位置・回転・Scaleを持つScene Transformを保持する。
        /// </summary>
        internal Transform Transform => BuilderValidation.Required(_transform, nameof(Transform));
        /// <summary>
        /// Model正面とGameplay正面のYaw差を保持する。
        /// </summary>
        internal float ModelForwardOffset => _modelForwardOffset.GetValueOrDefault();
        /// <summary>
        /// AIや配置計算で参照するArena半径を保持する。
        /// </summary>
        internal float ArenaRadius => _arenaRadius.GetValueOrDefault();
        /// <summary>
        /// World空間の重力加速度を保持する。
        /// </summary>
        internal float Gravity => _gravity.GetValueOrDefault();
        /// <summary>
        /// Model原点から足元までの高さを保持する。
        /// </summary>
        internal float FootOffset => _footOffset.GetValueOrDefault();
        /// <summary>
        /// 地面の高さを問い合わせる関数を保持する。指定しなければ重力と接地を使わず、置いた高さを保つ。
        /// </summary>
        internal Func<Vector3, float, float?>? GroundProbe => _groundProbe;
        /// <summary>
        /// 地形に対する水平移動の解決先を保持する。
        /// </summary>
        internal Func<Vector3, Vector3, Vector3>? HorizontalResolver { get; private set; }
        /// <summary>
        /// 地形との重なりから水平位置を戻す処理を取得する。
        /// </summary>
        internal Func<Vector3, Vector3>? WallRecovery { get; private set; }
        /// <summary>
        /// 直接配置で位置補正の移動履歴を破棄する処理を取得する。
        /// </summary>
        internal Action? ResetWallRecovery { get; private set; }
        /// <summary>
        /// 着地時に地面へ吸着する距離上限を保持する。
        /// </summary>
        internal float GroundSnapDistance => _groundSnapDistance.GetValueOrDefault();
        /// <summary>
        /// 接地Rayを始める足元からの高さを保持する。
        /// </summary>
        internal float ProbeStartHeight => _probeStartHeight.GetValueOrDefault();

        /// <summary>
        /// 位置・回転・Scaleを持つScene Transformを指定する。
        /// </summary>
        /// <param name = "value">位置・回転・Scaleを持つScene Transform</param>
        /// <returns>このBuilder</returns>
        public Builder WithTransform(Transform value) {

            _transform = value;
            return this;

        }
        /// <summary>
        /// Model正面とGameplay正面のYaw差を指定する。
        /// </summary>
        /// <param name = "value">Model正面とGameplay正面のYaw差</param>
        /// <returns>このBuilder</returns>
        public Builder WithModelForwardOffset(float value) {

            _modelForwardOffset = value;
            return this;

        }
        /// <summary>
        /// AIや配置計算で参照するArena半径を指定する。
        /// </summary>
        /// <param name = "value">行動計画用のArena半径</param>
        /// <returns>このBuilder</returns>
        public Builder WithArenaRadius(float value) {

            _arenaRadius = value;
            return this;

        }
        /// <summary>
        /// World空間の重力加速度を指定する。
        /// </summary>
        /// <param name = "value">World空間の重力加速度</param>
        /// <returns>このBuilder</returns>
        public Builder WithGravity(float value) {

            _gravity = value;
            return this;

        }
        /// <summary>
        /// Model原点から足元までの高さを指定する。
        /// </summary>
        /// <param name = "value">Model原点から足元までの高さ</param>
        /// <returns>このBuilder</returns>
        public Builder WithFootOffset(float value) {

            _footOffset = value;
            return this;

        }
        /// <summary>
        /// 地面の高さを問い合わせる関数を指定する。
        /// </summary>
        /// <param name = "value">地面の高さを問い合わせる関数</param>
        /// <returns>このBuilder</returns>
        public Builder WithGroundProbe(Func<Vector3, float, float?>? value) {

            _groundProbe = value;
            return this;

        }
        /// <summary>
        /// 水平移動を地形との接触で解決する処理を指定する。
        /// </summary>
        /// <param name="value">開始位置と変位から移動先を返す処理</param>
        /// <returns>このBuilder</returns>
        public Builder WithHorizontalResolver(Func<Vector3, Vector3, Vector3>? value) {

            HorizontalResolver = value;
            return this;

        }
        /// <summary>
        /// 地形との重なりから位置を戻す処理を接続する。
        /// </summary>
        /// <param name="value">現在位置から補正位置を返す処理</param>
        /// <param name="reset">直接配置の時に移動履歴を破棄する処理</param>
        /// <returns>このBuilder</returns>
        public Builder WithWallRecovery(Func<Vector3, Vector3>? value, Action? reset = null) {

            WallRecovery = value;
            ResetWallRecovery = reset;
            return this;

        }
        /// <summary>
        /// 着地時に地面へ吸着する距離上限を指定する。
        /// </summary>
        /// <param name = "value">着地時に地面へ吸着する距離上限</param>
        /// <returns>このBuilder</returns>
        public Builder WithGroundSnapDistance(float value) {

            _groundSnapDistance = value;
            return this;

        }
        /// <summary>
        /// 接地Rayを始める足元からの高さを指定する。
        /// </summary>
        /// <param name = "value">接地Rayを始める足元からの高さ</param>
        /// <returns>このBuilder</returns>
        public Builder WithProbeStartHeight(float value) {

            _probeStartHeight = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのCharacterMotor</returns>
        public CharacterMotor Build() {

            List<string> missing = [];
            if (_transform is null) {

                missing.Add(nameof(Transform));

            }

            if (_modelForwardOffset is null) {

                missing.Add(nameof(ModelForwardOffset));

            }

            if (_arenaRadius is null) {

                missing.Add(nameof(ArenaRadius));

            }

            if (_gravity is null) {

                missing.Add(nameof(Gravity));

            }

            if (_footOffset is null) {

                missing.Add(nameof(FootOffset));

            }

            if (_groundSnapDistance is null) {

                missing.Add(nameof(GroundSnapDistance));

            }

            if (_probeStartHeight is null) {

                missing.Add(nameof(ProbeStartHeight));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("CharacterMotor.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new CharacterMotor(this);

        }

    }

}
