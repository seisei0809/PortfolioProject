using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 蒼球のスキル。スキルボタンを押している間、両手を上げて頭上の妖精の玉を大きくし、離すとLock-on中の敵（いなければ正面）へ投げる。 最大未満は溜めた時間に比例して大きさと威力が上がり、最大に達すると一段大きくなって威力も跳ね上がる。 玉を持ち上げている間は被弾しても止まらず、歩いて動ける。
/// </summary>
internal sealed class PlayerOrbState : PlayerState {

    /// <summary>
    /// PlayerActionCoordinatorの依存を保持する。
    /// </summary>
    private readonly PlayerActionCoordinator _actions;
    /// <summary>
    /// PlayerMovementSettingsの依存を保持する。
    /// </summary>
    private readonly PlayerMovementSettings _movementSettings;
    /// <summary>
    /// PlayerAnimatorの依存を保持する。
    /// </summary>
    private readonly PlayerAnimator _animation;
    /// <summary>
    /// PlayerInputReaderの依存を保持する。
    /// </summary>
    private readonly PlayerInputReader _input;
    /// <summary>
    /// PlayerTargetingの依存を保持する。
    /// </summary>
    private readonly PlayerTargeting _targeting;
    /// <summary>
    /// PlayerMotionの依存を保持する。
    /// </summary>
    private readonly PlayerMotion _motion;
    /// <summary>
    /// この行動に対応するスキルのInstanceを保持する。
    /// </summary>
    private readonly OrbSkill _skill;
    /// <summary>
    /// スキルの経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 玉を持ち上げて溜めている段階、投げる動作の段階、玉を手から離した段階を保持する。
    /// </summary>
    private OrbPhase _phase;
    /// <summary>
    /// 溜めながら歩く専用Clipを再生中かを保持する。
    /// </summary>
    private bool _walkingClip;

    /// <summary>
    /// 投げる動作に入った後だけProfileの投げの表情を使い、溜め中は既定の表情を使う。
    /// </summary>
    public override string ExpressionKey => Presentation.For(_phase == OrbPhase.Charging ? string.Empty : PlayerKeys.Variant.Throwing).Expression;
    /// <summary>
    /// 玉の保持中に被弾で中断しないことを取得する。
    /// </summary>
    public override bool PreventsFlinch => _phase != OrbPhase.Released;
    /// <summary>
    /// スキル中であることを取得する。
    /// </summary>
    public override bool IsSkill => true;

    /// <summary>
    /// 検証済みの依存を、このPlayerOrbStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerOrbState(Builder builder) : base(builder.Presentation) {

