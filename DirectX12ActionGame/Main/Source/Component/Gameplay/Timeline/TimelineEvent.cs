namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// TimelineEventの型付きデータ。
/// </summary>
public abstract class TimelineEvent {

    /// <summary>
    /// 発火するTimeline上の秒を取得または設定する。HitEventsでは使わない。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// イベントの種類を取得または設定する。
    /// </summary>
    public string Type { get; set; } = string.Empty;
    /// <summary>
    /// 命中の完了時に実行するイベントの一覧を取得または設定する。Fairyでは最後の妖精が相手へ届いた時、Strikeでは命中した相手に対して実行する。
    /// </summary>
    public List<TimelineEvent> FinalEvents { get; set; } = [];

}
