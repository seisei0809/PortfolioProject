namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Profileのtypeから敵の行動Strategyを生成する登録表。
/// </summary>
internal static class AttackPatternRegistry {

    /// <summary>
    /// typeごとの生成関数を保持する。
    /// </summary>
    private static readonly Dictionary<string, Func<TrainingEnemyController, IAttackPattern>> s_factories = new(StringComparer.OrdinalIgnoreCase) {

        ["meleeChase"] = owner => new MeleeChasePattern(owner)

    };

    /// <summary>
    /// 新しい敵の行動方針を登録する。
    /// </summary>
    /// <param name = "type">登録表で選択する実装の識別子</param>
    /// <param name = "factory">識別子に対応する部品の生成関数</param>
    internal static void Register(string type, Func<TrainingEnemyController, IAttackPattern> factory) => s_factories.Add(type, factory);
    /// <summary>
    /// 登録された方針を生成する。
    /// </summary>
    /// <param name = "type">登録表で選択する実装の識別子</param>
    /// <param name = "owner">行動を所有するCharacterまたはStateのLifecycle</param>
    /// <returns>独立したStrategy</returns>
    internal static IAttackPattern Create(string type, TrainingEnemyController owner) => s_factories.TryGetValue(type, out var factory) ? factory(owner) : throw new InvalidDataException("Unknown enemy attack pattern: " + type);
    /// <summary>
    /// 登録済みの敵Strategyかを検証する。
    /// </summary>
    /// <param name = "type">登録表で選択する実装の識別子</param>
    internal static void Validate(string type) {

        if (string.IsNullOrWhiteSpace(type) || !s_factories.ContainsKey(type)) {

            throw new InvalidDataException("Unknown enemy attack pattern: " + type);

        }

    }

}
