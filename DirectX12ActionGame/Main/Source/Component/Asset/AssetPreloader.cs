using Seisei3DActionGame.Framework;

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
public sealed class AudioPreloadRequest {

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
/// Effekseer EffectをMain Threadで読み込み、AssetManagerのCacheへ入れる準備処理を表す。
/// </summary>
internal sealed class EffekseerPreparation : IAssetPreparation {

    /// <summary>
    /// 読込先のAssetManagerを保持する。
    /// </summary>
    private readonly AssetManager _assets;
    /// <summary>
    /// 読み込むEffect FileのPack内Pathを保持する。
    /// </summary>
    private readonly string _path;

    /// <summary>
    /// EffekseerPreparationを初期化する。
    /// </summary>
    /// <param name = "assets">読込先のAssetManager</param>
    /// <param name = "path">Pack内のEffect File Path</param>
    internal EffekseerPreparation(AssetManager assets, string path) {

        _assets = assets;
        _path = path;

    }

    /// <summary>
    /// Effectを読み込み、完了を知らせる。
    /// </summary>
    /// <returns>読み込めたらtrue。失敗時は例外を投げる</returns>
    public bool TryPrepare() {

        _assets.TryLoadEffekseer(_path);
        return true;

    }

}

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
    /// Start時に自動でLoadを開始するかを保持する。
    /// </summary>
    [SerializeField]
    private bool autoStart = true;

    /// <summary>
    /// Load Startedを保持する。
    /// </summary>
    private bool _loadStarted;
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
    /// Loaded Countを取得する。
    /// </summary>
    public int LoadedCount {

        get {

            int count = _preparedCount;
            for (int index = 0; index < models.Count; ++index) {

                ModelPreloadRequest request = models[index];
                if (Assets.GetModelLoadState(logicalPath: request.Path, useSkinning: request.Skinning, useMorphTargets: request.MorphTargets) == AssetLoadState.Loaded) {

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

            int count = 0;
            for (int index = 0; index < models.Count; ++index) {

                ModelPreloadRequest request = models[index];
                if (Assets.GetModelLoadState(logicalPath: request.Path, useSkinning: request.Skinning, useMorphTargets: request.MorphTargets) == AssetLoadState.Failed) {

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
    /// Progressを取得する。
    /// </summary>
    public float Progress => TotalCount == 0 ? 1.0f : (float)LoadedCount / TotalCount;
    /// <summary>
    /// Loadedかどうかを取得する。
    /// </summary>
    public bool IsLoaded {

        get {

            if (_preparations.Count > 0) {

                return false;

            }

            for (int index = 0; index < models.Count; ++index) {

                ModelPreloadRequest request = models[index];
                if (!Assets.IsModelLoaded(logicalPath: request.Path, useSkinning: request.Skinning, useMorphTargets: request.MorphTargets)) {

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

            return true;

        }

    }
    /// <summary>
    /// Loading Countを取得する。
    /// </summary>
    public int LoadingCount {

        get {

            int count = _preparations.Count;
            for (int index = 0; index < models.Count; ++index) {

                ModelPreloadRequest request = models[index];
                if (Assets.GetModelLoadState(logicalPath: request.Path, useSkinning: request.Skinning, useMorphTargets: request.MorphTargets) == AssetLoadState.Loading) {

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
    /// <param name = "preparation">所有元が解放する準備処理</param>
    public void RegisterPreparation(IAssetPreparation preparation) {

        ArgumentNullException.ThrowIfNull(preparation);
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

        _loadStarted = true;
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
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (!_loadStarted) {

            return;

        }

        // Assetの読込だけでなく、表示InstanceとPSOの確定も進捗へ含める。
        foreach (IAssetPreparation preparation in _preparations.ToArray()) {

            if (preparation.TryPrepare()) {

                _preparations.Remove(preparation);
                ++_preparedCount;

            }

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
