using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;
using static Seisei3DActionGame.Gameplay.SettingsValidation;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Player状態ごとのAnimation名。空文字は未導入としてIdleで代用する。
/// </summary>
public sealed class PlayerAnimationSettings : IValidatable {

    /// <summary>
    /// 待機Animation名を取得または設定する。
    /// </summary>
    public string Idle { get; set; } = "Idle";
    /// <summary>
    /// 移動Animation名を取得または設定する。
    /// </summary>
    public string Walk { get; set; } = "Walk";
    /// <summary>
    /// 走りAnimation名を取得または設定する。
    /// </summary>
    public string Run { get; set; } = string.Empty;
    /// <summary>
    /// Clipを切り替える時に前のClipから補間する秒数を取得または設定する。0ならカットで切り替える。
    /// </summary>
    public float Crossfade { get; set; } = 0.12f;
    /// <summary>
    /// 死亡Animation名を取得または設定する。
    /// </summary>
    public string Death { get; set; } = string.Empty;

    /// <summary>
    /// この設定の必須値と範囲を検証する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        Text(Idle, path + ".idle");
        Require(Walk is not null, path + ".walk", "text required");
        Require(Run is not null, path + ".run", "text required");
        Require(Death is not null, path + ".death", "text required");
        Number(value: Crossfade, path: path + ".crossfade");

    }

}
