using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 固定した移動方向へ回避し、無敵中はジャスト回避の成立を許可する。
/// </summary>
internal sealed class DodgeState : TimelineActionState {

    /// <summary>
    /// 通常の回避を練習へ伝える。ジャスト回避の反撃とは区別する。
    /// </summary>
    internal override PlayerTrainingTraits TrainingTraits => new(Dodge: true);
    /// <summary>
    /// 回避中の実命中からジャスト回避の成立を許すことを取得する。
    /// </summary>
    internal override bool AllowsJustDodge => true;
    /// <summary>
    /// 回避の足場では指定方向への水平移動を続ける。
    /// </summary>
    protected override bool AllowsPlatformMovement => true;

    /// <summary>
    /// 検証済みの依存を、このDodgeStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private DodgeState(Builder builder) : base(builder.ToTimelineDependencies()) {

    }

    /// <summary>
    /// 回避方向へ向きを合わせる。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    protected override void FaceOnEnter(PlayerStateLifetime owner) => _motion.Motor.FaceImmediately(_direction);

    /// <summary>
    /// DodgeStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 開始する行動のTimeline定義を保持する。
        /// </summary>
        private ActionTimeline? _timeline;
        /// <summary>
        /// Directionを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasDirection;
        /// <summary>
        /// 今回の行動で固定する移動方向を保持する。
        /// </summary>
        private Vector3 _direction;
        /// <summary>
        /// 現在Clipの再生と速度を操作する契約を保持する。
        /// </summary>
        private PlayerAnimator? _animation;
        /// <summary>
        /// Timelineの再生時刻と有効窓を管理する再生口を保持する。
        /// </summary>
        private ActionTimelinePlayer? _timelinePlayer;
        /// <summary>
        /// World位置・Yaw・速度を扱う移動契約を保持する。
        /// </summary>
        private PlayerMotion? _motion;
        /// <summary>
        /// 入力を検査して状態遷移を要求する行動契約を保持する。
        /// </summary>
        private PlayerActionCoordinator? _actions;
        /// <summary>
        /// 検証するTimelineイベントの一覧を保持する。
        /// </summary>
        private TimelineEventDispatcher? _events;
        /// <summary>
        /// 移動意図と先行入力を読み取る契約を保持する。
        /// </summary>
        private PlayerInputReader? _input;
        /// <summary>
        /// Profileで定義した表示名・表情・優先度を保持する。
        /// </summary>
        private PlayerStatePresentation? _presentation;

        /// <summary>
        /// 行動の時刻とイベントを管理するTimelineを取得する。
        /// </summary>
        internal ActionTimeline Timeline => BuilderValidation.Required(_timeline, nameof(Timeline));
        /// <summary>
        /// 今回の行動で固定する移動方向を取得する。
        /// </summary>
        internal Vector3 Direction => _direction;
        /// <summary>
        /// Clipを再生するAnimation契約を取得する。
        /// </summary>
        internal PlayerAnimator Animation => BuilderValidation.Required(_animation, nameof(Animation));
        /// <summary>
        /// 行動の時刻とイベントを管理するTimelineを取得する。
        /// </summary>
        internal ActionTimelinePlayer TimelinePlayer => BuilderValidation.Required(_timelinePlayer, nameof(TimelinePlayer));
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を取得する。
        /// </summary>
        internal PlayerMotion Motion => BuilderValidation.Required(_motion, nameof(Motion));
        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を取得する。
        /// </summary>
        internal PlayerActionCoordinator Actions => BuilderValidation.Required(_actions, nameof(Actions));
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を取得する。
        /// </summary>
        internal TimelineEventDispatcher Events => BuilderValidation.Required(_events, nameof(Events));
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を取得する。
        /// </summary>
        internal PlayerInputReader Input => BuilderValidation.Required(_input, nameof(Input));
        /// <summary>
        /// 表示名・表情または描画部品の所有者を取得する。
        /// </summary>
        internal PlayerStatePresentation Presentation => BuilderValidation.Required(_presentation, nameof(Presentation));

        /// <summary>
        /// 行動の時刻とイベントを管理するTimelineを指定する。
        /// </summary>
        /// <param name = "value">行動の時刻とイベントを管理するTimeline</param>
        /// <returns>このBuilder</returns>
        public Builder WithTimeline(ActionTimeline value) {

            _timeline = value;
            return this;

        }
        /// <summary>
        /// 今回の行動で固定する移動方向を指定する。
        /// </summary>
        /// <param name = "value">今回の行動で固定する移動方向</param>
        /// <returns>このBuilder</returns>
        public Builder WithDirection(Vector3 value) {

            _direction = value;
            _hasDirection = true;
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
        /// 行動の時刻とイベントを管理するTimelineを指定する。
        /// </summary>
        /// <param name = "value">行動の時刻とイベントを管理するTimeline</param>
        /// <returns>このBuilder</returns>
        public Builder WithTimelinePlayer(ActionTimelinePlayer value) {

            _timelinePlayer = value;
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
        /// 入力意図を状態遷移へ変換する行動契約を指定する。
        /// </summary>
        /// <param name = "value">入力意図を状態遷移へ変換する行動契約</param>
        /// <returns>このBuilder</returns>
        public Builder WithActions(PlayerActionCoordinator value) {

            _actions = value;
            return this;

        }
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を指定する。
        /// </summary>
        /// <param name = "value">Timelineイベントを登録Handlerへ配信する実行口</param>
        /// <returns>このBuilder</returns>
        public Builder WithEvents(TimelineEventDispatcher value) {

            _events = value;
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
        /// <returns>検証済みのDodgeState</returns>
        public DodgeState Build() {

            List<string> missing = [];
            BuilderValidation.RequireValue(missing, nameof(Timeline), _timeline);
            BuilderValidation.RequireFlag(missing, nameof(Direction), _hasDirection);
            BuilderValidation.RequireValue(missing, nameof(Animation), _animation);
            BuilderValidation.RequireValue(missing, nameof(TimelinePlayer), _timelinePlayer);
            BuilderValidation.RequireValue(missing, nameof(Motion), _motion);
            BuilderValidation.RequireValue(missing, nameof(Actions), _actions);
            BuilderValidation.RequireValue(missing, nameof(Events), _events);
            BuilderValidation.RequireValue(missing, nameof(Input), _input);
            BuilderValidation.RequireValue(missing, nameof(Presentation), _presentation);
            BuilderValidation.ThrowIfMissing("DodgeState.Builder", missing);
            return new DodgeState(this);

        }
        /// <summary>
        /// 検証済みの値を、Timeline行動の共通の依存へ詰め直す。回避は対象を持たない。
        /// </summary>
        /// <returns>Timeline行動の共通の依存と開始値</returns>
        internal TimelineActionDependencies ToTimelineDependencies() => new() { Timeline = Timeline, Target = null,
            Direction = _direction, Animation = Animation, TimelinePlayer = TimelinePlayer, Motion = Motion,
            Actions = Actions, Events = Events, Input = Input, Presentation = Presentation };

        /// <summary>
        /// DodgeStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、状態が保持する依存を固定する。
            states.Register<DodgeState, DodgeArguments>(arguments => new Builder()
                .WithTimeline(arguments.Timeline)
                .WithDirection(arguments.Direction)
                .WithAnimation(parts.Animator)
                .WithTimelinePlayer(parts.ActionTimelinePlayer)
                .WithMotion(parts.Motion)
                .WithActions(parts.ActionCoordinator)
                .WithEvents(parts.TimelineEventDispatcher)
                .WithInput(parts.InputReader)
                .WithPresentation(states.Presentation<DodgeState>())
                .Build());

        }

    }

}
