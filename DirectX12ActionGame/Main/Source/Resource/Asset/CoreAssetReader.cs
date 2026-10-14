using System.Text;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Assets;

/// <summary>
/// NativeのAssetStoreへPack内BinaryとUTF-8テキストの読込を委譲する。
/// </summary>
public sealed class CoreAssetReader {

    /// <summary>
    /// Packからの読込を委譲するNative Runtimeを保持する。
    /// </summary>
    private readonly CoreRuntime _core;

    /// <summary>
    /// CoreAssetReaderを初期化する。
    /// </summary>
    /// <param name = "core">Native Core Runtime</param>
    public CoreAssetReader(CoreRuntime core) {

        _core = core ?? throw new ArgumentNullException(nameof(core));

    }
    /// <summary>
    /// Binaryを読み取る。
    /// </summary>
    /// <param name = "logicalPath">対象AssetのPath</param>
    /// <returns>読み取ったDataを返す。</returns>
    public byte[] ReadBinary(string logicalPath) => _core.ReadAsset(AssetPath.Normalize(logicalPath));
    /// <summary>
    /// 指定Assetが存在するか確認する。
    /// </summary>
    /// <param name = "logicalPath">対象AssetのPath</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool Exists(string logicalPath) => _core.AssetExists(AssetPath.Normalize(logicalPath));
    /// <summary>
    /// Pack内のUTF-8テキストを読み取る。
    /// </summary>
    /// <param name = "logicalPath">Pack内のPath</param>
    /// <returns>読み取ったテキスト</returns>
    public string ReadText(string logicalPath) => Encoding.UTF8.GetString(ReadBinary(logicalPath));

}
