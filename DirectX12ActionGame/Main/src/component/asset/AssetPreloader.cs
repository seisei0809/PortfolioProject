using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Assets;

/// <summary>
/// 非同期Model準備に必要なPathとSkinning・Morph条件を保持する。
/// </summary>
public sealed class ModelPreloadRequest
{
    /// <summary>
    /// Pathを取得または設定する。
    /// </summary>
    public string Path { get; set; } = string.Empty;
    /// <summary>
    /// Skinningを取得または設定する。
    /// </summary>
    public bool Skinning { get; set; }
    /// <summary>
    /// Morph Targetsを取得または設定する。
    /// </summary>
    public bool MorphTargets { get; set; }
}

/// <summary>
/// 非同期Audio準備に必要なPathとSpatial条件を保持する。
/// </summary>
public sealed class AudioPreloadRequest
{
    /// <summary>
    /// Pathを取得または設定する。
    /// </summary>
    public string Path { get; set; } = string.Empty;
    /// <summary>
    /// Spatialを取得または設定する。
    /// </summary>
    public bool Spatial { get; set; }
}

/// <summary>
/// Scene開始前に必要なAsset Requestをまとめ、Load進捗と完了状態を管理する。
/// </summary>
[SceneComponent("AssetPreloader")]
public sealed class AssetPreloader : Component
{
    /// <summary>
    /// 非同期準備するModel Request一覧を保持する。
    /// </summary>
    [SerializeField]
    private List<ModelPreloadRequest> models = [];
    /// <summary>
    /// 非同期準備するAudio Request一覧を保持する。
    /// </summary>
    [SerializeField]
    private List<AudioPreloadRequest> audio = [];
    /// <summary>
    /// 非同期準備するTexture Path一覧を保持する。
    /// </summary>
    [SerializeField]
    private List<string> textures = [];
    /// <summary>
    /// 非同期準備するFont Path一覧を保持する。
    /// </summary>
    [SerializeField]
    private List<string> fonts = [];
    /// <summary>
    /// Start時に自動でLoadを開始するかを保持する。
    /// </summary>
    [SerializeField]
    private bool autoStart = true;

    /// <summary>
    /// Load Startedを保持する。
    /// </summary>
    private bool _loadStarted;

