using Seisei3DActionGame.Rendering;
using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 開始・Timeline更新・移動・取消の共通手順を持つ行動State。
/// </summary>
internal abstract class TimelineActionState : IState<PlayerStateLifetime> {

    /// <summary>
    /// PlayerAnimatorの依存を保持する。
    /// </summary>
    protected readonly PlayerAnimator _animation;
    /// <summary>
    /// ActionTimelinePlayerの依存を保持する。
    /// </summary>
    protected readonly ActionTimelinePlayer _timelinePlayer;
    /// <summary>
    /// PlayerMotionの依存を保持する。
    /// </summary>
    protected readonly PlayerMotion _motion;
    /// <summary>
    /// PlayerActionCoordinatorの依存を保持する。
    /// </summary>
    protected readonly PlayerActionCoordinator _actions;
    /// <summary>
    /// TimelineEventDispatcherの依存を保持する。
    /// </summary>
    protected readonly TimelineEventDispatcher _events;
    /// <summary>
    /// PlayerInputReaderの依存を保持する。
    /// </summary>
    protected readonly PlayerInputReader _input;
    /// <summary>
    /// PlayerStatePresentationの依存を保持する。
    /// </summary>
    protected readonly PlayerStatePresentation Presentation;
    /// <summary>
    /// 再生する不変のTimelineを保持する。
    /// </summary>
    protected readonly ActionTimeline TimelineDefinition;
    /// <summary>
    /// 開始時の攻撃対象を保持する。
    /// </summary>
    protected readonly Character? Target;
    /// <summary>
    /// 開始時の移動方向を保持する。
    /// </summary>
    protected readonly Vector3 Direction;
    /// <summary>
    /// 開始時に固定した再生倍率を保持する。
    /// </summary>
    protected float Rate;

    /// <summary>
    /// 行動の表情の参照キーを取得する。
    /// </summary>
    public virtual string ExpressionKey => Presentation.Expression;
    /// <summary>
    /// 攻撃・回避の表情優先度を取得する。
    /// </summary>
    public virtual int ExpressionPriority => Presentation.Priority;
    /// <summary>
    /// 表示名を取得する。
    /// </summary>
    public virtual string DisplayName => Presentation.DisplayName;
    /// <summary>
    /// 行動に固有の追加表示を取得する。
    /// </summary>
    public virtual string? StatusText => null;

    /// <summary>
    /// 攻撃Stateかを取得する。
    /// </summary>
    internal virtual bool IsAttack => false;
    /// <summary>
    /// ジャスト回避の成立を許すかを取得する。
    /// </summary>
    internal virtual bool IsJustDodgeEligible => false;
    /// <summary>
    /// 回避Stateかを取得する。
    /// </summary>
    internal virtual bool IsDodge => false;
    /// <summary>
    /// 溜め中かを取得する。
    /// </summary>
    internal virtual bool IsCharging => false;
    /// <summary>
    /// 最大溜めを通知済みかを取得する。
    /// </summary>
    internal virtual bool ChargeFull => false;

    /// <summary>
    /// 向き・再生倍率・行動固有の開始処理からTimelineを始める。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public virtual void Enter(PlayerStateLifetime owner) {

