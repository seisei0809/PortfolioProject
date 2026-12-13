using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Assets;

/// <summary>
/// Scene開始前に必要なAsset Requestをまとめ、Load進捗と完了状態を管理する。
/// </summary>
[SceneComponent("AssetPreloader")]
public sealed class AssetPreloader : Component {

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
    /// 読み込むEffekseer Effectのパック内Path一覧を保持する。Loading画面の進捗に含まれる。
    /// </summary>
    [SerializeField]
    private List<string> effekseer = [];
    /// <summary>
    /// Textureと投影用PSOまで準備するMaterialのPath一覧を保持する。
    /// </summary>
    [SerializeField]
    private List<string> decalMaterials = [];
    /// <summary>
    /// 共通ロードでNativeまで準備するMaterialの一覧を保持する。
    /// </summary>
    [SerializeField]
    private List<string> materials = [];
    /// <summary>
    /// 起動時にPack内から展開するフォルダと末尾の条件を保持する。
    /// </summary>
    [SerializeField]
    private AssetPreloadFolders folders = new();
    /// <summary>
    /// Start時に自動でLoadを開始するかを保持する。
    /// </summary>
    [SerializeField]
    private bool autoStart = true;
    /// <summary>
    /// 読込失敗を共通ロード画面へ渡すかを保持する。
    /// </summary>
    [SerializeField]
    private bool captureFailures = false;
    /// <summary>
    /// 1FrameでMain Threadへ確定する準備数の上限を保持する。
    /// </summary>
    [SerializeField]
    private int preparationsPerFrame = int.MaxValue;

    /// <summary>
    /// Load Startedを保持する。
    /// </summary>
    private bool _loadStarted;
    /// <summary>
    /// このSceneで要求したAssetの読込がすべて成功したことを保持する。
    /// </summary>
    private bool _assetsLoaded;
    /// <summary>
    /// Main Threadで進める未完了の準備を保持する。
    /// </summary>
    private readonly List<IAssetPreparation> _preparations = [];
    /// <summary>
    /// 登録した準備の総数を保持する。
    /// </summary>
    private int _preparationCount;
    /// <summary>
    /// 完了した準備の数を保持する。
    /// </summary>
    private int _preparedCount;

