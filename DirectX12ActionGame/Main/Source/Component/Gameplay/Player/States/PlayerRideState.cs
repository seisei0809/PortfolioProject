using Seisei3DActionGame.Rendering;
using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 閃光のスキル。黄色の妖精の群れに乗って少し浮き、止まらずに高速で進み続けながら、近くの敵へ新しい妖精を短い間隔で自動で撃ち出す。 入力がない間は今の向きへ進み、入力があればその方向へ曲がる。Arenaの端では端に沿って曲がり、止まらない。 空中で使った場合は重力を止めて今の高さを乗っている間保ち、降りると落下する。 時間切れ、スキルの再入力、攻撃、回避で降りる。
/// </summary>
internal sealed class PlayerRideState : IState<PlayerStateLifetime> {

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
    /// PlayerModelGroundingの依存を保持する。
    /// </summary>
    private readonly PlayerModelGrounding _grounding;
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
    /// PlayerStatePresentationの依存を保持する。
    /// </summary>
    private readonly PlayerStatePresentation Presentation;
    /// <summary>
    /// この行動に対応するスキルのInstanceを保持する。
    /// </summary>
    private readonly RideSkill _skill;
    /// <summary>
    /// 乗っている経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 次の自動射撃までの残り秒数を保持する。
    /// </summary>
    private float _shotRemaining;
    /// <summary>
    /// 進んでいる水平方向を保持する。
    /// </summary>
    private Vector3 _direction;
    /// <summary>
    /// 空中の今の高さを保って乗っているかを保持する。
    /// </summary>
    private bool _heldInAir;

    /// <summary>
    /// このスキルの表示名を取得する。
    /// </summary>
    public string DisplayName => Presentation.DisplayName;
    /// <summary>
    /// スキル中であることを取得する。
    /// </summary>
    public bool IsSkill => true;
    /// <summary>
    /// スキルの表情を参照する。
    /// </summary>
    public string ExpressionKey => Presentation.Expression;
    /// <summary>
    /// スキルの表情優先度を取得する。
    /// </summary>
    public int ExpressionPriority => Presentation.Priority;

    /// <summary>
    /// 群れを出して乗る。地上では体を持ち上げ、空中では今の高さを保つ。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Enter(PlayerStateLifetime owner) {

        RideSkillSettings ride = _skill.Settings;
        _elapsed = 0.0f;
        _shotRemaining = 0.0f;
        _direction = _motion.Forward;
        _heldInAir = _air.Active;
        _skill.Show(_heldInAir);
        // 地上では群れが体を持ち上げる。空中では今の高さのまま重力と縦速度を止め、乗っている間は高さを保つ。
        if (_heldInAir) {

            _motion.Motor.Launch(0.0f);
            _motion.Motor.SuspendGravity = true;

        }
        else {

            _grounding!.ExtraHeight = ride.Height;

        }

