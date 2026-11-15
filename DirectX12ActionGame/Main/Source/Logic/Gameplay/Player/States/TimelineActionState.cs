using Seisei3DActionGame.Rendering;
using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 開始・Timeline更新・移動・取消の共通手順を持つ行動State。
/// </summary>
internal abstract class TimelineActionState : PlayerState {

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
    /// 再生する不変のTimelineを保持する。
    /// </summary>
    protected readonly ActionTimeline _timelineDefinition;
    /// <summary>
    /// 開始時の攻撃対象を保持する。
    /// </summary>
    protected readonly Character? _target;
    /// <summary>
    /// 開始時の移動方向を保持する。
    /// </summary>
    protected readonly Vector3 _direction;
    /// <summary>
    /// 現在の再生倍率を保持する。基準値と一時的な補正は派生Stateが解決する。
    /// </summary>
    protected float _rate;
    /// <summary>
    /// 行動開始時に実際の床へ接地していたかを保持する。空中回避には崖止めを適用しない。
    /// </summary>
    private bool _startedOnGround;

    /// <summary>
    /// 溜めの保持中などに、Animationの速度を時間倍率へ合わせないかを取得する。
    /// </summary>
    protected virtual bool AnimationSpeedFrozen => false;
    /// <summary>
    /// 空中足場の上でもTimelineの水平移動を適用するかを取得する。
    /// </summary>
    protected virtual bool AllowsPlatformMovement => false;

    /// <summary>
    /// 次の通常攻撃や回避へ、コンボと空中足場を引き継ぐ行動であることを取得する。
    /// </summary>
    internal override bool CarriesComboState => true;

    /// <summary>
    /// 検証済みの依存と開始値を、このTimelineActionStateへ固定する。
    /// </summary>
    /// <param name = "dependencies">Builderが検証して渡す依存と開始値</param>
    protected TimelineActionState(TimelineActionDependencies dependencies) : base(dependencies.Presentation) {

        _animation = dependencies.Animation;
        _timelinePlayer = dependencies.TimelinePlayer;
        _motion = dependencies.Motion;
        _actions = dependencies.Actions;
        _events = dependencies.Events;
        _input = dependencies.Input;
        _timelineDefinition = dependencies.Timeline;
        _target = dependencies.Target;
        _direction = dependencies.Direction;

    }

    /// <summary>
    /// 向き・再生倍率・行動固有の開始処理からTimelineを始める。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Enter(PlayerStateLifetime owner) {

