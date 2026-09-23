using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Assets;

/// <summary>
/// AssetLoadStateで使用する列挙値を定義する。
/// </summary>
public enum AssetLoadState
{
    NotRequested,
    Loading,
    Loaded,
    Failed
}

/// <summary>
/// AssetManagerが担当するResource一覧とLifecycleを一元管理する。
/// </summary>
public sealed class AssetManager : IDisposable
{
    /// <summary>
    /// AssetManagerを初期化する。
    /// </summary>
    /// <param name="core">Native Core Runtime</param>
    /// <param name="reader">Assetの読込元</param>
    public AssetManager(
        CoreRuntime core,
        IAssetReader reader)
    {
        _core = core ?? throw new ArgumentNullException(nameof(core));
        _reader = reader ?? throw new ArgumentNullException(nameof(reader));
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
    /// <returns>読み取ったDataを返す。</returns>
    public byte[] ReadBinary(string logicalPath) =>
        _reader.ReadBinary(AssetPath.Normalize(logicalPath));
    /// <summary>
    /// Textを読み取る。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>読み取ったDataを返す。</returns>
    public string ReadText(string logicalPath) =>
        _reader.ReadText(AssetPath.Normalize(logicalPath));
    /// <summary>
    /// Sceneを読み込む。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <param name="registry">Scene JSONのComponent型を解決するComponentRegistry</param>
    public Scene LoadScene(string logicalPath, ComponentRegistry? registry = null) =>
        SceneSerializer.Load(ReadText(logicalPath), registry);
    /// <summary>
    /// Model Asyncを読み込む。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
    /// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
    public void LoadModelAsync(
        string logicalPath,
        bool useSkinning = false,
        bool useMorphTargets = false)
    {
        // 入力を検証して、必要なAsset準備処理を開始する。
        /// <summary>
        /// pathを保持する。
        /// </summary>
        string path = NormalizeExistingPath(logicalPath);
        /// <summary>
        /// requestKeyを保持する。
        /// </summary>
        string requestKey = BuildModelRequestKey(path, useSkinning, useMorphTargets);
        StartRequest(
            requestKey,
            $"Model:{Path.GetFileName(path)}",
            () => _core.PrepareModelAsset(path, useSkinning, useMorphTargets));
    }
    /// <summary>
    /// Model Load Stateを取得する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
    /// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
    /// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
    public AssetLoadState GetModelLoadState(
        string logicalPath,
        bool useSkinning = false,
        bool useMorphTargets = false) =>
        GetLoadState(BuildModelRequestKey(
            AssetPath.Normalize(logicalPath),
            useSkinning,
            useMorphTargets));
    /// <summary>
    /// Model Loadedかどうかを確認する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
    /// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsModelLoaded(
        string logicalPath,
        bool useSkinning = false,
        bool useMorphTargets = false) =>
        GetModelLoadState(logicalPath, useSkinning, useMorphTargets) == AssetLoadState.Loaded;
    /// <summary>
    /// Model Load Failedの場合に例外を送出する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
    /// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
    public void ThrowIfModelLoadFailed(
        string logicalPath,
        bool useSkinning = false,
        bool useMorphTargets = false) =>
        ThrowIfLoadFailed(BuildModelRequestKey(
            AssetPath.Normalize(logicalPath),
            useSkinning,
            useMorphTargets));
    /// <summary>
    /// Texture Asyncを読み込む。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public void LoadTextureAsync(string logicalPath)
    {
        // 入力を検証して、必要なAsset準備処理を開始する。
        /// <summary>
        /// pathを保持する。
        /// </summary>
        string path = NormalizeExistingPath(logicalPath);
        /// <summary>
        /// requestKeyを保持する。
        /// </summary>
        string requestKey = BuildTextureRequestKey(path);
        StartRequest(
            requestKey,
            $"Texture:{Path.GetFileName(path)}",
            () => _core.PrepareTextureAsset(path));
    }
    /// <summary>
    /// Texture Load Stateを取得する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public AssetLoadState GetTextureLoadState(string logicalPath) =>
        GetLoadState(BuildTextureRequestKey(AssetPath.Normalize(logicalPath)));
    /// <summary>
    /// Texture Loadedかどうかを確認する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsTextureLoaded(string logicalPath) =>
        GetTextureLoadState(logicalPath) == AssetLoadState.Loaded;
    /// <summary>
    /// Texture Load Failedの場合に例外を送出する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public void ThrowIfTextureLoadFailed(string logicalPath) =>
        ThrowIfLoadFailed(BuildTextureRequestKey(AssetPath.Normalize(logicalPath)));
    /// <summary>
    /// Audio Asyncを読み込む。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
    public void LoadAudioAsync(string logicalPath, bool spatial = false)
    {
        // 入力を検証して、必要なAsset準備処理を開始する。
        /// <summary>
        /// pathを保持する。
        /// </summary>
        string path = NormalizeExistingPath(logicalPath);
        /// <summary>
        /// requestKeyを保持する。
        /// </summary>
        string requestKey = BuildAudioRequestKey(path, spatial);
        StartRequest(
            requestKey,
            $"Audio:{Path.GetFileName(path)}",
            () => _core.PrepareAudioAsset(path, spatial));
    }
    /// <summary>
    /// Audio Load Stateを取得する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
    /// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
    public AssetLoadState GetAudioLoadState(string logicalPath, bool spatial = false) =>
        GetLoadState(BuildAudioRequestKey(AssetPath.Normalize(logicalPath), spatial));
    /// <summary>
    /// Audio Loadedかどうかを確認する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsAudioLoaded(string logicalPath, bool spatial = false) =>
        GetAudioLoadState(logicalPath, spatial) == AssetLoadState.Loaded;
    /// <summary>
    /// Audio Load Failedの場合に例外を送出する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
    public void ThrowIfAudioLoadFailed(string logicalPath, bool spatial = false) =>
        ThrowIfLoadFailed(BuildAudioRequestKey(AssetPath.Normalize(logicalPath), spatial));
    /// <summary>
    /// Font Asyncを読み込む。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public void LoadFontAsync(string logicalPath)
    {
        // 入力を検証して、必要なAsset準備処理を開始する。
        /// <summary>
        /// pathを保持する。
        /// </summary>
        string path = NormalizeExistingPath(logicalPath);
        /// <summary>
        /// requestKeyを保持する。
        /// </summary>
        string requestKey = BuildFontRequestKey(path);
        StartRequest(
            requestKey,
            $"Font:{Path.GetFileName(path)}",
            () =>
            {
                /// <summary>
                /// fontを保持する。
                /// </summary>
                FontResource font = FontResource.Load(_reader, path);
                font.Prepare(_core);
                lock (_fontsSync)
                {
                    if (!_fonts.TryAdd(path, font))
                    {
                        throw new InvalidOperationException(
                            $"Font Resource was prepared more than once: {path}");
                    }
                }
            });
    }
    /// <summary>
    /// Font Load Stateを取得する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public AssetLoadState GetFontLoadState(string logicalPath) =>
        GetLoadState(BuildFontRequestKey(AssetPath.Normalize(logicalPath)));
    /// <summary>
    /// Font Loadedかどうかを確認する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsFontLoaded(string logicalPath) =>
        GetFontLoadState(logicalPath) == AssetLoadState.Loaded;
    /// <summary>
    /// Font Load Failedの場合に例外を送出する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public void ThrowIfFontLoadFailed(string logicalPath) =>
        ThrowIfLoadFailed(BuildFontRequestKey(AssetPath.Normalize(logicalPath)));

