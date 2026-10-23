using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボス戦の演出カメラ（登場・せめぎあい・撃破）の設定。
/// </summary>
public sealed class BossCameraSettings : IValidatable {

    /// <summary>
    /// 登場演出のカメラを取得または設定する。
    /// </summary>
    public BossIntroCameraSettings Intro { get; set; } = new();
    /// <summary>
    /// せめぎあいの冒頭、ボスだけを映して咆哮を見せるカメラを取得または設定する。
    /// </summary>
    public BossRoarCameraSettings Roar { get; set; } = new();
    /// <summary>
    /// せめぎあいのカメラを取得または設定する。
    /// </summary>
    public BossClashCameraSettings Clash { get; set; } = new();
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Part(Intro, $"{path}.intro");
        SettingsValidation.Part(Roar, $"{path}.roar");
        SettingsValidation.Part(Clash, $"{path}.clash");

    }

}
