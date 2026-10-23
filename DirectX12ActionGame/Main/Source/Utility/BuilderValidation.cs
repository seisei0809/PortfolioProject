namespace Seisei3DActionGame;

/// <summary>
/// Builderの必須項目を共通の書式で検証し、未検証の値を読んだ時の例外を統一する。
/// </summary>
internal static class BuilderValidation {

    /// <summary>
    /// 値が未指定なら不足項目の一覧へ項目名を追加する。
    /// </summary>
    /// <param name = "missing">不足項目の一覧</param>
    /// <param name = "name">項目名</param>
    /// <param name = "value">検証する値</param>
    internal static void RequireValue(List<string> missing, string name, object? value) {

        if (value is null) {

            missing.Add(name);

        }

    }
    /// <summary>
    /// 指定が無ければ不足項目の一覧へ項目名を追加する。
    /// </summary>
    /// <param name = "missing">不足項目の一覧</param>
    /// <param name = "name">項目名</param>
    /// <param name = "isSet">項目を指定したかどうか</param>
    internal static void RequireFlag(List<string> missing, string name, bool isSet) {

        if (!isSet) {

            missing.Add(name);

        }

    }
    /// <summary>
    /// 不足項目があれば、Builder名と項目名を並べて例外を投げる。
    /// </summary>
    /// <param name = "builderName">Builderの名前</param>
    /// <param name = "missing">不足項目の一覧</param>
    internal static void ThrowIfMissing(string builderName, List<string> missing) {

        if (missing.Count > 0) {

            throw new InvalidOperationException(builderName + " missing: " + string.Join(", ", missing));

        }

    }
    /// <summary>
    /// 検証済みの参照型の値を返す。未検証のまま読まれたら例外にする。
    /// </summary>
    /// <param name = "value">Builderが保持する値</param>
    /// <param name = "name">項目名</param>
    /// <returns>null以外の値</returns>
    internal static T Required<T>(T? value, string name) where T : class => value ?? throw new InvalidOperationException(name + " is read before Build validation.");
    /// <summary>
    /// 検証済みの値型の値を返す。未検証のまま読まれたら例外にする。
    /// </summary>
    /// <param name = "value">Builderが保持する値</param>
    /// <param name = "name">項目名</param>
    /// <returns>指定された値</returns>
    internal static T RequiredValue<T>(T? value, string name) where T : struct => value ?? throw new InvalidOperationException(name + " is read before Build validation.");

}
