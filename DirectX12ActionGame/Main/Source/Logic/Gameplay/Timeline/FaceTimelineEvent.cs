namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 行動中に表情を切り替えるイベントのデータ。
/// </summary>
public sealed class FaceTimelineEvent : TimelineEvent {

    /// <summary>
    /// 表情名を取得する。
    /// </summary>
    public string Expression { get; init; } = string.Empty;
    /// <summary>
    /// 種類IDを初期化する。
    /// </summary>
    public FaceTimelineEvent() {

        Type = "face";

    }

}
