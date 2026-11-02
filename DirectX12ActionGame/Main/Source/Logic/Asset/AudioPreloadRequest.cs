namespace Seisei3DActionGame.Assets;

/// <summary>
/// 非同期Audio準備に必要なPathとSpatial条件を保持する。
/// </summary>
public sealed class AudioPreloadRequest {

    /// <summary>
    /// Pathを取得または設定する。
    /// </summary>
    public string Path { get; set; } = string.Empty;
    /// <summary>
    /// フォルダ指定時の末尾条件を取得または設定する。個別指定では使わない。
    /// </summary>
    public string Suffix { get; set; } = string.Empty;
    /// <summary>
    /// Spatialを取得または設定する。
    /// </summary>
    public bool Spatial { get; set; }

}