    /// <summary>
    /// Loading Countを取得する。
    /// </summary>
    public int LoadingCount
    {
        get
        {
            lock (_loadRequestsSync)
            {
                return _loadRequests.Values.Count(request => request.State == AssetLoadState.Loading);
            }
        }
    }
    /// <summary>
    /// Requested Countを取得する。
    /// </summary>
    public int RequestedCount
    {
        get
        {
            lock (_loadRequestsSync)
            {
                return _loadRequests.Count;
            }
        }
    }
    /// <summary>
    /// Loaded Countを取得する。
    /// </summary>
    public int LoadedCount
    {
        get
        {
            lock (_loadRequestsSync)
            {
                return _loadRequests.Values.Count(request => request.State == AssetLoadState.Loaded);
            }
        }
    }
    /// <summary>
    /// Failed Countを取得する。
    /// </summary>
    public int FailedCount
    {
        get
        {
            lock (_loadRequestsSync)
            {
                return _loadRequests.Values.Count(request => request.State == AssetLoadState.Failed);
            }
        }
    }
    /// <summary>
    /// Progressを取得する。
    /// </summary>
    public float Progress
    {
        get
        {
            lock (_loadRequestsSync)
            {
                if (_loadRequests.Count == 0)
                {
                    return 1.0f;
                }
                /// <summary>
                /// loadedCountを保持する。
                /// </summary>
                int loadedCount = _loadRequests.Values.Count(
                    request => request.State == AssetLoadState.Loaded);
                return (float)loadedCount / _loadRequests.Count;
            }
        }
    }
    /// <summary>
    /// All Requested Assets Loadedを取得する。
    /// </summary>
    public bool AllRequestedAssetsLoaded
    {
        get
        {
            lock (_loadRequestsSync)
            {
                return _loadRequests.Values.All(request => request.State == AssetLoadState.Loaded);
            }
        }
    }

