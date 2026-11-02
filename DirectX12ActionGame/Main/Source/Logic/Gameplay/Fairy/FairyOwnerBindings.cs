using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 接続した所有者をまとめる。
/// </summary>
internal sealed class FairyOwnerBindings {

    /// <summary>
    /// 妖精が追従する所有者を取得する。
    /// </summary>
    internal required Character Owner { get; init; }

}
