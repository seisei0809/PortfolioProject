using Seisei3DActionGame.Debugging;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Assets;

/// <summary>
/// AssetLoadStateで使用する列挙値を定義する。
/// </summary>
public enum AssetLoadState {

    NotRequested,
    Loading,
    Loaded,
    Failed

}

/// <summary>
/// Pack内のResourceと設定Cacheを所有し、解放前に準備Workerの完了を待つ。
/// </summary>
public sealed class AssetManager : IDisposable {

    /// <summary>
    /// Native Resourceを作るCoreRuntimeを保持する。
    /// </summary>
    private readonly CoreRuntime _core;
    /// <summary>
    /// Packから直接読む読み取り口を保持する。
    /// </summary>
    private readonly CoreAssetReader _reader;
    /// <summary>
    /// 読み込みの要求の一覧の読み書きを排他する錠を保持する。
    /// </summary>
    private readonly object _loadRequestsSync = new();
    /// <summary>
    /// Load Requestsを保持する。
    /// </summary>
    private readonly Dictionary<string, LoadRequest> _loadRequests = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// 読み込んだMaterialを、Pathで引けるように保持する。
    /// </summary>
    private readonly Dictionary<string, Material> _materials = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Fonts Syncを保持する。
    /// </summary>
    private readonly object _fontsSync = new();
    /// <summary>
    /// 読み込んだFontを、Pathで引けるように保持する。
    /// </summary>
    private readonly Dictionary<string, FontResource> _fonts = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Load済みEffekseer Effectを保持する。
    /// </summary>
    private readonly Dictionary<string, EffekseerEffect> _effekseerEffects = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Pack内に見つからず、すでにログを出したEffekseer Effectのpathを保持する。
    /// </summary>
    private readonly HashSet<string> _missingEffekseer = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Disposeしたかを保持する。
    /// </summary>
    private bool _disposed;
    /// <summary>
    /// 同じPackと型で共有する読み込み済みの設定Assetを保持する。
    /// </summary>
    private readonly Dictionary<(Type Type, string Path), object> _dataAssets = new();
    /// <summary>
    /// 設定Assetの生成と解放を直列化するLockを保持する。
    /// </summary>
    private readonly object _dataAssetsSync = new();