    /// <summary>
    /// Materialを読み込む。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    public Material LoadMaterial(string logicalPath)
    {
        // 入力を検証して、必要なAsset準備処理を開始する。
        /// <summary>
        /// normalizedPathを保持する。
        /// </summary>
        string normalizedPath = AssetPath.Normalize(logicalPath);
        if (_materials.TryGetValue(normalizedPath, out Material? cached))
        {
            return cached;
        }

        /// <summary>
        /// materialを保持する。
        /// </summary>
        Material material = Material.Load(_reader, normalizedPath);
        _materials.Add(normalizedPath, material);
        return material;
    }
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_disposed)
        {
            return;
        }
        // Seisei3DActionCore.dllを破棄する前に、Coreへ入っているWorker Threadをすべてjoinする。
        // 添付Thread例と同じく、Threadを管理する側が終了まで回収する。
        /// <summary>
        /// requestsを保持する。
        /// </summary>
        LoadRequest[] requests;
        // 共有状態をLockして、複数Threadからの更新を直列化する。
        lock (_loadRequestsSync)
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            requests = _loadRequests.Values.ToArray();
        }
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < requests.Length; ++index)
        {
            requests[index].Worker.Join();
        }
        // 共有状態をLockして、複数Threadからの更新を直列化する。
        lock (_loadRequestsSync)
        {
            _loadRequests.Clear();
        }

        foreach (
            /// <summary>
            /// materialを保持する。
            /// </summary>
            Material material in _materials.Values)
        {
            material.Dispose();
        }
        _materials.Clear();
        // 共有状態をLockして、複数Threadからの更新を直列化する。
        lock (_fontsSync)
        {
            foreach (
                /// <summary>
                /// fontを保持する。
                /// </summary>
                FontResource font in _fonts.Values)
            {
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
    internal FontResource GetFontResource(string logicalPath)
    {
        /// <summary>
        /// pathを保持する。
        /// </summary>
        string path = AssetPath.Normalize(logicalPath);
        // 共有状態をLockして、複数Threadからの更新を直列化する。
        lock (_fontsSync)
        {
            return _fonts.TryGetValue(path, out FontResource? font)
                ? font
                : throw new InvalidOperationException($"Font Resource is not loaded: {path}");
        }
    }

    /// <summary>
    /// 1件の非同期Asset Prepare Task、状態、例外を追跡する。
    /// </summary>
    private sealed class LoadRequest
    {
        /// <summary>
        /// Workerを取得または設定する。
        /// </summary>
        internal Thread Worker { get; private set; } = null!;
        /// <summary>
        /// Stateを取得する。
        /// </summary>
        internal AssetLoadState State
        {
            get
            {
                lock (_sync)
                {
                    return _state;
                }
            }
        }
        /// <summary>
        /// Errorを取得する。
        /// </summary>
        internal Exception? Error
        {
            get
            {
                lock (_sync)
                {
                    return _error;
                }
            }
        }

        /// <summary>
        /// Component開始時の初期化処理を行う。
        /// </summary>
        /// <param name="threadName">診断用Thread名</param>
        /// <param name="operation">失敗時Messageへ表示する操作名</param>
        internal void Start(string threadName, Action operation)
        {
            Worker = new Thread(() =>
            {
                try
                {
                    operation();
                    lock (_sync)
                    {
                        _state = AssetLoadState.Loaded;
                    }
                }
                catch (Exception exception)
                {
                    lock (_sync)
                    {
                        _error = exception;
                        _state = AssetLoadState.Failed;
                    }
                }
            })
            {
                IsBackground = true,
                Name = threadName
            };
            Worker.Start();
        }

        /// <summary>
        /// Syncを保持する。
        /// </summary>
        private readonly object _sync = new();
        /// <summary>
        /// Stateを保持する。
        /// </summary>
        private AssetLoadState _state = AssetLoadState.Loading;
        /// <summary>
        /// Errorを保持する。
        /// </summary>
        private Exception? _error;
    }

    /// <summary>
    /// Coreを保持する。
    /// </summary>
    private readonly CoreRuntime _core;
    /// <summary>
    /// Readerを保持する。
    /// </summary>
    private readonly IAssetReader _reader;
    /// <summary>
    /// Load Requests Syncを保持する。
    /// </summary>
    private readonly object _loadRequestsSync = new();
    /// <summary>
    /// Load Requestsを保持する。
    /// </summary>
    private readonly Dictionary<string, LoadRequest> _loadRequests =
        new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Materialsを保持する。
    /// </summary>
    private readonly Dictionary<string, Material> _materials =
        new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Fonts Syncを保持する。
    /// </summary>
    private readonly object _fontsSync = new();
    /// <summary>
    /// Fontsを保持する。
    /// </summary>
    private readonly Dictionary<string, FontResource> _fonts =
        new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Disposedを保持する。
    /// </summary>
    private bool _disposed;

    /// <summary>
    /// Existing Pathを正規化する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>変換後の値を返す。</returns>
    private string NormalizeExistingPath(string logicalPath)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        /// <summary>
        /// normalizedPathを保持する。
        /// </summary>
        string normalizedPath = AssetPath.Normalize(logicalPath);
        if (!_reader.Exists(normalizedPath))
        {
            throw new FileNotFoundException($"Asset was not found in GameAssets.pack: {normalizedPath}");
        }
        return normalizedPath;
    }
    /// <summary>
    /// Asset Prepare RequestのTaskを一度だけ開始する。
    /// </summary>
    /// <param name="requestKey">Asset Prepare Requestを一意化するKey</param>
    /// <param name="threadName">診断用Thread名</param>
    /// <param name="operation">失敗時Messageへ表示する操作名</param>
    private void StartRequest(string requestKey, string threadName, Action operation)
    {
        lock (_loadRequestsSync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_loadRequests.ContainsKey(requestKey))
            {
                return;
            }

            /// <summary>
            /// requestを保持する。
            /// </summary>
            LoadRequest request = new();
            _loadRequests.Add(requestKey, request);
            request.Start(threadName, operation);
        }
    }
    /// <summary>
    /// Load Stateを取得する。
    /// </summary>
    /// <param name="requestKey">Asset Prepare Requestを一意化するKey</param>
    private AssetLoadState GetLoadState(string requestKey)
    {
        lock (_loadRequestsSync)
        {
            return _loadRequests.TryGetValue(requestKey, out LoadRequest? request)
                ? request.State
                : AssetLoadState.NotRequested;
        }
    }
    /// <summary>
    /// Load Failedの場合に例外を送出する。
    /// </summary>
    /// <param name="requestKey">Asset Prepare Requestを一意化するKey</param>
    private void ThrowIfLoadFailed(string requestKey)
    {
        /// <summary>
        /// requestを保持する。
        /// </summary>
        LoadRequest? request;
        // 共有状態をLockして、複数Threadからの更新を直列化する。
        lock (_loadRequestsSync)
        {
            _loadRequests.TryGetValue(requestKey, out request);
        }
        if (request?.State == AssetLoadState.Failed)
        {
            throw new InvalidOperationException(
                $"Asynchronous asset load failed: {requestKey}",
                request.Error);
        }
    }
    /// <summary>
    /// Model Request Keyを構築する。
    /// </summary>
    /// <param name="normalizedPath">normalizedのLogical PathまたはFile Path</param>
    /// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
    /// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
    /// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
    private static string BuildModelRequestKey(
        string normalizedPath,
        bool useSkinning,
        bool useMorphTargets) =>
        $"Model|{normalizedPath}|Skinning={(useSkinning ? 1 : 0)}|Morph={(useMorphTargets ? 1 : 0)}";
    /// <summary>
    /// Texture Request Keyを構築する。
    /// </summary>
    /// <param name="normalizedPath">normalizedのLogical PathまたはFile Path</param>
    private static string BuildTextureRequestKey(string normalizedPath) =>
        $"Texture|{normalizedPath}";
    /// <summary>
    /// Audio Request Keyを構築する。
    /// </summary>
    /// <param name="normalizedPath">normalizedのLogical PathまたはFile Path</param>
    /// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
    /// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
    private static string BuildAudioRequestKey(string normalizedPath, bool spatial) =>
        $"Audio|{normalizedPath}|Spatial={(spatial ? 1 : 0)}";
    /// <summary>
    /// Font Request Keyを構築する。
    /// </summary>
    /// <param name="normalizedPath">normalizedのLogical PathまたはFile Path</param>
    private static string BuildFontRequestKey(string normalizedPath) =>
        $"Font|{normalizedPath}";
}