        _startedOnGround = _motion.Motor.IsGrounded;
        _rate = PlaybackRate(owner);
        FaceOnEnter(owner);
        _animation.Play(new AnimationPlayback() { Clip = _timelineDefinition.Animation, Loop = false, Restart = true,
            Speed = _timelineDefinition.AnimationSpeed * _rate });
        BeginAction(owner);
        _timelinePlayer.Start(_timelineDefinition, e => Dispatch(owner, e));

    }
    /// <summary>
    /// 共通の時間窓を進め、行動固有の前後処理を挟む。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public override void Tick(PlayerStateLifetime owner, float deltaSeconds) {

        if (deltaSeconds <= 0.0f) {

            return;

        }

        // 補正の終了をTimelineとAnimationの同じFrameへ反映し、強攻撃の溜め保持は解除しない。
        float rate = PlaybackRate(owner);
        if (rate != _rate) {

            _rate = rate;
            if (!AnimationSpeedFrozen) {

                _animation.SetSpeed(_timelineDefinition.AnimationSpeed * _rate);

            }

        }

        float actionDelta = deltaSeconds;
        deltaSeconds *= _rate;
        TimelineFrame frame = BeforeAdvance(owner, actionDelta, ref deltaSeconds);
        if (frame == TimelineFrame.Stop) {

            return;

        }

        ActionTimelinePlayer player = _timelinePlayer;
        float previousTime = player.Time;
        float moveDistance = player.Advance(deltaSeconds, e => Dispatch(owner, e));
        ApplyMove(owner, player.ActiveMoveWindow(), moveDistance);
        if (AllowsPlatformMovement && _motion.Motor.SuspendGravity) {

            // 空中では回避の移動窓が終わってもブレーキを掛けず、落下へ滑らかに引き継ぐ。
            float lastMoveEnd = _timelineDefinition.Windows.Where(window => window.Type == TimelineWindowType.Move).Select(window => window.End).DefaultIfEmpty(_timelineDefinition.Duration).Max();
            float coastSeconds = MathF.Max(0.0f, player.Time - MathF.Max(previousTime, lastMoveEnd)) / _rate;
            _motion.Motor.MoveHorizontal(_motion.HorizontalVelocity * coastSeconds);

        }
        TimelineWindow? face = player.Active(TimelineWindowType.FaceTarget);
        if (face is not null && _target is not null) {

            _motion.Motor.Face(_target.Position - _motion.Position, face.TurnSpeed * deltaSeconds);

        }

        if (AfterAdvance(owner, frame == TimelineFrame.AdvanceToHold) || TryCancel(owner)) {

            return;

        }

        if (player.IsFinished) {

            _actions.ReturnToMovement();

        }

    }
    /// <summary>
    /// 共通のTimelineを終了する。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public override void Exit(PlayerStateLifetime owner) => _timelinePlayer.Stop();

    /// <summary>
    /// 開始時の倍率を決める。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <returns>再生倍率</returns>
    protected virtual float PlaybackRate(PlayerStateLifetime owner) => 1.0f;
    /// <summary>
    /// 開始時の向きを決める。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    protected virtual void FaceOnEnter(PlayerStateLifetime owner) {

    }
    /// <summary>
    /// 行動固有の開始処理を行う。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    protected virtual void BeginAction(PlayerStateLifetime owner) {

        if (AllowsPlatformMovement) {

            TimelineWindow? move = _timelineDefinition.Windows.LastOrDefault(window => window.Type == TimelineWindowType.Move && window.End > window.Start);
            if (move is not null) {

                _motion.HorizontalVelocity = _direction * (move.Distance / (move.End - move.Start)) * _rate;

            }

        }

    }
    /// <summary>
    /// 進行前の行動固有処理を行い、このFrameの時間窓の進め方を決める。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "actionDelta">Hit Stopと時間倍率を適用した行動の秒数</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    /// <returns>このFrameの時間窓の進め方</returns>
    protected virtual TimelineFrame BeforeAdvance(PlayerStateLifetime owner, float actionDelta,
        ref float deltaSeconds) => TimelineFrame.Advance;
    /// <summary>
    /// 進行後の行動固有処理を行う。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "reachedHold">このFrameの進行で構えの保持へ入ったか</param>
    /// <returns>このFrameの残りを停止するか</returns>
    protected virtual bool AfterAdvance(PlayerStateLifetime owner, bool reachedHold) => false;
    /// <summary>
    /// 発火したイベントを実行する。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "timelineEvent">実行する時刻付きイベント定義</param>
    protected virtual void Dispatch(PlayerStateLifetime owner,
        TimelineEvent timelineEvent) => _events.Dispatch(new TimelineDispatch() { TimelineEvent = timelineEvent, Target = _target });
    /// <summary>
    /// 移動窓の距離を適用する。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "window">Timelineで有効な攻撃判定窓</param>
    /// <param name = "distance">配置または距離判定に使う長さ</param>
    protected void ApplyMove(PlayerStateLifetime owner, TimelineWindow? window, float distance) {

        if ((_motion.Motor.SuspendGravity && !AllowsPlatformMovement) || MathF.Abs(distance) <= float.Epsilon) {

            return;

        }

        Vector3 direction = MovesAlongFacing ? _motion.Forward : _direction;
        if (window is { TowardTarget: true } && _target is not null && distance > 0.0f) {

            Vector3 toTarget = GameMath.Flat(_target.Position - _motion.Position);
            float remaining = toTarget.Length() - window.StopDistance;
            if (remaining <= 0.0f) {

                return;

            }

            direction = toTarget / toTarget.Length();
            distance = MathF.Min(distance, remaining);

        }

        if (_startedOnGround && _timelineDefinition.GroundEdgeMargin > 0) {

            _motion.Motor.MoveHorizontalOnGround(direction * distance, _timelineDefinition.GroundEdgeMargin);

        }
        else {

            _motion.Motor.MoveHorizontal(direction * distance);

        }

    }

    /// <summary>
    /// 共通の取消窓を処理する。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <returns>状態を切り替えたか</returns>
    private bool TryCancel(PlayerStateLifetime owner) {

        ActionTimelinePlayer player = _timelinePlayer;
        if (_actions.TryStartBufferedAction(PlayerActionChoices.Timeline(player, AllowsSkillCancel))) {

            return true;

        }

        if (player.CanCancelInto(PlayerKeys.Cancel.Move) && _input.MoveInput.LengthSquared() > PlayerThresholds.MoveIntentSquared) {

            _actions.ReturnToMovement();
            return true;

        }

        return false;

    }

    /// <summary>
    /// Tick内で、行動固有の処理が時間窓の進め方を伝える。
    /// </summary>
    protected enum TimelineFrame {

        /// <summary>
        /// 通常どおり時間窓を進める。
        /// </summary>
        Advance,
        /// <summary>
        /// 時間窓を進めた後に構えの保持へ入る。
        /// </summary>
        AdvanceToHold,
        /// <summary>
        /// このFrameの時間窓と取消処理を行わない。
        /// </summary>
        Stop

    }

}

/// <summary>
/// Timeline行動の共通の依存と開始値をまとめ、Builderから派生Stateへ一度に渡す。名前付きの初期化子で指定する。
/// </summary>
internal sealed record TimelineActionDependencies {

    /// <summary>
    /// 再生するTimelineを取得または設定する。
    /// </summary>
    internal required ActionTimeline Timeline { get; init; }
    /// <summary>
    /// 開始時の攻撃対象を取得または設定する。対象がない行動はnull。
    /// </summary>
    internal required Character? Target { get; init; }
    /// <summary>
    /// 開始時に固定する移動方向を取得または設定する。
    /// </summary>
    internal required Vector3 Direction { get; init; }
    /// <summary>
    /// Clipを再生するAnimation契約を取得または設定する。
    /// </summary>
    internal required PlayerAnimator Animation { get; init; }
    /// <summary>
    /// 時刻と有効窓を管理する再生口を取得または設定する。
    /// </summary>
    internal required ActionTimelinePlayer TimelinePlayer { get; init; }
    /// <summary>
    /// 位置・向き・速度を扱う移動契約を取得または設定する。
    /// </summary>
    internal required PlayerMotion Motion { get; init; }
    /// <summary>
    /// 入力を状態遷移へ変換する行動契約を取得または設定する。
    /// </summary>
    internal required PlayerActionCoordinator Actions { get; init; }
    /// <summary>
    /// Timelineイベントを登録Handlerへ配信する実行口を取得または設定する。
    /// </summary>
    internal required TimelineEventDispatcher Events { get; init; }
    /// <summary>
    /// 移動意図と先行入力を読み取る契約を取得または設定する。
    /// </summary>
    internal required PlayerInputReader Input { get; init; }
    /// <summary>
    /// Profileで定義した表示名・表情・優先度を取得または設定する。
    /// </summary>
    internal required PlayerStatePresentation Presentation { get; init; }

}
