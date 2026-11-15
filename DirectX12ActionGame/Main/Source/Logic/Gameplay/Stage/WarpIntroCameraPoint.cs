using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 登場演出のカメラの1つの構図を、プレイヤーの足元を中心にした角度・距離・高さで保持する。
/// </summary>
public sealed class WarpIntroCameraPoint : IValidatable {

    /// <summary>
    /// プレイヤーの正面を0とした水平の角度（度）を取得する。180で真後ろ。
    /// </summary>
    public float YawDegrees { get; set; }
    /// <summary>
    /// 足元からの水平距離（m）を取得する。
    /// </summary>
    public float Distance { get; set; }
    /// <summary>
    /// 足元からのカメラの高さ（m）を取得する。
    /// </summary>
    public float Height { get; set; } = 1.0f;
    /// <summary>
    /// 足元から見る位置の高さ（m）を取得する。
    /// </summary>
    public float LookHeight { get; set; } = 1.0f;

    /// <summary>
    /// 有限の値と正の距離を検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Finite(YawDegrees, path + ".yawDegrees");
        SettingsValidation.Number(Distance, path + ".distance", 0, float.PositiveInfinity, false);
        SettingsValidation.Finite(Height, path + ".height");
        SettingsValidation.Finite(LookHeight, path + ".lookHeight");

    }

}
