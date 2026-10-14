using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 任意の時間演出から使える波紋空間の寸法と再生曲線を定義する。
/// </summary>
public sealed class TimeStopStageSettings : IValidatable {

    /// <summary>
    /// Cube定義のPack内Pathを取得または設定する。
    /// </summary>
    public string Model { get; set; } = string.Empty;
    /// <summary>
    /// 加算の波紋MaterialのPack内Pathを取得または設定する。
    /// </summary>
    public string Material { get; set; } = string.Empty;
    /// <summary>
    /// 波紋の水平半径をmで取得または設定する。
    /// </summary>
    public float Radius { get; set; } = float.NaN;
    /// <summary>
    /// 床の天面のWorld高さをmで取得または設定する。
    /// </summary>
    public float FloorHeight { get; set; } = float.NaN;
    /// <summary>
    /// 薄い板の厚さをmで取得または設定する。
    /// </summary>
    public float SurfaceThickness { get; set; } = float.NaN;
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

        if (string.IsNullOrWhiteSpace(Model) || string.IsNullOrWhiteSpace(Material) || !float.IsFinite(FloorHeight) || new[] {

            Radius,
            SurfaceThickness,
            ExpandSeconds,
            FadeSeconds

        }.Any(value => !float.IsFinite(value) || value <= 0.0f) || SurfaceThickness >= Radius) {

            throw new InvalidDataException($"Invalid stage settings: {path}");

        }

    }

}
