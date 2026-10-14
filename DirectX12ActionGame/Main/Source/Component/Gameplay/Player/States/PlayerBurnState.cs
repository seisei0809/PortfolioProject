using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 紅炎の合図を専用Clipで再生し、握り込む時刻に選んだ敵の炎を一度だけ爆発させる。 回避・被弾・死亡による中断が発動前なら、炎を消費しない。
/// </summary>
internal sealed class PlayerBurnState : IState<PlayerStateLifetime> {

    /// <summary>
    /// PlayerActionCoordinatorの依存を保持する。
    /// </summary>
    private readonly PlayerActionCoordinator _actions;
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
    /// この行動に対応するスキルのInstanceを保持する。
    /// </summary>
    private readonly BurnSkill _skill;
    /// <summary>
    /// 合図を向ける敵を保持する。
    /// </summary>
    private Character? _target;
    /// <summary>
    /// 合図の開始からの経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 発動時刻を処理済みかを保持する。連続Frameでの二重爆発を防ぐ。
    /// </summary>
    private bool _released;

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
    /// 敵の方へ向き、合図のClipを先頭から再生する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Enter(PlayerStateLifetime owner) {

        _elapsed = 0.0f;
        _released = false;
        if (_target is not null) {

            _motion.Motor.FaceImmediately(_target.Position - _motion.Position);

        }

        _animation!.Play(new AnimationPlayback() { Clip = _skill.Settings.Animation, Loop = false, Restart = true });

    }
    /// <summary>
    /// 回避による中断、時刻による一度の爆発、動作終了を処理する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        if (deltaSeconds <= 0.0f) {

            return;

        }

        if (_input.ConsumeDodge() && _actions.StartDodge()) {

            return;

        }

        BurnSkillSettings burn = _skill.Settings;
        _elapsed += deltaSeconds;
        if (!_released && _elapsed >= burn.ReleaseTime) {

            _released = true;
            _skill.Stacks.ExplodeBurn(_target);

        }

        if (_elapsed >= burn.Duration) {

            _actions.EnterLocomotion();

        }

    }
    /// <summary>
    /// 終了した合図の対象を外す。未発動なら敵の炎は残る。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Exit(PlayerStateLifetime owner) {

        _target = null;

    }

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerBurnStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerBurnState(Builder builder) {

        BurnSkill skill = builder.Skill;
        Character target = builder.Target;
        PlayerActionCoordinator actions = builder.Actions;
        PlayerMotion motion = builder.Motion;
        PlayerAnimator animation = builder.Animation;
        PlayerInputReader input = builder.Input;
        PlayerStatePresentation presentation = builder.Presentation;
        _actions = actions;
        _motion = motion;
        _animation = animation;
        _input = input;
        Presentation = presentation;
        _skill = skill;
        _target = target;

    }

    /// <summary>
    /// PlayerBurnStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        private BurnSkill? _skill;
        /// <summary>
        /// 今回の攻撃またはスキルの相手を保持する。
        /// </summary>
        private Character? _target;
        /// <summary>
        /// 入力を検査して状態遷移を要求する行動契約を保持する。
        /// </summary>
        private PlayerActionCoordinator? _actions;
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
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        internal BurnSkill Skill => _skill!;
        /// <summary>
        /// 今回の行動が狙う相手を保持する。
        /// </summary>
        internal Character Target => _target!;
        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を保持する。
        /// </summary>
        internal PlayerActionCoordinator Actions => _actions!;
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
        /// 属性に対応するスキル実行部品を指定する。
        /// </summary>
        /// <param name = "value">属性に対応するスキル実行部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithSkill(BurnSkill value) {

            _skill = value;
            return this;

        }
        /// <summary>
        /// 今回の行動が狙う相手を指定する。
        /// </summary>
        /// <param name = "value">今回の行動が狙う相手</param>
        /// <returns>このBuilder</returns>
        public Builder WithTarget(Character value) {

            _target = value;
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
        /// <returns>検証済みのPlayerBurnState</returns>
        public PlayerBurnState Build() {

            List<string> missing = [];
            if (_skill is null) {

                missing.Add(nameof(Skill));

            }

            if (_target is null) {

                missing.Add(nameof(Target));

            }

            if (_actions is null) {

                missing.Add(nameof(Actions));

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

                throw new InvalidOperationException("PlayerBurnState.Builder missing: " + string.Join(", ", missing));

            }

            return new PlayerBurnState(this);

        }

        /// <summary>
        /// PlayerBurnStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、状態が保持する依存を固定する。
            states.Register<PlayerBurnState, BurnArguments>(arguments => new Builder()
                .WithSkill(arguments.Skill)
                .WithTarget(arguments.Target!)
                .WithActions(parts.ActionCoordinator)
                .WithMotion(parts.Motion)
                .WithAnimation(parts.Animator)
                .WithInput(parts.InputReader)
                .WithPresentation(states.Presentation<PlayerBurnState>())
                .Build());

        }

    }

}
