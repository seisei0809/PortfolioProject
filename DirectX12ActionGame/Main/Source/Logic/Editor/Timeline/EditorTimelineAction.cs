namespace Seisei3DActionGame.Editor;

/// <summary>
/// 時間軸上で行った操作。Native側が返す番号と揃える。
/// </summary>
internal enum EditorTimelineAction {
    None, Seek, Select, Move, TrimStart, TrimEnd
}
