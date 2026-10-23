
namespace Seisei3DActionGame.Rendering;

/// <summary>
/// ゲーム側で保持し、実行中に適用できるSkybox・距離Fog・影の濃さの設定。
/// </summary>
public sealed class EnvironmentSettings {

    /// <summary>
    /// 横4×縦3のCross CubemapのPack内Pathを取得または設定する。
    /// </summary>
    public string SkyboxTexture { get; set; } = string.Empty;
    /// <summary>
    /// Skyboxの水平回転角を取得または設定する。
    /// </summary>
    public float SkyboxYawDegrees { get; set; }
    /// <summary>
    /// Skyboxの明るさ倍率を取得または設定する。
    /// </summary>
    public float SkyboxExposure { get; set; } = 1;
    /// <summary>
    /// 距離Fogの有効状態を取得または設定する。
    /// </summary>
    public bool FogEnabled { get; set; } = true;
    /// <summary>
    /// Fogの開始距離を取得または設定する。
    /// </summary>
    public float FogStart { get; set; } = 25;
    /// <summary>
    /// Fogの最大距離を取得または設定する。
    /// </summary>
    public float FogEnd { get; set; } = 90;
    /// <summary>
    /// FogのRGB色を取得または設定する。
    /// </summary>
    public float[] FogColor { get; set; } = [0.5f, 0.5f, 0.5f];
    /// <summary>
    /// Fogの最大不透明度を取得または設定する。
    /// </summary>
    public float FogMaximumOpacity { get; set; } = 0.8f;
    /// <summary>
    /// 平行光源の影の濃さを取得または設定する。0は影なし、1は元の影。
    /// </summary>
    public float DirectionalShadowStrength { get; set; } = 0.9f;
    /// <summary>
    /// Nativeへ渡す前に不正な数値とPathを拒否する。
    /// </summary>
    public void Validate() {

        SettingsValidation.NotNull(SkyboxTexture, "skyboxTexture", "skybox texture required");
        SettingsValidation.Require(!SkyboxTexture.Contains('\0'), "skyboxTexture", "must not contain NUL");
        SettingsValidation.Finite(SkyboxYawDegrees, "skyboxYawDegrees");
        SettingsValidation.Number(SkyboxExposure, "skyboxExposure", 0.0f);
        SettingsValidation.Number(FogStart, "fogStart", 0.0f);
        SettingsValidation.Number(FogEnd, "fogEnd", FogStart, inclusiveMinimum: false);
        SettingsValidation.Number(FogMaximumOpacity, "fogMaximumOpacity", 0.0f, 1.0f);
        SettingsValidation.NotNull(FogColor, "fogColor", "fog color required");
        SettingsValidation.Require(FogColor.Length == 3, "fogColor", "three values required");
        foreach (float value in FogColor) {

            SettingsValidation.Number(value, "fogColor", 0.0f, 1.0f);

        }

        SettingsValidation.Number(DirectionalShadowStrength, "directionalShadowStrength", 0.0f, 1.0f);

    }

}
