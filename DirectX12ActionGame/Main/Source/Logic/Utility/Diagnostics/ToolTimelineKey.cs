namespace Seisei3DActionGame.Debugging;

/// <summary>
/// 時間軸に表示する行、時刻、ラベルを保持する。
/// </summary>
internal readonly record struct ToolTimelineKey(int Row, float Start, float End, string Label);
