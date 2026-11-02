using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避の固定残像の間隔・Pool・Fade・ネオン輪郭・横縞・合成を定義する。
/// </summary>
public sealed class PlayerAfterimageSettings : IValidatable {

    // 残像1種類が保持できる数の上限。Poolの確保量を抑えるための値。
    private const int MaximumCountLimit = 64;

    /// <summary>
    /// Capture間隔を実時間の秒で取得または設定する。
    /// </summary>
    public float IntervalSeconds { get; set; } = float.NaN;
    /// <summary>
    /// 同時表示の上限となるPoolの体数を取得または設定する。
    /// </summary>
    public int MaximumCount { get; set; }
    /// <summary>
    /// 個々の残像の寿命を秒で取得または設定する。
    /// </summary>
    public float FadeSeconds { get; set; } = float.NaN;
    /// <summary>
    /// 専用Custom Shaderを持つMaterialのPack Pathを取得または設定する。
    /// </summary>
    public string Material { get; set; } = "";
    /// <summary>
    /// 単色シルエットのRGBを取得または設定する。
    /// </summary>
    public float[] NeonColor { get; set; } = [];
    /// <summary>
    /// 発生直後の内部の不透明度を取得または設定する。
    /// </summary>
    public float BodyOpacity { get; set; } = float.NaN;
    /// <summary>
    /// 輪郭の発光倍率を取得または設定する。
    /// </summary>
    public float RimStrength { get; set; } = float.NaN;
    /// <summary>
    /// リムの指数を取得または設定する。大きいほど細い輪郭になる。
    /// </summary>
    public float RimPower { get; set; } = float.NaN;
    /// <summary>
    /// 横縞の間隔をClient Pixel単位で取得または設定する。
    /// </summary>
    public float StripeSpacingPixels { get; set; } = float.NaN;
    /// <summary>
    /// 上から下へ移動する横縞の速さをPixel毎秒で取得または設定する。
    /// </summary>
    public float StripeSpeedPixelsPerSecond { get; set; } = float.NaN;
    /// <summary>
    /// AdditiveまたはTransparentの合成方法を取得または設定する。
    /// </summary>
    public MaterialBlendMode BlendMode { get; set; } = MaterialBlendMode.Transparent;
    /// <summary>
    /// 時間・Pool数・色・輪郭・縞・Material Pathを検証する。
    /// </summary>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    public void Validate(string logicalPath) {

        SettingsValidation.Number(IntervalSeconds, logicalPath + ".intervalSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Require(MaximumCount >= 1 && MaximumCount <= MaximumCountLimit,
            logicalPath + ".maximumCount", "1から64の範囲で指定してください。");
        SettingsValidation.Number(FadeSeconds, logicalPath + ".fadeSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Text(Material, logicalPath + ".material");
        SettingsValidation.Require(Material.EndsWith(".material.json", StringComparison.OrdinalIgnoreCase),
            logicalPath + ".material", ".material.jsonを指定してください。");
        SettingsValidation.Require(NeonColor is { Length: 3 } neonColor && neonColor.All(value => float.IsFinite(value) && value >= 0 && value <= 1),
            logicalPath + ".neonColor", "三つの0から1の値を指定してください。");
        SettingsValidation.Number(BodyOpacity, logicalPath + ".bodyOpacity", 0.0f, 1.0f, inclusiveMinimum: false);
        SettingsValidation.Number(RimStrength, logicalPath + ".rimStrength", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(RimPower, logicalPath + ".rimPower", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(StripeSpacingPixels, logicalPath + ".stripeSpacingPixels", 0.0f,
            float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(StripeSpeedPixelsPerSecond, logicalPath + ".stripeSpeedPixelsPerSecond", 0.0f,
            float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Require(BlendMode is MaterialBlendMode.Additive or MaterialBlendMode.Transparent,
            logicalPath + ".blendMode", "合成方法にはadditiveまたはtransparentを指定してください。");

    }

}
