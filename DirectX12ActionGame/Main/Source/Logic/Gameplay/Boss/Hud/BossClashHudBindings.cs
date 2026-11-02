using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// OnStartで解決した設定と配置をまとめる。
/// </summary>
internal sealed class BossClashHudBindings {

    /// <summary>
    /// ボタンの寸法・画像・色を取得または設定する。
    /// </summary>
    internal required ClashHudLayout Layout { get; init; }
    /// <summary>
    /// 押した時の大きさの反応の倍率と時間を取得または設定する。
    /// </summary>
    internal required ClashButtonPulseSettings Pulse { get; init; }

}
