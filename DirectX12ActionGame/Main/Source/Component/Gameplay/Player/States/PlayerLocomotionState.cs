using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Camera基準の移動と待機。倒し量で歩きと走りを切り替え、回避・攻撃の入力があれば行動状態へ移る。
/// </summary>
internal sealed class PlayerLocomotionState : IState<PlayerStateLifetime> {

    /// <summary>
    /// PlayerActionCoordinatorの依存を保持する。
    /// </summary>
    private readonly PlayerActionCoordinator _actions;
    /// <summary>
    /// PlayerMovementSettingsの依存を保持する。
    /// </summary>
    private readonly PlayerMovementSettings _movementSettings;
    /// <summary>
    /// PlayerAnimationSettingsの依存を保持する。
    /// </summary>
    private readonly PlayerAnimationSettings _animationSettings;
    /// <summary>
    /// PlayerMotionの依存を保持する。
    /// </summary>
    private readonly PlayerMotion _motion;
    /// <summary>
    /// PlayerInputReaderの依存を保持する。
    /// </summary>
    private readonly PlayerInputReader _input;
    /// <summary>
    /// PlayerAnimatorの依存を保持する。
    /// </summary>
    private readonly PlayerAnimator _animation;
    /// <summary>
    /// PlayerStatePresentationの依存を保持する。
    /// </summary>
    private readonly PlayerStatePresentation Presentation;
    /// <summary>
    /// 前Frameの移動の種類を保持する。nullは状態に入った直後。
    /// </summary>
    private Gait? _previousGait;

    /// <summary>
    /// 行動の表示名を取得する。
    /// </summary>
    public string DisplayName => Presentation.DisplayName;
    /// <summary>
    /// 表情の参照キーを取得する。
    /// </summary>
    public string ExpressionKey => Presentation.For(_previousGait?.ToString() ?? string.Empty).Expression;
    /// <summary>
    /// 表情の優先度を取得する。
    /// </summary>
    public int ExpressionPriority => Presentation.Priority;

    /// <summary>
    /// 移動の種類を次のTickで判定し直す。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Enter(PlayerStateLifetime owner) {

