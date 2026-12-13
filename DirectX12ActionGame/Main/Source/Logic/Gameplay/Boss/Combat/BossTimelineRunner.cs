using System.Numerics;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスのTimelineを1つ再生する。Animationの開始、イベントの発火、向き直りと踏み込みの時間窓を処理する。
/// 攻撃・咆哮・怯み・Break・せめぎあいの各Stateが共通で使う。
/// </summary>
internal sealed class BossTimelineRunner {

    /// <summary>
    /// 再生を持つボスを保持する。
    /// </summary>
    private readonly BossController _owner;
    /// <summary>
    /// Timelineの時間管理を保持する。
    /// </summary>
    private readonly ActionTimelinePlayer _player = new();
    /// <summary>
    /// このFrameの移動・旋回が終わってから発火するイベントを保持する。
    /// </summary>
    private readonly List<TimelineEvent> _pendingEvents = [];
    /// <summary>
    /// この再生で戦闘へ戻るTimeline上の時刻を保持する。
    /// </summary>
    private float _endTime;
    /// <summary>
    /// 発火したキーを受け取る処理を保持する。
    /// </summary>
    private Action<TimelineEvent>? _onEvent;
    /// <summary>
    /// 予兆の描画を範囲管理に任せるかを保持する。
    /// </summary>
    private bool _drawTelegraphs;
    /// <summary>
    /// 一度FBXに無いと分かったClip名と、その代用Clip名を保持する。以後の再生は例外を通さずに代用する。
    /// </summary>
    private readonly Dictionary<string, string> _substitutedClips = new(StringComparer.Ordinal);

    /// <summary>
    /// 再生中のTimelineの再生速度の倍率を取得する。攻撃判定の時間もこの倍率で進める。
    /// </summary>
    internal float Speed { get; private set; } = 1.0f;
    /// <summary>
    /// 再生中のTimelineを取得する。停止中はnull。
    /// </summary>
    internal ActionTimeline? Current => _player.Timeline;
    /// <summary>
    /// 武器を振っている区間か取得する。
    /// </summary>
    internal bool IsWeaponTrail => _player.Active(TimelineWindowType.WeaponTrail) is not null;
    /// <summary>
    /// 被弾で動作を中断しない時間窓の中かを取得する。
    /// </summary>
    internal bool IsSuperArmor => _player.Active(TimelineWindowType.SuperArmor) is not null;
    /// <summary>
    /// Damageを受けない時間窓の中かを取得する。
    /// </summary>
    internal bool IsInvincible => _player.Active(TimelineWindowType.Invincible) is not null;
    /// <summary>
    /// アニメーションを止めて構えを保つ溜めの時間窓の中かを取得する。
    /// </summary>
    internal bool IsHolding => _player.Active(TimelineWindowType.Hold) is not null;
    /// <summary>
    /// 再生開始からの秒数を取得する。
    /// </summary>
    internal float Time => _player.Time;

