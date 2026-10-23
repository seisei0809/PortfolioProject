using Seisei3DActionGame.Data;

namespace Seisei3DActionGame;

/// <summary>
/// 個々の設定値の範囲と必須参照を検証する。
/// </summary>
internal static class SettingsValidation {

    /// <summary>
    /// 条件を満たさなければ値のPathと必要条件を通知する。
    /// </summary>
    /// <param name = "condition">検証結果</param>
    /// <param name = "path">値のPath</param>
    /// <param name = "requirement">必要条件</param>
    internal static void Require(bool condition, string path, string requirement) {

        if (!condition) {

            throw new InvalidDataException($"{path}: {requirement}");

        }

    }
    /// <summary>
    /// 数値が有限で、指定した上限・下限を満たすことを検証する。
    /// </summary>
    /// <param name = "value">検証する数値</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "minimum">許容する下限</param>
    /// <param name = "maximum">許容する上限</param>
    /// <param name = "inclusiveMinimum">下限の値を含めるかどうか</param>
    /// <param name = "inclusiveMaximum">上限の値を含めるかどうか</param>
    internal static void Number(float value, string path, float minimum = 0, float maximum = float.PositiveInfinity, bool inclusiveMinimum = true, bool inclusiveMaximum = true) {

        Require(float.IsFinite(value) && (inclusiveMinimum ? value >= minimum : value > minimum) && (inclusiveMaximum ? value <= maximum : value < maximum), path, $"finite number {(inclusiveMinimum ? ">=" : ">")} {minimum} and {(inclusiveMaximum ? "<=" : "<")} {maximum} required");

    }
    /// <summary>
    /// 必須文字列を検証する。
    /// </summary>
    /// <param name = "value">文字列</param>
    /// <param name = "path">値のPath</param>
    internal static void Text(string? value, string path) => Require(!string.IsNullOrWhiteSpace(value), path, "non-empty text required");
    /// <summary>
    /// 値が存在することを検証し、以降の処理で非nullとして扱えるようにする。
    /// </summary>
    /// <param name = "value">検証する参照</param>
    /// <param name = "path">値のPath</param>
    /// <param name = "requirement">必要条件</param>
    internal static void NotNull<T>([System.Diagnostics.CodeAnalysis.NotNull] T? value, string path, string requirement) where T : class {

        if (value is null) {

            throw new InvalidDataException($"{path}: {requirement}");

        }

    }
    /// <summary>
    /// 数値が有限であることを検証する。
    /// </summary>
    /// <param name = "value">検証する数値</param>
    /// <param name = "path">値のPath</param>
    internal static void Finite(float value, string path) => Require(float.IsFinite(value), path, "finite number required");
    /// <summary>
    /// 必須の設定オブジェクトを検証する。
    /// </summary>
    /// <param name = "value">設定</param>
    /// <param name = "path">設定のPath</param>
    internal static void Part(IValidatable? value, string path) {

        NotNull(value, path, "settings required");
        value.Validate(path);

    }

}

