using System.Text.Json;

namespace Seisei3DActionGame.Editor;

/// <summary>
/// 配列の時刻の読み方、行とキーのラベル、許可する操作を利用側から受け取る。
/// </summary>
internal sealed record EditorTimelineTrack(
    string ArrayName,
    Func<JsonElement, (string Row, string Label)> Describe,
    string StartField = "time",
    string? EndField = null,
    bool EndIsDuration = false,
    bool Ordered = false,
    bool CanChangeCount = true);
