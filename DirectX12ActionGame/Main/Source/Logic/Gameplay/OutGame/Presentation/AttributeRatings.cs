using System.Numerics;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 選択画面の相対ランクと、指定されたランク色を提供する。
/// </summary>
internal static class AttributeRatings {

    /// <summary>
    /// CからSの表示順を保持する。
    /// </summary>
    private static readonly string[] Grades = ["C", "B", "A", "S"];
    /// <summary>
    /// ランクごとの文字色を保持する。
    /// </summary>
    private static readonly Dictionary<string, Vector4> Colors = new() { ["C"] = new(0, 1, 0, 1), ["B"] = new(1, 0, 0,
        1), ["A"] = new(1, 1, 0, 1), ["S"] = new(0, 0.5f, 1, 1) };

    /// <summary>
    /// 同値を同じ段へまとめ、現在の設定値の大小をCからSへ割り当てる。
    /// </summary>
    /// <param name="value">表示する属性の設定値</param>
    /// <param name="values">全属性の同じ項目の設定値</param>
    /// <returns>最小がC、最大がSの相対ランク</returns>
    internal static string Relative(float value, IEnumerable<float> values) {

        float[] ordered = values.Distinct().Order().ToArray();
        int index = Array.IndexOf(ordered, value);
        int grade = ordered.Length < 2 ? 2 : (int)MathF.Round(index * 3.0f / (ordered.Length - 1));
        return Grades[Math.Clamp(grade, 0, 3)];

    }
    /// <summary>
    /// 指定されたランクの表示色を取得する。
    /// </summary>
    /// <param name="grade">C、B、A、Sのいずれか</param>
    /// <returns>ランクの色</returns>
    internal static Vector4 Color(string grade) => Colors.TryGetValue(grade,
        out Vector4 color) ? color : throw new InvalidDataException("未定義の評価ランクです: " + grade);

}
