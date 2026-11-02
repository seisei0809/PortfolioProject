namespace Seisei3DActionGame.Application;

/// <summary>
/// 属性選択の選択反応とフェードの設定。静的な配置はSceneに保持する。
/// </summary>
internal sealed class ElementPanelLayout {

    /// <summary>
    /// 選択中に文字を右へずらす量（px）を取得または設定する。
    /// </summary>
    public float RowIndent { get; set; }
    /// <summary>
    /// 選択中の行の属性色のひし形の大きさ（px）を取得または設定する。
    /// </summary>
    public float DotSelectedSize { get; set; }
    /// <summary>
    /// 選択されていない行のひし形の不透明度を取得または設定する。
    /// </summary>
    public float UnselectedAlpha { get; set; }
    /// <summary>
    /// 属性名の下の属性色の線の不透明度を取得または設定する。
    /// </summary>
    public float UnderlineAlpha { get; set; }
    /// <summary>
    /// 切り替え時に属性名と線が現れる秒数を取得または設定する。
    /// </summary>
    public float RevealSeconds { get; set; }
    /// <summary>
    /// 現れる時に下から上へ動かす量（px）を取得または設定する。
    /// </summary>
    public float RevealRise { get; set; }

}
