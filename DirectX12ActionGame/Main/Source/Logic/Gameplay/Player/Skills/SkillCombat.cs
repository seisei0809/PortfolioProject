namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキルの攻撃元、対象一覧、照準、威力と射程の読取口を接続する。
/// </summary>
internal sealed class SkillCombat {

    /// <summary>
    /// Scene内の戦闘対象を保持する。
    /// </summary>
    private readonly CombatRegistry _registry;
    /// <summary>
    /// 現在の照準とロックオン対象を保持する。
    /// </summary>
    private readonly PlayerTargeting _targeting;
    /// <summary>
    /// スキルの所属属性と共通の射程基準を保持する。
    /// </summary>
    private readonly PlayerProfile _profile;

    /// <summary>
    /// 命中通知へ渡す攻撃元を取得する。
    /// </summary>
    internal Character Source { get; }
    /// <summary>
    /// 攻撃元の陣営を取得する。
    /// </summary>
    internal int Team => Source.Team;
    /// <summary>
    /// 通常攻撃との補正を合わせる威力設定を取得する。
    /// </summary>
    internal PlayerDamageSettings Damage => _profile.Damage;
    /// <summary>
    /// 有効な戦闘対象を列挙する。
    /// </summary>
    internal IEnumerable<Character> Targets => _registry.Characters;
    /// <summary>
    /// 現在ロックオンしている対象を取得する。
    /// </summary>
    internal LockOnTarget? Target => _targeting.LockOnTarget;

    /// <summary>
    /// 所有者と、読み取りに必要な既存の部品を接続する。
    /// </summary>
    /// <param name="source">命中を発生させる戦闘者</param>
    /// <param name="targeting">照準の解決口</param>
    /// <param name="registry">Sceneの戦闘対象一覧</param>
    /// <param name="profile">検証済みの威力・属性設定</param>
    internal SkillCombat(Character source, PlayerTargeting targeting, CombatRegistry registry, PlayerProfile profile) {

        Source = source;
        _targeting = targeting;
        _registry = registry;
        _profile = profile;

    }
    /// <summary>
    /// スキルが所属する属性の射程を、通常攻撃と同じ基準から求める。
    /// </summary>
    /// <param name="skillId">設定済みのスキルID</param>
    /// <returns>World空間での到達距離</returns>
    internal float ResolveShotRange(string skillId) => _profile.Elements.First(element => element.SkillId == skillId).ResolveAimRange(_profile.Fairy.Reach);

}
