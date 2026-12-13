using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 武器だけの残像の設定。武器を速く振っている間、武器の材質だけを残したコピーを一定の間隔で置き、光る色で薄れさせる。
/// </summary>
public sealed class WeaponAfterimageSettings : IValidatable {

    /// <summary>
    /// 速さを測る武器のNode（握りの骨など）の名前を取得または設定する。
    /// </summary>
    public string Node { get; set; } = string.Empty;
    /// <summary>
    /// 残像では描かない材質Slot（武器以外の体の部品）の名前を取得または設定する。
    /// </summary>
    public List<string> HiddenSlots { get; set; } = [];
    /// <summary>
    /// 残像を置き始める武器の速さ（m/秒）を取得または設定する。
    /// </summary>
    public float MinimumSpeed { get; set; } = float.NaN;
    /// <summary>
    /// 残像を置く間隔（秒）を取得または設定する。
    /// </summary>
    public float IntervalSeconds { get; set; } = float.NaN;
    /// <summary>
    /// 同時に表示する残像の数を取得または設定する。
    /// </summary>
    public int MaximumCount { get; set; }
    /// <summary>
    /// 残像が消えるまでの秒数を取得または設定する。
    /// </summary>
    public float FadeSeconds { get; set; } = float.NaN;
    /// <summary>
    /// 残像の材質のPathを取得または設定する。プレイヤーの残像と同じ描き方の材質を、別のファイルとして持つ。
    /// </summary>
    public string Material { get; set; } = string.Empty;
    /// <summary>
    /// 残像の光る色（RGB）を取得または設定する。
    /// </summary>
    public float[] NeonColor { get; set; } = [];
    /// <summary>
    /// 残像の本体の不透明度を取得または設定する。
    /// </summary>
    public float BodyOpacity { get; set; } = float.NaN;
    /// <summary>
    /// 輪郭の光の強さを取得または設定する。
    /// </summary>
    public float RimStrength { get; set; } = float.NaN;
    /// <summary>
    /// 輪郭の光の絞り（大きいほど縁だけ光る）を取得または設定する。
    /// </summary>
    public float RimPower { get; set; } = float.NaN;
    /// <summary>
    /// 横縞の間隔（Pixel）を取得または設定する。
    /// </summary>
    public float StripeSpacingPixels { get; set; } = float.NaN;
    /// <summary>
    /// 横縞が流れる速さ（Pixel/秒）を取得または設定する。
    /// </summary>
    public float StripeSpeedPixelsPerSecond { get; set; } = float.NaN;
    /// <summary>
    /// 残像の合成方法を取得または設定する。
    /// </summary>
    public MaterialBlendMode BlendMode { get; set; } = MaterialBlendMode.Additive;

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">エラーに出す設定の場所</param>
    public void Validate(string path) {

        SettingsValidation.Text(Node, path + ".node");
        SettingsValidation.Require(HiddenSlots is { Count: > 0 } && HiddenSlots.All(slot => !string.IsNullOrWhiteSpace(slot)), path + ".hiddenSlots",
            "描かない材質Slotの名前を1つ以上指定してください。");
        SettingsValidation.Number(MinimumSpeed, path + ".minimumSpeed", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(IntervalSeconds, path + ".intervalSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Require(MaximumCount is > 0 and <= 32, path + ".maximumCount", "1〜32を指定してください。");
        SettingsValidation.Number(FadeSeconds, path + ".fadeSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Text(Material, path + ".material");
        SettingsValidation.Require(NeonColor is { Length: 3 } && NeonColor.All(float.IsFinite), path + ".neonColor", "RGBの3個の有限の数値を指定してください。");
        SettingsValidation.Number(BodyOpacity, path + ".bodyOpacity", 0.0f, 1.0f);
        SettingsValidation.Number(RimStrength, path + ".rimStrength");
        SettingsValidation.Number(RimPower, path + ".rimPower");
        SettingsValidation.Number(StripeSpacingPixels, path + ".stripeSpacingPixels", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(StripeSpeedPixelsPerSecond, path + ".stripeSpeedPixelsPerSecond");

    }

}
