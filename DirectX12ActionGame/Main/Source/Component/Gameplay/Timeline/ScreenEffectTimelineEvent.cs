namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Timelineから画面効果を再生するイベントのデータ。
/// </summary>
public sealed class ScreenEffectTimelineEvent : TimelineEvent {

    /// <summary>
    /// Screen JSONのPathを取得または設定する。
    /// </summary>
    public string Effect { get; set; } = string.Empty;
    /// <summary>
    /// 実再生尺を取得または設定する。nullならScreen JSONの基準尺。
    /// </summary>
    public float? Duration { get; set; }

    /// <summary>
    /// 種類IDを初期化する。
    /// </summary>
    public ScreenEffectTimelineEvent() {

        Type = "screen";

    }

}
