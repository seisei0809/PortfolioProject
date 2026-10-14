using Seisei3DActionGame.Rendering;
using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 紫影のスキル。ブラックホールの詠唱を専用Clipで再生し、Profileで決めた時刻にブラックホールを置く。 詠唱の開始時に置く地点を決めて地面へ目印を出し、狙う向きへ体を向ける。 回避で詠唱を中断できる。置く前に中断した場合はブラックホールも再使用待ちも発生しない。 置いた後もブラックホールは残り、Playerは詠唱が終わればそのまま動ける。
/// </summary>
internal sealed class PlayerBlackHoleState : IState<PlayerStateLifetime> {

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
    private readonly BlackHoleSkill _skill;
    /// <summary>
    /// 詠唱の経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// ブラックホールを置いたかを保持する。連続Frameでの二重生成を防ぐ。
    /// </summary>
    private bool _generated;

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
    /// 置く地点を決めて目印を出し、狙う向きへ向いて詠唱のClipを先頭から再生する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Enter(PlayerStateLifetime owner) {

        BlackHoleSkillSettings hole = _skill.Settings;
        _elapsed = 0.0f;
        _generated = false;
        Vector3 aim = _skill.Field.BeginBlackHoleCast();
        _motion.Motor.FaceImmediately(aim);
        _animation!.Play(new AnimationPlayback() { Clip = hole.Animation, Loop = false, Restart = true });

    }
    /// <summary>
    /// 詠唱を進め、置く時刻に生成し、詠唱が終われば移動へ戻る。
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

        BlackHoleSkillSettings hole = _skill.Settings;
        _elapsed += deltaSeconds;
        if (!_generated && _elapsed >= hole.GenerateTime) {

            _generated = true;
            _skill.Field.GenerateBlackHole();

        }

        if (_elapsed >= hole.CastSeconds) {

            _actions.EnterLocomotion();

        }

    }
    /// <summary>
    /// 後始末はない。置いたブラックホールはPlayerSkillsが管理する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public void Exit(PlayerStateLifetime owner) {

    }

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerBlackHoleStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerBlackHoleState(Builder builder) {

        BlackHoleSkill skill = builder.Skill;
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

    }

    /// <summary>
    /// PlayerBlackHoleStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 属性に対応するスキル実行部品を保持する。
        /// </summary>
        private BlackHoleSkill? _skill;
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
        internal BlackHoleSkill Skill => _skill!;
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
        public Builder WithSkill(BlackHoleSkill value) {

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
        /// <returns>検証済みのPlayerBlackHoleState</returns>
        public PlayerBlackHoleState Build() {

            List<string> missing = [];
            if (_skill is null) {

                missing.Add(nameof(Skill));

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

                throw new InvalidOperationException("PlayerBlackHoleState.Builder missing: " + string.Join(", ", missing));

            }

            return new PlayerBlackHoleState(this);

        }

        /// <summary>
        /// PlayerBlackHoleStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、状態が保持する依存を固定する。
            states.Register<PlayerBlackHoleState, BlackHoleSkill>(arguments => new Builder()
                .WithSkill(arguments)
                .WithActions(parts.ActionCoordinator)
                .WithMotion(parts.Motion)
                .WithAnimation(parts.Animator)
                .WithInput(parts.InputReader)
                .WithPresentation(states.Presentation<PlayerBlackHoleState>())
                .Build());

        }

    }

}
