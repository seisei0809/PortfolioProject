namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキルの設定型と生成Strategyを同じType IDで登録する。
/// </summary>
internal static class SkillFactory {

    /// <summary>
    /// 型付き設定の登録表を保持する。
    /// </summary>
    private static readonly Dictionary<string, Type> s_settings = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// 生成処理の登録表を保持する。
    /// </summary>
    private static readonly Dictionary<string, Func<PlayerSkillContext, SkillSettings, PlayerSkill>> s_factories = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 登録された設定型を取得する。
    /// </summary>
    /// <param name = "type">登録表で選択する実装の識別子</param>
    /// <returns>派生設定型</returns>
    internal static Type SettingsType(string type) => s_settings.TryGetValue(type, out Type? result) ? result : throw new InvalidDataException($"Unknown skill type: {type}. Available: {string.Join(", ", s_settings.Keys)}");
    /// <summary>
    /// 登録された生成Strategyでスキルを作る。
    /// </summary>
    /// <param name = "context">Core・Asset・Input・Sceneの共有サービス</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    /// <returns>独立スキル</returns>
    internal static PlayerSkill Create(PlayerSkillContext context, SkillSettings settings) => s_factories.TryGetValue(settings.Type, out Func<PlayerSkillContext, SkillSettings, PlayerSkill>? factory) ? factory(context, settings) : throw new InvalidDataException($"Unknown skill type: {settings.Type}");
    /// <summary>
    /// スキルの設定型と生成関数を同じIDで登録する。
    /// </summary>
    /// <typeparam name = "TSettings">検証と読込に使う設定型</typeparam>
    /// <param name = "id">JSONのtype識別子</param>
    /// <param name = "factory">型付き設定から生成する関数</param>
    internal static void Register<TSettings>(string id, Func<PlayerSkillContext, TSettings, PlayerSkill> factory)
        where TSettings : SkillSettings {

        if (string.IsNullOrWhiteSpace(id) || !s_settings.TryAdd(id, typeof(TSettings))) {

            throw new InvalidOperationException($"Invalid or duplicate skill: {id}");

        }

        s_factories.Add(id, (context, settings) => factory(context, (TSettings)settings));

    }

    /// <summary>
    /// 標準のスキルを明示的に登録する。
    /// </summary>
    static SkillFactory() {

        Register<RideSkillSettings>("ride", (context, settings) => new RideSkill(context, settings));
        Register<OrbSkillSettings>("orb", (context, settings) => new OrbSkill(context, settings));
        Register<BurnSkillSettings>("burn", (context, settings) => new BurnSkill(context, settings));
        Register<BlackHoleSkillSettings>("blackHole", (context, settings) => new BlackHoleSkill(context, settings));

    }

}
