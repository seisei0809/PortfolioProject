using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 蒼球のスキル。スキルボタンを押している間、両手を上げて頭上の妖精の玉を大きくし、離すとLock-on中の敵（いなければ正面）へ投げる。 最大未満は溜めた時間に比例して大きさと威力が上がり、最大に達すると一段大きくなって威力も跳ね上がる。 玉を持ち上げている間は被弾しても止まらず、歩いて動ける。
/// </summary>
internal sealed class PlayerOrbState : IState<PlayerStateLifetime> {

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
    /// PlayerStatePresentationの依存を保持する。
    /// </summary>
    private readonly PlayerStatePresentation Presentation;
    /// <summary>
    /// この行動に対応するスキルのInstanceを保持する。
    /// </summary>
    private readonly OrbSkill _skill;
    /// <summary>
    /// スキルの経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 投げる動作に入ったかを保持する。
    /// </summary>
    private bool _throwing;
    /// <summary>
    /// 玉を手から離したかを保持する。
    /// </summary>
    private bool _released;
    /// <summary>
    /// 溜めながら歩く専用Clipを再生中かを保持する。
    /// </summary>
    private bool _walkingClip;

    /// <summary>
    /// このスキルの表示名を取得する。
    /// </summary>
    public string DisplayName => Presentation.DisplayName;
    /// <summary>
    /// スキル中であることを取得する。
    /// </summary>
    public bool IsSkill => true;
    /// <summary>
    /// 玉の保持中に被弾で中断しないことを取得する。
    /// </summary>
    public bool PreventsFlinch => IsCharging;
    /// <summary>
    /// 溜めている玉の割合をHUDへ渡す。
    /// </summary>
    public string? StatusText => IsCharging ? _skill.Projectile.OrbCharge >= 1.0f ? "溜め 最大!" : $"溜め {_skill.Projectile.OrbCharge * 100.0f:0}%" : null;
    /// <summary>
    /// スキルの表情を参照する。
    /// </summary>
    public string ExpressionKey => Presentation.For(_throwing ? "Throwing" : string.Empty).Expression;
    /// <summary>
    /// スキルの表情優先度を取得する。
    /// </summary>
    public int ExpressionPriority => Presentation.Priority;

    /// <summary>
    /// 持ち上げているかを取得する。被弾で止めない判定に使う。
    /// </summary>
    internal bool IsCharging => !_released;

    /// <summary>
    /// 玉を出し、両手を上げるClipを一度だけ再生する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Enter(PlayerStateLifetime owner) {

