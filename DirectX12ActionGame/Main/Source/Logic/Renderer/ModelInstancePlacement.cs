using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 共通Modelを参照する1個の配置情報を保持する。
/// </summary>
public sealed class ModelInstancePlacement {

    /// <summary>
    /// Model設定のPack内Pathを取得または設定する。
    /// </summary>
    public string Model { get; set; } = string.Empty;
    /// <summary>
    /// Slot順のMaterial一覧を取得または設定する。
    /// </summary>
    public List<string> Materials { get; set; } = [];
    /// <summary>
    /// この配置が投影デカールを受けるかを取得または設定する。
    /// </summary>
    public bool ReceivesDecals { get; set; } = true;
    /// <summary>
    /// 配置Transformを取得または設定する。
    /// </summary>
    public Transform Transform { get; set; } = new();

}
