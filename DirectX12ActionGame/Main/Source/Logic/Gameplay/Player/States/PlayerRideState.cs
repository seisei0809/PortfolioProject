using Seisei3DActionGame.Rendering;
using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の群れに乗り、発動した高さを保って移動しながら自動射撃する。地上では判定ごと浮き上がり、降りると落下する。
/// </summary>
internal sealed class PlayerRideState : PlayerState {

    /// <summary>
    /// PlayerMovementSettingsの依存を保持する。
    /// </summary>
    private readonly PlayerMovementSettings _movementSettings;
    /// <summary>
    /// PlayerMotionの依存を保持する。
    /// </summary>
    private readonly PlayerMotion _motion;
    /// <summary>
    /// PlayerAirborneの依存を保持する。
    /// </summary>
    private readonly PlayerAirborne _air;
    /// <summary>
    /// PlayerAnimatorの依存を保持する。
    /// </summary>
    private readonly PlayerAnimator _animation;
    /// <summary>
    /// PlayerInputReaderの依存を保持する。
    /// </summary>
    private readonly PlayerInputReader _input;
    /// <summary>
    /// PlayerActionCoordinatorの依存を保持する。
    /// </summary>
    private readonly PlayerActionCoordinator _actions;
    /// <summary>
    /// PlayerTargetingの依存を保持する。
    /// </summary>
    private readonly PlayerTargeting _targeting;
    /// <summary>
    /// この行動に対応するスキルのInstanceを保持する。
    /// </summary>
    private readonly RideSkill _skill;
    /// <summary>
    /// 乗っている間に使うスタミナを保持する。
    /// </summary>
    private readonly PlayerStamina _stamina;
    /// <summary>
    /// 次の自動射撃までの残り秒数を保持する。
    /// </summary>
    private float _shotRemaining;
    /// <summary>
    /// 進んでいる水平方向を保持する。
    /// </summary>
    private Vector3 _direction;

    /// <summary>
    /// スキル中であることを取得する。
    /// </summary>
    public override bool IsSkill => true;

    /// <summary>
    /// 検証済みの依存を、このPlayerRideStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerRideState(Builder builder) : base(builder.Presentation) {

