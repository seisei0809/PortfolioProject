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
    /// 開発時にテキストを差し替える読込口。nullならPackを使う。
    /// </summary>
    private readonly Func<string, string?>? textSource;

    /// <summary>
    /// CoreAssetReaderを初期化する。
    /// </summary>
    /// <param name="core">Coreの実行基盤</param>
    /// <param name="textSource">Packより先に問い合わせる任意のテキスト読込口</param>
    public CoreAssetReader(CoreRuntime core, Func<string, string?>? textSource = null) {

        this.textSource = textSource;
        _core = core ?? throw new ArgumentNullException(nameof(core), "参照にはnullを指定できません。");

    }
    /// <summary>
    /// 指定フォルダ以下のPack内Pathを取得する。
    /// </summary>
    /// <param name="directory">基準フォルダ。空またはドットならPack全体</param>
    /// <returns>下位フォルダを含むPath一覧</returns>
    public IReadOnlyList<string> GetFiles(string directory) => _core.GetAssetPaths(directory is "" or "." ? "" : AssetPath.Normalize(directory));
    /// <summary>
    /// Binaryを読み取る。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>AssetのByte列</returns>
    public byte[] ReadBinary(string logicalPath) => _core.ReadAsset(AssetPath.Normalize(logicalPath));
    /// <summary>
    /// 指定Assetが存在するか確認する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool Exists(string logicalPath) => _core.AssetExists(AssetPath.Normalize(logicalPath));
    /// <summary>
    /// Pack内のUTF-8テキストを読み取る。
    /// </summary>
    /// <param name="logicalPath">Pack内のPath</param>
    /// <returns>読み取ったテキスト</returns>
    public string ReadText(string logicalPath) => textSource?.Invoke(AssetPath.Normalize(logicalPath)) ?? Encoding.UTF8.GetString(ReadBinary(logicalPath));

}