    /// <summary>
    /// Total Countを取得する。
    /// </summary>
    public int TotalCount => models.Count + audio.Count + textures.Count + fonts.Count;
    /// <summary>
    /// Has Startedを取得する。
    /// </summary>
    public bool HasStarted => _loadStarted;
    /// <summary>
    /// Loaded Countを取得する。
    /// </summary>
    public int LoadedCount
    {
        get
        {
            /// <summary>
            /// countを保持する。
            /// </summary>
            int count = 0;
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < models.Count; ++index)
            {
                /// <summary>
                /// requestを保持する。
                /// </summary>
                ModelPreloadRequest request = models[index];
                if (Assets.GetModelLoadState(request.Path, request.Skinning, request.MorphTargets) ==
                    AssetLoadState.Loaded)
                {
                    ++count;
                }
            }
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < audio.Count; ++index)
            {
                /// <summary>
                /// requestを保持する。
                /// </summary>
                AudioPreloadRequest request = audio[index];
                if (Assets.GetAudioLoadState(request.Path, request.Spatial) == AssetLoadState.Loaded)
                {
                    ++count;
                }
            }
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < textures.Count; ++index)
            {
                if (Assets.GetTextureLoadState(textures[index]) == AssetLoadState.Loaded)
                {
                    ++count;
                }
            }
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < fonts.Count; ++index)
            {
                if (Assets.GetFontLoadState(fonts[index]) == AssetLoadState.Loaded)
                {
                    ++count;
                }
            }
            return count;
        }
    }
    /// <summary>
    /// Failed Countを取得する。
    /// </summary>
    public int FailedCount
    {
        get
        {
            /// <summary>
            /// countを保持する。
            /// </summary>
            int count = 0;
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < models.Count; ++index)
            {
                /// <summary>
                /// requestを保持する。
                /// </summary>
                ModelPreloadRequest request = models[index];
                if (Assets.GetModelLoadState(request.Path, request.Skinning, request.MorphTargets) ==
                    AssetLoadState.Failed)
                {
                    ++count;
                }
            }
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < audio.Count; ++index)
            {
                /// <summary>
                /// requestを保持する。
                /// </summary>
                AudioPreloadRequest request = audio[index];
                if (Assets.GetAudioLoadState(request.Path, request.Spatial) == AssetLoadState.Failed)
                {
                    ++count;
                }
            }
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < textures.Count; ++index)
            {
                if (Assets.GetTextureLoadState(textures[index]) == AssetLoadState.Failed)
                {
                    ++count;
                }
            }
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < fonts.Count; ++index)
            {
                if (Assets.GetFontLoadState(fonts[index]) == AssetLoadState.Failed)
                {
                    ++count;
                }
            }
            return count;
        }
    }
    /// <summary>
    /// Progressを取得する。
    /// </summary>
    public float Progress => TotalCount == 0 ? 1.0f : (float)LoadedCount / TotalCount;
    /// <summary>
    /// Loadedかどうかを取得する。
    /// </summary>
    public bool IsLoaded
    {
        get
        {
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < models.Count; ++index)
            {
                /// <summary>
                /// requestを保持する。
                /// </summary>
                ModelPreloadRequest request = models[index];
                if (!Assets.IsModelLoaded(request.Path, request.Skinning, request.MorphTargets))
                {
                    return false;
                }
            }
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < audio.Count; ++index)
            {
                /// <summary>
                /// requestを保持する。
                /// </summary>
                AudioPreloadRequest request = audio[index];
                if (!Assets.IsAudioLoaded(request.Path, request.Spatial))
                {
                    return false;
                }
            }
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < textures.Count; ++index)
            {
                if (!Assets.IsTextureLoaded(textures[index]))
                {
                    return false;
                }
            }
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < fonts.Count; ++index)
            {
                if (!Assets.IsFontLoaded(fonts[index]))
                {
                    return false;
                }
            }
            return true;
        }
    }
    /// <summary>
    /// Loading Countを取得する。
    /// </summary>
    public int LoadingCount
    {
        get
        {
            /// <summary>
            /// countを保持する。
            /// </summary>
            int count = 0;
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < models.Count; ++index)
            {
                /// <summary>
                /// requestを保持する。
                /// </summary>
                ModelPreloadRequest request = models[index];
                if (Assets.GetModelLoadState(request.Path, request.Skinning, request.MorphTargets) ==
                    AssetLoadState.Loading)
                {
                    ++count;
                }
            }
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < audio.Count; ++index)
            {
                /// <summary>
                /// requestを保持する。
                /// </summary>
                AudioPreloadRequest request = audio[index];
                if (Assets.GetAudioLoadState(request.Path, request.Spatial) == AssetLoadState.Loading)
                {
                    ++count;
                }
            }
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < textures.Count; ++index)
            {
                if (Assets.GetTextureLoadState(textures[index]) == AssetLoadState.Loading)
                {
                    ++count;
                }
            }
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < fonts.Count; ++index)
            {
                if (Assets.GetFontLoadState(fonts[index]) == AssetLoadState.Loading)
                {
                    ++count;
                }
            }
            return count;
        }
    }

    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start()
    {
        if (autoStart)
        {
            BeginLoad();
        }
    }
    /// <summary>
    /// Loadを開始するための状態を準備する。
    /// </summary>
    public void BeginLoad()
    {
        if (_loadStarted)
        {
            return;
        }
        _loadStarted = true;

        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < models.Count; ++index)
        {
            /// <summary>
            /// requestを保持する。
            /// </summary>
            ModelPreloadRequest request = models[index];
            Assets.LoadModelAsync(request.Path, request.Skinning, request.MorphTargets);
        }
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < audio.Count; ++index)
        {
            /// <summary>
            /// requestを保持する。
            /// </summary>
            AudioPreloadRequest request = audio[index];
            Assets.LoadAudioAsync(request.Path, request.Spatial);
        }
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < textures.Count; ++index)
        {
            Assets.LoadTextureAsync(textures[index]);
        }
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < fonts.Count; ++index)
        {
            Assets.LoadFontAsync(fonts[index]);
        }
    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds)
    {
        if (!_loadStarted)
        {
            return;
        }

        // Preloader自身しか参照しないAssetでも、Worker Threadの失敗を見落とさない。
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < models.Count; ++index)
        {
            /// <summary>
            /// requestを保持する。
            /// </summary>
            ModelPreloadRequest request = models[index];
            Assets.ThrowIfModelLoadFailed(request.Path, request.Skinning, request.MorphTargets);
        }
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < audio.Count; ++index)
        {
            /// <summary>
            /// requestを保持する。
            /// </summary>
            AudioPreloadRequest request = audio[index];
            Assets.ThrowIfAudioLoadFailed(request.Path, request.Spatial);
        }
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < textures.Count; ++index)
        {
            Assets.ThrowIfTextureLoadFailed(textures[index]);
        }
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < fonts.Count; ++index)
        {
            Assets.ThrowIfFontLoadFailed(fonts[index]);
        }
    }

}
