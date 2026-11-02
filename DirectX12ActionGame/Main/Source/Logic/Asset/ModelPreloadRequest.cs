namespace Seisei3DActionGame.Assets;

/// <summary>
/// 非同期Model準備に必要なPathとSkinning・Morph条件を保持する。
/// </summary>
public sealed class ModelPreloadRequest {

    /// <summary>
    /// Pathを取得または設定する。
    /// </summary>
    public string Path { get; set; } = string.Empty;
    /// <summary>
    /// フォルダ指定時の末尾条件を取得または設定する。個別指定では使わない。
    /// </summary>
    public string Suffix { get; set; } = string.Empty;
    /// <summary>
    /// Skinningを取得または設定する。
    /// </summary>
    public bool Skinning { get; set; }
    /// <summary>
    /// Morph Targetsを取得または設定する。
    /// </summary>
    public bool MorphTargets { get; set; }

}
