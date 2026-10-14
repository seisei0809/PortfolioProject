using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャンプ開始・上昇下降・二段目・着地のClipと空中操作を担当する状態。
/// </summary>
internal sealed class PlayerAirState : IState<PlayerStateLifetime> {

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
    /// PlayerStatePresentationの依存を保持する。
    /// </summary>
    private readonly PlayerStatePresentation Presentation;
    /// <summary>
    /// 再生中の空中動作を保持する。
    /// </summary>
    private Phase _phase;
    /// <summary>
    /// 動作の経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 一段目の踏み切りを処理済みかを保持する。
    /// </summary>
    private bool _launched;
    /// <summary>
    /// 空中Loopに落下用Clipを選択しているかを保持する。
    /// </summary>
    private bool _falling;

    /// <summary>
    /// HUDへ表示する空中動作名を取得する。
    /// </summary>
    public string DisplayName => Presentation.For(_phase.ToString()).DisplayName;
    /// <summary>
    /// 着地だけneutral、それ以外は空中の表情を参照する。
    /// </summary>
    public string ExpressionKey => Presentation.For(_phase.ToString()).Expression;
    /// <summary>
    /// 空中の表情優先度を取得する。
    /// </summary>
    public int ExpressionPriority => Presentation.Priority;

    /// <summary>
    /// 一段目の予備動作中かを取得する。まだ地面にいても着地として扱わない。
    /// </summary>
    internal bool TakeoffPending => _phase == Phase.Start && !_launched;

    /// <summary>
    /// 動作に対応するClipを先頭から再生する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Enter(PlayerStateLifetime owner) {

