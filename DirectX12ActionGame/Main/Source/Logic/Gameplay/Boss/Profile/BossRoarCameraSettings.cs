using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいの冒頭に、ボスだけを映して咆哮を見せるカメラ。Playerを画面の外に置いたまま接点へ配置するために、横から寄って撮る。
/// </summary>
public sealed class BossRoarCameraSettings : IValidatable {

    /// <summary>
    /// ボスの横へ離れる距離（m）を取得または設定する。
    /// </summary>
    public float SideDistance { get; set; }
    /// <summary>
    /// ボスの顔から下げた位置を注視する高さ（m）を取得または設定する。
    /// </summary>
    public float LookBelowHead { get; set; }
    /// <summary>
    /// Cameraの高さ（顔からの差、m）を取得または設定する。
    /// </summary>
    public float Height { get; set; }
    /// <summary>
    /// 始まりの縦画角（度）を取得または設定する。
    /// </summary>
    public float StartFieldOfView { get; set; }
    /// <summary>
    /// 咆哮の終わりの縦画角（度）を取得または設定する。
    /// </summary>
    public float EndFieldOfView { get; set; }
    /// <summary>
    /// 画角が変わり切るまでの秒数を取得または設定する。
    /// </summary>
    public float PushInSeconds { get; set; }
    /// <summary>
    /// 咆哮に合わせた揺れの振幅（m）を取得または設定する。
    /// </summary>
    public float Shake { get; set; }
    /// <summary>
    /// 実時間の揺れの基準周波数（Hz）を取得または設定する。
    /// </summary>
    public float ShakeFrequency { get; set; }
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(ShakeFrequency, path + ".shakeFrequency", 0, float.PositiveInfinity, inclusiveMinimum: false);

        SettingsValidation.Number(SideDistance, $"{path}.sideDistance", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(LookBelowHead, $"{path}.lookBelowHead", 0.0f);
        SettingsValidation.Number(Height, $"{path}.height", float.NegativeInfinity);
        SettingsValidation.Number(StartFieldOfView, $"{path}.startFieldOfView", 20.0f, 100.0f);
        SettingsValidation.Number(EndFieldOfView, $"{path}.endFieldOfView", 20.0f, 100.0f);
        SettingsValidation.Number(PushInSeconds, $"{path}.pushInSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(Shake, $"{path}.shake", 0.0f);

    }

}
