using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャンプ開始・上昇下降・二段目・着地のClipと空中操作を担当する状態。開始段階は遷移時の引数で受け取る。
/// </summary>
internal sealed class PlayerAirState : PlayerState {

    /// <summary>
    /// PlayerActionCoordinatorの依存を保持する。
    /// </summary>
    private readonly PlayerActionCoordinator _actions;
    /// <summary>
    /// PlayerJumpSettingsの依存を保持する。
    /// </summary>
    private readonly PlayerJumpSettings _jumpSettings;
    /// <summary>
    /// PlayerMovementSettingsの依存を保持する。
    /// </summary>
    private readonly PlayerMovementSettings _movementSettings;
    /// <summary>
    /// PlayerMotionの依存を保持する。
    /// </summary>
    private readonly PlayerMotion _motion;
    /// <summary>
    /// PlayerAnimatorの依存を保持する。
    /// </summary>
    private readonly PlayerAnimator _animation;
    /// <summary>
    /// PlayerInputReaderの依存を保持する。
    /// </summary>
    private readonly PlayerInputReader _input;
    /// <summary>
    /// 再生中の空中動作を保持する。
    /// </summary>
    private AirPhase _phase;
    /// <summary>
    /// 動作の経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 空中Loopに落下用Clipを選択しているかを保持する。
    /// </summary>
    private bool _falling;

    /// <summary>
    /// HUDへ表示する空中動作名を取得する。Phaseごとの表示はProfileのvariantsで決める。
    /// </summary>
    public override string DisplayName => Presentation.For(VariantName).DisplayName;
    /// <summary>
    /// 空中動作ごとの表情を参照する。
    /// </summary>
    public override string ExpressionKey => Presentation.For(VariantName).Expression;

    /// <summary>
    /// 一段目の予備動作中（まだ踏み切っていない）かを取得する。まだ地面にいても着地として扱わない。
    /// </summary>
    internal bool TakeoffPending => _phase == AirPhase.Takeoff;

    /// <summary>
    /// 空中Phaseに対応するProfileのvariant名を取得する。踏み切りの前後は同じ表示を使う。
    /// </summary>
    private string VariantName => _phase switch {

        AirPhase.Takeoff or AirPhase.Rising => PlayerKeys.Variant.AirStart,
        AirPhase.Double => PlayerKeys.Variant.Double,
        AirPhase.Land => PlayerKeys.Variant.Land,
        _ => PlayerKeys.Variant.Air

    };
    /// <summary>
    /// 踏み切りの前後を含む、ジャンプの開始段階かを取得する。
    /// </summary>
    private bool IsStartPhase => _phase is AirPhase.Takeoff or AirPhase.Rising;
    /// <summary>
    /// 検証済みの依存と開始段階を、このPlayerAirStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerAirState(Builder builder) : base(builder.Presentation) {

