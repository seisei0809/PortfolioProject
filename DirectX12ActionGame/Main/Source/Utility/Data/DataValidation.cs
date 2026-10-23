namespace Seisei3DActionGame.Data;

/// <summary>
/// JSONや文字列から読んだ値の必須条件を検証する。値の欠落は読み込み元の不備として扱う。
/// </summary>
internal static class DataValidation {

    /// <summary>
    /// 値が無ければInvalidDataExceptionを投げ、以降の処理で非nullとして扱えるように返す。
    /// </summary>
    /// <param name = "value">読み込んだ値</param>
    /// <param name = "message">値が無い時の説明</param>
    /// <returns>null以外の値</returns>
    internal static T Required<T>(T? value, string message) => value ?? throw new InvalidDataException(message);

    /// <summary>
    /// 値型の値が無ければInvalidDataExceptionを投げる。
    /// </summary>
    /// <param name = "value">読み込んだ値</param>
    /// <param name = "message">値が無い時の説明</param>
    /// <returns>指定された値</returns>
    internal static T RequiredValue<T>(T? value, string message) where T : struct => value ?? throw new InvalidDataException(message);

}
