namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Timelineの指定時刻に一度だけ鳴らす音を保持する。
/// </summary>
public sealed class SoundTimelineEvent : TimelineEvent {

    /// <summary>
    /// 音の登録名を取得する。
    /// </summary>
    public string Cue { get; init; } = string.Empty;

}
