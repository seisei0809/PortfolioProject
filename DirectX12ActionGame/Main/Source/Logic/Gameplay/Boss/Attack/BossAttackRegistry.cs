namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Profileの攻撃のtypeから、攻撃の実装を生成する登録表。独自の動きを持つ攻撃は、継承したクラスと登録1行で足す。
/// </summary>
internal static class BossAttackRegistry {

    /// <summary>
    /// 新しい攻撃の実装を登録する。
    /// </summary>
    /// <param name="type">Profileのtype</param>
    /// <param name="factory">攻撃を生成する関数</param>
    /// <param name="validate">この種類の必須設定を検証する関数</param>
    internal static void Register(string type, Func<BossController, BossAttackSettings, BossAttack> factory,
        Action<BossAttackSettings, string> validate) => s_factories.Add(type, (factory, validate));
    /// <summary>
    /// 設定から攻撃を生成する。
    /// </summary>
    /// <param name="owner">攻撃を行うボス</param>
    /// <param name="settings">攻撃のProfile上の設定</param>
    /// <returns>独立した攻撃の実装</returns>
    internal static BossAttack Create(BossController owner,
        BossAttackSettings settings) => s_factories.TryGetValue(settings.Type, out var entry) ? entry.Create(owner,
        settings) : throw new InvalidDataException("未登録のボス攻撃形式です: " + settings.Type);
    /// <summary>
    /// 登録済みの種類かを検証する。
    /// </summary>
    /// <param name="settings">Profileの攻撃設定</param>
    /// <param name="path">設定元のPath</param>
    internal static void Validate(BossAttackSettings settings, string path) {

        SettingsValidation.Text(settings.Type, path);
        SettingsValidation.Require(s_factories.TryGetValue(settings.Type, out var entry), path,
            $"未登録のボス攻撃形式です: '{settings.Type}'。指定できる値: {string.Join(", ", s_factories.Keys)}");
        entry.Validate(settings, path);

    }

    /// <summary>
    /// typeごとの生成関数を保持する。
    /// </summary>
    private static readonly Dictionary<string, (Func<BossController, BossAttackSettings, BossAttack> Create, Action<BossAttackSettings, string> Validate)> s_factories = new(StringComparer.OrdinalIgnoreCase) {

        ["timeline"] = ((owner, settings) => new TimelineBossAttack(owner, settings), (settings,
            path) => SettingsValidation.Require(settings.Leap is null && settings.FlyingSlash is null, path,
            "タイムライン攻撃に移動の設定がありません。")),
        ["leap"] = ((owner, settings) => new LeapBossAttack(owner, settings), (settings,
            path) => SettingsValidation.Require(settings.Leap is not null && settings.FlyingSlash is null, path, "leapの設定を指定してください。")),
        ["flyingSlash"] = ((owner, settings) => new FlyingSlashBossAttack(owner, settings), FlyingSlashBossAttack.Validate)

    };

}
