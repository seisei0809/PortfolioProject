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
    /// この配置の属するレイヤーを取得または設定する（GameLayers）。指定しなければ配置群の設定を使う。
    /// </summary>
    public LayerMask? Layers { get; set; }
    /// <summary>
    /// 配置Transformを取得または設定する。
    /// </summary>
    public Transform Transform { get; set; } = new();

}
