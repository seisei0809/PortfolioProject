namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 構図の名前から実装を引く登録表。新しい構図は継承したクラスと登録1行で足す。
/// </summary>
internal static class ClashShotRegistry {

    /// <summary>
    /// 構図の名前ごとの実装を保持する。
    /// </summary>
    private static readonly Dictionary<string, ClashShot> s_shots = new(StringComparer.OrdinalIgnoreCase) {

        ["orbit"] = new OrbitClashShot(),
        ["contactClose"] = new ContactCloseClashShot(),
        ["bossFace"] = new OrcFaceClashShot(),
        ["playerFace"] = new PlayerFaceClashShot(),
        ["wide"] = new WideClashShot()

    };

    /// <summary>
    /// 新しい構図を登録する。
    /// </summary>
    /// <param name="name">構図の名前</param>
    /// <param name="shot">構図の実装</param>
    internal static void Register(string name, ClashShot shot) => s_shots.Add(name, shot);
    /// <summary>
    /// 名前から構図を取得する。
    /// </summary>
    /// <param name="name">構図の名前</param>
    /// <returns>構図の実装</returns>
    internal static ClashShot Get(string name) => s_shots.TryGetValue(name,
        out ClashShot? shot) ? shot : throw new InvalidDataException("未登録のせめぎ合いのカメラ構図です: " + name);
    /// <summary>
    /// 登録済みの構図を確認し、項目が必要な構図にはshotsへの設定があることを確認する。
    /// </summary>
    /// <param name="name">構図の名前</param>
    /// <param name="settings">構図ごとの設定</param>
    /// <param name="path">設定元のPath</param>
    internal static void Require(string name, Dictionary<string, CameraShotPoint> settings, string path) {

        SettingsValidation.Require(s_shots.ContainsKey(name ?? string.Empty), path,
            $"未登録のせめぎ合いのカメラ構図です: '{name}'。指定できる値: {string.Join(", ", s_shots.Keys)}");
        SettingsValidation.Require(!s_shots[name ?? string.Empty].NeedsSettings || settings.Keys.Contains(name,
            StringComparer.OrdinalIgnoreCase), path, $"構図'{name}'をshotsへ登録してください。");

    }

}
