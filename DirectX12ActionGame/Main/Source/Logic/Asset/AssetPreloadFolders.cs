namespace Seisei3DActionGame.Assets;

/// <summary>
/// フォルダ以下から選ぶPathと、拡張子を含む末尾条件を保持する。
/// </summary>
public sealed class AssetFolderRequest {

    /// <summary>
    /// 下位フォルダも含めて検索するPack内の基準フォルダを取得または設定する。
    /// </summary>
    public string Path { get; set; } = string.Empty;
    /// <summary>
    /// .font.jsonなどの末尾条件を取得または設定する。
    /// </summary>
    public string Suffix { get; set; } = string.Empty;

}

/// <summary>
/// Asset種別ごとに、フォルダと末尾でまとめて準備する条件を保持する。
/// </summary>
public sealed class AssetPreloadFolders {

    /// <summary>
    /// モデルの検索条件とSkinning・Morph設定を取得または設定する。
    /// </summary>
    public List<ModelPreloadRequest> Models { get; set; } = [];
    /// <summary>
    /// 音声の検索条件と空間音響設定を取得または設定する。
    /// </summary>
    public List<AudioPreloadRequest> Audio { get; set; } = [];
    /// <summary>
    /// テクスチャの検索条件を取得または設定する。
    /// </summary>
    public List<AssetFolderRequest> Textures { get; set; } = [];
    /// <summary>
    /// フォント設定の検索条件を取得または設定する。
    /// </summary>
    public List<AssetFolderRequest> Fonts { get; set; } = [];
    /// <summary>
    /// Effekseerの検索条件を取得または設定する。
    /// </summary>
    public List<AssetFolderRequest> Effekseer { get; set; } = [];
    /// <summary>
    /// Material設定の検索条件を取得または設定する。
    /// </summary>
    public List<AssetFolderRequest> Materials { get; set; } = [];
    /// <summary>
    /// 投影Material設定の検索条件を取得または設定する。
    /// </summary>
    public List<AssetFolderRequest> DecalMaterials { get; set; } = [];

}
