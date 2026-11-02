namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ActionTimelineを1つ再生し、経過時間に応じたイベント発火と移動量を求める。
/// Componentへ依存しないため、所有者が止めている間（Hit Stop中）は時間を進めない。
/// </summary>
internal sealed class ActionTimelinePlayer {

    /// <summary>
    /// 再生開始からの秒数を取得する。
    /// </summary>
    public float Time { get; private set; }
    /// <summary>
    /// 最後まで再生したかを取得する。
    /// </summary>
    public bool IsFinished => Timeline is null || Time >= Timeline.Duration;

    /// <summary>
    /// 再生中のTimelineを取得する。停止中はnull。
    /// </summary>
    internal ActionTimeline? Timeline { get; private set; }

    /// <summary>
    /// 再生中のTimelineを取得する。停止中は例外にする。
    /// </summary>
    /// <returns>再生中のTimeline</returns>
    private ActionTimeline RequireTimeline() => Timeline ?? throw new InvalidOperationException("Timelineが再生されていない。");

    /// <summary>
    /// Timelineを先頭から再生し、0秒のイベントを発火する。
    /// </summary>
    /// <param name = "timeline">再生するTimeline</param>
    /// <param name = "onEvent">発火したイベントを受け取る処理</param>
    public void Start(ActionTimeline timeline, Action<TimelineEvent> onEvent) {

        Timeline = timeline ?? throw new ArgumentNullException(nameof(timeline), "参照にはnullを指定できません。");
        Time = 0.0f;
        FireEvents(-1.0f, 0.0f, onEvent);

    }
    /// <summary>
    /// 時間を進め、通過したイベントを発火する。
    /// </summary>
    /// <param name = "deltaSeconds">進める秒数</param>
    /// <param name = "onEvent">発火したイベントを受け取る処理</param>
    /// <returns>前回からの移動窓による移動距離（論理Forward方向）</returns>
    public float Advance(float deltaSeconds, Action<TimelineEvent> onEvent) {

        if (Timeline is null || deltaSeconds <= 0.0f) {

            return 0.0f;

        }

        float previous = Time;
        Time = Math.Min(Timeline.Duration, Time + deltaSeconds);
        FireEvents(previous, Time, onEvent);
        return CalculateMoveDistance(previous, Time);

    }
    /// <summary>
    /// 再生を止める。
    /// </summary>
    public void Stop() {

        Timeline = null;
        Time = 0.0f;

    }
    /// <summary>
    /// 現在秒を含む指定種類の時間窓を取得する。
    /// </summary>
    /// <param name = "type">時間窓の種類</param>
    /// <returns>見つかった時間窓。なければnull</returns>
    public TimelineWindow? Active(TimelineWindowType type) => Timeline?.FindActive(type, Time);
    /// <summary>
    /// 現在秒に指定行動への割り込みが許可されているかを判定する。
    /// </summary>
    /// <param name = "action">割り込む行動名（attack / dodge / move）</param>
    /// <returns>許可されている場合はtrue</returns>
    public bool CanCancelInto(string action) => Timeline?.CanCancelInto(action, Time) == true;
    /// <summary>
    /// 現在秒を含む移動窓を取得する。TowardTargetの判定に使う。
    /// </summary>
    /// <returns>移動窓。なければnull</returns>
    public TimelineWindow? ActiveMoveWindow() => Active(TimelineWindowType.Move);

    /// <summary>
    /// 前回秒より後、今回秒以下のイベントを発火する。
    /// </summary>
    /// <param name = "previous">前回の秒（開始時は負の値）</param>
    /// <param name = "current">今回の秒</param>
    /// <param name = "onEvent">発火したイベントを受け取る処理</param>
    private void FireEvents(float previous, float current, Action<TimelineEvent> onEvent) {

        ActionTimeline timeline = RequireTimeline();
        foreach (TimelineEvent timelineEvent in timeline.Events) {

            if (timelineEvent.Time > previous && timelineEvent.Time <= current) {

                onEvent(timelineEvent);

            }

        }

    }
    /// <summary>
    /// 前回秒から今回秒までに移動窓と重なった時間から、進む距離を求める。
    /// </summary>
    /// <param name = "previous">前回の秒</param>
    /// <param name = "current">今回の秒</param>
    /// <returns>移動距離。負の値は後退</returns>
    private float CalculateMoveDistance(float previous, float current) {

        // 移動窓の距離を窓の長さで割った等速移動として、このFrameと重なった時間分だけ進める。
        float distance = 0.0f;
        ActionTimeline timeline = RequireTimeline();
        foreach (TimelineWindow window in timeline.Windows) {

            if (window.Type != TimelineWindowType.Move) {

                continue;

            }

            float overlap = Math.Min(current, window.End) - Math.Max(previous, window.Start);
            if (overlap > 0.0f) {

                distance += window.Distance * overlap / (window.End - window.Start);

            }

        }

        return distance;

    }

}
