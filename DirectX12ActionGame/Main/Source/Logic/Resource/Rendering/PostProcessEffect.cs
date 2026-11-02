namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Scene PostProcess Stackへ追加するMaterial PathとEnabled状態を保持する。
/// </summary>
public sealed class PostProcessEffect {

    /// <summary>
    /// Materialを取得または設定する。
    /// </summary>
    public string Material { get; set; } = string.Empty;
    /// <summary>
    /// Enabledを取得または設定する。
    /// </summary>
    public bool Enabled { get; set; } = true;

}
