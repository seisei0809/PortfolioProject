namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいの入力方式のtypeから実装を生成する登録表。新しい入力方式は継承したクラスと登録1行で足す。
/// </summary>
internal static class QteInputRegistry {

    /// <summary>
    /// 設定から入力を生成する。
    /// </summary>
    /// <param name="qte">せめぎあいの設定</param>
    /// <returns>入力の実装</returns>
    internal static QteInput Create(BossQteSettings qte) => s_inputs.TryGetValue(qte.InputType, out Func<BossQteSettings, QteInput>? create) ? create(qte) : throw new InvalidDataException("Unknown QTE input type: " + qte.InputType);
    /// <summary>
    /// 入力の種類が登録されているかを検証する。
    /// </summary>
    /// <param name="qte">せめぎあいの設定</param>
    /// <param name="path">設定元のPath</param>
    internal static void Validate(BossQteSettings qte, string path) => SettingsValidation.Require(s_inputs.ContainsKey(qte.InputType ?? string.Empty), path, $"unknown QTE input type '{qte.InputType}'. Available: {string.Join(", ", s_inputs.Keys)}");

    /// <summary>
    /// typeごとの生成関数を保持する。
    /// </summary>
    private static readonly Dictionary<string, Func<BossQteSettings, QteInput>> s_inputs = new(StringComparer.OrdinalIgnoreCase) {

        ["mash"] = qte => new MashQteInput(qte)

    };

}
