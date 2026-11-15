using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 登場演出のカメラの構図を保持する。魔法陣が開く間は引いて全体を見せ、体の描き出しでは足元の後ろから回り込みながら上がり、
/// 頭まで出る頃に真正面へ来る。
/// </summary>
public sealed class WarpIntroCameraSettings : IValidatable {

    /// <summary>
    /// 魔法陣が開き始める時の構図を取得する。
    /// </summary>
    public WarpIntroCameraPoint CircleStart { get; set; } = new();
    /// <summary>
    /// 引き終えて魔法陣全体を見せる構図を取得する。
    /// </summary>
    public WarpIntroCameraPoint CircleEnd { get; set; } = new();
    /// <summary>
    /// 足元が現れ始める時の構図を取得する。
    /// </summary>
    public WarpIntroCameraPoint FormStart { get; set; } = new();
    /// <summary>
    /// 頭まで現れた時の構図を取得する。
    /// </summary>
    public WarpIntroCameraPoint FormEnd { get; set; } = new();
    /// <summary>
    /// 縦画角（度）を取得する。
    /// </summary>
    public float FieldOfView { get; set; }

    /// <summary>
    /// 4つの構図と画角を検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Part(CircleStart, path + ".circleStart");
        SettingsValidation.Part(CircleEnd, path + ".circleEnd");
        SettingsValidation.Part(FormStart, path + ".formStart");
        SettingsValidation.Part(FormEnd, path + ".formEnd");
        SettingsValidation.Number(FieldOfView, path + ".fieldOfView", 1, 170, false, false);

    }

}
