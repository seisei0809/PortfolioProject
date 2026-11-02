using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// OnStart時に解決したボスと照明をまとめる。
/// </summary>
internal sealed class BossClashLightBindings {

    /// <summary>
    /// 接点を持つボスを取得する。
    /// </summary>
    internal required BossController Boss { get; init; }
    /// <summary>
    /// 押し合い中だけ点ける照明を取得する。
    /// </summary>
    internal required PointLight Light { get; init; }

}