        _animation!.Play(new AnimationPlayback() { Clip = ride.Animation, Loop = true, Restart = true });

    }
    /// <summary>
    /// 止まらずに進み続け、入力方向へ曲がる。自動射撃と降りる条件も処理する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        RideSkillSettings ride = _skill.Settings;
        _elapsed += deltaSeconds;
        // 回避と攻撃は降りてからそのまま出す。スキルの再入力と時間切れはその場で降りる。
        if (_input.ConsumeDodge()) {

            if (_actions.StartDodge()) {

                return;

            }

        }

        if (_input.ConsumeJump() && _actions.TryJump()) {

            return;

        }

        if (_actions.TryBufferedAttack()) {

            return;

        }

        if (_input.ConsumeSkill() || _elapsed >= ride.Duration) {

            _actions.ReturnToMovement();
            return;

        }

        // 入力があれば進む向きをその方向へ回し、入力がなくても今の向きへ進み続ける。
        if (_input.MoveInput.LengthSquared() > 0.0025f) {

            _motion.Motor.Face(Vector3.Normalize(_input.MoveInput), _movementSettings.RotationSpeed * deltaSeconds);
            _direction = _motion.Forward;

        }

        AlongArenaEdge(owner, ride.Speed * deltaSeconds);
        _motion.Motor.MoveHorizontal(_direction * ride.Speed * deltaSeconds);
        _skill.Move(_heldInAir);
        // 乗っている間は短い間隔で新しい妖精を撃ち出し続ける。撃った妖精は戻ってこない。
        // Lock-on中の敵、いなければ射程内で一番近い敵を狙い、敵がいなければ正面へ撃つ。
        _shotRemaining -= deltaSeconds;
        while (_shotRemaining <= 0.0f) {

            _shotRemaining += ride.ShotInterval;
            Character? target = _targeting.LockOnTarget?.Character ?? _targeting.FindNearestEnemy(ride.ShotRange);
            _skill.Funnels.LaunchFunnel(target, _motion.AimPoint + _motion.Forward * ride.AimFallbackDistance);

        }

    }
    /// <summary>
    /// 群れを消し、体の高さを戻して再使用待ちを始める。空中で乗っていた場合は重力を再開して落下へ移る。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Exit(PlayerStateLifetime owner) {

        _skill.End();
        _grounding!.ExtraHeight = 0.0f;
        // 次の状態が空中攻撃・空中回避の足場を出した場合は、足場が重力を止めているので触らない。
        if (_heldInAir && !_air.PlatformActive) {

            _motion.Motor.SuspendGravity = false;

        }

        _heldInAir = false;

    }

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerRideStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerRideState(Builder builder) {

        RideSkill skill = builder.Skill;
        PlayerMovementSettings movementSettings = builder.MovementSettings;
        PlayerMotion motion = builder.Motion;
        PlayerAirborne air = builder.Air;
        PlayerModelGrounding grounding = builder.Grounding;
        PlayerAnimator animation = builder.Animation;
        PlayerInputReader input = builder.Input;
        PlayerActionCoordinator actions = builder.Actions;
        PlayerTargeting targeting = builder.Targeting;
        PlayerStatePresentation presentation = builder.Presentation;
        _movementSettings = movementSettings;
        _motion = motion;
        _air = air;
        _grounding = grounding;
        _animation = animation;
        _input = input;
        _actions = actions;
        _targeting = targeting;
        Presentation = presentation;
        _skill = skill;

    }
    /// <summary>
    /// 次の移動でArenaの外へ出る場合は、進む向きから外向きの成分を除いて端に沿う向きへ変える。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "step">コンボの段番号</param>
    private void AlongArenaEdge(PlayerStateLifetime owner, float step) {

        float radius = _motion.Motor.ArenaRadius;
        Vector3 next = _motion.Position + _direction * step;
        Vector3 outward = new(next.X, 0.0f, next.Z);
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
        if (along.LengthSquared() <= 0.0001f) {

            along = new Vector3(-outward.Z, 0.0f, outward.X);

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
        /// Clipごとの足元高さを補正する部品を保持する。
        /// </summary>
        private PlayerModelGrounding? _grounding;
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
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        internal RideSkill Skill => _skill!;
        /// <summary>
        /// 地上の移動速度と旋回速度の設定を保持する。
        /// </summary>
        internal PlayerMovementSettings MovementSettings => _movementSettings!;
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を保持する。
        /// </summary>
        internal PlayerMotion Motion => _motion!;
        /// <summary>
        /// ジャンプ回数と空中行動の取得口を保持する。
        /// </summary>
        internal PlayerAirborne Air => _air!;
        /// <summary>
        /// Clipごとの足元高さを補正する部品を保持する。
        /// </summary>
        internal PlayerModelGrounding Grounding => _grounding!;
        /// <summary>
        /// Clipを再生するAnimation契約を保持する。
        /// </summary>
        internal PlayerAnimator Animation => _animation!;
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を保持する。
        /// </summary>
        internal PlayerInputReader Input => _input!;
        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を保持する。
        /// </summary>
        internal PlayerActionCoordinator Actions => _actions!;
        /// <summary>
        /// 射程内の相手とLock-onを解決する照準契約を保持する。
        /// </summary>
        internal PlayerTargeting Targeting => _targeting!;
        /// <summary>
        /// 表示名・表情または描画部品の所有者を保持する。
        /// </summary>
        internal PlayerStatePresentation Presentation => _presentation!;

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
        /// Clipごとの足元高さを補正する部品を指定する。
        /// </summary>
        /// <param name = "value">Clipごとの足元高さを補正する部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithGrounding(PlayerModelGrounding value) {

            _grounding = value;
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
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerRideState</returns>
        public PlayerRideState Build() {

            List<string> missing = [];
            if (_skill is null) {

                missing.Add(nameof(Skill));

            }

            if (_movementSettings is null) {

                missing.Add(nameof(MovementSettings));

            }

            if (_motion is null) {

                missing.Add(nameof(Motion));

            }

            if (_air is null) {

                missing.Add(nameof(Air));

            }

            if (_grounding is null) {

                missing.Add(nameof(Grounding));

            }

            if (_animation is null) {

                missing.Add(nameof(Animation));

            }

            if (_input is null) {

                missing.Add(nameof(Input));

            }

            if (_actions is null) {

                missing.Add(nameof(Actions));

            }

            if (_targeting is null) {

                missing.Add(nameof(Targeting));

            }

            if (_presentation is null) {

                missing.Add(nameof(Presentation));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerRideState.Builder missing: " + string.Join(", ", missing));

            }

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
                .WithGrounding(parts.ModelGrounding)
                .WithAnimation(parts.Animator)
                .WithInput(parts.InputReader)
                .WithActions(parts.ActionCoordinator)
                .WithTargeting(parts.Targeting)
                .WithPresentation(states.Presentation<PlayerRideState>())
                .Build());

        }

    }

}
