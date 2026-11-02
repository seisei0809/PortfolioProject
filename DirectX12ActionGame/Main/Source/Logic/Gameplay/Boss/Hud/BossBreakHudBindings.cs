using Seisei3DActionGame.UI;
using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// OnStart時に解決したBreakの表示部品をまとめる。
/// </summary>
internal sealed class BossBreakHudBindings {

    /// <summary>
    /// ゲージの背景を取得する。
    /// </summary>
    internal required SpriteRenderer Back { get; init; }
    /// <summary>
    /// Breakの量を描く塗りを取得する。
    /// </summary>
    internal required SpriteRenderer Fill { get; init; }

}
