using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 登場演出で、体を足元から頭へ順に描き出す見た目を保持する。
/// </summary>
public sealed class WarpFormingSettings : IValidatable {

    /// <summary>
    /// 足元から頭頂までの高さ（m）を取得する。
    /// </summary>
    public float Height { get; set; }
    /// <summary>
    /// 描き出す境目の光の色（rgb）と強さ（a）を取得する。
    /// </summary>
    public float[] GlowColor { get; set; } = [];
    /// <summary>
    /// 境目から下へ光が残る幅（m）を取得する。
    /// </summary>
    public float GlowWidth { get; set; }
    /// <summary>
    /// 境目より上に横縞のホログラムを出す高さ（m）を取得する。
    /// </summary>
    public float GhostHeight { get; set; }
    /// <summary>
    /// ホログラムと境目の横縞の間隔（画素）を取得する。
    /// </summary>
    public float StripeSpacing { get; set; }
    /// <summary>
    /// 横縞が下へ流れる速さ（画素/秒）を取得する。
    /// </summary>
    public float StripeSpeed { get; set; }
    /// <summary>
    /// 境目付近にまたたくノイズの欠片の色（rgb）と強さ（a）を取得する。
    /// </summary>
    public float[] NoiseColor { get; set; } = [];
    /// <summary>
    /// 描き出す間に体へ使うMaterialを取得する。
    /// </summary>
    public string Material { get; set; } = string.Empty;

    /// <summary>
    /// 高さ・光・Materialを検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Number(Height, path + ".height", 0, float.PositiveInfinity, false);
        SettingsValidation.Number(GlowWidth, path + ".glowWidth", 0, float.PositiveInfinity, false);
        SettingsValidation.Number(GhostHeight, path + ".ghostHeight", 0, float.PositiveInfinity, false);
        SettingsValidation.Number(StripeSpacing, path + ".stripeSpacing", 1);
        SettingsValidation.Finite(StripeSpeed, path + ".stripeSpeed");
        SettingsValidation.Require(NoiseColor is { Length: 4 } && NoiseColor.All(float.IsFinite), path + ".noiseColor", "有限の数値を4個指定してください。");
        SettingsValidation.Require(GlowColor is { Length: 4 } && GlowColor.All(float.IsFinite), path + ".glowColor", "有限の数値を4個指定してください。");
        SettingsValidation.Text(Material, path + ".material");

    }

}
