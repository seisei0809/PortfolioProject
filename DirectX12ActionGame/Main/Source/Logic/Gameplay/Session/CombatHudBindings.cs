using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Start時に解決した表示部品と照準の位置をまとめる。
/// </summary>
internal sealed class CombatHudBindings {

    /// <summary>
    /// Playerの表示窓口を取得または設定する。
    /// </summary>
    internal required PlayerStatusPresenter Player { get; init; }
    /// <summary>
    /// 表示Sceneと区別した戦闘側の登録表を取得する。
    /// </summary>
    internal required CombatRegistry Registry { get; init; }
    /// <summary>
    /// 照準を表示するTextRendererを取得または設定する。
    /// </summary>
    internal required TextRenderer Reticle { get; init; }
    /// <summary>
    /// 宿った数を表示するTextRendererを取得または設定する。
    /// </summary>
    internal required TextRenderer Mark { get; init; }
    /// <summary>
    /// 画面座標への変換に使うCameraを取得または設定する。
    /// </summary>
    internal required Camera Camera { get; init; }
    /// <summary>
    /// 照準の文字の中心を狙い位置へ合わせるためのずれを取得または設定する。
    /// </summary>
    internal required Vector2 ReticleOffset { get; init; }

}
