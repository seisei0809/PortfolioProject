using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの共通行動が参照するScene VisualのGroupを定義する。
/// </summary>
public sealed class PlayerVisualSettings : IValidatable {

    /// <summary>
    /// 空中足場のScene Visual Groupを取得または設定する。
    /// </summary>
    public string AirPlatformGroup { get; set; } = string.Empty;
    /// <summary>
    /// 強攻撃の溜めのScene Visual Groupを取得または設定する。
    /// </summary>
    public string HeavyChargeGroup { get; set; } = string.Empty;

    /// <summary>
    /// Sceneの種類名をコードから補わず、明示設定を要求する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(AirPlatformGroup, path + ".airPlatformGroup");
        SettingsValidation.Text(HeavyChargeGroup, path + ".heavyChargeGroup");

    }

}
