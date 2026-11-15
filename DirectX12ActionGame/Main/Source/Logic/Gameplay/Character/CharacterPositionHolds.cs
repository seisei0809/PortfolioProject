using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1体のCharacterに掛かっている位置拘束を、掛けた順に保持する。先頭の拘束の位置が使われる。
/// </summary>
internal sealed class CharacterPositionHolds {

    /// <summary>
    /// 掛けた順の拘束を保持する。
    /// </summary>
    private readonly List<PositionHold> _holds = [];

    /// <summary>
    /// 拘束が1つ以上掛かっているかを取得する。
    /// </summary>
    internal bool Any => _holds.Count > 0;
    /// <summary>
    /// 先頭の拘束の位置を取得する。拘束が無い時は呼ばない。
    /// </summary>
    internal Vector3 Anchor => _holds[0].Anchor;

    /// <summary>
    /// 拘束を最後に加える。
    /// </summary>
    /// <param name="hold">加える拘束</param>
    internal void Add(PositionHold hold) => _holds.Add(hold);
    /// <summary>
    /// 拘束を1つ外す。外れていれば何もしない。
    /// </summary>
    /// <param name="hold">外す拘束</param>
    internal void Remove(PositionHold hold) => _holds.Remove(hold);
    /// <summary>
    /// すべての拘束を失効させる。
    /// </summary>
    internal void Clear() => _holds.Clear();
    /// <summary>
    /// 拘束がまだ掛かっているかを返す。
    /// </summary>
    /// <param name="hold">調べる拘束</param>
    /// <returns>掛かっていればtrue</returns>
    internal bool Contains(PositionHold hold) => _holds.Contains(hold);
    /// <summary>
    /// 拘束が先頭（位置を決める拘束）かを返す。
    /// </summary>
    /// <param name="hold">調べる拘束</param>
    /// <returns>先頭ならtrue</returns>
    internal bool IsFirst(PositionHold hold) => _holds.Count > 0 && ReferenceEquals(_holds[0], hold);

}
