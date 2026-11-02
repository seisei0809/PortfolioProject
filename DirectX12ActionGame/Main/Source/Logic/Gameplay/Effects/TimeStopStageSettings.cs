using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 任意の時間演出から使える波紋空間の寸法と再生曲線を定義する。
/// </summary>
public sealed class TimeStopStageSettings : IValidatable {

    /// <summary>
    /// 加算の波紋MaterialのPack内Pathを取得または設定する。
    /// </summary>
    public string Material { get; set; } = string.Empty;
    /// <summary>
    /// 波紋の水平半径をmで取得または設定する。
    /// </summary>
    public float Radius { get; set; } = float.NaN;
    /// <summary>
    /// 成立時の地面から上へ投影する高さをmで取得または設定する。
    /// </summary>
    public float ProjectionHeightAbove { get; set; } = float.NaN;
    /// <summary>
    /// 成立時の地面から下へ投影する深さをmで取得または設定する。
    /// </summary>
    public float ProjectionDepthBelow { get; set; } = float.NaN;
    /// <summary>
    /// 中心から波紋全体へ展開する実秒数を取得または設定する。
    /// </summary>
    public float ExpandSeconds { get; set; } = float.NaN;
    /// <summary>
    /// 総継続時間の末尾で消える実秒数を取得または設定する。
    /// </summary>
    public float FadeSeconds { get; set; } = float.NaN;
    /// <summary>
    /// Path・寸法・秒数の欠落と不正値を拒否する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(Material, $"{path}.material");
        SettingsValidation.Number(Radius, $"{path}.radius", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(ProjectionHeightAbove, $"{path}.projectionHeightAbove", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(ProjectionDepthBelow, $"{path}.projectionDepthBelow", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(ExpandSeconds, $"{path}.expandSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(FadeSeconds, $"{path}.fadeSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Finite(ProjectionHeightAbove + ProjectionDepthBelow, $"{path}.projectionHeightAbove + projectionDepthBelow");

    }

}