        _skill = builder.Skill;
        _actions = builder.Actions;
        _movementSettings = builder.MovementSettings;
        _animation = builder.Animation;
        _input = builder.Input;
        _targeting = builder.Targeting;
        _motion = builder.Motion;

    }

    /// <summary>
    /// 玉を出し、両手を上げるClipを一度だけ再生する。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Enter(PlayerStateLifetime owner) {

        _elapsed = 0.0f;
        _phase = OrbPhase.Charging;
        _walkingClip = false;
        _skill.BeginCharge();
        _animation.Play(new AnimationPlayback() { Clip = _skill.Settings.ChargeAnimation, Loop = false, Restart = true });

    }
    /// <summary>
    /// スキルボタンを押している間は玉を大きくし、離したら投げる姿勢へ移り、手を離す瞬間に玉を投げる。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        OrbSkillSettings orb = _skill.Settings;
        _skill.Projectile.SetChargeSound(_phase == OrbPhase.Charging && _input.IsSkillHeld);
        _elapsed += deltaSeconds;
        if (_phase == OrbPhase.Charging) {

            // 押している間だけ溜める。最大に達した後は押し続けても大きさを保つ。
            MoveWhileCharging(owner, orb, deltaSeconds);
            _skill.Projectile.UpdateOrbCharge(_elapsed / orb.ChargeSeconds);
            bool released = !_input.IsSkillHeld && _elapsed >= orb.MinimumChargeSeconds;
            if (released) {

                // 投げ始めだけLock-onへ即座に向く。対象がなければ移動で決まった向きを保持する。
                FaceLockedTarget();
                _phase = OrbPhase.Throwing;
                _elapsed = 0.0f;
                _animation.Play(new AnimationPlayback() { Clip = orb.ThrowAnimation, Loop = false, Restart = true });

            }

            return;

        }

        if (_phase == OrbPhase.Throwing && _elapsed >= orb.ReleaseTime) {

            // 投射Frameにも狙いと表示方向をそろえ、投げ始めから相手が動いても手元から相手へ飛ばす。
            FaceLockedTarget();
            _phase = OrbPhase.Released;
            _skill.Projectile.ThrowOrb(_targeting.LockOnTarget?.Character);

        }

        if (_elapsed >= orb.ThrowSeconds) {

            _actions.EnterLocomotion();

        }

    }
    /// <summary>
    /// 投げる前に止められた場合は玉を消す。次の状態が再生Clipを切り替える。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Exit(PlayerStateLifetime owner) {

        _skill.Projectile.SetChargeSound(false);

        if (_phase != OrbPhase.Released) {

            _skill.Projectile.CancelOrb();

        }

    }

    /// <summary>
    /// 溜めている間はLock-onの有無によらず、歩き速度で動いて移動方向へ体を向ける。 専用の歩きClipがProfileにあれば、動いている間だけそのClipへ切り替える。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "orb">蒼球属性のスキル設定</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    private void MoveWhileCharging(PlayerStateLifetime owner, OrbSkillSettings orb, float deltaSeconds) {

        PlayerMovementSettings movement = _movementSettings;
        float magnitude = _input.MoveInput.Length();
        bool moving = magnitude > movement.IdleThreshold;
        if (moving) {

            float speed = movement.WalkSpeed * orb.ChargeMoveSpeedScale * MathF.Min(magnitude, 1.0f) * _motion.MovementSpeedScale;
            _motion.Motor.MoveHorizontal(_input.MoveInput / magnitude * speed * deltaSeconds);
            _motion.Motor.Face(_input.MoveInput, movement.RotationSpeed * deltaSeconds);

        }

        if (moving && _walkingClip && !string.IsNullOrWhiteSpace(orb.ChargeWalkAnimation)) {

            _animation.SetSpeed(_motion.MovementSpeedScale);

        }

        if (string.IsNullOrWhiteSpace(orb.ChargeWalkAnimation) || moving == _walkingClip) {

            return;

        }

        // 動き始め・止まった瞬間にだけClipを切り替える。止まった時は持ち上げた姿勢のClipへ戻す。
        _walkingClip = moving;
        if (moving) {

            _animation.Play(new AnimationPlayback() { Clip = orb.ChargeWalkAnimation, Loop = true, Restart = false,
                Speed = _motion.MovementSpeedScale });

        }
        else {

            _animation.Play(new AnimationPlayback() { Clip = orb.ChargeAnimation, Loop = false, Restart = false });

        }

    }
    /// <summary>
    /// Lock-on中の敵の方へ向く。対象がいなければ向きを変えない。
    /// </summary>
    private void FaceLockedTarget() => _motion.FaceToward(_targeting.LockOnTarget?.Character);

    /// <summary>
    /// PlayerOrbStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        private OrbSkill? _skill;
        /// <summary>
        /// 入力を検査して状態遷移を要求する行動契約を保持する。
        /// </summary>
        private PlayerActionCoordinator? _actions;
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を保持する。
        /// </summary>
        private PlayerMovementSettings? _movementSettings;
        /// <summary>
        /// 現在Clipの再生と速度を操作する契約を保持する。
        /// </summary>
        private PlayerAnimator? _animation;
        /// <summary>
        /// 移動意図と先行入力を読み取る契約を保持する。
        /// </summary>
        private PlayerInputReader? _input;
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を保持する。
        /// </summary>
        private PlayerTargeting? _targeting;
        /// <summary>
        /// World位置・Yaw・速度を扱う移動契約を保持する。
        /// </summary>
        private PlayerMotion? _motion;
        /// <summary>
        /// Profileで定義した表示名・表情・優先度を保持する。
        /// </summary>
        private PlayerStatePresentation? _presentation;

        /// <summary>
        /// 属性に対応するスキル実行部品を取得する。
        /// </summary>
        internal OrbSkill Skill => BuilderValidation.Required(_skill, nameof(Skill));
        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を取得する。
        /// </summary>
        internal PlayerActionCoordinator Actions => BuilderValidation.Required(_actions, nameof(Actions));
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を取得する。
        /// </summary>
        internal PlayerMovementSettings MovementSettings => BuilderValidation.Required(_movementSettings, nameof(MovementSettings));
        /// <summary>
        /// Clipを再生するAnimation契約を取得する。
        /// </summary>
        internal PlayerAnimator Animation => BuilderValidation.Required(_animation, nameof(Animation));
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を取得する。
        /// </summary>
        internal PlayerInputReader Input => BuilderValidation.Required(_input, nameof(Input));
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を取得する。
        /// </summary>
        internal PlayerTargeting Targeting => BuilderValidation.Required(_targeting, nameof(Targeting));
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を取得する。
        /// </summary>
        internal PlayerMotion Motion => BuilderValidation.Required(_motion, nameof(Motion));
        /// <summary>
        /// 表示名・表情または描画部品の所有者を取得する。
        /// </summary>
        internal PlayerStatePresentation Presentation => BuilderValidation.Required(_presentation, nameof(Presentation));

        /// <summary>
        /// 属性に対応するスキル実行部品を指定する。
        /// </summary>
        /// <param name = "value">属性に対応するスキル実行部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithSkill(OrbSkill value) {

            _skill = value;
            return this;

        }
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
        /// 射程内の相手とLock-onを解決する照準契約を指定する。
        /// </summary>
        /// <param name = "value">射程内の相手とLock-onを解決する照準契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithTargeting(PlayerTargeting value) {

            _targeting = value;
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
        /// <returns>検証済みのPlayerOrbState</returns>
        public PlayerOrbState Build() {

            List<string> missing = [];
            BuilderValidation.RequireValue(missing, nameof(Skill), _skill);
            BuilderValidation.RequireValue(missing, nameof(Actions), _actions);
            BuilderValidation.RequireValue(missing, nameof(MovementSettings), _movementSettings);
            BuilderValidation.RequireValue(missing, nameof(Animation), _animation);
            BuilderValidation.RequireValue(missing, nameof(Input), _input);
            BuilderValidation.RequireValue(missing, nameof(Targeting), _targeting);
            BuilderValidation.RequireValue(missing, nameof(Motion), _motion);
            BuilderValidation.RequireValue(missing, nameof(Presentation), _presentation);
            BuilderValidation.ThrowIfMissing("PlayerOrbState.Builder", missing);
            return new PlayerOrbState(this);

        }

        /// <summary>
        /// PlayerOrbStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、状態が保持する依存を固定する。
            states.Register<PlayerOrbState, OrbSkill>(arguments => new Builder()
                .WithSkill(arguments)
                .WithActions(parts.ActionCoordinator)
                .WithMovementSettings(parts.MovementSettings)
                .WithAnimation(parts.Animator)
                .WithInput(parts.InputReader)
                .WithTargeting(parts.Targeting)
                .WithMotion(parts.Motion)
                .WithPresentation(states.Presentation<PlayerOrbState>())
                .Build());

        }

    }

    /// <summary>
    /// 蒼球の段階。溜め・投げる動作・投射済みの順に進む。
    /// </summary>
    private enum OrbPhase {

        /// <summary>
        /// スキルボタンを押したまま玉を大きくしている。
        /// </summary>
        Charging,
        /// <summary>
        /// 離した後の投げる動作。まだ玉は手にある。
        /// </summary>
        Throwing,
        /// <summary>
        /// 玉を投げ終えている。
        /// </summary>
        Released

    }

}
