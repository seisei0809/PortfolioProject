namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の行動IDと実行Strategyを明示的に登録する。
/// </summary>
internal static class FairyActionRegistry {

    /// <summary>
    /// 行動の登録表を保持する。
    /// </summary>
    private static readonly Dictionary<string, IFairyAction> s_actions = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Strategyから登録表を構築する。
    /// </summary>
    static FairyActionRegistry() {

        Register(new StrikeFairyAction());
        Register(new SweepFairyAction());

    }

    /// <summary>
    /// 新しい妖精の行動を登録し、空IDと重複を拒否する。
    /// </summary>
    /// <param name = "action">登録する行動Strategy</param>
    internal static void Register(IFairyAction action) {

        SettingsValidation.Require(!string.IsNullOrWhiteSpace(action.Id) && s_actions.TryAdd(action.Id, action),
            nameof(FairyActionRegistry), "重複しないアクションIDを指定してください。");

    }
    /// <summary>
    /// 行動IDに対応するStrategyを取得する。
    /// </summary>
    /// <param name = "id">種類ID</param>
    /// <returns>登録済みStrategy</returns>
    internal static IFairyAction Get(string id) => s_actions.TryGetValue(id,
        out IFairyAction? action) ? action : throw new InvalidDataException($"未登録の妖精アクションです: {id}");

}

