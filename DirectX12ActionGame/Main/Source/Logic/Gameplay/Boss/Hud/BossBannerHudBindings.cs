using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// OnStart時に解決した表示部品をまとめる。
/// </summary>
internal sealed class BossBannerHudBindings {

    /// <summary>
    /// 名前を表示する文字の部品を取得する。
    /// </summary>
    internal required TextRenderer Text { get; init; }

}
