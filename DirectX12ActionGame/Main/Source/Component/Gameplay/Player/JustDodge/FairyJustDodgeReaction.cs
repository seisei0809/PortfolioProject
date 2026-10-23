using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避のFairy反応だけを担当する。
/// </summary>
internal sealed class FairyJustDodgeReaction : IJustDodgeReaction {

    /// <summary>
    /// eventsの依存を保持する。
    /// </summary>
    private readonly IReadOnlyList<TimelineEvent> _events;
    /// <summary>
    /// dispatcherの依存を保持する。
    /// </summary>
    private readonly TimelineEventDispatcher _dispatcher;

    /// <summary>
    /// この反応の依存を受け取る。
    /// </summary>
    /// <param name = "events">eventsの依存</param>
    /// <param name = "dispatcher">dispatcherの依存</param>
    internal FairyJustDodgeReaction(IReadOnlyList<TimelineEvent> events, TimelineEventDispatcher dispatcher) {

        _events = events;
        _dispatcher = dispatcher;

    }

    /// <summary>
    /// 成立通知へ反応する。
    /// </summary>
    /// <param name = "attacker">回避した相手</param>
    public void Apply(Character attacker) {

        foreach (TimelineEvent value in _events) {

            _dispatcher.Dispatch(new TimelineDispatch() { TimelineEvent = value, Target = attacker });

        }

    }

}