    /// <summary>
    /// 再生中のTimelineを取得する。停止中は例外にする。
    /// </summary>
    /// <returns>再生中のTimeline</returns>
    private ActionTimeline RequireCurrent() => Current ?? throw new InvalidOperationException("Timelineが再生されていない。");
    /// <summary>
    /// ボスに紐づく再生部品を作る。
    /// </summary>
    /// <param name="owner">再生を持つボス</param>
    internal BossTimelineRunner(BossController owner) {

        _owner = owner;

    }
    /// <summary>
    /// Timelineを先頭から再生し、対応するAnimationを開始する。
    /// </summary>
    /// <param name="timeline">再生するTimeline</param>
    /// <param name="speed">Timelineとアニメーションの再生速度の倍率</param>
    /// <param name="attackTailSeconds">攻撃の最後の判定後に残す秒数。未指定なら全尺</param>
    /// <param name="onEvent">キーの通知先。省略するとボスのDispatcherへ渡す</param>
    /// <param name="drawTelegraphs">攻撃の予兆を描画するか</param>
    internal void Start(ActionTimeline timeline, float speed = 1.0f, float? attackTailSeconds = null,
        Action<TimelineEvent>? onEvent = null, bool drawTelegraphs = true) {

        if (timeline.KeepFacingOnStart) {

            _owner.Motor.KeepVisibleFacing();

        }
        Speed = speed;
        _endTime = EndTime(timeline, attackTailSeconds);
        _onEvent = onEvent ?? Dispatch;
        _drawTelegraphs = drawTelegraphs;
        _owner.Areas.Begin(timeline);
        PlayClip(timeline, speed);
        _player.Start(timeline, _pendingEvents.Add);
        PublishEvents();

    }
    /// <summary>
    /// Timelineを進め、向き直りと踏み込みを行う。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    /// <returns>最後まで再生した場合はtrue</returns>
    internal bool Tick(float deltaSeconds) {

        if (_player.Timeline is null) {

            return true;

        }

        float scaled = Math.Min(deltaSeconds * Speed, Math.Max(0.0f, _endTime - _player.Time));
        if (scaled <= 0.0f) {

            return _player.IsFinished || _player.Time >= _endTime;

        }

        float previous = _player.Time;
        _pendingEvents.Clear();
        float distance = _player.Advance(scaled, _pendingEvents.Add);
        Character target = _owner.Target;
        ActionTimeline timeline = RequireCurrent();
        TimelineWindow? face = timeline.Windows.FirstOrDefault(window => window.Type == TimelineWindowType.FaceTarget && window.Start < _player.Time && window.End > previous);
        if (face is not null) {

            float overlap = Math.Min(face.End, _player.Time) - Math.Max(face.Start, previous);
            _owner.Motor.Face(target.Position - _owner.Position, face.TurnSpeed * overlap);

        }

        // 踏み込みはTargetの手前StopDistanceで止め、Playerにめり込まないようにする。
        TimelineWindow? move = timeline.Windows.FirstOrDefault(window => window.Type == TimelineWindowType.Move && window.Start < _player.Time && window.End > previous);
        if (distance != 0.0f && move is not null) {

            if (move.TowardTarget) {

                Vector3 toTarget = GameMath.Flat(target.Position - _owner.Position);
                distance = MathF.Min(distance, MathF.Max(0.0f, toTarget.Length() - move.StopDistance));

            }

            _owner.Motor.MoveHorizontal(_owner.Locomotion.ConstrainMotion(_owner, _owner.Forward * distance));

        }

        // 最初のAnimationが先に終わる行動は、指定時刻で続きのループへ切り替え、最後の姿勢で止めない。
        if (timeline.ThenAnimation.Length > 0 && previous < timeline.ThenAnimationTime && _player.Time >= timeline.ThenAnimationTime) {

            _owner.Animator.Play(new AnimationPlayback() { Clip = timeline.ThenAnimation, Restart = true, Loop = true, Speed = Speed });

        }

        // 予兆・判定・演出はすべて今回の踏み込みと旋回後の姿勢から発生させる。
        PublishEvents();

        return _player.IsFinished || _player.Time >= _endTime;

    }
    /// <summary>
    /// 再生を止める。
    /// </summary>
    internal void Stop() {

        _player.Stop();
        _pendingEvents.Clear();
        _onEvent = null;
        _owner.Areas.Clear();

    }
    /// <summary>
    /// 命中の持続・踏み込み・後続イベントを残し、攻撃後の戻りだけを段階の指定で短縮する。
    /// </summary>
    /// <param name="timeline">再生するTimeline</param>
    /// <param name="tail">最後の判定後の秒数。未指定なら短縮しない</param>
    /// <returns>再生を終えるTimeline上の時刻</returns>
    internal static float EndTime(ActionTimeline timeline, float? tail) {

        StrikeTimelineEvent[] strikes = timeline.Events.OfType<StrikeTimelineEvent>().ToArray();
        if (tail is null || strikes.Length == 0) {

            return timeline.Duration;

        }

        float lastHit = strikes.Max(strike => strike.Time + strike.Duration);
        // 攻撃判定の寿命、踏み込み、後から出るイベントより前には短縮しない。
        float lastEvent = timeline.Events.Select(timelineEvent => timelineEvent.Time).DefaultIfEmpty(0.0f).Max();
        float lastMove = timeline.Windows.Where(window => window.Type == TimelineWindowType.Move).Select(window => window.End).DefaultIfEmpty(0.0f).Max();
        return Math.Min(timeline.Duration, Math.Max(lastHit + tail.Value, Math.Max(lastEvent, lastMove)));

    }

    /// <summary>
    /// Timelineのアニメーションを再生する。FBXにまだ無いClipは、Profileの代用Clipに置き換える。
    /// </summary>
    /// <param name="timeline">再生するTimeline</param>
    /// <param name="speed">再生速度の倍率</param>
    private void PlayClip(ActionTimeline timeline, float speed) {

        // 代用済みのClipは、最初から代用Clipを再生する。
        if (_substitutedClips.TryGetValue(timeline.Animation, out string? known)) {

            PlayAnimation(known, timeline, speed);
            return;

        }

        // FBXに無いClipは、初回の再生でだけ例外を受け、代用表に登録する。
        try {

            PlayAnimation(timeline.Animation, timeline, speed);

        }
        catch (CoreException) when (_owner.Profile.Model.ClipFallbacks.TryGetValue(timeline.Animation, out string? substitute)) {

            _substitutedClips[timeline.Animation] = substitute;
            PlayAnimation(substitute, timeline, speed);

        }

    }
    /// <summary>
    /// 指定したClipをTimelineの設定どおりに再生する。
    /// </summary>
    /// <param name="clip">再生するClip名</param>
    /// <param name="timeline">再生ループと速度の元になるTimeline</param>
    /// <param name="speed">再生速度の倍率</param>
    private void PlayAnimation(string clip, ActionTimeline timeline, float speed) {

        AnimationPlayback playback = new() { Clip = clip, Restart = true, Loop = timeline.AnimationLoop, Speed = timeline.AnimationSpeed * speed };
        // Clipの途中から使う技は、指定の秒数から再生する。
        if (timeline.AnimationStart > 0.0f) {

            _owner.Animator.PlayFrom(playback, timeline.AnimationStart);
            return;

        }
        _owner.Animator.Play(playback);

    }
    /// <summary>
    /// 発火したイベントをボスのDispatcherへ渡す。
    /// </summary>
    /// <param name="timelineEvent">発火したイベント</param>
    internal void Dispatch(TimelineEvent timelineEvent) => _owner.Dispatcher.Dispatch(new TimelineDispatch() { TimelineEvent = timelineEvent,
        Target = _owner.Target, PlaybackSpeed = Speed });

    /// <summary>
    /// 判定の起点を確定してから、その時刻を通過したキーを通知する。
    /// </summary>
    private void PublishEvents() {

        _owner.Areas.Tick(_player.Time, _drawTelegraphs);
        foreach (TimelineEvent timelineEvent in _pendingEvents) {

            _onEvent?.Invoke(timelineEvent);

        }
        _pendingEvents.Clear();

    }

}
