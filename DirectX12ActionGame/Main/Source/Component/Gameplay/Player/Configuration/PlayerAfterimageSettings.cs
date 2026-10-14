using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避の固定残像の間隔・Pool・Fade・ネオン輪郭・横縞・合成を定義する。
/// </summary>
public sealed class PlayerAfterimageSettings : IValidatable {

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

        if (!float.IsFinite(IntervalSeconds) || IntervalSeconds <= 0 || MaximumCount < 1 || MaximumCount > 64 || !float.IsFinite(FadeSeconds) || FadeSeconds <= 0 || string.IsNullOrWhiteSpace(Material) || !Material.EndsWith(".material.json", StringComparison.OrdinalIgnoreCase) || NeonColor is null || NeonColor.Length != 3 || NeonColor.Any(value => !float.IsFinite(value) || value < 0 || value > 1) || !float.IsFinite(BodyOpacity) || BodyOpacity <= 0 || BodyOpacity > 1 || !float.IsFinite(RimStrength) || RimStrength <= 0 || !float.IsFinite(RimPower) || RimPower <= 0 || !float.IsFinite(StripeSpacingPixels) || StripeSpacingPixels <= 0 || !float.IsFinite(StripeSpeedPixelsPerSecond) || StripeSpeedPixelsPerSecond <= 0 || BlendMode is not (MaterialBlendMode.Additive or MaterialBlendMode.Transparent)) {

            throw new InvalidDataException($"Player afterimage values are invalid: {logicalPath}");

        }

    }

}
