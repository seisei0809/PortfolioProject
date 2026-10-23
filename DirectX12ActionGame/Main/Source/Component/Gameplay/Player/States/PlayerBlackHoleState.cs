using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 紫影のスキル。ブラックホールの詠唱を専用Clipで再生し、Profileで決めた時刻にブラックホールを置く。 詠唱の開始時に置く地点を決めて地面へ目印を出し、狙う向きへ体を向ける。 回避で詠唱を中断できる。置く前に中断した場合はブラックホールも再使用待ちも発生しない。 置いた後もブラックホールは残り、Playerは詠唱が終わればそのまま動ける。
/// </summary>
internal sealed class PlayerBlackHoleState : TimedSkillActionState {

    /// <summary>
    /// PlayerMotionの依存を保持する。
    /// </summary>
    private readonly PlayerMotion _motion;
    /// <summary>
    /// この行動に対応するスキルのInstanceを保持する。
    /// </summary>
    private readonly BlackHoleSkill _skill;

    /// <summary>
    /// 詠唱で再生するClip名を取得する。
    /// </summary>
    protected override string ClipName => _skill.Settings.Animation;
    /// <summary>
    /// ブラックホールを置く経過秒数を取得する。
    /// </summary>
    protected override float TriggerSeconds => _skill.Settings.GenerateTime;
    /// <summary>
    /// 詠唱を終えて移動へ戻る経過秒数を取得する。
    /// </summary>
    protected override float EndSeconds => _skill.Settings.CastSeconds;

    /// <summary>
    /// 検証済みの依存を、このPlayerBlackHoleStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerBlackHoleState(Builder builder) : base(builder.Actions, builder.Animation, builder.Input, builder.Presentation) {

        _motion = builder.Motion;
        _skill = builder.Skill;

    }

    /// <summary>
    /// 置く地点を決めて目印を出し、その地点へ向く。
    /// </summary>
    protected override void BeginCast() {

        Vector3 aim = _skill.Field.BeginBlackHoleCast();
        _motion.Motor.FaceImmediately(aim);

    }
    /// <summary>
    /// 詠唱の時刻に、決めた地点へブラックホールを生成する。
    /// </summary>
    protected override void OnRelease() => _skill.Field.GenerateBlackHole();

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
        /// 属性に対応するスキル実行部品を取得する。
        /// </summary>
        internal BlackHoleSkill Skill => BuilderValidation.Required(_skill, nameof(Skill));
        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を取得する。
        /// </summary>
        internal PlayerActionCoordinator Actions => BuilderValidation.Required(_actions, nameof(Actions));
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
            BuilderValidation.RequireValue(missing, nameof(Skill), _skill);
            BuilderValidation.RequireValue(missing, nameof(Actions), _actions);
            BuilderValidation.RequireValue(missing, nameof(Motion), _motion);
            BuilderValidation.RequireValue(missing, nameof(Animation), _animation);
            BuilderValidation.RequireValue(missing, nameof(Input), _input);
            BuilderValidation.RequireValue(missing, nameof(Presentation), _presentation);
            BuilderValidation.ThrowIfMissing("PlayerBlackHoleState.Builder", missing);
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
