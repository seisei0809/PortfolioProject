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
    /// <param name="prepare">戦闘の開始時に一度だけ、攻撃をまたいで残る物をボスへ用意する関数。不要ならnull</param>
    internal static void Register(string type, Func<BossController, BossAttackSettings, BossAttack> factory,
        Action<BossAttackSettings, string> validate, Action<BossController, BossAttackSettings>? prepare = null) =>
        s_factories.Add(type, new Entry(factory, validate, prepare));
    /// <summary>
    /// 専用のボス型で攻撃を登録する。型の不一致は生成時に通知し、攻撃中の変換を不要にする。
    /// </summary>
    /// <typeparam name="TBoss">攻撃を使えるボスの型</typeparam>
    /// <param name="type">Profileのtype</param>
    /// <param name="factory">型が確定したボスから攻撃を作る関数</param>
    /// <param name="validate">この種類の必須設定を検証する関数</param>
    /// <param name="prepare">戦闘の開始時に一度だけ、攻撃をまたいで残る物をボスへ用意する関数。不要ならnull</param>
    internal static void Register<TBoss>(string type, Func<TBoss, BossAttackSettings, BossAttack> factory,
        Action<BossAttackSettings, string> validate, Action<TBoss, BossAttackSettings>? prepare = null) where TBoss : BossController =>
        Register(type, (owner, settings) => factory(Require<TBoss>(owner, type), settings), validate,
            prepare is null ? null : (owner, settings) => prepare(Require<TBoss>(owner, type), settings));
    /// <summary>
    /// Profileに並ぶ攻撃のうち、開始時の用意を持つ種類だけを一度ずつ用意する。
    /// </summary>
    /// <param name="owner">攻撃を行うボス</param>
    /// <param name="attacks">Profileの攻撃設定</param>
    internal static void Prepare(BossController owner, IEnumerable<BossAttackSettings> attacks) {

        foreach (BossAttackSettings settings in attacks) {

            if (s_factories.TryGetValue(settings.Type, out Entry? entry)) {

                entry.Prepare?.Invoke(owner, settings);

            }

        }

    }
    /// <summary>
    /// 設定から攻撃を生成する。
    /// </summary>
    /// <param name="owner">攻撃を行うボス</param>
    /// <param name="settings">攻撃のProfile上の設定</param>
    /// <returns>独立した攻撃の実装</returns>
    internal static BossAttack Create(BossController owner,
        BossAttackSettings settings) => s_factories.TryGetValue(settings.Type, out Entry? entry) ? entry.Create(owner,
        settings) : throw new InvalidDataException("未登録のボス攻撃形式です: " + settings.Type);
    /// <summary>
    /// 登録済みの種類かを検証する。
    /// </summary>
    /// <param name="settings">Profileの攻撃設定</param>
    /// <param name="path">設定元のPath</param>
    internal static void Validate(BossAttackSettings settings, string path) {

        SettingsValidation.Text(settings.Type, path);
        if (!s_factories.TryGetValue(settings.Type, out Entry? entry)) {

            SettingsValidation.Require(false, path,
                $"未登録のボス攻撃形式です: '{settings.Type}'。指定できる値: {string.Join(", ", s_factories.Keys)}");
            return;

        }
        entry.Validate(settings, path);

    }
    /// <summary>
    /// 専用のボス型を要求する攻撃で、型が合うかを確かめて返す。
    /// </summary>
    /// <typeparam name="TBoss">攻撃を使えるボスの型</typeparam>
    /// <param name="owner">攻撃を行うボス</param>
    /// <param name="type">Profileのtype</param>
    /// <returns>型が確定したボス</returns>
    private static TBoss Require<TBoss>(BossController owner, string type) where TBoss : BossController => owner as TBoss
        ?? throw new InvalidDataException($"攻撃'{type}'には{typeof(TBoss).Name}が必要です。対象は{owner.GetType().Name}です。");

    /// <summary>
    /// typeごとの生成関数を保持する。
    /// </summary>
    private static readonly Dictionary<string, Entry> s_factories = new(StringComparer.OrdinalIgnoreCase) {

        ["timeline"] = new((owner, settings) => new TimelineBossAttack(owner, settings), (settings,
            path) => SettingsValidation.Require(settings.Leap is null && settings.FlyingSlash is null, path,
            "タイムライン攻撃に移動の設定がありません。"), null),
        ["leap"] = new((owner, settings) => new LeapBossAttack(owner, settings), (settings,
            path) => SettingsValidation.Require(settings.Leap is not null && settings.FlyingSlash is null, path, "leapの設定を指定してください。"), null),
        ["flyingSlash"] = new((owner, settings) => new FlyingSlashBossAttack(owner, settings), FlyingSlashBossAttack.Validate, null)

    };

    /// <summary>
    /// 1つの攻撃の種類の、生成・検証・開始時の用意の関数。
    /// </summary>
    /// <param name="Create">攻撃を生成する関数</param>
    /// <param name="Validate">必須設定を検証する関数</param>
    /// <param name="Prepare">戦闘の開始時の用意。不要ならnull</param>
    private sealed record Entry(Func<BossController, BossAttackSettings, BossAttack> Create, Action<BossAttackSettings, string> Validate,
        Action<BossController, BossAttackSettings>? Prepare);

}
