using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Start時に解決したプレイヤーと照明をまとめる。
/// </summary>
internal sealed class PlayerElementLightBindings {

    /// <summary>
    /// 属性色と位置を読むプレイヤーを取得する。
    /// </summary>
    internal required PlayerController Player { get; init; }
    /// <summary>
    /// プレイヤーの足元に置く照明を取得する。
    /// </summary>
    internal required PointLight Light { get; init; }

}
