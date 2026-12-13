using System.Numerics;
using System.Text;
using System.Runtime.InteropServices;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Native;

/// <summary>
/// AssetPackを所有し、C ABIからNative Runtime BackendへEngine操作を配送する。
/// </summary>
public unsafe sealed partial class CoreRuntime : IDisposable {

    /// <summary>
    /// C APIのCoreのHandleを保持する。破棄後はnull。
    /// </summary>
    private void* _handle;
    /// <summary>
    /// 表示順を保った投影表示の所有者を保持する。
    /// </summary>
    private readonly List<Decal> _decals = [];
    /// <summary>
    /// 1Frameの描画の手順を組み立てる描画パイプライン。未設定はnull。
    /// </summary>
    private RenderPipeline? _renderPipeline;
    /// <summary>
    /// 描画パイプラインがパスを並べる先。Frameごとに使い回す。
    /// </summary>
    private readonly RenderContext _renderContext;

    /// <summary>
    /// 現在Fullscreenかを取得する。起動時の設定とSetFullscreenの呼出しから保持する。
    /// </summary>
    public bool IsFullscreen { get; private set; }

    /// <summary>
    /// 次回Presentから使用する垂直同期を取得または設定する。
    /// </summary>
    public bool VSync {

        get {

            int value = 0;
            CoreException.ThrowIfFailed(NativeMethods.Core_GetVSync(Handle, &value));
            return value != 0;

        }
        set => CoreException.ThrowIfFailed(NativeMethods.Core_SetVSync(Handle, value ? 1 : 0));

    }
    /// <summary>
    /// 場面の表示を取得または設定する。Debug / EditorのCoreだけで値が色になる。
    /// </summary>
    public SceneView SceneView {

        get {

            CoreSceneView value;
            CoreException.ThrowIfFailed(NativeMethods.Core_GetSceneView(Handle, &value));
            return (SceneView)value;

        }
        set => CoreException.ThrowIfFailed(NativeMethods.Core_SetSceneView(Handle, (CoreSceneView)value));

    }
    /// <summary>
    /// Coreが直近の計測区間で保持しているFrames Per Secondを取得する。
    /// </summary>
    public double Fps {

        get {

            double fps = 0.0;
            CoreException.ThrowIfFailed(NativeMethods.Core_GetFps(Handle, &fps));
            return fps;

        }

    }
    /// <summary>
    /// CursorをWindow中央へ固定して非表示にするかを取得または設定する。
    /// </summary>
    public bool CursorLocked {

        get {

            int locked = 0;
            CoreException.ThrowIfFailed(NativeMethods.Core_IsCursorLocked(Handle, &locked));
            return locked != 0;

        }

        set => CoreException.ThrowIfFailed(NativeMethods.Core_SetCursorLocked(Handle, value ? 1 : 0));

    }
    /// <summary>
    /// Debug UIが表示中かを取得する。
    /// </summary>
    public bool DebugUiVisible {

        get {

            int visible = 0;
            CoreException.ThrowIfFailed(NativeMethods.Core_IsDebugUiVisible(Handle, &visible));
            return visible != 0;

        }

    }

    /// <summary>
    /// 破棄していないかを確かめてHandleを取得する。
    /// </summary>
    private void* Handle {

        get {

            ArgumentValidation.NotDisposed(_handle == null, this);
            return _handle;

        }

    }

    /// <summary>
    /// Win32 Messageを処理し、非Active・最小化中は休止してWindow Close後はMain Loop終了を通知する。
    /// </summary>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool PumpEvents() {

