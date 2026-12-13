namespace Seisei3DActionGame.Editor;

/// <summary>
/// 元の配列内のキーと、時間軸に表示する区間を保持する。
/// </summary>
internal sealed record EditorTimelineKey(
    EditorTimelineTrack Track, int Index, string Label, int Row, float Start, float End) {

    /// <summary>
    /// 元JSON内のキーの位置を取得する。
    /// </summary>
    internal string Pointer => $"/{EditorJsonDocument.Escape(Track.ArrayName)}/{Index}";

}
