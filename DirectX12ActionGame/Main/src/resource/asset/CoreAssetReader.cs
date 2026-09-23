using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Assets;

/// <summary>
/// CoreAssetReaderが担当する入力を読み込み、Runtimeで使うDataへ変換する。
/// </summary>
public sealed class CoreAssetReader : IAssetReader
{
    /// <summary>
    /// CoreAssetReaderを初期化する。
    /// </summary>
    /// <param name="core">Native Core Runtime</param>
    public CoreAssetReader(CoreRuntime core)
    {
        _core = core ?? throw new ArgumentNullException(nameof(core));
    }
    /// <summary>
    /// Binaryを読み取る。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>読み取ったDataを返す。</returns>
    public byte[] ReadBinary(string logicalPath) =>
        _core.ReadAsset(AssetPath.Normalize(logicalPath));
    /// <summary>
    /// 指定Assetが存在するか確認する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool Exists(string logicalPath) =>
        _core.AssetExists(AssetPath.Normalize(logicalPath));

    /// <summary>
    /// coreを保持する。
    /// </summary>
    private readonly CoreRuntime _core;
}