        _elapsed = 0.0f;
        _throwing = false;
        _released = false;
        _walkingClip = false;
        _skill.BeginCharge();
        _animation!.Play(new AnimationPlayback() { Clip = _skill.Settings.ChargeAnimation, Loop = false, Restart = true });

    }
    /// <summary>
    /// スキルボタンを押している間は玉を大きくし、離したら投げる姿勢へ移り、手を離す瞬間に玉を投げる。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        OrbSkillSettings orb = _skill.Settings;
        _elapsed += deltaSeconds;
        if (!_throwing) {

            // 押している間だけ溜める。最大に達した後は押し続けても大きさを保つ。
            MoveWhileCharging(owner, orb, deltaSeconds);
            _skill.Projectile.UpdateOrbCharge(_elapsed / orb.ChargeSeconds);
            bool released = !_input.IsSkillHeld && _elapsed >= orb.MinimumChargeSeconds;
            if (released) {

                // 投げ始めだけLock-onへ即座に向く。対象がなければ移動で決まった向きを保持する。
                FaceTarget(owner);
                _throwing = true;
                _elapsed = 0.0f;
                _animation!.Play(new AnimationPlayback() { Clip = orb.ThrowAnimation, Loop = false, Restart = true });

            }

            return;

        }

        if (!_released && _elapsed >= orb.ReleaseTime) {

            // 投射Frameにも狙いと表示方向をそろえ、投げ始めから相手が動いても手元から相手へ飛ばす。
            FaceTarget(owner);
            _released = true;
            _skill.Projectile.ThrowOrb(_targeting.LockOnTarget?.Character);

        }

        if (_elapsed >= orb.ThrowSeconds) {

            _actions.EnterLocomotion();

        }

    }
    /// <summary>
    /// 投げる前に止められた場合は玉を消す。次の状態が再生Clipを切り替える。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Exit(PlayerStateLifetime owner) {

        if (!_released) {

            _skill.Projectile.CancelOrb();

        }

    }

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerOrbStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerOrbState(Builder builder) {

        OrbSkill skill = builder.Skill;
        PlayerActionCoordinator actions = builder.Actions;
        PlayerMovementSettings movementSettings = builder.MovementSettings;
        PlayerAnimator animation = builder.Animation;
        PlayerInputReader input = builder.Input;
        PlayerTargeting targeting = builder.Targeting;
        PlayerMotion motion = builder.Motion;
        PlayerStatePresentation presentation = builder.Presentation;
        _actions = actions;
        _movementSettings = movementSettings;
        _animation = animation;
        _input = input;
        _targeting = targeting;
        _motion = motion;
        Presentation = presentation;
        _skill = skill;

    }
    /// <summary>
    /// 溜めている間はLock-onの有無によらず、歩き速度で動いて移動方向へ体を向ける。 専用の歩きClipがProfileにあれば、動いている間だけそのClipへ切り替える。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "orb">蒼球属性のスキル設定</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    private void MoveWhileCharging(PlayerStateLifetime owner, OrbSkillSettings orb, float deltaSeconds) {

        PlayerMovementSettings movement = _movementSettings;
        float magnitude = _input.MoveInput.Length();
        bool moving = magnitude > movement.IdleThreshold;
        if (moving) {

            float speed = movement.WalkSpeed * orb.ChargeMoveSpeedScale * MathF.Min(magnitude, 1.0f);
            _motion.Motor.MoveHorizontal(_input.MoveInput / magnitude * speed * deltaSeconds);
            _motion.Motor.Face(_input.MoveInput, movement.RotationSpeed * deltaSeconds);

        }

        if (string.IsNullOrWhiteSpace(orb.ChargeWalkAnimation) || moving == _walkingClip) {

            return;

        }

        // 動き始め・止まった瞬間にだけClipを切り替える。止まった時は持ち上げた姿勢のClipへ戻す。
        _walkingClip = moving;
        if (moving) {

            _animation!.Play(new AnimationPlayback() { Clip = orb.ChargeWalkAnimation, Loop = true, Restart = false });

        }
        else {

            _animation!.Play(new AnimationPlayback() { Clip = orb.ChargeAnimation, Loop = false, Restart = false });

        }

    }
    /// <summary>
    /// Lock-on中の敵の方へ向く。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    private void FaceTarget(PlayerStateLifetime owner) {

        Character? target = _targeting.LockOnTarget?.Character;
        if (target is not null) {

            _motion.Motor.FaceImmediately(target.Position - _motion.Position);

        }

    }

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
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        internal OrbSkill Skill => _skill!;
        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を保持する。
        /// </summary>
        internal PlayerActionCoordinator Actions => _actions!;
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を保持する。
        /// </summary>
        internal PlayerMovementSettings MovementSettings => _movementSettings!;
        /// <summary>
        /// Clipを再生するAnimation契約を保持する。
        /// </summary>
        internal PlayerAnimator Animation => _animation!;
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を保持する。
        /// </summary>
        internal PlayerInputReader Input => _input!;
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を保持する。
        /// </summary>
        internal PlayerTargeting Targeting => _targeting!;
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を保持する。
        /// </summary>
        internal PlayerMotion Motion => _motion!;
        /// <summary>
        /// 表示名・表情または描画部品の所有者を保持する。
        /// </summary>
        internal PlayerStatePresentation Presentation => _presentation!;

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
            if (_skill is null) {

                missing.Add(nameof(Skill));

            }

            if (_actions is null) {

                missing.Add(nameof(Actions));

            }

            if (_movementSettings is null) {

                missing.Add(nameof(MovementSettings));

            }

            if (_animation is null) {

                missing.Add(nameof(Animation));

            }

            if (_input is null) {

                missing.Add(nameof(Input));

            }

            if (_targeting is null) {

                missing.Add(nameof(Targeting));

            }

            if (_motion is null) {

                missing.Add(nameof(Motion));

            }

            if (_presentation is null) {

                missing.Add(nameof(Presentation));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerOrbState.Builder missing: " + string.Join(", ", missing));

            }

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

}