        _actions = builder.Actions;
        _jumpSettings = builder.JumpSettings;
        _movementSettings = builder.MovementSettings;
        _motion = builder.Motion;
        _animation = builder.Animation;
        _input = builder.Input;
        _phase = builder.Phase;

    }

    /// <summary>
    /// 動作に対応するClipを先頭から再生する。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Enter(PlayerStateLifetime owner) {

        _elapsed = 0.0f;
        PlayerJumpSettings jump = _jumpSettings;
        _falling = _motion.Motor.VerticalVelocity <= 0.0f;
        string clip = _phase switch {

            AirPhase.Takeoff or AirPhase.Rising => jump.StartAnimation,
            AirPhase.Double => jump.DoubleAnimation,
            AirPhase.Land => jump.LandAnimation,
            _ => _falling ? jump.FallAnimation : jump.AirAnimation

        };
        _animation.Play(new AnimationPlayback() { Clip = clip, Loop = _phase == AirPhase.Air, Restart = true });

    }
    /// <summary>
    /// 踏み切り、二段目、空中移動と空中攻撃を処理する。着地硬直は操作で即座に抜ける。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        if (deltaSeconds <= 0.0f) {

            return;

        }

        PlayerJumpSettings jump = _jumpSettings;
        _elapsed += deltaSeconds;
        if (_phase == AirPhase.Land) {

            // 着地時の再入力はLocomotionで同じFrameに処理し、Move入力でも硬直を残さない。
            if (_elapsed >= jump.LandSeconds || _input.HasMovementActionInput) {

                _actions.EnterLocomotion();
                _actions.TickLocomotion(deltaSeconds);

            }

            return;

        }

        // 予備動作の時間が過ぎたら一度だけ上昇の速度を与え、開始Clipは終わるまで続ける。
        if (TakeoffPending && _elapsed >= jump.TakeoffTime) {

            _phase = AirPhase.Rising;
            _motion.Motor.Launch(jump.JumpVelocity);

        }

        if (!TakeoffPending) {

            if (_actions.TryStartBufferedAction(PlayerActionChoices.Standard)) {

                return;

            }

            float magnitude = _input.MoveInput.Length();
            if (magnitude > _movementSettings.IdleThreshold) {

                _motion.Motor.MoveHorizontal(_input.MoveInput * jump.AirMoveSpeed * _motion.MovementSpeedScale * deltaSeconds);
                _motion.Motor.Face(_input.MoveInput, jump.AirRotationSpeed * deltaSeconds);

            }

        }

        if ((IsStartPhase && _elapsed >= jump.StartSeconds) || (_phase == AirPhase.Double && _elapsed >= jump.DoubleSeconds)) {

            _phase = AirPhase.Air;
            _falling = _motion.Motor.VerticalVelocity <= 0.0f;
            _animation.Play(new AnimationPlayback() { Clip = _falling ? jump.FallAnimation : jump.AirAnimation, Loop = true, Restart = true });

        }

        if (_phase == AirPhase.Air && _falling != (_motion.Motor.VerticalVelocity <= 0.0f)) {

            // 頂点で一度だけClipを切り替え、既存Crossfadeで上昇姿勢から落下姿勢へつなぐ。
            _falling = _motion.Motor.VerticalVelocity <= 0.0f;
            _animation.Play(new AnimationPlayback() { Clip = _falling ? jump.FallAnimation : jump.AirAnimation, Loop = true, Restart = true });

        }

    }
    /// <summary>
    /// 次の状態へClipの切り替えを委ねる。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Exit(PlayerStateLifetime owner) {

    }

    /// <summary>
    /// 接地している時、空中の足場と使用履歴を整理し、空中状態からなら着地Clipへ切り替える。踏み切りの予備動作中は着地として扱わない。
    /// </summary>
    /// <param name = "context">行動の条件・遷移・空中足場をまとめた実行部品</param>
    internal static void ResolveLanding(PlayerActionContext context) {

        if (!context.Motor.IsGrounded || !context.Airborne.Active || context.Airborne.PlatformActive) {

            return;

        }

        if (context.CurrentState is PlayerAirState { TakeoffPending: true }) {

            return;

        }

        context.Airborne.Reset();
        if (context.CurrentState is PlayerAirState) {

            context.ChangeState(context.States.Create<PlayerAirState, AirArguments>(new(AirPhase.Land)));

        }

    }

    /// <summary>
    /// PlayerAirStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 入力を検査して状態遷移を要求する行動契約を保持する。
        /// </summary>
        private PlayerActionCoordinator? _actions;
        /// <summary>
        /// 上昇・落下・空中回数とClipの設定を保持する。
        /// </summary>
        private PlayerJumpSettings? _jumpSettings;
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を保持する。
        /// </summary>
        private PlayerMovementSettings? _movementSettings;
        /// <summary>
        /// World位置・Yaw・速度を扱う移動契約を保持する。
        /// </summary>
        private PlayerMotion? _motion;
        /// <summary>
        /// 現在Clipの再生と速度を操作する契約を保持する。
        /// </summary>
        private PlayerAnimator? _animation;
        /// <summary>
        /// 移動意図と先行入力を読み取る契約を保持する。
        /// </summary>
        private PlayerInputReader? _input;
        /// <summary>
        /// Profileで定義した表示名・表情・優先度を保持する。
        /// </summary>
        private PlayerStatePresentation? _presentation;
        /// <summary>
        /// 開始する空中動作の段階を保持する。
        /// </summary>
        private AirPhase _phase;
        /// <summary>
        /// 開始段階を明示的に指定したかを保持する。
        /// </summary>
        private bool _hasPhase;

        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を取得する。
        /// </summary>
        internal PlayerActionCoordinator Actions => BuilderValidation.Required(_actions, nameof(Actions));
        /// <summary>
        /// 上昇・落下・空中回数とClipの設定を取得する。
        /// </summary>
        internal PlayerJumpSettings JumpSettings => BuilderValidation.Required(_jumpSettings, nameof(JumpSettings));
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を取得する。
        /// </summary>
        internal PlayerMovementSettings MovementSettings => BuilderValidation.Required(_movementSettings, nameof(MovementSettings));
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を取得する。
        /// </summary>
        internal PlayerMotion Motion => BuilderValidation.Required(_motion, nameof(Motion));
        /// <summary>
        /// Clipを再生するAnimation契約を取得する。
        /// </summary>
        internal PlayerAnimator Animation => BuilderValidation.Required(_animation, nameof(Animation));
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を取得する。
        /// </summary>
        internal PlayerInputReader Input => BuilderValidation.Required(_input, nameof(Input));
        /// <summary>
        /// 表示名・表情または描画部品の所有者を取得する。
        /// </summary>
        internal PlayerStatePresentation Presentation => BuilderValidation.Required(_presentation, nameof(Presentation));
        /// <summary>
        /// 開始する空中動作の段階を取得する。
        /// </summary>
        internal AirPhase Phase => _phase;

        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を指定する。
        /// </summary>
        /// <param name = "value">入力意図を状態遷移へ変換する行動契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithActions(PlayerActionCoordinator value) {

            _actions = value;
            return this;

        }
        /// <summary>
        /// 上昇・落下・空中回数とClipの設定を指定する。
        /// </summary>
        /// <param name = "value">上昇・落下・空中回数とClipの設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithJumpSettings(PlayerJumpSettings value) {

            _jumpSettings = value;
            return this;

        }
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を指定する。
        /// </summary>
        /// <param name = "value">地上の移動速度と旋回速度の設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithMovementSettings(PlayerMovementSettings value) {

            _movementSettings = value;
            return this;

        }
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を指定する。
        /// </summary>
        /// <param name = "value">位置・向き・速度を扱う移動契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithMotion(PlayerMotion value) {

            _motion = value;
            return this;

        }
        /// <summary>
        /// Clipを再生するAnimation契約を指定する。
        /// </summary>
        /// <param name = "value">Clipを再生するAnimation契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithAnimation(PlayerAnimator value) {

            _animation = value;
            return this;

        }
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を指定する。
        /// </summary>
        /// <param name = "value">先行入力と移動意図を読み取る入力契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithInput(PlayerInputReader value) {

            _input = value;
            return this;

        }
        /// <summary>
        /// 表示名・表情または描画部品の所有者を指定する。
        /// </summary>
        /// <param name = "value">表示名・表情または描画部品の所有者</param>
        /// <returns>このBuilder</returns>
        public Builder WithPresentation(PlayerStatePresentation value) {

            _presentation = value;
            return this;

        }
        /// <summary>
        /// 開始する空中動作の段階を指定する。
        /// </summary>
        /// <param name = "value">開始する空中動作の段階</param>
        /// <returns>このBuilder</returns>
        public Builder WithPhase(AirPhase value) {

            _phase = value;
            _hasPhase = true;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerAirState</returns>
        public PlayerAirState Build() {

            List<string> missing = [];
            BuilderValidation.RequireValue(missing, nameof(Actions), _actions);
            BuilderValidation.RequireValue(missing, nameof(JumpSettings), _jumpSettings);
            BuilderValidation.RequireValue(missing, nameof(MovementSettings), _movementSettings);
            BuilderValidation.RequireValue(missing, nameof(Motion), _motion);
            BuilderValidation.RequireValue(missing, nameof(Animation), _animation);
            BuilderValidation.RequireValue(missing, nameof(Input), _input);
            BuilderValidation.RequireValue(missing, nameof(Presentation), _presentation);
            BuilderValidation.RequireFlag(missing, nameof(Phase), _hasPhase);
            BuilderValidation.ThrowIfMissing("PlayerAirState.Builder", missing);
            return new PlayerAirState(this);

        }

        /// <summary>
        /// PlayerAirStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、遷移ごとの開始段階を状態に固定する。
            states.Register<PlayerAirState, AirArguments>(arguments => new Builder()
                .WithPhase(arguments.Phase)
                .WithActions(parts.ActionCoordinator)
                .WithJumpSettings(parts.JumpSettings)
                .WithMovementSettings(parts.MovementSettings)
                .WithMotion(parts.Motion)
                .WithAnimation(parts.Animator)
                .WithInput(parts.InputReader)
                .WithPresentation(states.Presentation<PlayerAirState>())
                .Build());

        }

    }

}

/// <summary>
/// 空中状態内の動作の段階。遷移の開始引数として渡す。
/// </summary>
internal enum AirPhase {

    /// <summary>
    /// 踏み切り前の予備動作。まだ上昇していない。
    /// </summary>
    Takeoff,
    /// <summary>
    /// 踏み切り後、開始Clipの残りを再生して上昇している。
    /// </summary>
    Rising,
    /// <summary>
    /// 上昇と落下のLoop。
    /// </summary>
    Air,
    /// <summary>
    /// 二段目の宙返り。
    /// </summary>
    Double,
    /// <summary>
    /// 接地直後の衝撃吸収。
    /// </summary>
    Land

}
