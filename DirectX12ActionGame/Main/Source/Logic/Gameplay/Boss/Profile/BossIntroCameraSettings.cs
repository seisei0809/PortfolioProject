using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 登場演出のカメラ。Playerの背後側から着地点を見上げ、着地後にボスの顔へ寄っていく。
/// </summary>
public sealed class BossIntroCameraSettings : IValidatable {

    /// <summary>
    /// 跳んでいる間の、着地点からPlayer側へ離れる距離（m）を取得または設定する。
    /// </summary>
    public float StartDistance { get; set; }
    /// <summary>
    /// 跳んでいる間のCameraの高さ（m）を取得または設定する。
    /// </summary>
    public float StartHeight { get; set; }
    /// <summary>
    /// 咆哮の終わりでの着地点からの距離（m）を取得または設定する。
    /// </summary>
    public float EndDistance { get; set; }
    /// <summary>
    /// 咆哮の終わりでのCameraの高さ（m）を取得または設定する。
    /// </summary>
    public float EndHeight { get; set; }
    /// <summary>
    /// 着地点とPlayerを結ぶ線から横へずらす距離（m）を取得または設定する。
    /// </summary>
    public float SideOffset { get; set; }
    /// <summary>
    /// 注視する足元からの高さ（m）を取得または設定する。
    /// </summary>
    public float LookHeight { get; set; }
    /// <summary>
    /// 跳んでいる間の縦画角（度）を取得または設定する。
    /// </summary>
    public float StartFieldOfView { get; set; }
    /// <summary>
    /// 咆哮の終わりでの縦画角（度）を取得または設定する。
    /// </summary>
    public float EndFieldOfView { get; set; }
    /// <summary>
    /// 着地後にCameraが寄り切るまでの秒数を取得または設定する。
    /// </summary>
    public float PushInSeconds { get; set; }
    /// <summary>
    /// 着地の衝撃で視点へ加える揺れの最大振幅（m）を取得または設定する。
    /// </summary>
    public float LandingShake { get; set; }
    /// <summary>
    /// 着地の揺れが収まる実秒数を取得または設定する。
    /// </summary>
    public float LandingShakeSeconds { get; set; }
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

        SettingsValidation.Number(StartDistance, $"{path}.startDistance", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(StartHeight, $"{path}.startHeight", 0.0f);
        SettingsValidation.Number(EndDistance, $"{path}.endDistance", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(EndHeight, $"{path}.endHeight", 0.0f);
        SettingsValidation.Number(SideOffset, $"{path}.sideOffset", float.NegativeInfinity);
        SettingsValidation.Number(LookHeight, $"{path}.lookHeight", 0.0f);
        SettingsValidation.Number(StartFieldOfView, $"{path}.startFieldOfView", 20.0f, 100.0f);
        SettingsValidation.Number(EndFieldOfView, $"{path}.endFieldOfView", 20.0f, 100.0f);
        SettingsValidation.Number(LandingShake, path + ".landingShake", 0);
        SettingsValidation.Number(LandingShakeSeconds, path + ".landingShakeSeconds", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(PushInSeconds, $"{path}.pushInSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);

    }

}
