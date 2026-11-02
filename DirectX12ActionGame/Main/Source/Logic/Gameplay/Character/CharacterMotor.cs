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
    /// 接地中に段差やわずかな下り坂へ吸着させる最大距離（m）を保持する。
    /// </summary>
    private readonly float _groundSnapDistance;
    /// <summary>
    /// 足元のどれだけ上からRayを撃つか（m）を保持する。
    /// </summary>
    private readonly float _probeStartHeight;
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
    /// 所有者ごとに解除できる位置拘束を保持する。
    /// </summary>
    private readonly List<PositionHold> _positionHolds = [];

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
    internal bool IsMovementRestricted => _positionHolds.Count > 0;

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
        _horizontalResolver = builder.HorizontalResolver;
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

        SetPosition(ResolveHorizontalPosition(Position, displacement));

    }
    /// <summary>
    /// 地形への水平Queryを通さず論理位置を直接設定する。空中の放物線や登場演出に使い、縦速度を0へ戻す。接地は次のStepVerticalで確かめる。
    /// </summary>
    /// <param name="position">設定する論理World位置</param>
    public void Teleport(Vector3 position) {

        SetPosition(position);
        VerticalVelocity = 0.0f;
        IsGrounded = false;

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
        if (velocity > 0) {

            Launched?.Invoke(fromGround);

        }

    }

    /// <summary>
    /// 現在位置を固定し、この所有権だけを解除できるTokenを返す。
    /// </summary>
    /// <returns>位置拘束の所有権</returns>
    internal PositionHold HoldPosition() {

        PositionHold hold = new(this, Position);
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

        if (_positionHolds.Count > 0) {

            VerticalVelocity = 0;
            return;

        }

        if (_groundProbe is null || deltaSeconds <= 0.0f || SuspendGravity) {

            return;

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
        SetPosition(position);
        _yaw = NormalizeAngle(yaw);
        VerticalVelocity = 0.0f;
        SuspendGravity = false;
        GravityScale = 1.0f;
        IsGrounded = _groundProbe is null;
        ApplyYaw();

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
        if (_positionHolds.Count > 0) {

            position = _positionHolds[0].Anchor;

        }

        _position = position;
        float[] values = _transform.Position;
        values[0] = position.X + _visualOffset.X;
        values[1] = position.Y + _visualOffset.Y;
        values[2] = position.Z + _visualOffset.Z;

    }
    /// <summary>
    /// 論理YawにModel正面補正を加えて、表示用のTransform回転へ反映する。
    /// </summary>
    private void ApplyYaw() {

        _transform.Rotation[1] = NormalizeAngle(_yaw + _modelForwardOffset);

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
        /// 地面の高さを問い合わせる関数を保持する。
        /// </summary>
        internal Func<Vector3, float, float?>? GroundProbe => BuilderValidation.Required(_groundProbe, nameof(GroundProbe));
        /// <summary>
        /// 地形に対する水平移動の解決先を保持する。
        /// </summary>
        internal Func<Vector3, Vector3, Vector3>? HorizontalResolver { get; private set; }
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

    /// <summary>
    /// 位置拘束の寿命を持ち、別の拘束を解除せずに自身だけを終了する。
    /// </summary>
    internal sealed class PositionHold : IDisposable {

        /// <summary>
        /// 拘束を管理するMotorを保持する。
        /// </summary>
        private readonly CharacterMotor _motor;

        /// <summary>
        /// 拘束中の論理位置を取得する。固定では捕らえた位置、吸引では連続更新した位置を使う。
        /// </summary>
        internal Vector3 Anchor { get; private set; }
        /// <summary>
        /// 再戦や死亡で失効していないかを取得する。
        /// </summary>
        internal bool IsActive => _motor._positionHolds.Contains(this);

        /// <summary>
        /// 所有元と固定位置を保持する。
        /// </summary>
        /// <param name="motor">所有元</param>
        /// <param name="anchor">固定する位置</param>
        internal PositionHold(CharacterMotor motor, Vector3 anchor) {

            _motor = motor;
            Anchor = anchor;

        }
        /// <summary>
        /// 拘束の位置を指定点へ近づける。他の先行する拘束を動かさず、床を突き抜けない。
        /// </summary>
        /// <param name="target">Motorの論理中心で表す引き寄せ先</param>
        /// <param name="maximumDistance">このFrameで移動できる最大距離</param>
        /// <param name="stoppingDistance">引き寄せ先の手前で止める距離</param>
        internal void MoveTowards(Vector3 target, float maximumDistance, float stoppingDistance) {

            if (!float.IsFinite(target.X) || !float.IsFinite(target.Y) || !float.IsFinite(target.Z)) {

                throw new ArgumentOutOfRangeException(nameof(target), "対象の座標には有限値を指定してください。");

            }

            if (!float.IsFinite(maximumDistance) || maximumDistance < 0) {

                throw new ArgumentOutOfRangeException(nameof(maximumDistance), "最大距離には0以上の有限値を指定してください。");

            }

            if (!float.IsFinite(stoppingDistance) || stoppingDistance < 0) {

                throw new ArgumentOutOfRangeException(nameof(stoppingDistance), "停止距離には0以上の有限値を指定してください。");

            }
            if (!IsActive || !ReferenceEquals(_motor._positionHolds[0], this)) {

                return;

            }

            // 他の拘束を解除した直後も、古い位置ではなく現在地から距離を制限して動かす。
            Vector3 from = _motor.Position;
            Vector3 offset = target - from;
            float distance = offset.Length();
            if (distance <= stoppingDistance || distance <= float.Epsilon) {

                return;

            }
            Vector3 step = offset / distance * MathF.Min(maximumDistance, distance - stoppingDistance);
            Vector3 horizontal = GameMath.Flat(step);
            Vector3 next = _motor._horizontalResolver?.Invoke(from, horizontal) ?? from + horizontal;
            next.Y = from.Y + step.Y;

            // 水平の接触解決は共通の地形Query、下降先の床は足元Rayで確かめる。
            float probeLength = MathF.Abs(step.Y) + _motor._probeStartHeight + _motor._groundSnapDistance;
            float? ground = _motor.ProbeGroundAt(next.X, MathF.Max(from.Y, next.Y) - _motor._footOffset, next.Z, probeLength);
            if (ground is float floor) {

                next.Y = MathF.Max(next.Y, floor + _motor._footOffset);

            }
            Anchor = next;
            _motor.SetPosition(next);
            _motor.VerticalVelocity = 0;
            _motor.IsGrounded = ground is float height && next.Y <= height + _motor._footOffset;

        }

        /// <summary>
        /// 自身の拘束だけを解除する。繰り返しても安全に終了する。
        /// </summary>
        public void Dispose() => _motor._positionHolds.Remove(this);

    }

}
