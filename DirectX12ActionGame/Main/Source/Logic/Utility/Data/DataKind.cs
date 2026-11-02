namespace Seisei3DActionGame.Data;

/// <summary>
/// DataNodeが表す値の種類。
/// </summary>
public enum DataKind {

    /// <summary>
    /// 値がない、またはnull。
    /// </summary>
    Null,
    /// <summary>
    /// 名前つきの値を持つObject。
    /// </summary>
    Object,
    /// <summary>
    /// 順序つきの値を持つ配列。
    /// </summary>
    Array,
    /// <summary>
    /// 文字列。
    /// </summary>
    String,
    /// <summary>
    /// 数値。
    /// </summary>
    Number,
    /// <summary>
    /// 真偽値。
    /// </summary>
    Boolean

}
