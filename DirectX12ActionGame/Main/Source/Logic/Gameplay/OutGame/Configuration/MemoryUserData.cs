namespace Seisei3DActionGame.Application;

/// <summary>
/// 起動中のメモリだけに設定とステージ記録を持つ保存先。Editorで使い、閉じると何も残さない。
/// </summary>
internal sealed class MemoryUserData : UserDataStorage {

    /// <summary>
    /// 保存値名ごとのバイナリを保持する。
    /// </summary>
    private readonly Dictionary<string, byte[]> values = new(StringComparer.Ordinal);

    /// <summary>
    /// 保存値を読む。未保存ならnullを返す。
    /// </summary>
    /// <param name="name">保存値名</param>
    /// <returns>保存したバイナリの複製、またはnull</returns>
    internal override byte[]? Read(string name) => values.TryGetValue(name, out byte[]? value) ? (byte[])value.Clone() : null;
    /// <summary>
    /// 保存値をメモリへ書き込む。
    /// </summary>
    /// <param name="name">保存値名</param>
    /// <param name="value">型別にバイナリ化した設定または記録</param>
    internal override void Write(string name, byte[] value) => values[name] = (byte[])value.Clone();
    /// <summary>
    /// 保存値をメモリから消す。
    /// </summary>
    /// <param name="name">削除する保存値名</param>
    internal override void Delete(string name) => values.Remove(name);

}