        _previousGait = null;

    }
    /// <summary>
    /// 回避、攻撃、移動の順に入力を処理する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        if (!_motion.Motor.IsGrounded) {

            _actions.BeginFall();
            _actions.TickAir(deltaSeconds);
            return;

        }

        if (_input.ConsumeJump() && _actions.TryJump()) {

            return;

        }

        // 同時に押された場合は身を守る回避を優先する。スタミナが足りなければ回避しない。
        if (_input.ConsumeDodge() && _actions.StartDodge()) {

            return;

        }

        if (_input.ConsumeSkill() && _actions.TryUseSkill()) {

            return;

        }

        if (_actions.TryBufferedAttack()) {

            return;

        }

        // 倒し量がRunThreshold以上なら走り、それ未満なら倒し量に比例した速さで歩く。
        PlayerMovementSettings movement = _movementSettings;
        PlayerAnimationSettings animations = _animationSettings;
        float magnitude = _input.MoveInput.Length();
        Gait gait = magnitude <= movement.IdleThreshold ? Gait.Idle : magnitude >= movement.RunThreshold && !string.IsNullOrWhiteSpace(animations.Run) ? Gait.Run : Gait.Walk;
        if (gait != Gait.Idle) {

            float speed = gait == Gait.Run ? movement.RunSpeed : movement.WalkSpeed * magnitude;
            _motion.Motor.MoveHorizontal(_input.MoveInput / magnitude * speed * deltaSeconds);
            _motion.Motor.Face(_input.MoveInput, movement.RotationSpeed * deltaSeconds);

        }

        // 移動の種類が変わった時だけClipを先頭から再生し、歩きの間は倒し量に合わせて再生速度を変える。
        float walkAnimationSpeed = movement.WalkAnimationSpeed * Math.Clamp(magnitude, movement.WalkAnimationMinimum, 1.0f);
        if (_previousGait != gait) {

            switch (gait) {

                case Gait.Run:
                    _animation!.Play(new AnimationPlayback() { Clip = animations.Run, Loop = true, Restart = true, Speed = movement.RunAnimationSpeed });
                    break;
                case Gait.Walk:
                    _animation!.Play(new AnimationPlayback() { Clip = animations.Walk, Loop = true, Restart = true, Speed = walkAnimationSpeed });
                    break;
                default:
                    _animation!.Play(new AnimationPlayback() { Clip = animations.Idle, Loop = true, Restart = true });
                    break;

            }

            _previousGait = gait;

        }
        else if (gait == Gait.Walk) {

            _animation!.SetSpeed(walkAnimationSpeed);

        }

    }
    /// <summary>
    /// 次の行動へ移る。Clipの切り替えは次の状態に任せる。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Exit(PlayerStateLifetime owner) {

    }

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerLocomotionStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerLocomotionState(Builder builder) {

        PlayerActionCoordinator actions = builder.Actions;
        PlayerMovementSettings movementSettings = builder.MovementSettings;
        PlayerAnimationSettings animationSettings = builder.AnimationSettings;
        PlayerMotion motion = builder.Motion;
        PlayerInputReader input = builder.Input;
        PlayerAnimator animation = builder.Animation;
        PlayerStatePresentation presentation = builder.Presentation;
        _actions = actions;
        _movementSettings = movementSettings;
        _animationSettings = animationSettings;
        _motion = motion;
        _input = input;
        _animation = animation;
        Presentation = presentation;

    }

    /// <summary>
    /// PlayerLocomotionStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 入力を検査して状態遷移を要求する行動契約を保持する。
        /// </summary>
        private PlayerActionCoordinator? _actions;
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を保持する。
        /// </summary>
        private PlayerMovementSettings? _movementSettings;
        /// <summary>
        /// Idle・Walk・Sprint・死亡Clipの設定を保持する。
        /// </summary>
        private PlayerAnimationSettings? _animationSettings;
        /// <summary>
        /// World位置・Yaw・速度を扱う移動契約を保持する。
        /// </summary>
        private PlayerMotion? _motion;
        /// <summary>
        /// 移動意図と先行入力を読み取る契約を保持する。
        /// </summary>
        private PlayerInputReader? _input;
        /// <summary>
        /// 現在Clipの再生と速度を操作する契約を保持する。
        /// </summary>
        private PlayerAnimator? _animation;
        /// <summary>
        /// Profileで定義した表示名・表情・優先度を保持する。
        /// </summary>
        private PlayerStatePresentation? _presentation;

        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を保持する。
        /// </summary>
        internal PlayerActionCoordinator Actions => _actions!;
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を保持する。
        /// </summary>
        internal PlayerMovementSettings MovementSettings => _movementSettings!;
        /// <summary>
        /// Idle・Walk・Sprint・死亡Clipの設定を保持する。
        /// </summary>
        internal PlayerAnimationSettings AnimationSettings => _animationSettings!;
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を保持する。
        /// </summary>
        internal PlayerMotion Motion => _motion!;
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を保持する。
        /// </summary>
        internal PlayerInputReader Input => _input!;
        /// <summary>
        /// Clipを再生するAnimation契約を保持する。
        /// </summary>
        internal PlayerAnimator Animation => _animation!;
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
        /// 地上の移動速度と旋回速度の設定を指定する。
        /// </summary>
        /// <param name = "value">地上の移動速度と旋回速度の設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithMovementSettings(PlayerMovementSettings value) {

            _movementSettings = value;
            return this;

        }
        /// <summary>
        /// Idle・Walk・Sprint・死亡Clipの設定を指定する。
        /// </summary>
        /// <param name = "value">Idle・Walk・Sprint・死亡Clipの設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithAnimationSettings(PlayerAnimationSettings value) {

            _animationSettings = value;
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
        /// 先行入力と移動意図を読み取る入力契約を指定する。
        /// </summary>
        /// <param name = "value">先行入力と移動意図を読み取る入力契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithInput(PlayerInputReader value) {

            _input = value;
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
        /// <returns>検証済みのPlayerLocomotionState</returns>
        public PlayerLocomotionState Build() {

            List<string> missing = [];
            if (_actions is null) {

                missing.Add(nameof(Actions));

            }

            if (_movementSettings is null) {

                missing.Add(nameof(MovementSettings));

            }

            if (_animationSettings is null) {

                missing.Add(nameof(AnimationSettings));

            }

            if (_motion is null) {

                missing.Add(nameof(Motion));

            }

            if (_input is null) {

                missing.Add(nameof(Input));

            }

            if (_animation is null) {

                missing.Add(nameof(Animation));

            }

            if (_presentation is null) {

                missing.Add(nameof(Presentation));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerLocomotionState.Builder missing: " + string.Join(", ", missing));

            }

            return new PlayerLocomotionState(this);

        }

        /// <summary>
        /// PlayerLocomotionStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、状態が保持する依存を固定する。
            states.Register<PlayerLocomotionState, NoStateArguments>(arguments => new Builder()
                .WithActions(parts.ActionCoordinator)
                .WithMovementSettings(parts.MovementSettings)
                .WithAnimationSettings(parts.AnimationSettings)
                .WithMotion(parts.Motion)
                .WithInput(parts.InputReader)
                .WithAnimation(parts.Animator)
                .WithPresentation(states.Presentation<PlayerLocomotionState>())
                .Build());

        }

    }

    /// <summary>
    /// 移動の種類。
    /// </summary>
    private enum Gait {

        /// <summary>
        /// 止まっている。
        /// </summary>
        Idle,
        /// <summary>
        /// 歩いている。
        /// </summary>
        Walk,
        /// <summary>
        /// 走っている。
        /// </summary>
        Run

    }

}
