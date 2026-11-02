using System.Collections.Immutable;
namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 構築後は変更しないイベント定義。再生の進行や発火履歴は実行部品が持つ。
/// </summary>
public abstract class TimelineEvent {

    /// <summary>
    /// 発火するTimeline上の秒を取得する。HitEventsでは使わない。
    /// </summary>
    public float Time { get; init; }
    /// <summary>
    /// イベントの種類を取得する。
    /// </summary>
    public string Type { get; init; } = string.Empty;
    /// <summary>
    /// 命中の完了時に実行するイベントの一覧を取得する。Fairyでは最後の妖精が相手へ届いた時、Strikeでは命中した相手に対して実行する。
    /// </summary>
    public ImmutableList<TimelineEvent> FinalEvents { get; init; } = [];

}
