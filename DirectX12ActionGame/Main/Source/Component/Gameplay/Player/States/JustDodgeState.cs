using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃者を向いたまま固定方向へ跳び、再成立は許可しない。
/// </summary>
internal sealed class JustDodgeState : TimelineActionState {

    /// <summary>
    /// 固定した向きを保持する。
    /// </summary>
    private readonly Vector3 _facing;

    /// <summary>
    /// ジャスト回避の表情を参照する。
    /// </summary>
    public override string ExpressionKey => Presentation.Expression;
    /// <summary>
    /// ジャスト回避の表示名を取得する。
    /// </summary>
    public override string DisplayName => Presentation.DisplayName;

    /// <summary>
    /// 攻撃者へ向きを合わせる。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    protected override void FaceOnEnter(PlayerStateLifetime owner) => _motion.Motor.FaceImmediately(_facing);

    /// <summary>
    /// 検証済みBuilderの値を、このJustDodgeStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private JustDodgeState(Builder builder) : base(new TimelineActionState.Builder().WithTimeline(builder.Timeline).WithTarget(null).WithDirection(builder.Direction).WithAnimation(builder.Animation).WithTimelinePlayer(builder.TimelinePlayer).WithMotion(builder.Motion).WithActions(builder.Actions).WithEvents(builder.Events).WithInput(builder.Input).WithPresentation(builder.Presentation).Validate()) {

        ActionTimeline timeline = builder.Timeline;
        Vector3 direction = builder.Direction;
        Vector3 facing = builder.Facing;
        PlayerAnimator animation = builder.Animation;
        ActionTimelinePlayer timelinePlayer = builder.TimelinePlayer;
        PlayerMotion motion = builder.Motion;
        PlayerActionCoordinator actions = builder.Actions;
        TimelineEventDispatcher events = builder.Events;
        PlayerInputReader input = builder.Input;
        PlayerStatePresentation presentation = builder.Presentation;
        _facing = facing;

    }

    /// <summary>
    /// JustDodgeStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public new sealed class Builder {

        /// <summary>
        /// 開始する行動のTimeline定義を保持する。
        /// </summary>
        private ActionTimeline? _timeline;
        /// <summary>
        /// Directionを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasDirection;
        /// <summary>
        /// Facingを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasFacing;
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
        /// 行動の時刻とイベントを管理するTimelineを保持する。
        /// </summary>
        internal ActionTimeline Timeline => _timeline!;
        /// <summary>
        /// 今回の行動で固定する移動方向を保持する。
        /// </summary>
        internal Vector3 Direction { get; private set; }
        /// <summary>
        /// 開始時に固定するWorld空間の正面方向を保持する。
        /// </summary>
        internal Vector3 Facing { get; private set; }
        /// <summary>
        /// Clipを再生するAnimation契約を保持する。
        /// </summary>
        internal PlayerAnimator Animation => _animation!;
        /// <summary>
        /// 行動の時刻とイベントを管理するTimelineを保持する。
        /// </summary>
        internal ActionTimelinePlayer TimelinePlayer => _timelinePlayer!;
        /// <summary>
        /// 位置・向き・速度を扱う移動契約を保持する。
        /// </summary>
        internal PlayerMotion Motion => _motion!;
        /// <summary>
        /// 入力意図を状態遷移へ変換する行動契約を保持する。
        /// </summary>
        internal PlayerActionCoordinator Actions => _actions!;
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を保持する。
        /// </summary>
        internal TimelineEventDispatcher Events => _events!;
        /// <summary>
        /// 先行入力と移動意図を読み取る入力契約を保持する。
        /// </summary>
        internal PlayerInputReader Input => _input!;
        /// <summary>
        /// 表示名・表情または描画部品の所有者を保持する。
        /// </summary>
        internal PlayerStatePresentation Presentation => _presentation!;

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

            Direction = value;
            _hasDirection = true;
            return this;

        }
        /// <summary>
        /// 開始時に固定するWorld空間の正面方向を指定する。
        /// </summary>
        /// <param name = "value">開始時に固定するWorld空間の正面方向</param>
        /// <returns>このBuilder</returns>
        public Builder WithFacing(Vector3 value) {

            Facing = value;
            _hasFacing = true;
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
        /// <returns>検証済みのJustDodgeState</returns>
        public JustDodgeState Build() {

            List<string> missing = [];
            if (_timeline is null) {

                missing.Add(nameof(Timeline));

            }

            if (!_hasDirection) {

                missing.Add(nameof(Direction));

            }

            if (!_hasFacing) {

                missing.Add(nameof(Facing));

            }

            if (_animation is null) {

                missing.Add(nameof(Animation));

            }

            if (_timelinePlayer is null) {

                missing.Add(nameof(TimelinePlayer));

            }

            if (_motion is null) {

                missing.Add(nameof(Motion));

            }

            if (_actions is null) {

                missing.Add(nameof(Actions));

            }

            if (_events is null) {

                missing.Add(nameof(Events));

            }

            if (_input is null) {

                missing.Add(nameof(Input));

            }

            if (_presentation is null) {

                missing.Add(nameof(Presentation));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("JustDodgeState.Builder missing: " + string.Join(", ", missing));

            }

            return new JustDodgeState(this);

        }

        /// <summary>
        /// JustDodgeStateの生成手順を、型付き開始引数と一緒に登録する。
        /// </summary>
        /// <param name = "states">生成関数と表示設定の登録先</param>
        /// <param name = "parts">登録時だけ参照する解決済み実行部品</param>
        internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

            // 必要な部品だけをBuilderへ渡し、状態が保持する依存を固定する。
            states.Register<JustDodgeState, JustDodgeArguments>(arguments => new Builder()
                .WithTimeline(arguments.Timeline)
                .WithDirection(arguments.Direction)
                .WithFacing(arguments.Facing)
                .WithAnimation(parts.Animator)
                .WithTimelinePlayer(parts.ActionTimelinePlayer)
                .WithMotion(parts.Motion)
                .WithActions(parts.ActionCoordinator)
                .WithEvents(parts.TimelineEventDispatcher)
                .WithInput(parts.InputReader)
                .WithPresentation(states.Presentation<JustDodgeState>())
                .Build());

        }

    }

}
