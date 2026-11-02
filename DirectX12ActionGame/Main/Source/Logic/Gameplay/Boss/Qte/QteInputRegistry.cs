namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいの入力方式のtypeから実装を生成する登録表。新しい入力方式は継承したクラスと登録1行で足す。
/// </summary>
internal static class QteInputRegistry {

    /// <summary>
    /// 設定から入力を生成する。
    /// </summary>
    /// <param name="qte">QTEの入力の設定</param>
    /// <returns>入力の実装</returns>
    internal static QteInput Create(IQteInputSettings qte) => s_inputs.TryGetValue(qte.InputType,
        out Func<IQteInputSettings, QteInput>? create) ? create(qte) : throw new InvalidDataException("未登録のQTE入力形式です: " + qte.InputType);
    /// <summary>
    /// 入力の種類が登録されているかを検証する。
    /// </summary>
    /// <param name="qte">QTEの入力の設定</param>
    /// <param name="path">設定元のPath</param>
    internal static void Validate(IQteInputSettings qte,
        string path) => SettingsValidation.Require(s_inputs.ContainsKey(qte.InputType ?? string.Empty), path,
        $"未登録のQTE入力形式です: '{qte.InputType}'。指定できる値: {string.Join(", ", s_inputs.Keys)}");

    /// <summary>
    /// typeごとの生成関数を保持する。
    /// </summary>
    private static readonly Dictionary<string, Func<IQteInputSettings, QteInput>> s_inputs = new(StringComparer.OrdinalIgnoreCase) {

        ["mash"] = qte => new MashQteInput(qte)

    };

}
