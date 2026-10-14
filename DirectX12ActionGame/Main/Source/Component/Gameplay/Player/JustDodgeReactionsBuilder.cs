namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避の反応を組立順で登録し、変更不能な一覧へ固定する。
/// </summary>
internal sealed class JustDodgeReactionsBuilder {

    /// <summary>
    /// 組立中だけ編集する反応の一覧を保持する。
    /// </summary>
    private readonly List<IJustDodgeReaction> _reactions = [];

    /// <summary>
    /// 一つの独立した反応を登録する。
    /// </summary>
    /// <param name = "reaction">成立時に実行する反応</param>
    /// <returns>このBuilder</returns>
    internal JustDodgeReactionsBuilder WithReaction(IJustDodgeReaction reaction) {

        ArgumentNullException.ThrowIfNull(reaction);
        _reactions.Add(reaction);
        return this;

    }
    /// <summary>
    /// 登録した反応をBuilderから切り離したReadOnly一覧として返す。
    /// </summary>
    /// <returns>成立時に順番に実行する反応一覧</returns>
    internal IReadOnlyList<IJustDodgeReaction> Build() {

        if (_reactions.Count == 0 || _reactions.Select(r => r.GetType()).Distinct().Count() != _reactions.Count) {

            throw new InvalidOperationException("JustDodgeReactionsBuilder requires distinct reaction registrations.");

        }

        return Array.AsReadOnly(_reactions.ToArray());

    }

}
