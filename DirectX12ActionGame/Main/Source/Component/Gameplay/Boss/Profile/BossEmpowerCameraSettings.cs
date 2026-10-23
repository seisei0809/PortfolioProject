using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 顔の正面アップと放出後の全身の構図を設定する。
/// </summary>
public sealed class BossEmpowerCameraSettings : IValidatable {

    /// <summary>
    /// 顔の正面からの近景の距離を取得または設定する。
    /// </summary>
    public float CloseDistance { get; set; }
    /// <summary>
    /// 全身を映す正面からの距離を取得または設定する。
    /// </summary>
    public float WideDistance { get; set; }
    /// <summary>
    /// 近景の顔からの高さの差を取得または設定する。
    /// </summary>
    public float FaceHeightOffset { get; set; }
    /// <summary>
    /// 全身の構図の足元からの高さを取得または設定する。
    /// </summary>
    public float WideHeight { get; set; }
    /// <summary>
    /// 全身の構図で注視する足元からの高さを取得または設定する。
    /// </summary>
    public float WideLookHeight { get; set; }
    /// <summary>
    /// 顔の近景の縦画角を取得または設定する。
    /// </summary>
    public float CloseFieldOfView { get; set; }
    /// <summary>
    /// 全身の構図の縦画角を取得または設定する。
    /// </summary>
    public float WideFieldOfView { get; set; }
    /// <summary>
    /// 放出から引き切るまでの秒数を取得または設定する。
    /// </summary>
    public float PullBackSeconds { get; set; }
    /// <summary>
    /// 放出の瞬間の揺れの振幅を取得または設定する。
    /// </summary>
    public float Shake { get; set; }
    /// <summary>
    /// 実時間の揺れの基準周波数（Hz）を取得または設定する。
    /// </summary>
    public float ShakeFrequency { get; set; }
    /// <summary>
    /// 構図の距離・高さ・画角・時間を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(ShakeFrequency, path + ".shakeFrequency", 0, float.PositiveInfinity, inclusiveMinimum: false);

        SettingsValidation.Number(CloseDistance, $"{path}.closeDistance", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(WideDistance, $"{path}.wideDistance", CloseDistance, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(FaceHeightOffset, $"{path}.faceHeightOffset", float.NegativeInfinity);
        SettingsValidation.Number(WideHeight, $"{path}.wideHeight", 0.0f);
        SettingsValidation.Number(WideLookHeight, $"{path}.wideLookHeight", 0.0f);
        SettingsValidation.Number(CloseFieldOfView, $"{path}.closeFieldOfView", 20.0f, 100.0f);
        SettingsValidation.Number(WideFieldOfView, $"{path}.wideFieldOfView", 20.0f, 100.0f);
        SettingsValidation.Number(PullBackSeconds, $"{path}.pullBackSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(Shake, $"{path}.shake", 0.0f);

    }

}
