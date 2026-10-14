using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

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
    /// <param name = "value">この項目に指定する値</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "minimum">Minimum</param>
    /// <param name = "maximum">最大溜めとして実行するか</param>
    /// <param name = "inclusiveMinimum">InclusiveMinimum</param>
    /// <param name = "inclusiveMaximum">InclusiveMaximum</param>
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
    /// 必須の設定オブジェクトを検証する。
    /// </summary>
    /// <param name = "value">設定</param>
    /// <param name = "path">設定のPath</param>
    internal static void Part(IValidatable? value, string path) {

        Require(value is not null, path, "settings required");
        value!.Validate(path);

    }

}