    /// <summary>
    /// Loading Countを取得する。
    /// </summary>
    public int LoadingCount {

        get {

            lock (_loadRequestsSync) {

                return _loadRequests.Values.Count(request => request.State == AssetLoadState.Loading);

            }

        }

    }
    /// <summary>
    /// Requested Countを取得する。
    /// </summary>
    public int RequestedCount {

        get {

            lock (_loadRequestsSync) {

                return _loadRequests.Count;

            }

        }

    }
    /// <summary>
    /// Loaded Countを取得する。
    /// </summary>
    public int LoadedCount {

        get {

            lock (_loadRequestsSync) {

                return _loadRequests.Values.Count(request => request.State == AssetLoadState.Loaded);

            }

        }

    }
    /// <summary>
    /// Failed Countを取得する。
    /// </summary>
    public int FailedCount {

        get {

            lock (_loadRequestsSync) {

                return _loadRequests.Values.Count(request => request.State == AssetLoadState.Failed);

            }

        }

    }
    /// <summary>
    /// 要求済みAssetのうち、準備に成功した件数の割合を取得する。要求0件では1を返す。
    /// </summary>
    public float Progress {

        get {

            lock (_loadRequestsSync) {

                if (_loadRequests.Count == 0) {

                    return 1.0f;

                }

                int loadedCount = _loadRequests.Values.Count(request => request.State == AssetLoadState.Loaded);
                return (float)loadedCount / _loadRequests.Count;

            }

        }

    }
    /// <summary>
    /// 要求済みAssetがすべて準備済みかを取得する。失敗した要求は完了として数えない。
    /// </summary>
    public bool AllRequestedAssetsLoaded {

        get {

            lock (_loadRequestsSync) {

                return _loadRequests.Values.All(request => request.State == AssetLoadState.Loaded);

            }

        }

    }
    /// <summary>
    /// AssetManagerを初期化する。
    /// </summary>
    /// <param name="core">Coreの実行基盤</param>
    /// <param name="reader">Assetの読込元</param>
    public AssetManager(CoreRuntime core, CoreAssetReader reader) {

        _core = core ?? throw new ArgumentNullException(nameof(core), "参照にはnullを指定できません。");
        _reader = reader ?? throw new ArgumentNullException(nameof(reader), "参照にはnullを指定できません。");

    }
    /// <summary>
    /// 指定フォルダ以下から、末尾が一致するAssetだけを名前順で取得する。
    /// </summary>
    /// <param name="directory">基準フォルダ。空またはドットならPack全体</param>
    /// <param name="suffix">ピリオドから始まる末尾文字列。複合拡張子も指定可能</param>
    /// <returns>大文字小文字を区別せず末尾が一致したPath一覧</returns>
    public IReadOnlyList<string> GetFiles(string directory, string suffix) {

        ArgumentValidation.NotNull(directory);
        if (string.IsNullOrWhiteSpace(suffix) || !suffix.StartsWith('.') || suffix.IndexOfAny(['/', '\\', '*', '?', '\0']) >= 0) {

            throw new ArgumentException("拡張子には.font.jsonのような固定の接尾辞を指定してください。", nameof(suffix));

        }
        return _reader.GetFiles(directory).Where(path => path.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)).ToArray();

    }
    /// <summary>
    /// 指定Assetが存在するか確認する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool Exists(string logicalPath) => _reader.Exists(AssetPath.Normalize(logicalPath));
    /// <summary>
    /// Binaryを読み取る。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>AssetのByte列</returns>
    public byte[] ReadBinary(string logicalPath) => _reader.ReadBinary(AssetPath.Normalize(logicalPath));
    /// <summary>
    /// Textを読み取る。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>Assetの文字列</returns>
    public string ReadText(string logicalPath) => _reader.ReadText(AssetPath.Normalize(logicalPath));
    /// <summary>
    /// Sceneを読み込む。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <param name="registry">Scene JSONのComponent型を解決するComponentRegistry</param>
    public Scene LoadScene(string logicalPath, ComponentRegistry? registry = null) => SceneLoader.Load(ReadText(logicalPath), registry);
    /// <summary>
    /// 次の生成から設定を読み直す。使用中の設定自体は書き換えない。
    /// </summary>
    public void InvalidateDataCache() {

        lock (_dataAssetsSync) {

            _dataAssets.Clear();

        }

    }
    /// <summary>
    /// 正規化したPathと型で設定Assetを共有する。読込失敗はCacheへ残さない。
    /// </summary>
    /// <typeparam name="T">読み込み後に共有する設定型</typeparam>
    /// <param name="logicalPath">Pack内の設定Path</param>
    /// <param name="load">初回だけ実行する解析と検証</param>
    /// <returns>このAssetManagerが所有する解析済みの設定</returns>
    public T GetOrLoadData<T>(string logicalPath, Func<string, T> load) where T : class {

        ArgumentValidation.NotNull(load);
        string path = NormalizeExistingPath(logicalPath);
        lock (_dataAssetsSync) {

            ArgumentValidation.NotDisposed(_disposed, this);
            var key = (typeof(T), path);
            if (_dataAssets.TryGetValue(key, out object? existing)) {

                return (T)existing;

            }

            T result = load(path) ?? throw new InvalidDataException($"アセットの解析結果がnullです: {path}");
            _dataAssets.Add(key, result);
            return result;

        }

    }
    /// <summary>
    /// 同じPathとSkinning設定のModel読込を非同期で開始する。
    /// </summary>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    /// <param name="useSkinning">UseSkinning</param>
    /// <param name="useMorphTargets">UseMorphTargets</param>
    public void LoadModelAsync(string logicalPath, bool useSkinning = false, bool useMorphTargets = false) {

        // 入力を検証して、必要なAsset準備処理を開始する。
        string path = NormalizeExistingPath(logicalPath);
        string requestKey = BuildModelRequestKey(path, useSkinning, useMorphTargets);
        StartRequest(requestKey, $"Model:{Path.GetFileName(path)}", () => _core.PrepareModelAsset(path, useSkinning, useMorphTargets));

    }
    /// <summary>
    /// Modelの非同期準備の現在状態を取得する。
    /// </summary>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    /// <param name="useSkinning">UseSkinning</param>
    /// <param name="useMorphTargets">UseMorphTargets</param>
    /// <returns>GetModelLoadStateの処理結果</returns>
    public AssetLoadState GetModelLoadState(string logicalPath, bool useSkinning = false, bool useMorphTargets = false) {

        return GetLoadState(BuildModelRequestKey(AssetPath.Normalize(logicalPath), useSkinning, useMorphTargets));

    }
    /// <summary>
    /// Modelの非同期準備が完了したかを判定する。
    /// </summary>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    /// <param name="useSkinning">UseSkinning</param>
    /// <param name="useMorphTargets">UseMorphTargets</param>
    /// <returns>IsModelLoadedの処理結果</returns>
    public bool IsModelLoaded(string logicalPath, bool useSkinning = false, bool useMorphTargets = false) {

        return GetModelLoadState(logicalPath: logicalPath, useSkinning: useSkinning,
            useMorphTargets: useMorphTargets) == AssetLoadState.Loaded;

    }
    /// <summary>
    /// Model読込の失敗情報を例外として通知する。
    /// </summary>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    /// <param name="useSkinning">UseSkinning</param>
    /// <param name="useMorphTargets">UseMorphTargets</param>
    public void ThrowIfModelLoadFailed(string logicalPath, bool useSkinning = false, bool useMorphTargets = false) {

        ThrowIfLoadFailed(BuildModelRequestKey(AssetPath.Normalize(logicalPath), useSkinning, useMorphTargets));

    }
    /// <summary>
    /// Texture Asyncを読み込む。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public void LoadTextureAsync(string logicalPath) {

        // 入力を検証して、必要なAsset準備処理を開始する。
        string path = NormalizeExistingPath(logicalPath);
        string requestKey = BuildTextureRequestKey(path);
        StartRequest(requestKey, $"Texture:{Path.GetFileName(path)}", () => _core.PrepareTextureAsset(path));

    }
    /// <summary>
    /// Textureの読み込みの状態を取得する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public AssetLoadState GetTextureLoadState(string logicalPath) => GetLoadState(BuildTextureRequestKey(AssetPath.Normalize(logicalPath)));
    /// <summary>
    /// Texture Loadedかどうかを確認する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsTextureLoaded(string logicalPath) => GetTextureLoadState(logicalPath) == AssetLoadState.Loaded;
    /// <summary>
    /// Textureの読み込みに失敗していれば例外にする。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public void ThrowIfTextureLoadFailed(string logicalPath) => ThrowIfLoadFailed(BuildTextureRequestKey(AssetPath.Normalize(logicalPath)));
    /// <summary>
    /// 同じPathと空間音響設定のAudio読込を非同期で開始する。
    /// </summary>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    /// <param name="spatial">Spatial</param>
    public void LoadAudioAsync(string logicalPath, bool spatial = false) {

        // 入力を検証して、必要なAsset準備処理を開始する。
        string path = NormalizeExistingPath(logicalPath);
        string requestKey = BuildAudioRequestKey(path, spatial);
        StartRequest(requestKey, $"Audio:{Path.GetFileName(path)}", () => _core.PrepareAudioAsset(path, spatial));

    }
    /// <summary>
    /// Audioの非同期準備の現在状態を取得する。
    /// </summary>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    /// <param name="spatial">Spatial</param>
    /// <returns>GetAudioLoadStateの処理結果</returns>
    public AssetLoadState GetAudioLoadState(string logicalPath, bool spatial = false) {

        return GetLoadState(BuildAudioRequestKey(AssetPath.Normalize(logicalPath), spatial));

    }
    /// <summary>
    /// Audioの非同期準備が完了したかを判定する。
    /// </summary>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    /// <param name="spatial">Spatial</param>
    /// <returns>IsAudioLoadedの処理結果</returns>
    public bool IsAudioLoaded(string logicalPath, bool spatial = false) {

        return GetAudioLoadState(logicalPath: logicalPath, spatial: spatial) == AssetLoadState.Loaded;

    }
    /// <summary>
    /// Audio読込の失敗情報を例外として通知する。
    /// </summary>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    /// <param name="spatial">Spatial</param>
    public void ThrowIfAudioLoadFailed(string logicalPath, bool spatial = false) {

        ThrowIfLoadFailed(BuildAudioRequestKey(AssetPath.Normalize(logicalPath), spatial));

    }
    /// <summary>
    /// Font Asyncを読み込む。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public void LoadFontAsync(string logicalPath) {

        // 入力を検証して、必要なAsset準備処理を開始する。
        string path = NormalizeExistingPath(logicalPath);
        string requestKey = BuildFontRequestKey(path);
        StartRequest(requestKey, $"Font:{Path.GetFileName(path)}", () => {

            FontResource font = FontResource.Load(_reader, path);
            font.Prepare(_core);
            lock (_fontsSync) {

                if (!_fonts.TryAdd(path, font)) {

                    throw new InvalidOperationException($"フォントが重複して準備されました: {path}");

                }

            }

        });

    }
    /// <summary>
    /// Fontの読み込みの状態を取得する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public AssetLoadState GetFontLoadState(string logicalPath) => GetLoadState(BuildFontRequestKey(AssetPath.Normalize(logicalPath)));
    /// <summary>
    /// Font Loadedかどうかを確認する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsFontLoaded(string logicalPath) => GetFontLoadState(logicalPath) == AssetLoadState.Loaded;
    /// <summary>
    /// Fontの読み込みに失敗していれば例外にする。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public void ThrowIfFontLoadFailed(string logicalPath) => ThrowIfLoadFailed(BuildFontRequestKey(AssetPath.Normalize(logicalPath)));
    /// <summary>
    /// Materialを読み込む。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public Material LoadMaterial(string logicalPath) {

        // 入力を検証して、必要なAsset準備処理を開始する。
        string normalizedPath = AssetPath.Normalize(logicalPath);
        if (_materials.TryGetValue(normalizedPath, out Material? cached)) {

            return cached;

        }

        Material material = Material.Load(_reader, normalizedPath);
        _materials.Add(normalizedPath, material);
        return material;

    }
    /// <summary>
    /// Effekseer Effectを読み込む。同じPathと拡大率はCacheを共有する。GPU Resourceを作るためMain Threadで呼ぶ。
    /// </summary>
    /// <param name="logicalPath">Pack内のEffect File Path（.efkefcまたは.efk）</param>
    /// <param name="magnification">読込時にEffect全体へ掛ける拡大率（0より大きい値）</param>
    /// <returns>共有されるEffect Asset。呼び出し側はDisposeしない</returns>
    public EffekseerEffect LoadEffekseer(string logicalPath, float magnification = 1.0f) {

        // 入力を検証し、Cacheにあれば再利用する。
        string normalizedPath = AssetPath.Normalize(logicalPath);
        if (!float.IsFinite(magnification) || magnification <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(magnification), "指定された値が許容範囲外です。");

        }

        string key = $"{normalizedPath}|{magnification:R}";
        if (_effekseerEffects.TryGetValue(key, out EffekseerEffect? cached)) {

            return cached;

        }

        // Pack内に存在しない場合は、Nativeの汎用Errorより先に分かりやすい例外にする。
        if (!_reader.Exists(normalizedPath)) {

            throw new FileNotFoundException($"GameAssets.packにEffekseerエフェクトが見つかりません: {normalizedPath}");

        }

        EffekseerEffect effect = new(normalizedPath, _core.LoadEffekseerEffect(normalizedPath, magnification));
        _effekseerEffects.Add(key, effect);
        return effect;

    }
    /// <summary>
    /// Effekseer EffectのFileがPackにあるかを返す。
    /// </summary>
    /// <param name="logicalPath">Pack内のEffect File Path</param>
    /// <returns>存在する場合はtrue</returns>
    public bool HasEffekseer(string logicalPath) => _reader.Exists(AssetPath.Normalize(logicalPath));
    /// <summary>
    /// Effekseer Effectを読み込む。Pack内にFileが無い場合は、一度だけログを出してnullを返す。後から差し替える演出素材を参照だけ先に置くために使う。
    /// </summary>
    /// <param name="logicalPath">Pack内のEffect File Path</param>
    /// <returns>読み込んだEffect。Fileが無ければnull</returns>
    public EffekseerEffect? TryLoadEffekseer(string logicalPath) {

        string normalizedPath = AssetPath.Normalize(logicalPath);
        if (!_reader.Exists(normalizedPath)) {

            if (_missingEffekseer.Add(normalizedPath)) {

                Debug.Log($"[Effekseer]エフェクトが見つからないため再生を省略しました: {normalizedPath}");

            }

            return null;

        }

        return LoadEffekseer(normalizedPath);

    }
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_disposed) {

            return;

        }

        // Seisei3DActionCore.dllを破棄する前に、Coreへ入っているWorker Threadをすべてjoinする。
        // 添付Thread例と同じく、Threadを管理する側が終了まで回収する。
        LoadRequest[] requests;
        // 共有状態をLockして、複数Threadからの更新を直列化する。
        lock (_loadRequestsSync) {

            if (_disposed) {

                return;

            }

            _disposed = true;
            requests = _loadRequests.Values.ToArray();

        }

        for (int index = 0; index < requests.Length; ++index) {

            requests[index].WorkerThread.Join();

        }

        // 共有状態をLockして、複数Threadからの更新を直列化する。
        lock (_loadRequestsSync) {

            _loadRequests.Clear();

        }

        foreach (Material material in _materials.Values) {

            material.Dispose();

        }

        _materials.Clear();
        lock (_dataAssetsSync) {

            _dataAssets.Clear();

        }
        foreach (EffekseerEffect effect in _effekseerEffects.Values) {

            effect.Dispose();

        }

        _effekseerEffects.Clear();
        // 共有状態をLockして、複数Threadからの更新を直列化する。
        lock (_fontsSync) {

            foreach (FontResource font in _fonts.Values) {

                font.Dispose();

            }

            _fonts.Clear();

        }

        GC.SuppressFinalize(this);

    }

    /// <summary>
    /// Font Resourceを取得する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    internal FontResource GetFontResource(string logicalPath) {

        string path = AssetPath.Normalize(logicalPath);
        // 共有状態をLockして、複数Threadからの更新を直列化する。
        lock (_fontsSync) {

            return _fonts.TryGetValue(path,
                out FontResource? font) ? font : throw new InvalidOperationException($"フォントが読み込まれていません: {path}");

        }

    }

    /// <summary>
    /// Existing Pathを正規化する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>Packに存在する正規化済みのAsset Path</returns>
    private string NormalizeExistingPath(string logicalPath) {

        ArgumentValidation.NotDisposed(_disposed, this);
        string normalizedPath = AssetPath.Normalize(logicalPath);
        if (!_reader.Exists(normalizedPath)) {

            throw new FileNotFoundException($"GameAssets.packにアセットが見つかりません: {normalizedPath}");

        }

        return normalizedPath;

    }
    /// <summary>
    /// 同じ要求識別子のWorkerを重複して開始しない。
    /// </summary>
    /// <param name="requestKey">Asset Prepare Requestを一意化するKey</param>
    /// <param name="threadName">診断用Thread名</param>
    /// <param name="operation">Worker上で実行するAssetの準備処理</param>
    private void StartRequest(string requestKey, string threadName, Action operation) {

        lock (_loadRequestsSync) {

            ArgumentValidation.NotDisposed(_disposed, this);
            if (_loadRequests.ContainsKey(requestKey)) {

                return;

            }

            LoadRequest request = new();
            _loadRequests.Add(requestKey, request);
            request.Start(threadName, operation);

        }

    }
    /// <summary>
    /// Load Stateを取得する。
    /// </summary>
    /// <param name="requestKey">Asset Prepare Requestを一意化するKey</param>
    private AssetLoadState GetLoadState(string requestKey) {

        lock (_loadRequestsSync) {

            return _loadRequests.TryGetValue(requestKey, out LoadRequest? request) ? request.State : AssetLoadState.NotRequested;

        }

    }
    /// <summary>
    /// Load Failedの場合に例外を送出する。
    /// </summary>
    /// <param name="requestKey">Asset Prepare Requestを一意化するKey</param>
    private void ThrowIfLoadFailed(string requestKey) {

        LoadRequest? request;
        // 共有状態をLockして、複数Threadからの更新を直列化する。
        lock (_loadRequestsSync) {

            _loadRequests.TryGetValue(requestKey, out request);

        }

        if (request?.State == AssetLoadState.Failed) {

            throw new InvalidOperationException($"アセットの非同期読み込みに失敗しました: {requestKey}", request.Error);

        }

    }
    /// <summary>
    /// Modelの読み込み要求を見分けるキーを作る。Skinningの有無も含める。
    /// </summary>
    /// <param name="normalizedPath">normalizedのLogical PathまたはFile Path</param>
    /// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
    /// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
    /// <returns>Pathと読込条件を含む要求識別子を返す。</returns>
    private static string BuildModelRequestKey(string normalizedPath, bool useSkinning,
        bool useMorphTargets) => $"Model|{normalizedPath}|Skinning={(useSkinning ? 1 : 0)}|Morph={(useMorphTargets ? 1 : 0)}";
    /// <summary>
    /// Textureの読み込み要求を見分けるキーを作る。
    /// </summary>
    /// <param name="normalizedPath">normalizedのLogical PathまたはFile Path</param>
    private static string BuildTextureRequestKey(string normalizedPath) => $"Texture|{normalizedPath}";
    /// <summary>
    /// 音の読み込み要求を見分けるキーを作る。
    /// </summary>
    /// <param name="normalizedPath">normalizedのLogical PathまたはFile Path</param>
    /// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
    /// <returns>Pathと読込条件を含む要求識別子を返す。</returns>
    private static string BuildAudioRequestKey(string normalizedPath,
        bool spatial) => $"Audio|{normalizedPath}|Spatial={(spatial ? 1 : 0)}";
    /// <summary>
    /// Fontの読み込み要求を見分けるキーを作る。
    /// </summary>
    /// <param name="normalizedPath">normalizedのLogical PathまたはFile Path</param>
    private static string BuildFontRequestKey(string normalizedPath) => $"Font|{normalizedPath}";
    /// <summary>
    /// 1件の非同期Asset Prepare Task、状態、例外を追跡する。
    /// </summary>
    private sealed class LoadRequest {

        /// <summary>
        /// 状態の読み書きを排他するための錠を保持する。
        /// </summary>
        private readonly object _sync = new();
        /// <summary>
        /// 読み込みの進み具合を保持する。
        /// </summary>
        private AssetLoadState _state = AssetLoadState.Loading;
        /// <summary>
        /// 読み込みに失敗した時の例外を保持する。
        /// </summary>
        private Exception? _error;

        /// <summary>
        /// Workerを取得または設定する。
        /// </summary>
        internal Thread? Worker { get; private set; }
        /// <summary>
        /// 起動済みの読み込みThreadを取得する。未起動なら例外にする。
        /// </summary>
        internal Thread WorkerThread => Worker ?? throw new InvalidOperationException("読み込みThreadが無い。");
        /// <summary>
        /// 読み込みの進み具合を取得する。
        /// </summary>
        internal AssetLoadState State {

            get {

                lock (_sync) {

                    return _state;

                }

            }

        }
        /// <summary>
        /// 読み込みに失敗した時の例外を取得する。
        /// </summary>
        internal Exception? Error {

            get {

                lock (_sync) {

                    return _error;

                }

            }

        }

        /// <summary>
        /// 専用Workerで準備処理を実行し、完了状態または例外を保持する。
        /// </summary>
        /// <param name="threadName">診断用Thread名</param>
        /// <param name="operation">Worker上で実行するAssetの準備処理</param>
        internal void Start(string threadName, Action operation) {

            Worker = new Thread(() => {

                try {

                    operation();
                    lock (_sync) {

                        _state = AssetLoadState.Loaded;

                    }

                }
                catch (Exception exception) {

                    lock (_sync) {

                        _error = exception;
                        _state = AssetLoadState.Failed;

                    }

                }

            }) {

                IsBackground = true,
                Name = threadName

            };
            Worker.Start();

        }

    }

}
