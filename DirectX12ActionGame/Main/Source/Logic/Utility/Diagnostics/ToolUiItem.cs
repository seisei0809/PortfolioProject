namespace Seisei3DActionGame.Debugging;
/// <summary>
/// 汎用ImGuiパネルへ渡す表示値と、今回の入力結果を保持する。
/// </summary>
public sealed class ToolUiItem {

    /// <summary>
    /// 項目の表示方法を取得する。
    /// </summary>
    public ToolUiKind Kind { get; init; }
    /// <summary>
    /// 表示名を取得する。
    /// </summary>
    public string Label { get; init; } = string.Empty;
    /// <summary>
    /// 選択肢を取得する。
    /// </summary>
    public string[] Choices { get; init; } = [];
    /// <summary>
    /// 数値または選択番号を取得または設定する。
    /// </summary>
    public double Value { get; set; }
    /// <summary>
    /// 数値入力またはドラッグの増減幅を取得する。
    /// </summary>
    public double Step { get; init; } = 0.1;
    /// <summary>
    /// 操作可能かを取得する。
    /// </summary>
    public bool Enabled { get; init; } = true;
    /// <summary>
    /// 今回の描画で操作されたかを取得または設定する。
    /// </summary>
    public bool Changed { get; set; }

}