    /// <summary>
    /// Total Countを取得する。
    /// </summary>
    public int TotalCount => models.Count + audio.Count + textures.Count + fonts.Count + _preparationCount;
    /// <summary>
    /// Has Startedを取得する。
    /// </summary>
    public bool HasStarted => _loadStarted;
    /// <summary>
    /// 共通ロード画面へ通知する失敗を取得する。
    /// </summary>
    public Exception? Failure { get; private set; }
    /// <summary>
    /// Loaded Countを取得する。
    /// </summary>
    public int LoadedCount {

        get {

            if (_assetsLoaded) {

                return models.Count + audio.Count + textures.Count + fonts.Count + _preparedCount;

            }

            int count = _preparedCount;
            for (int index = 0; index < models.Count; ++index) {

                ModelPreloadRequest request = models[index];
                if (Assets.GetModelLoadState(logicalPath: request.Path, useSkinning: request.Skinning,
                    useMorphTargets: request.MorphTargets) == AssetLoadState.Loaded) {

                    ++count;

                }

            }

            for (int index = 0; index < audio.Count; ++index) {

                AudioPreloadRequest request = audio[index];
                if (Assets.GetAudioLoadState(logicalPath: request.Path, spatial: request.Spatial) == AssetLoadState.Loaded) {

                    ++count;

                }

            }

            for (int index = 0; index < textures.Count; ++index) {

                if (Assets.GetTextureLoadState(textures[index]) == AssetLoadState.Loaded) {

                    ++count;

                }

            }

            for (int index = 0; index < fonts.Count; ++index) {

                if (Assets.GetFontLoadState(fonts[index]) == AssetLoadState.Loaded) {

                    ++count;

                }

            }

            return count;

        }

    }
    /// <summary>
    /// Failed Countを取得する。
    /// </summary>
    public int FailedCount {

        get {

            if (_assetsLoaded) {

                return 0;

            }

            int count = 0;
            for (int index = 0; index < models.Count; ++index) {

                ModelPreloadRequest request = models[index];
                if (Assets.GetModelLoadState(logicalPath: request.Path, useSkinning: request.Skinning,
                    useMorphTargets: request.MorphTargets) == AssetLoadState.Failed) {

                    ++count;

                }

            }

            for (int index = 0; index < audio.Count; ++index) {

                AudioPreloadRequest request = audio[index];
                if (Assets.GetAudioLoadState(logicalPath: request.Path, spatial: request.Spatial) == AssetLoadState.Failed) {

                    ++count;

                }

            }

            for (int index = 0; index < textures.Count; ++index) {

                if (Assets.GetTextureLoadState(textures[index]) == AssetLoadState.Failed) {

                    ++count;

                }

            }

            for (int index = 0; index < fonts.Count; ++index) {

                if (Assets.GetFontLoadState(fonts[index]) == AssetLoadState.Failed) {

                    ++count;

                }

            }

            return count;

        }

    }
    /// <summary>
    /// 読み込みの進み（0〜1）を取得する。
    /// </summary>
    public float Progress => TotalCount == 0 ? 1.0f : (float)LoadedCount / TotalCount;
    /// <summary>
    /// Loadedかどうかを取得する。
    /// </summary>
    public bool IsLoaded {

        get {

            if (Failure is not null) {

                return false;

            }
            if (_preparations.Count > 0) {

                return false;

            }

            if (_assetsLoaded) {

                return true;

            }

            for (int index = 0; index < models.Count; ++index) {

                ModelPreloadRequest request = models[index];
                if (!Assets.IsModelLoaded(logicalPath: request.Path, useSkinning: request.Skinning,
                    useMorphTargets: request.MorphTargets)) {

                    return false;

                }

            }

            for (int index = 0; index < audio.Count; ++index) {

                AudioPreloadRequest request = audio[index];
                if (!Assets.IsAudioLoaded(logicalPath: request.Path, spatial: request.Spatial)) {

                    return false;

                }

            }

            for (int index = 0; index < textures.Count; ++index) {

                if (!Assets.IsTextureLoaded(textures[index])) {

                    return false;

                }

            }

            for (int index = 0; index < fonts.Count; ++index) {

                if (!Assets.IsFontLoaded(fonts[index])) {

                    return false;

                }

            }

            _assetsLoaded = true;
            return true;

        }

    }
    /// <summary>
    /// Loading Countを取得する。
    /// </summary>
    public int LoadingCount {

        get {

            if (_assetsLoaded) {

                return _preparations.Count;

            }

            int count = _preparations.Count;
            for (int index = 0; index < models.Count; ++index) {

                ModelPreloadRequest request = models[index];
                if (Assets.GetModelLoadState(logicalPath: request.Path, useSkinning: request.Skinning,
                    useMorphTargets: request.MorphTargets) == AssetLoadState.Loading) {

                    ++count;

                }

            }

            for (int index = 0; index < audio.Count; ++index) {

                AudioPreloadRequest request = audio[index];
                if (Assets.GetAudioLoadState(logicalPath: request.Path, spatial: request.Spatial) == AssetLoadState.Loading) {

                    ++count;

                }

            }

            for (int index = 0; index < textures.Count; ++index) {

                if (Assets.GetTextureLoadState(textures[index]) == AssetLoadState.Loading) {

                    ++count;

                }

            }

            for (int index = 0; index < fonts.Count; ++index) {

                if (Assets.GetFontLoadState(fonts[index]) == AssetLoadState.Loading) {

                    ++count;

                }

            }

            return count;

        }

    }

    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public override void Start() {

        if (autoStart) {

            BeginLoad();

        }

    }
    /// <summary>
    /// Main Threadの準備をロード進捗へ登録する。
    /// </summary>
    /// <param name="preparation">所有元が解放する準備処理</param>
    public void RegisterPreparation(IAssetPreparation preparation) {

        ArgumentValidation.NotNull(preparation);
        if (_preparations.Contains(preparation)) {

            return;

        }

        _preparations.Add(preparation);
        ++_preparationCount;

    }
    /// <summary>
    /// Scene終了時に登録元への参照を解除する。Resourceの解放は所有元へ任せる。
    /// </summary>
    public override void OnDestroy() {

        _preparations.Clear();

    }
    /// <summary>
    /// Loadを開始するための状態を準備する。
    /// </summary>
    public void BeginLoad() {

        if (_loadStarted) {

            return;

        }

        try {

            ResolveFolderRequests();

        }
        catch (Exception exception) when (captureFailures) {

            Failure = exception;
            Console.Error.WriteLine(exception);
            return;

        }
        _loadStarted = true;
        _assetsLoaded = false;
        foreach (string path in materials) {

            RegisterPreparation(new MaterialAssetPreparation(Assets, Core, path));

        }
        foreach (string path in decalMaterials) {

            RegisterPreparation(new DecalMaterialPreparation(Assets, Core, path));

        }
        // Effekseer EffectのTexture生成はMain Threadで行うため、進捗に数える準備処理として登録する。
        foreach (string effectPath in effekseer) {

            RegisterPreparation(new EffekseerPreparation(Assets, effectPath));

        }

        for (int index = 0; index < models.Count; ++index) {

            ModelPreloadRequest request = models[index];
            Assets.LoadModelAsync(logicalPath: request.Path, useSkinning: request.Skinning, useMorphTargets: request.MorphTargets);

        }

        for (int index = 0; index < audio.Count; ++index) {

            AudioPreloadRequest request = audio[index];
            Assets.LoadAudioAsync(logicalPath: request.Path, spatial: request.Spatial);

        }

        for (int index = 0; index < textures.Count; ++index) {

            Assets.LoadTextureAsync(textures[index]);

        }

        for (int index = 0; index < fonts.Count; ++index) {

            Assets.LoadFontAsync(fonts[index]);

        }

    }
    /// <summary>
    /// フォルダと末尾の指定を既存の準備要求へ展開し、重複を取り除く。
    /// </summary>
    private void ResolveFolderRequests() {

        models = models.Concat(folders.Models.SelectMany(request => Assets.GetFiles(request.Path, request.Suffix)
            .Select(path => new ModelPreloadRequest { Path = path, Skinning = request.Skinning, MorphTargets = request.MorphTargets })))
            .DistinctBy(request => (AssetPath.Normalize(request.Path), request.Skinning, request.MorphTargets)).ToList();
        audio = audio.Concat(folders.Audio.SelectMany(request => Assets.GetFiles(request.Path, request.Suffix)
            .Select(path => new AudioPreloadRequest { Path = path, Spatial = request.Spatial })))
            .DistinctBy(request => (AssetPath.Normalize(request.Path), request.Spatial)).ToList();
        textures = textures.Concat(SelectPaths(folders.Textures)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        fonts = fonts.Concat(SelectPaths(folders.Fonts)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        effekseer = effekseer.Concat(SelectPaths(folders.Effekseer)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        materials = materials.Concat(SelectPaths(folders.Materials)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        decalMaterials = decalMaterials.Concat(SelectPaths(folders.DecalMaterials)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    }
    /// <summary>
    /// 各検索条件に一致するPathを取得する。
    /// </summary>
    /// <param name="requests">フォルダと末尾の条件一覧</param>
    /// <returns>条件に一致するPack内Path</returns>
    private IEnumerable<string> SelectPaths(IEnumerable<AssetFolderRequest> requests) => requests.SelectMany(request => Assets.GetFiles(request.Path,
        request.Suffix));
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (Failure is not null) {

            return;

        }
        try {

            UpdatePreparations();

        }
        catch (Exception exception) when (captureFailures) {

            Failure = exception;
            Console.Error.WriteLine(exception);

        }

    }
    /// <summary>
    /// 準備を分割して進め、非同期の失敗も確認する。
    /// </summary>
    private void UpdatePreparations() {

        if (!_loadStarted) {

            return;

        }

        // Assetの読込だけでなく、表示InstanceとPSOの確定も進捗へ含める。
        foreach (IAssetPreparation preparation in _preparations.Take(Math.Max(1, preparationsPerFrame)).ToArray()) {

            if (preparation.TryPrepare()) {

                _preparations.Remove(preparation);
                ++_preparedCount;

            }

        }

        // 読込成功はAssetManagerの寿命中に失敗へ戻らない。追加の準備は上で引き続き進める。
        if (_assetsLoaded) {

            return;

        }

        // Preloader自身しか参照しないAssetでも、Worker Threadの失敗を見落とさない。
        for (int index = 0; index < models.Count; ++index) {

            ModelPreloadRequest request = models[index];
            Assets.ThrowIfModelLoadFailed(logicalPath: request.Path, useSkinning: request.Skinning, useMorphTargets: request.MorphTargets);

        }

        for (int index = 0; index < audio.Count; ++index) {

            AudioPreloadRequest request = audio[index];
            Assets.ThrowIfAudioLoadFailed(logicalPath: request.Path, spatial: request.Spatial);

        }

        for (int index = 0; index < textures.Count; ++index) {

            Assets.ThrowIfTextureLoadFailed(textures[index]);

        }

        for (int index = 0; index < fonts.Count; ++index) {

            Assets.ThrowIfFontLoadFailed(fonts[index]);

        }

    }

}