        _skill = builder.Skill;
        _movementSettings = builder.MovementSettings;
        _motion = builder.Motion;
        _air = builder.Air;
        _animation = builder.Animation;
        _input = builder.Input;
        _actions = builder.Actions;
        _targeting = builder.Targeting;
        _stamina = builder.Stamina;

    }

    /// <summary>
    /// 群れを出して乗る。地上では体を持ち上げ、空中では今の高さを保つ。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Enter(PlayerStateLifetime owner) {

        RideSkillSettings ride = _skill.Settings;
        _shotRemaining = 0.0f;
        _direction = _motion.Forward;
        _motion.HorizontalVelocity = _direction * ride.Speed * _motion.MovementSpeedScale;
        // 地上発動でも表示だけでなく論理位置を上げ、被弾判定を実際の足元へ追従させる。
        if (_motion.Motor.IsGrounded && !_air.Active) {

            _motion.Motor.Teleport(_motion.Motor.Position + Vector3.UnitY * ride.Height);

        }
        _motion.Motor.Launch(0.0f);
        _motion.Motor.SuspendGravity = true;
        _air.BeginFall();
        _skill.Show();

        _animation.Play(new AnimationPlayback() { Clip = ride.Animation, Loop = true, Restart = true });

    }
    /// <summary>
    /// 止まらずに進み続け、入力方向へ曲がる。自動射撃と降りる条件も処理する。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        RideSkillSettings ride = _skill.Settings;
        _motion.HorizontalVelocity = _direction * ride.Speed * _motion.MovementSpeedScale;
        // 回避と攻撃は降りてからそのまま出す。スキルの再入力とスタミナ切れはその場で降りる。
        if (_actions.TryStartBufferedAction(PlayerActionChoices.Ride)) {

            return;

        }

        if (_input.ConsumeSkill() || !_stamina.ConsumeContinuous(ride.StaminaPerSecond * deltaSeconds)) {

            _actions.ReturnToMovement();
            return;

        }

        // 入力があれば進む向きをその方向へ回し、入力がなくても今の向きへ進み続ける。
        if (_input.MoveInput.LengthSquared() > PlayerThresholds.RideTurnInputSquared) {

            _motion.Motor.Face(Vector3.Normalize(_input.MoveInput), _movementSettings.RotationSpeed * deltaSeconds);
            _direction = _motion.Forward;

        }

        AlongArenaEdge(owner, ride.Speed * deltaSeconds);
        _motion.HorizontalVelocity = _direction * ride.Speed * _motion.MovementSpeedScale;
        _motion.Motor.MoveHorizontal(_motion.HorizontalVelocity * deltaSeconds);
        _skill.Move();
        // 乗っている間は短い間隔で新しい妖精を撃ち出し続ける。撃った妖精は戻ってこない。
        // Lock-on中の敵、いなければ射程内で一番近い敵を狙い、敵がいなければ正面へ撃つ。
        _shotRemaining -= deltaSeconds;
        while (_shotRemaining <= 0.0f) {

            _shotRemaining += ride.ShotInterval;
            Character? target = FindShotTarget(_skill.ShotRange);
            _skill.Funnels.LaunchFunnel(target, _motion.AimPoint + _motion.Forward * ride.AimFallbackDistance);

        }

    }
    /// <summary>
    /// 群れを消して再使用待ちを始める。現在の高さから重力を再開し、落下へ移る。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Exit(PlayerStateLifetime owner) {

        _skill.End();
        // 次の状態が空中攻撃・空中回避の足場を出した場合は、足場が重力を止めているので触らない。
        if (!_air.PlatformActive) {

            _motion.Motor.SuspendGravity = false;

        }

    }

    /// <summary>
    /// 射程内のLock-on中の敵、いなければ射程内で一番近い敵を返す。
    /// </summary>
    /// <param name = "range">通常攻撃の妖精が届く距離（m）</param>
    /// <returns>狙う敵。射程内に敵がいなければnull</returns>
    private Character? FindShotTarget(float range) {

        Character? locked = _targeting.LockOnTarget?.Character;
        if (locked is not null && locked.DistanceToHurtShape(_motion.AimPoint) <= range) {

            return locked;

        }

        return _targeting.FindNearestEnemy(range);

    }
    /// <summary>
    /// 次の移動でArenaの外へ出る場合は、進む向きから外向きの成分を除いて端に沿う向きへ変える。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "distance">このFrameで進む距離（m）</param>
    private void AlongArenaEdge(PlayerStateLifetime owner, float distance) {

        float radius = _motion.Motor.ArenaRadius;
        Vector3 next = _motion.Position + _direction * distance;
        Vector3 outward = GameMath.Flat(next);
        if (radius <= 0.0f || outward.Length() < radius || outward.LengthSquared() <= float.Epsilon) {

            return;

        }

        outward = Vector3.Normalize(outward);
        float away = Vector3.Dot(_direction, outward);
        if (away <= 0.0f) {

            return;

        }

        // 真っすぐ外へ向かっていた場合は、端に沿う左右どちらかへ逃がす。
        Vector3 along = _direction - outward * away;
        if (along.LengthSquared() <= PlayerThresholds.DegenerateDirectionSquared) {

            along = GameMath.LeftOf(outward);

        }

        _direction = Vector3.Normalize(along);
        _motion.Motor.FaceImmediately(_direction);

    }

    /// <summary>
    /// PlayerRideStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        private RideSkill? _skill;
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を保持する。
        /// </summary>
        private PlayerMovementSettings? _movementSettings;
        /// <summary>
        /// World位置・Yaw・速度を扱う移動契約を保持する。
        /// </summary>
        private PlayerMotion? _motion;
        /// <summary>
        /// ジャンプ回数と空中行動の取得口を保持する。
        /// </summary>
        private PlayerAirborne? _air;
        /// <summary>
        /// 現在Clipの再生と速度を操作する契約を保持する。
        /// </summary>
        private PlayerAnimator? _animation;
        /// <summary>
        /// 移動意図と先行入力を読み取る契約を保持する。
        /// </summary>
        private PlayerInputReader? _input;
        /// <summary>
        /// 入力を検査して状態遷移を要求する行動契約を保持する。
        /// </summary>
        private PlayerActionCoordinator? _actions;
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を保持する。
        /// </summary>
        private PlayerTargeting? _targeting;
        /// <summary>
        /// Profileで定義した表示名・表情・優先度を保持する。
        /// </summary>
        private PlayerStatePresentation? _presentation;
        /// <summary>
        /// 乗っている間に使うスタミナを保持する。
        /// </summary>
        private PlayerStamina? _stamina;

        /// <summary>
        /// 属性に対応するスキル実行部品を取得する。
        /// </summary>
        internal RideSkill Skill => BuilderValidation.Required(_skill, nameof(Skill));
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を取得する。
        /// </summary>
        internal PlayerMovementSettings MovementSettings => BuilderValidation.Required(_movementSettings, nameof(MovementSettings));
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を取得する。
        /// </summary>
        internal PlayerMotion Motion => BuilderValidation.Required(_motion, nameof(Motion));
        /// <summary>
        /// ジャンプ回数と空中行動の取得口を取得する。
        /// </summary>
        internal PlayerAirborne Air => BuilderValidation.Required(_air, nameof(Air));
        /// <summary>
        /// Clipを再生するAnimation契約を取得する。
        /// </summary>
        internal PlayerAnimator Animation => BuilderValidation.Required(_animation, nameof(Animation));
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を取得する。
        /// </summary>
        internal PlayerInputReader Input => BuilderValidation.Required(_input, nameof(Input));
        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を取得する。
        /// </summary>
        internal PlayerActionCoordinator Actions => BuilderValidation.Required(_actions, nameof(Actions));
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を取得する。
        /// </summary>
        internal PlayerTargeting Targeting => BuilderValidation.Required(_targeting, nameof(Targeting));
        /// <summary>
        /// 表示名・表情または描画部品の所有者を取得する。
        /// </summary>
        internal PlayerStatePresentation Presentation => BuilderValidation.Required(_presentation, nameof(Presentation));
        /// <summary>
        /// 乗っている間に使うスタミナを取得する。
        /// </summary>
        internal PlayerStamina Stamina => BuilderValidation.Required(_stamina, nameof(Stamina));

        /// <summary>
        /// 属性に対応するスキル実行部品を指定する。
        /// </summary>
        /// <param name = "value">属性に対応するスキル実行部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithSkill(RideSkill value) {

            _skill = value;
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
        /// ジャンプ回数と空中行動の取得口を指定する。
        /// </summary>
        /// <param name = "value">ジャンプ回数と空中行動の取得口</param>
        /// <returns>このBuilder</returns>
        public Builder WithAir(PlayerAirborne value) {

            _air = value;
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
        /// 入力意図を状態遷移へ変換する行動契約を指定する。
        /// </summary>
        /// <param name = "value">入力意図を状態遷移へ変換する行動契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithActions(PlayerActionCoordinator value) {

            _actions = value;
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
        /// 表示名・表情または描画部品の所有者を指定する。
        /// </summary>
        /// <param name = "value">表示名・表情または描画部品の所有者</param>
        /// <returns>このBuilder</returns>
        public Builder WithPresentation(PlayerStatePresentation value) {

            _presentation = value;
            return this;

        }
        /// <summary>
        /// 乗っている間に使うスタミナを指定する。
        /// </summary>
        /// <param name = "value">乗っている間に使うスタミナ</param>
        /// <returns>このBuilder</returns>
        public Builder WithStamina(PlayerStamina value) {

            _stamina = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerRideState</returns>
        public PlayerRideState Build() {

            List<string> missing = [];
            BuilderValidation.RequireValue(missing, nameof(Skill), _skill);
            BuilderValidation.RequireValue(missing, nameof(MovementSettings), _movementSettings);
            BuilderValidation.RequireValue(missing, nameof(Motion), _motion);
            BuilderValidation.RequireValue(missing, nameof(Air), _air);
            BuilderValidation.RequireValue(missing, nameof(Animation), _animation);
            BuilderValidation.RequireValue(missing, nameof(Input), _input);
            BuilderValidation.RequireValue(missing, nameof(Actions), _actions);
            BuilderValidation.RequireValue(missing, nameof(Targeting), _targeting);
            BuilderValidation.RequireValue(missing, nameof(Presentation), _presentation);
            BuilderValidation.RequireValue(missing, nameof(Stamina), _stamina);
            BuilderValidation.ThrowIfMissing("PlayerRideState.Builder", missing);
            return new PlayerRideState(this);

        }

        /// <summary>
        /// PlayerRideStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、状態が保持する依存を固定する。
            states.Register<PlayerRideState, RideSkill>(arguments => new Builder()
                .WithSkill(arguments)
                .WithMovementSettings(parts.MovementSettings)
                .WithMotion(parts.Motion)
                .WithAir(parts.Airborne)
                .WithAnimation(parts.Animator)
                .WithInput(parts.InputReader)
                .WithActions(parts.ActionCoordinator)
                .WithTargeting(parts.Targeting)
                .WithPresentation(states.Presentation<PlayerRideState>())
                .WithStamina(parts.Stamina)
                .Build());

        }

    }

}
