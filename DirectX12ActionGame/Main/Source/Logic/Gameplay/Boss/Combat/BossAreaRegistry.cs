namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 判定形へ割り当てる範囲表示の生成担当を登録する。
/// </summary>
internal static class BossAreaRegistry {

    /// <summary>
    /// 表示typeごとの短い生成関数を保持する。
    /// </summary>
    private static readonly Dictionary<string, Func<BossController, StrikeTimelineEvent, BossAreaStyle, BossAreaVisual>> s_factories = new(StringComparer.OrdinalIgnoreCase) {

        ["circle"] = (owner, strike, style) => new CircleAreaVisual(owner, strike, style),
        ["fan"] = (owner, strike, style) => new FanAreaVisual(owner, strike, style),
        ["line"] = (owner, strike, style) => new LineAreaVisual(owner, strike, style),
        ["ring"] = (owner, strike, style) => new RingAreaVisual(owner, strike, style),
        ["zone"] = (owner, strike, style) => new ZoneAreaVisual(owner, strike, style)

    };

    /// <summary>
    /// 指定した表示typeが登録されているかを返す。
    /// </summary>
    /// <param name="type">表示担当のid</param>
    /// <returns>登録済みならtrue</returns>
    internal static bool Contains(string type) => !string.IsNullOrWhiteSpace(type) && s_factories.ContainsKey(type);
    /// <summary>
    /// 新しい表示担当を明示的に登録する。
    /// </summary>
    /// <param name="type">表示担当のid</param>
    /// <param name="create">種類ごとの生成関数</param>
    internal static void Register(string type,
        Func<BossController, StrikeTimelineEvent, BossAreaStyle, BossAreaVisual> create) => s_factories.Add(type, create);
    /// <summary>
    /// 登録済み担当へ、1つの範囲の表示生成を依頼する。
    /// </summary>
    /// <param name="owner">表示を所有するボス</param>
    /// <param name="strike">唯一の判定形の設定</param>
    /// <param name="style">種類とEffect参照</param>
    /// <returns>独立して解除できる範囲表示</returns>
    internal static BossAreaVisual Create(BossController owner, StrikeTimelineEvent strike,
        BossAreaStyle style) => s_factories.TryGetValue(style.Type, out var create) ? create(owner, strike,
        style) : throw new InvalidDataException("未登録の範囲表示形式です: " + style.Type);

}