        Rate = PlaybackRate(owner);
        FaceOnEnter(owner);
        _animation!.Play(new AnimationPlayback() { Clip = TimelineDefinition.Animation, Loop = false, Restart = true, Speed = TimelineDefinition.AnimationSpeed * Rate });
        BeginAction(owner);
        _timelinePlayer.Start(TimelineDefinition, e => Dispatch(owner, e));

    }
    /// <summary>
    /// 共通の時間窓を進め、行動固有の前後処理を挟む。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        if (deltaSeconds <= 0.0f) {

            return;

        }

        float actionDelta = deltaSeconds;
        deltaSeconds *= Rate;
        if (BeforeAdvance(owner, actionDelta, ref deltaSeconds)) {

            return;

        }

        ActionTimelinePlayer player = _timelinePlayer;
        float moveDistance = player.Advance(deltaSeconds, e => Dispatch(owner, e));
        ApplyMove(owner, player.ActiveMoveWindow(), moveDistance);
        TimelineWindow? face = player.Active(TimelineWindowType.FaceTarget);
        if (face is not null && Target is not null) {

            _motion.Motor.Face(Target.Position - _motion.Position, face.TurnSpeed * deltaSeconds);

        }

        if (AfterAdvance(owner) || TryCancel(owner)) {

            return;

        }

        if (player.IsFinished) {

            _actions.ReturnToMovement();

        }

    }
    /// <summary>
    /// 共通のTimelineを終了する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    public virtual void Exit(PlayerStateLifetime owner) => _timelinePlayer.Stop();

    /// <summary>
    /// 検証済みBuilderの値を、このTimelineActionStateへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    protected TimelineActionState(Builder builder) {

        ActionTimeline timeline = builder.Timeline;
        Character? target = builder.Target;
        Vector3 direction = builder.Direction;
        PlayerAnimator animation = builder.Animation;
        ActionTimelinePlayer timelinePlayer = builder.TimelinePlayer;
        PlayerMotion motion = builder.Motion;
        PlayerActionCoordinator actions = builder.Actions;
        TimelineEventDispatcher events = builder.Events;
        PlayerInputReader input = builder.Input;
        PlayerStatePresentation presentation = builder.Presentation;
        _animation = animation;
        _timelinePlayer = timelinePlayer;
        _motion = motion;
        _actions = actions;
        _events = events;
        _input = input;
        Presentation = presentation;
        TimelineDefinition = timeline;
        Target = target;
        Direction = direction;

    }
    /// <summary>
    /// 開始時の倍率を決める。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <returns>再生倍率</returns>
    protected virtual float PlaybackRate(PlayerStateLifetime owner) => 1.0f;
    /// <summary>
    /// 開始時の向きを決める。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    protected virtual void FaceOnEnter(PlayerStateLifetime owner) {

    }
    /// <summary>
    /// 行動固有の開始処理を行う。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    protected virtual void BeginAction(PlayerStateLifetime owner) {

    }
    /// <summary>
    /// 進行前の行動固有処理を行う。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "actionDelta">Hit Stopと時間倍率を適用した行動の秒数</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>このFrameの残りを停止するか</returns>
    protected virtual bool BeforeAdvance(PlayerStateLifetime owner, float actionDelta, ref float deltaSeconds) => false;
    /// <summary>
    /// 進行後の行動固有処理を行う。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <returns>このFrameの残りを停止するか</returns>
    protected virtual bool AfterAdvance(PlayerStateLifetime owner) => false;
    /// <summary>
    /// 発火したイベントを実行する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    protected virtual void Dispatch(PlayerStateLifetime owner, TimelineEvent timelineEvent) => _events!.Dispatch(new TimelineDispatch() { TimelineEvent = timelineEvent, Target = Target });
    /// <summary>
    /// 移動窓の距離を適用する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <param name = "window">Timelineで有効な攻撃判定窓</param>
    /// <param name = "distance">配置または距離判定に使う長さ</param>
    protected void ApplyMove(PlayerStateLifetime owner, TimelineWindow? window, float distance) {

        if (MathF.Abs(distance) <= float.Epsilon) {

            return;

        }

        Vector3 direction = IsAttack ? _motion.Forward : Direction;
        if (window is { TowardTarget: true } && Target is not null && distance > 0.0f) {

            Vector3 toTarget = Target.Position - _motion.Position;
            toTarget.Y = 0.0f;
            float remaining = toTarget.Length() - window.StopDistance;
            if (remaining <= 0.0f) {

                return;

            }

            direction = toTarget / toTarget.Length();
            distance = MathF.Min(distance, remaining);

        }

        _motion.Motor.MoveHorizontal(direction * distance);

    }

    /// <summary>
    /// 共通の取消窓を処理する。
    /// </summary>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <returns>状態を切り替えたか</returns>
    private bool TryCancel(PlayerStateLifetime owner) {

        ActionTimelinePlayer player = _timelinePlayer;
        if (player.CanCancelInto("dodge") && _input.ConsumeDodge() && _actions.StartDodge()) {

            return true;

        }

        if (IsAttack && _input.ConsumeSkill() && _actions.TryUseSkill()) {

            return true;

        }

        if (player.CanCancelInto("attack") && _actions.TryBufferedAttack()) {

            return true;

        }

        if (player.CanCancelInto("move") && _input.MoveInput.LengthSquared() > 0.01f) {

            _actions.ReturnToMovement();
            return true;

        }

        return false;

    }

    /// <summary>
    /// TimelineActionStateの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// 開始する行動のTimeline定義を保持する。
        /// </summary>
        private ActionTimeline? _timeline;
        /// <summary>
        /// 今回の攻撃またはスキルの相手を保持する。
        /// </summary>
        private Character? _target;
        /// <summary>
        /// Directionを明示的に指定したかを保持する。
        /// </summary>
        private bool _hasDirection;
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
        /// 今回の行動が狙う相手を保持する。
        /// </summary>
        internal Character? Target => _target!;
        /// <summary>
        /// 今回の行動で固定する移動方向を保持する。
        /// </summary>
        internal Vector3 Direction { get; private set; }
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
        /// 今回の行動が狙う相手を指定する。
        /// </summary>
        /// <param name = "value">今回の行動が狙う相手</param>
        /// <returns>このBuilder</returns>
        public Builder WithTarget(Character? value) {

            _target = value;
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
        /// <returns>検証済みのBuilder</returns>
        internal Builder Validate() {

            List<string> missing = [];
            if (_timeline is null) {

                missing.Add(nameof(Timeline));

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

            if (!_hasDirection) {

                missing.Add(nameof(Direction));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("TimelineActionState.Builder missing: " + string.Join(", ", missing));

            }

            return this;

        }

    }

}
