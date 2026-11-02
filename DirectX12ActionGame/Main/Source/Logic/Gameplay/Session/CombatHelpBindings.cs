using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Start時に解決したボスと表示部品、Sceneで設定された色をまとめる。
/// </summary>
internal sealed class CombatHelpBindings {

    /// <summary>
    /// 登場演出の有無を読むボスを取得または設定する。
    /// </summary>
    internal required BossController Boss { get; init; }
    /// <summary>
    /// 操作の文字を取得または設定する。
    /// </summary>
    internal required TextRenderer Text { get; init; }
    /// <summary>
    /// Sceneで設定された文字の色を取得または設定する。不透明度の基準に使う。
    /// </summary>
    internal required Vector4 TextColor { get; init; }
}