        int shouldContinue = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_PumpEvents(Handle, &shouldContinue));
        return shouldContinue != 0;

    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public void Update(float deltaSeconds) => CoreException.ThrowIfFailed(NativeMethods.Core_Update(Handle, deltaSeconds));
    /// <summary>
    /// 描画パイプラインの手順を確定し、Frameを開始する。
    /// </summary>
    public void BeginFrame() {

        RenderPipeline pipeline = _renderPipeline ??
            throw new InvalidOperationException("描画パイプラインが設定されていません。CoreRuntime.SetRenderPipelineで設定してください。");
        // Frameを開く前にパイプラインの手順を並べて検証させ、並びの誤りでFrameが開いたまま残らないようにする。
        // 並びは前のFrameから変わった時だけCoreへ送る。
        _renderContext.Clear();
        pipeline.Render(_renderContext);
        _renderContext.Submit(this);
        SynchronizeDecals();
        CoreException.ThrowIfFailed(NativeMethods.Core_BeginFrame(Handle));

    }
    /// <summary>
    /// 描画パイプラインの手順でFrameを描いて表示する。
    /// </summary>
    public void EndFrame() => CoreException.ThrowIfFailed(NativeMethods.Core_EndFrame(Handle));
    /// <summary>
    /// Windowedの描画領域の大きさを変更し、SwapChainを同期する。
    /// </summary>
    /// <param name="width">Client領域の横幅</param>
    /// <param name="height">Client領域の縦幅</param>
    public void SetWindowSize(uint width, uint height) {

        if (width < 640 || height < 360 || width > 7680 || height > 4320 || IsFullscreen) {

            throw new ArgumentOutOfRangeException(nameof(width), "ウィンドウの大きさは640×360から7680×4320の範囲で指定してください。");

        }
        CoreException.ThrowIfFailed(NativeMethods.Core_SetWindowSize(Handle, width, height));

    }
    /// <summary>
    /// Fullscreenと通常のWindowを切り替える。
    /// </summary>
    /// <param name="enabled">Fullscreenへ移るならtrue</param>
    public void SetFullscreen(bool enabled) {

        // Coreが切替とSwapChainのSize合わせに成功した時だけ、保持する状態を更新する。
        CoreException.ThrowIfFailed(NativeMethods.Core_SetWindowMode(Handle,
            enabled ? CoreWindowMode.CoreWindowMode_Fullscreen : CoreWindowMode.CoreWindowMode_Windowed));
        IsFullscreen = enabled;

    }
    /// <summary>
    /// Client Sizeを取得する。
    /// </summary>
    /// <returns>ClientSizeの現在値を返す。</returns>
    public (uint Width, uint Height) GetClientSize() {

        uint width = 0;
        uint height = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_GetClientSize(Handle, &width, &height));
        return (width, height);

    }
    /// <summary>
    /// 指定Logical Pathが読み込み済みGameAssets.packに存在するか判定する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool AssetExists(string logicalPath) {

        using NativeUtf8String nativePath = new(logicalPath);
        int exists = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetExists(Handle, nativePath.Pointer, &exists));
        return exists != 0;

    }
    /// <summary>
    /// 指定フォルダ以下のPack内Pathを名前順で取得する。
    /// </summary>
    /// <param name="directory">基準フォルダ。空ならPack全体</param>
    /// <returns>下位フォルダを含むPath一覧</returns>
    public IReadOnlyList<string> GetAssetPaths(string directory = "") {

        ArgumentValidation.NotNull(directory);
        if (directory.Contains('\0')) {

            throw new ArgumentException("アセットのディレクトリにNUL文字を含めることはできません。", nameof(directory));

        }
        using NativeUtf8String nativeDirectory = new(directory);
        ulong size = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetList(Handle, nativeDirectory.Pointer, null, 0, &size));
        if (size > int.MaxValue) {

            throw new InvalidDataException("アセットのパス一覧が大きすぎます。");

        }
        if (size == 0) {

            return Array.Empty<string>();

        }
        byte[] data = new byte[(int)size];
        fixed (byte* destination = data) {

            CoreException.ThrowIfFailed(NativeMethods.Core_AssetList(Handle, nativeDirectory.Pointer, destination, size, &size));

        }
        return Encoding.UTF8.GetString(data).Split('\0', StringSplitOptions.RemoveEmptyEntries);

    }
    /// <summary>
    /// Assetを読み取る。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>AssetのByte列</returns>
    public byte[] ReadAsset(string logicalPath) {

        using NativeUtf8String nativePath = new(logicalPath);
        ulong size = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetGetSize(Handle, nativePath.Pointer, &size));
        if (size > int.MaxValue) {

            throw new InvalidDataException($"アセットがManagedの配列に収まる大きさを超えています: {logicalPath}");

        }

        byte[] data = new byte[(int)size];
        if (data.Length > 0) {

            fixed (byte* destination = data) {

                CoreException.ThrowIfFailed(NativeMethods.Core_AssetRead(Handle, nativePath.Pointer, destination, size));

            }

        }

        return data;

    }
    /// <summary>
    /// Asset Textを読み取る。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>Assetの文字列</returns>
    public string ReadAssetText(string logicalPath) => Encoding.UTF8.GetString(ReadAsset(logicalPath));
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null) {

            foreach (Decal decal in _decals.ToArray()) {

                decal.Dispose();

            }
            NativeMethods.Core_Destroy(_handle);
            _handle = null;

        }

        GC.SuppressFinalize(this);

    }

    /// <summary>
    /// CoreRuntimeを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    /// <param name="fullscreen">起動時のWindow ModeがFullscreenか</param>
    internal CoreRuntime(void* handle, bool fullscreen) {

        _renderContext = new RenderContext(this);
        _handle = handle != null ? handle : throw new ArgumentException("Coreのハンドルにはnullを指定できません。", nameof(handle));
        IsFullscreen = fullscreen;

    }

}
