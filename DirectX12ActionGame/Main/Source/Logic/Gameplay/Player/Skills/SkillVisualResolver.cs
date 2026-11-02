namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 起動時にSkillVisualをGroup別に解決し、毎FrameのScene検索を不要にする。
/// </summary>
internal sealed class SkillVisualResolver {

    /// <summary>
    /// 解決済みのGroupごとの一覧を保持する。
    /// </summary>
    private readonly IReadOnlyDictionary<string, SkillVisual[]> _groups;

    /// <summary>
    /// 見た目の一覧をGroup別に一度だけまとめる。
    /// </summary>
    /// <param name = "visuals">配置または解除するVisualの一覧</param>
    internal SkillVisualResolver(IEnumerable<SkillVisual> visuals) {

        _groups = visuals.GroupBy(v => v.Group, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key,
            g => g.ToArray(), StringComparer.OrdinalIgnoreCase);

    }
    /// <summary>
    /// Groupの見た目を取得する。
    /// </summary>
    /// <param name = "group">設定で識別する時間またはVisualのグループ</param>
    /// <returns>見た目一覧</returns>
    internal IReadOnlyList<SkillVisual> Get(string group) => _groups.TryGetValue(group, out SkillVisual[]? values) ? values : [];

}
