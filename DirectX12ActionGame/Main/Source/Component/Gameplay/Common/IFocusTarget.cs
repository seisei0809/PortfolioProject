using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// フォーカスに必要な生存状態・陣営・位置・描画対象だけを提供する。
/// </summary>
internal interface IFocusTarget {

    /// <summary>
    /// フォーカスに参加できる状態かを取得する。
    /// </summary>
    bool CanFocus { get; }
    /// <summary>
    /// 戦闘の陣営を取得する。
    /// </summary>
    int Team { get; }
    /// <summary>
    /// 距離選別のWorld位置を取得する。
    /// </summary>
    Vector3 Position { get; }
    /// <summary>
    /// 色を残すRendererを取得する。
    /// </summary>
    ModelRenderer? FocusRenderer { get; }

}
