using System.Text;

namespace Seisei3DActionGame.Editor;

/// <summary>
/// 一つのJSONの保存前の内容と編集内容を保持する。
/// </summary>
internal sealed class EditorSourceDocument {

    /// <summary>
    /// 最後に保存した文字列を保持し、表示のたびのバイト列生成を避ける。
    /// </summary>
    private string savedText;
    /// <summary>
    /// 元のファイルがBOM付きかを保持する。
    /// </summary>
    private readonly bool hasBom;
    /// <summary>
    /// 最後に読んだ保存内容を保持する。
    /// </summary>
    internal byte[] Original { get; private set; }

    /// <summary>
    /// 編集中のJSONを取得または設定する。
    /// </summary>
    internal string Text { get; set; }
    /// <summary>
    /// 保存した内容と異なるかを取得する。
    /// </summary>
    internal bool IsDirty => !string.Equals(Text, savedText, StringComparison.Ordinal);

    /// <summary>
    /// UTF-8ファイルから、文字と元のバイト列を保持する。
    /// </summary>
    /// <param name="bytes">読込時の内容</param>
    internal EditorSourceDocument(byte[] bytes) {

        Original = bytes;
        hasBom = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble);
        Text = Encoding.UTF8.GetString(hasBom ? bytes.AsSpan(3) : bytes);
        savedText = Text;

    }

    /// <summary>
    /// 元のBOMの有無を維持して保存内容を作る。
    /// </summary>
    /// <returns>元のBOMを維持した保存用データ</returns>
    internal byte[] Bytes() => new UTF8Encoding(hasBom).GetPreamble().Concat(Encoding.UTF8.GetBytes(Text)).ToArray();
    /// <summary>
    /// 保存に成功した内容を確定する。
    /// </summary>
    internal void Accept() {

        Original = Bytes();
        savedText = Text;

    }

}
