namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Timelineの指定時刻に一度だけ鳴らす音を保持する。
/// </summary>
public sealed class SoundTimelineEvent : TimelineEvent {

    /// <summary>
    /// 音の登録名を取得する。
    /// </summary>
    public string Cue { get; init; } = string.Empty;
    /// <summary>
    /// 再生を維持する行動秒数を取得する。0なら素材を一度だけ最後まで再生する。
    /// </summary>
    public float Duration { get; init; }


}
