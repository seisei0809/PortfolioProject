using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Camera基準の移動と待機。入力側の走行許可と倒し量で歩きと走りを切り替え、回避・攻撃の入力があれば行動状態へ移る。
/// </summary>
internal sealed class PlayerLocomotionState : PlayerState {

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
    /// 前Frameの移動の種類を保持する。nullは状態に入った直後。
    /// </summary>
    private Gait? _previousGait;

    /// <summary>
    /// 走っている時だけProfileの走りの表情を使い、歩きと待機は既定の表情を使う。
    /// </summary>
    public override string ExpressionKey => Presentation.For(_previousGait == Gait.Run ? PlayerKeys.Variant.Run : string.Empty).Expression;

    /// <summary>
    /// 待機と歩行・走行を地上移動として練習へ伝える。
    /// </summary>
    internal override PlayerTrainingTraits TrainingTraits => new(Locomotion: true);

    /// <summary>
    /// 検証済みの依存を、このPlayerLocomotionStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerLocomotionState(Builder builder) : base(builder.Presentation) {

        _actions = builder.Actions;
        _movementSettings = builder.MovementSettings;
        _animationSettings = builder.AnimationSettings;
        _motion = builder.Motion;
        _input = builder.Input;
        _animation = builder.Animation;

    }

    /// <summary>
    /// 移動の種類を次のTickで判定し直す。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Enter(PlayerStateLifetime owner) {

        _previousGait = null;

    }
    /// <summary>
    /// 回避、攻撃、移動の順に入力を処理する。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        if (!_motion.Motor.IsGrounded) {

            _actions.BeginFallAndTick(deltaSeconds);
            return;

        }

        // Keyboardは回避後の保持中だけ、Stickは倒し量で走りを選ぶ。
        PlayerMovementSettings movement = _movementSettings;
        PlayerAnimationSettings animations = _animationSettings;
        float magnitude = _input.MoveInput.Length();
        Gait gait = magnitude <= movement.IdleThreshold ? Gait.Idle : _input.AllowsRun && magnitude >= movement.RunThreshold && !string.IsNullOrWhiteSpace(animations.Run) ? Gait.Run : Gait.Walk;
        float speed = gait == Gait.Run ? movement.RunSpeed : gait == Gait.Walk ? movement.WalkSpeed * magnitude : 0.0f;
        // 入力があるFrameの地上速度の大きさを踏み切り前に確定する。踏み切りでは大きさだけを残して体の正面へ向け、静止ジャンプは0のまま。
        _motion.HorizontalVelocity = magnitude > movement.IdleThreshold ? _input.MoveInput / magnitude * speed * _motion.MovementSpeedScale : System.Numerics.Vector3.Zero;

        // 同時に押された場合は身を守る回避を優先する。スタミナが足りなければ回避しない。
        if (_actions.TryStartBufferedAction(PlayerActionChoices.Standard)) {

            return;

        }

        if (gait != Gait.Idle) {

            _motion.Motor.MoveHorizontal(_motion.HorizontalVelocity * deltaSeconds);
            _motion.Motor.Face(_input.MoveInput, movement.RotationSpeed * deltaSeconds);

        }

        // 移動の種類が変わった時だけClipを先頭から再生し、歩きの間は倒し量に合わせて再生速度を変える。
        float walkAnimationSpeed = movement.WalkAnimationSpeed * Math.Clamp(magnitude, movement.WalkAnimationMinimum,
            1.0f) * _motion.MovementSpeedScale;
        float runAnimationSpeed = movement.RunAnimationSpeed * _motion.MovementSpeedScale;
        if (_previousGait != gait) {

            switch (gait) {

                case Gait.Run:
                    _animation.Play(new AnimationPlayback() { Clip = animations.Run, Loop = true, Restart = true,
                        Speed = runAnimationSpeed });
                    break;
                case Gait.Walk:
                    _animation.Play(new AnimationPlayback() { Clip = animations.Walk, Loop = true, Restart = true,
                        Speed = walkAnimationSpeed });
                    break;
                default:
                    _animation.Play(new AnimationPlayback() { Clip = animations.Idle, Loop = true, Restart = true });
                    break;

            }

            _previousGait = gait;

        }
        else if (gait == Gait.Walk) {

            _animation.SetSpeed(walkAnimationSpeed);

        }
        else if (gait == Gait.Run) {

            _animation.SetSpeed(runAnimationSpeed);

        }

    }
    /// <summary>
    /// 次の行動へ移る。Clipの切り替えは次の状態に任せる。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Exit(PlayerStateLifetime owner) {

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
        /// 入力意図を状態遷移へ変換する行動契約を取得する。
        /// </summary>
        internal PlayerActionCoordinator Actions => BuilderValidation.Required(_actions, nameof(Actions));
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を取得する。
        /// </summary>
        internal PlayerMovementSettings MovementSettings => BuilderValidation.Required(_movementSettings, nameof(MovementSettings));
        /// <summary>
        /// Idle・Walk・Sprint・死亡Clipの設定を取得する。
        /// </summary>
        internal PlayerAnimationSettings AnimationSettings => BuilderValidation.Required(_animationSettings, nameof(AnimationSettings));
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を取得する。
        /// </summary>
        internal PlayerMotion Motion => BuilderValidation.Required(_motion, nameof(Motion));
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を取得する。
        /// </summary>
        internal PlayerInputReader Input => BuilderValidation.Required(_input, nameof(Input));
        /// <summary>
        /// Clipを再生するAnimation契約を取得する。
        /// </summary>
        internal PlayerAnimator Animation => BuilderValidation.Required(_animation, nameof(Animation));
        /// <summary>
        /// 表示名・表情または描画部品の所有者を取得する。
        /// </summary>
        internal PlayerStatePresentation Presentation => BuilderValidation.Required(_presentation, nameof(Presentation));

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
            BuilderValidation.RequireValue(missing, nameof(Actions), _actions);
            BuilderValidation.RequireValue(missing, nameof(MovementSettings), _movementSettings);
            BuilderValidation.RequireValue(missing, nameof(AnimationSettings), _animationSettings);
            BuilderValidation.RequireValue(missing, nameof(Motion), _motion);
            BuilderValidation.RequireValue(missing, nameof(Input), _input);
            BuilderValidation.RequireValue(missing, nameof(Animation), _animation);
            BuilderValidation.RequireValue(missing, nameof(Presentation), _presentation);
            BuilderValidation.ThrowIfMissing("PlayerLocomotionState.Builder", missing);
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
