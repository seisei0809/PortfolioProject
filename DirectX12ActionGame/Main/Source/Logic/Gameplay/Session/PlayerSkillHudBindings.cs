using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Start時に解決した表示部品と、脈打ちの基準になる寸法をまとめる。
/// </summary>
internal sealed class PlayerSkillHudBindings {

    /// <summary>
    /// 読み取り専用のプレイヤーの表示窓口を取得または設定する。
    /// </summary>
    internal required PlayerStatusPresenter Player { get; init; }
    /// <summary>
    /// 属性色の円盤を取得または設定する。
    /// </summary>
    internal required SpriteRenderer Disc { get; init; }
    /// <summary>
    /// 全周の輪の下地を取得または設定する。
    /// </summary>
    internal required SpriteRenderer Track { get; init; }
    /// <summary>
    /// 充填の輪を取得または設定する。
    /// </summary>
    internal required SpriteRenderer Fill { get; init; }
    /// <summary>
    /// 円盤の中央の属性色のひし形を取得または設定する。
    /// </summary>
    internal required SpriteRenderer Diamond { get; init; }
    /// <summary>
    /// 使用可能の瞬間に広がる枠を取得または設定する。
    /// </summary>
    internal required SpriteRenderer Echo { get; init; }
        /// <summary>
    /// 輪の下地の満タン時のサイズを取得または設定する。
    /// </summary>
    internal required Vector2 TrackSize { get; init; }
    /// <summary>
    /// 充填の輪の満タン時のサイズを取得または設定する。
    /// </summary>
    internal required Vector2 FillSize { get; init; }
        /// <summary>
    /// ひし形の満タン時のサイズを取得または設定する。
    /// </summary>
    internal required Vector2 DiamondSize { get; init; }

}
