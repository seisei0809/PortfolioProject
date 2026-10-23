namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 紅炎の合図を専用Clipで再生し、握り込む時刻に選んだ敵の炎を一度だけ爆発させる。 回避・被弾・死亡による中断が発動前なら、炎を消費しない。
/// </summary>
internal sealed class PlayerBurnState : TimedSkillActionState {

    /// <summary>
    /// PlayerMotionの依存を保持する。
    /// </summary>
    private readonly PlayerMotion _motion;
    /// <summary>
    /// この行動に対応するスキルのInstanceを保持する。
    /// </summary>
    private readonly BurnSkill _skill;
    /// <summary>
    /// 合図を向ける敵を保持する。
    /// </summary>
    private Character? _target;

    /// <summary>
    /// 合図で再生するClip名を取得する。
    /// </summary>
    protected override string ClipName => _skill.Settings.Animation;
    /// <summary>
    /// 握り込んで炎を爆発させる経過秒数を取得する。
    /// </summary>
    protected override float TriggerSeconds => _skill.Settings.ReleaseTime;
    /// <summary>
    /// 合図を終えて移動へ戻る経過秒数を取得する。
    /// </summary>
    protected override float EndSeconds => _skill.Settings.Duration;

    /// <summary>
    /// 検証済みの依存と対象を、このPlayerBurnStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerBurnState(Builder builder) : base(builder.Actions, builder.Animation, builder.Input, builder.Presentation) {

        _motion = builder.Motion;
        _skill = builder.Skill;
        _target = builder.Target;

    }

    /// <summary>
    /// 終了した合図の対象を外す。未発動なら敵の炎は残る。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Exit(PlayerStateLifetime owner) {

        _target = null;

    }

    /// <summary>
    /// 敵の方へ向く。対象がいなければ向きを変えない。
    /// </summary>
    protected override void BeginCast() => _motion.FaceToward(_target);
    /// <summary>
    /// 握り込む時刻に、対象の敵の炎を爆発させる。
    /// </summary>
    protected override void OnRelease() => _skill.Stacks.ExplodeBurn(_target);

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
        /// 属性に対応するスキル実行部品を取得する。
        /// </summary>
        internal BurnSkill Skill => BuilderValidation.Required(_skill, nameof(Skill));
        /// <summary>
        /// 今回の行動が狙う相手を取得する。
        /// </summary>
        internal Character Target => BuilderValidation.Required(_target, nameof(Target));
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
            BuilderValidation.RequireValue(missing, nameof(Skill), _skill);
            BuilderValidation.RequireValue(missing, nameof(Target), _target);
            BuilderValidation.RequireValue(missing, nameof(Actions), _actions);
            BuilderValidation.RequireValue(missing, nameof(Motion), _motion);
            BuilderValidation.RequireValue(missing, nameof(Animation), _animation);
            BuilderValidation.RequireValue(missing, nameof(Input), _input);
            BuilderValidation.RequireValue(missing, nameof(Presentation), _presentation);
            BuilderValidation.ThrowIfMissing("PlayerBurnState.Builder", missing);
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
                .WithTarget(BuilderValidation.Required(arguments.Target, nameof(arguments.Target)))
                .WithActions(parts.ActionCoordinator)
                .WithMotion(parts.Motion)
                .WithAnimation(parts.Animator)
                .WithInput(parts.InputReader)
                .WithPresentation(states.Presentation<PlayerBurnState>())
                .Build());

        }

    }

}
