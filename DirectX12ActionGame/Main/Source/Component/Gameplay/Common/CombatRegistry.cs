using System.Runtime.CompilerServices;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Sceneごとに戦闘ActorとLock-on対象を登録し、毎FrameのScene全検索をなくす。
/// </summary>
internal sealed class CombatRegistry {

    /// <summary>
    /// Sceneの寿命へ追従する登録表を保持する。
    /// </summary>
    private static readonly ConditionalWeakTable<Scene, CombatRegistry> s_registries = new();
    /// <summary>
    /// 生存期間中の戦闘Actorを保持する。
    /// </summary>
    private readonly List<Character> _characters = [];
    /// <summary>
    /// 生存期間中のLock-on目印を保持する。
    /// </summary>
    private readonly List<LockOnTarget> _targets = [];

    /// <summary>
    /// 登録されたActorを取得する。
    /// </summary>
    internal IReadOnlyList<Character> Characters => _characters;
    /// <summary>
    /// 登録されたLock-on対象を取得する。
    /// </summary>
    internal IReadOnlyList<LockOnTarget> Targets => _targets;

    /// <summary>
    /// Sceneの登録表を取得する。
    /// </summary>
    /// <param name = "scene">部品を検索または登録するScene</param>
    /// <returns>同じSceneで共有する登録表</returns>
    internal static CombatRegistry For(Scene scene) => s_registries.GetValue(scene, _ => new CombatRegistry());
    /// <summary>
    /// Actorを登録する。
    /// </summary>
    /// <param name = "character">戦闘の登録対象Character</param>
    internal void Add(Character character) {

        if (!_characters.Contains(character)) {

            _characters.Add(character);

        }

    }
    /// <summary>
    /// Actorを登録解除する。
    /// </summary>
    /// <param name = "character">戦闘の登録対象Character</param>
    internal void Remove(Character character) => _characters.Remove(character);
    /// <summary>
    /// Lock-on対象を登録する。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    internal void Add(LockOnTarget target) {

        if (!_targets.Contains(target)) {

            _targets.Add(target);

        }

    }
    /// <summary>
    /// Lock-on対象を登録解除する。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    internal void Remove(LockOnTarget target) => _targets.Remove(target);

}