        _elapsed = 0.0f;
        _launched = _phase != Phase.Start;
        PlayerJumpSettings jump = _jumpSettings;
        _falling = _motion.Motor.VerticalVelocity <= 0.0f;
        string clip = _phase switch {

            Phase.Start => jump.StartAnimation,
            Phase.Double => jump.DoubleAnimation,
            Phase.Land => jump.LandAnimation,
            _ => _falling ? jump.FallAnimation : jump.AirAnimation

        };
        _animation!.Play(new AnimationPlayback() { Clip = clip, Loop = _phase == Phase.Air, Restart = true });

    }
    /// <summary>
    /// 踏み切り、二段目、空中移動と空中攻撃を処理する。着地硬直は操作で即座に抜ける。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        if (deltaSeconds <= 0.0f) {

            return;

        }

        PlayerJumpSettings jump = _jumpSettings;
        _elapsed += deltaSeconds;
        if (_phase == Phase.Land) {

            // 着地時の再入力はLocomotionで同じFrameに処理し、Move入力でも硬直を残さない。
            if (_elapsed >= jump.LandSeconds || _input.HasMovementActionInput) {

                _actions.EnterLocomotion();
                _actions.TickLocomotion(deltaSeconds);

            }

            return;

        }

        if (TakeoffPending && _elapsed >= jump.TakeoffTime) {

            _launched = true;
            _motion.Motor.Launch(jump.JumpVelocity);

        }

        if (!TakeoffPending) {

            if (_input.ConsumeJump() && _actions.TryJump()) {

                return;

            }

            if (_input.ConsumeDodge() && _actions.StartDodge()) {

                return;

            }

            if (_input.ConsumeSkill() && _actions.TryUseSkill()) {

                return;

            }

            if (_actions.TryBufferedAttack()) {

                return;

            }

            float magnitude = _input.MoveInput.Length();
            if (magnitude > _movementSettings.IdleThreshold) {

                _motion.Motor.MoveHorizontal(_input.MoveInput * jump.AirMoveSpeed * deltaSeconds);
                _motion.Motor.Face(_input.MoveInput, jump.AirRotationSpeed * deltaSeconds);

            }

        }

        if ((_phase == Phase.Start && _elapsed >= jump.StartSeconds) || (_phase == Phase.Double && _elapsed >= jump.DoubleSeconds)) {

            _phase = Phase.Air;
            _falling = _motion.Motor.VerticalVelocity <= 0.0f;
            _animation!.Play(new AnimationPlayback() { Clip = _falling ? jump.FallAnimation : jump.AirAnimation, Loop = true, Restart = true });

        }

        if (_phase == Phase.Air && _falling != (_motion.Motor.VerticalVelocity <= 0.0f)) {

            // 頂点で一度だけClipを切り替え、既存Crossfadeで上昇姿勢から落下姿勢へつなぐ。
            _falling = _motion.Motor.VerticalVelocity <= 0.0f;
            _animation!.Play(new AnimationPlayback() { Clip = _falling ? jump.FallAnimation : jump.AirAnimation, Loop = true, Restart = true });

        }

    }
    /// <summary>
    /// 次の状態へClipの切り替えを委ねる。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Exit(PlayerStateLifetime owner) {

    }

    /// <summary>
    /// 地上または二段目の動作を準備する。
    /// </summary>
    /// <param name = "first">コンボの第1段として実行するか</param>
    internal void PrepareJump(bool first) {

        _phase = first ? Phase.Start : Phase.Double;

    }
    /// <summary>
    /// 落下中のLoopを準備する。
    /// </summary>
    internal void PrepareFall() {

        _phase = Phase.Air;

    }
    /// <summary>
    /// 接地した直後の短い着地動作を準備する。
    /// </summary>
    internal void PrepareLanding() {

        _phase = Phase.Land;

    }

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerAirStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerAirState(Builder builder) {

        PlayerActionCoordinator actions = builder.Actions;
        PlayerJumpSettings jumpSettings = builder.JumpSettings;
        PlayerMovementSettings movementSettings = builder.MovementSettings;
        PlayerMotion motion = builder.Motion;
        PlayerAnimator animation = builder.Animation;
        PlayerInputReader input = builder.Input;
        PlayerStatePresentation presentation = builder.Presentation;
        _actions = actions;
        _jumpSettings = jumpSettings;
        _movementSettings = movementSettings;
        _motion = motion;
        _animation = animation;
        _input = input;
        Presentation = presentation;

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
        /// 入力意図を状態遷移へ変換する行動契約を保持する。
        /// </summary>
        internal PlayerActionCoordinator Actions => _actions!;
        /// <summary>
        /// 上昇・落下・空中回数とClipの設定を保持する。
        /// </summary>
        internal PlayerJumpSettings JumpSettings => _jumpSettings!;
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を保持する。
        /// </summary>
        internal PlayerMovementSettings MovementSettings => _movementSettings!;
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を保持する。
        /// </summary>
        internal PlayerMotion Motion => _motion!;
        /// <summary>
        /// Clipを再生するAnimation契約を保持する。
        /// </summary>
        internal PlayerAnimator Animation => _animation!;
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を保持する。
        /// </summary>
        internal PlayerInputReader Input => _input!;
        /// <summary>
        /// 表示名・表情または描画部品の所有者を保持する。
        /// </summary>
        internal PlayerStatePresentation Presentation => _presentation!;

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
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerAirState</returns>
        public PlayerAirState Build() {

            List<string> missing = [];
            if (_actions is null) {

                missing.Add(nameof(Actions));

            }

            if (_jumpSettings is null) {

                missing.Add(nameof(JumpSettings));

            }

            if (_movementSettings is null) {

                missing.Add(nameof(MovementSettings));

            }

            if (_motion is null) {

                missing.Add(nameof(Motion));

            }

            if (_animation is null) {

                missing.Add(nameof(Animation));

            }

            if (_input is null) {

                missing.Add(nameof(Input));

            }

            if (_presentation is null) {

                missing.Add(nameof(Presentation));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerAirState.Builder missing: " + string.Join(", ", missing));

            }

            return new PlayerAirState(this);

        }

        /// <summary>
        /// PlayerAirStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、状態が保持する依存を固定する。
            states.Register<PlayerAirState, NoStateArguments>(arguments => new Builder()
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

    /// <summary>
    /// 空中状態内で切り替える動作。
    /// </summary>
    private enum Phase {

        /// <summary>
        /// 一段目の予備動作と踏み切り。
        /// </summary>
        Start,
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

}
