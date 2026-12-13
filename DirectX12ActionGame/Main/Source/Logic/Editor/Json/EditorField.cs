namespace Seisei3DActionGame.Editor;

/// <summary>
/// 元JSON内の位置と、その数値を編集するための表示情報を保持する。
/// </summary>
internal sealed record EditorField(string Pointer, string Label, double Value, bool IsToggle, bool AllowsNegative,
    EditorJsonPropertyDefault? InitialProperty = null);
