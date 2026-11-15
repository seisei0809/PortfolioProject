using System.Runtime.CompilerServices;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Sceneごとに、通常HUDを隠して黒帯を出すシネマティックの要求を所有者ごとに保持する。
/// 敵を持たない演出（ステージの登場など）も、この要求で共通の黒帯を出せる。
/// </summary>
internal sealed class CinematicRequests {

    /// <summary>
    /// Sceneの寿命へ追従する要求表を保持する。
    /// </summary>
    private static readonly ConditionalWeakTable<Scene, CinematicRequests> s_requests = new();
    /// <summary>
    /// シネマティックを要求している所有者を保持する。
    /// </summary>
    private readonly HashSet<object> _owners = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// いずれかの所有者がシネマティックを要求しているかを取得する。
    /// </summary>
    internal bool Active => _owners.Count > 0;
    /// <summary>
    /// Sceneの要求表を取得する。
    /// </summary>
    /// <param name="scene">要求を共有するScene</param>
    /// <returns>同じSceneで共有する要求表</returns>
    internal static CinematicRequests For(Scene scene) => s_requests.GetValue(scene, _ => new CinematicRequests());
    /// <summary>
    /// 所有者のシネマティックを要求する。同じ所有者の重複は1つとして扱う。
    /// </summary>
    /// <param name="owner">要求する所有者</param>
    internal void Request(object owner) => _owners.Add(owner);
    /// <summary>
    /// 所有者の要求だけを解除し、他の所有者の要求は残す。
    /// </summary>
    /// <param name="owner">解除する所有者</param>
    internal void Release(object owner) => _owners.Remove(owner);

}
