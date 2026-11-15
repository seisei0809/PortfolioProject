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
public unsafe sealed class CoreRuntime : IDisposable {

    /// <summary>
    /// handleを保持する。
    /// </summary>
    private void* _handle;
    /// <summary>
    /// 表示順を保った投影表示の所有者を保持する。
    /// </summary>
    private readonly List<Decal> _decals = [];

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
    /// 接続中の機器の現在のSlot、または未接続を表す-1を取得する。
    /// </summary>
    public int SelectedGamepadIndex {

        get {

            int value = -1;
            CoreException.ThrowIfFailed(NativeMethods.Core_InputGetSelectedGamepadIndex(Handle, &value));
            return value;

        }

    }
    /// <summary>
    /// 接続中の機器情報を取得する。未接続のSlotはConnected=falseになる。
    /// </summary>
    /// <param name="slot">0から3の物理Slot</param>
    /// <returns>名前と持続する識別子</returns>
    public GamepadDeviceInfo GetGamepadInfo(int slot) {

        CoreGamepadInfo info = default;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputGetGamepadInfo(Handle, slot, &info));
        return new(slot, Marshal.PtrToStringUTF8((nint)(&info.identity.e0)) ?? string.Empty,
            Marshal.PtrToStringUTF8((nint)(&info.name.e0)) ?? string.Empty, (GamepadLayout)info.layout, info.connected != 0);

    }
    /// <summary>
    /// 選択する機器を接続順と独立した識別子で指定する。
    /// </summary>
    /// <param name="identity">未接続でも保持する識別子。空ならKeyboard/Mouse</param>
    public void SelectGamepad(string identity) {

        ArgumentValidation.NotNull(identity);
        if (identity.Contains('\0') || Encoding.UTF8.GetByteCount(identity) >= 1024) {

            throw new ArgumentException("コントローラーの識別子が終端NULを含むUTF-8バッファに収まりません。", nameof(identity));

        }
        using NativeUtf8String text = new(identity);
        CoreException.ThrowIfFailed(NativeMethods.Core_InputSelectGamepad(Handle, text.Pointer));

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
    /// Handleを取得する。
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
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public void Update(float deltaSeconds) => CoreException.ThrowIfFailed(NativeMethods.Core_Update(Handle, deltaSeconds));
    /// <summary>
    /// Frameを開始するための状態を準備する。
    /// </summary>
    public void BeginFrame() {

        SynchronizeDecals();
        CoreException.ThrowIfFailed(NativeMethods.Core_BeginFrame(Handle));

    }
    /// <summary>
    /// Frameを完了し、結果を確定する。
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
    /// Fullscreenを設定する。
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
    /// 位置・注視点・画角とClip範囲をNative Cameraへ同期する。
    /// </summary>
    /// <param name = "position">World空間の発生位置</param>
    /// <param name = "forward">World空間の正面単位方向</param>
    /// <param name = "up">World空間の上方向</param>
    /// <param name = "fovYDegrees">Cameraの縦方向画角の度数</param>
    /// <param name = "nearZ">CameraのNear面までの距離</param>
    /// <param name = "farZ">CameraのFar面までの距離</param>
    public void SetCamera(Vector3 position, Vector3 forward, Vector3 up, float fovYDegrees, float nearZ, float farZ) {

        CoreCameraData camera = default;
        camera.position[0] = position.X;
        camera.position[1] = position.Y;
        camera.position[2] = position.Z;
        camera.forward[0] = forward.X;
        camera.forward[1] = forward.Y;
        camera.forward[2] = forward.Z;
        camera.up[0] = up.X;
        camera.up[1] = up.Y;
        camera.up[2] = up.Z;
        camera.fovYDegrees = fovYDegrees;
        camera.nearZ = nearZ;
        camera.farZ = farZ;
        CoreException.ThrowIfFailed(NativeMethods.Core_SetCamera(Handle, &camera));

    }
    /// <summary>
    /// Render Settingsを設定する。
    /// </summary>
    /// <param name = "settings">適用する設定Data</param>
    public void SetRenderSettings(RenderSettings settings) {

        ArgumentValidation.NotNull(settings);
        CoreRenderSettingsData nativeSettings = ToNativeRenderSettings(settings);
        CoreException.ThrowIfFailed(NativeMethods.Core_SetRenderSettings(Handle, &nativeSettings));

    }
    /// <summary>
    /// Skyboxと距離FogをCoreへ設定する。
    /// </summary>
    /// <param name="settings">ゲーム側で検証する環境設定</param>
    public void SetEnvironment(EnvironmentSettings settings) {

        ArgumentValidation.NotNull(settings);
        settings.Validate();
        byte[] path = Encoding.UTF8.GetBytes(settings.SkyboxTexture + "\0");
        fixed (byte* pathPointer = path) {

            CoreEnvironmentData data = default;
            data.skyboxTexturePathUtf8 = (sbyte*)pathPointer;
            data.skyboxYawDegrees = settings.SkyboxYawDegrees;
            data.skyboxExposure = settings.SkyboxExposure;
            data.fogEnabled = settings.FogEnabled ? 1 : 0;
            data.fogStart = settings.FogStart;
            data.fogEnd = settings.FogEnd;
            data.fogMaximumOpacity = settings.FogMaximumOpacity;
            data.directionalShadowStrength = settings.DirectionalShadowStrength;
            for (int index = 0; index < 3; ++index) {

                data.fogColor[index] = settings.FogColor[index];

            }
            CoreException.ThrowIfFailed(NativeMethods.Core_SetEnvironment(Handle, &data));

        }

    }
    /// <summary>
    /// 指定Logical Pathが読み込み済みGameAssets.packに存在するか判定する。
    /// </summary>
    /// <param name = "logicalPath">対象AssetのPath</param>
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
    /// 接続中の音声出力先を取得する。空文字列で選ぶシステム既定は一覧へ含めない。
    /// </summary>
    /// <returns>SetAudioOutputDeviceへそのまま渡せる機器名</returns>
    public IReadOnlyList<string> GetAudioOutputDevices() => ReadAudioOutputText(true);
    /// <summary>
    /// 実際に再生に使われている音声出力先を取得する。
    /// </summary>
    /// <returns>現在の機器名</returns>
    public string GetCurrentAudioOutputDevice() => ReadAudioOutputText(false).FirstOrDefault() ?? string.Empty;
    /// <summary>
    /// 準備済みのSourceを維持して音声出力を切り替える。失敗時は旧出力を保つ。
    /// </summary>
    /// <param name="deviceName">列挙された機器名。空ならシステム既定へ追従</param>
    public void SetAudioOutputDevice(string deviceName) {

        ArgumentValidation.NotNull(deviceName);
        if (deviceName.Contains('\0') || Encoding.UTF8.GetByteCount(deviceName) >= 4096) {

            throw new ArgumentException("音声出力名が終端NULを含むUTF-8バッファに収まりません。", nameof(deviceName));

        }
        using NativeUtf8String name = new(deviceName);
        CoreException.ThrowIfFailed(NativeMethods.Core_AudioSetOutputDevice(Handle, name.Pointer));

    }
    /// <summary>
    /// Client領域の左上を基準にしたマウス位置を取得する。
    /// </summary>
    /// <returns>Pixel位置。非Focus時は負値</returns>
    public Vector2 GetMousePosition() {

        float x = 0, y = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputGetMousePosition(Handle, &x, &y));
        return new Vector2(x, y);

    }
    /// <summary>
    /// Assetを読み取る。
    /// </summary>
    /// <param name = "logicalPath">対象AssetのPath</param>
    /// <returns>読み取ったDataを返す。</returns>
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
    /// <param name = "logicalPath">対象AssetのPath</param>
    /// <returns>読み取ったDataを返す。</returns>
    public string ReadAssetText(string logicalPath) => Encoding.UTF8.GetString(ReadAsset(logicalPath));
    /// <summary>
    /// カプセルと重なる接触面ごとの解消方向を、呼出側が再利用する配列へ書き込む。
    /// </summary>
    /// <param name="query">カプセルと衝突条件</param>
    /// <param name="hits">結果の書き込み先</param>
    /// <returns>必要な要素数。容量より大きければ配列を拡張して再問い合わせする</returns>
    public int GetCapsulePenetrations(PhysicsCapsuleQuery query, Span<PhysicsPenetration> hits) {

        CorePhysicsCapsuleQuery data = default;
        data.point0[0] = query.Point0.X;
        data.point0[1] = query.Point0.Y;
        data.point0[2] = query.Point0.Z;
        data.point1[0] = query.Point1.X;
        data.point1[1] = query.Point1.Y;
        data.point1[2] = query.Point1.Z;
        data.radius = query.Radius;
        data.collisionLayer = query.Filter.CollisionLayer;
        data.collisionMask = query.Filter.CollisionMask;
        data.collisionId = query.Filter.CollisionId;
        data.ignoredCollisionIds = query.Filter.IgnoredCollisionIds;
        data.hitTriggers = query.Filter.HitTriggers ? 1 : 0;
        data.hitStatic = query.Filter.HitStatic ? 1 : 0;
        data.hitDynamic = query.Filter.HitDynamic ? 1 : 0;
        uint count = 0;
        Span<CorePhysicsPenetration> nativeHits = MemoryMarshal.Cast<PhysicsPenetration, CorePhysicsPenetration>(hits);
        CorePhysicsPenetration empty = new() { direction = default, depth = 0.0f, position = default, collisionId = 0, minimumTranslation = 0, userId = 0 };
        nativeHits.Fill(empty);
        fixed (CorePhysicsPenetration* buffer = nativeHits) {

            CoreException.ThrowIfFailed(NativeMethods.Core_PhysicsCapsulePenetrations(Handle, &data,
                buffer, checked((uint)hits.Length), &count));

        }
        return checked((int)count);

    }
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
    /// <param name = "handle">対象Native ResourceのHandle</param>
    /// <param name = "fullscreen">起動時のWindow ModeがFullscreenか</param>
    internal CoreRuntime(void* handle, bool fullscreen) {

        _handle = handle != null ? handle : throw new ArgumentException("Coreのハンドルにはnullを指定できません。", nameof(handle));
        IsFullscreen = fullscreen;

    }
    /// <summary>
    /// 最大数を確認して表示順の末尾へ登録する。
    /// </summary>
    /// <param name="decal">Coreが描画状態を読む表示</param>
    internal void RegisterDecal(Decal decal) {

        ArgumentValidation.NotDisposed(_handle == null, this);
        if (_decals.Count >= 128) {

            throw new InvalidOperationException("登録できるデカールは128個までです。");

        }
        _decals.Add(decal);

    }
    /// <summary>
    /// 所有者が解除した表示を次Frameの一覧から外す。
    /// </summary>
    /// <param name="decal">解除対象</param>
    internal void UnregisterDecal(Decal decal) => _decals.Remove(decal);
    // Worker ThreadではCPU側の解析/Decodeだけを行う。
    // Model/Sprite/AudioSourceのNative Resource生成はComponentがMain Threadで行う。
    /// <summary>
    /// Model Assetを事前準備する。
    /// </summary>
    /// <param name = "configAssetPath">configAssetのLogical PathまたはFile Path</param>
    /// <param name = "useSkinning">Skinning機能を有効にする場合はtrue</param>
    /// <param name = "useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
    internal void PrepareModelAsset(string configAssetPath, bool useSkinning, bool useMorphTargets) {

        using NativeUtf8String nativePath = new(configAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetPrepareModel(Handle, nativePath.Pointer,
            useSkinning ? 1 : 0, useMorphTargets ? 1 : 0));

    }
    /// <summary>
    /// Texture Assetを事前準備する。
    /// </summary>
    /// <param name = "textureAssetPath">textureAssetのLogical PathまたはFile Path</param>
    internal void PrepareTextureAsset(string textureAssetPath) {

        using NativeUtf8String nativePath = new(textureAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetPrepareTexture(Handle, nativePath.Pointer));

    }
    /// <summary>
    /// Audio Assetを事前準備する。
    /// </summary>
    /// <param name = "audioAssetPath">audioAssetのLogical PathまたはFile Path</param>
    /// <param name = "spatial">3D距離減衰を有効にする場合はtrue</param>
    internal void PrepareAudioAsset(string audioAssetPath, bool spatial) {

        using NativeUtf8String nativePath = new(audioAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetPrepareAudio(Handle, nativePath.Pointer, spatial ? 1 : 0));

    }
    /// <summary>
    /// FontのRasterize結果を準備し、Main Threadで確定できる状態にする。
    /// </summary>
    /// <param name = "fontAssetPath">Pack内のFont FileのPath</param>
    /// <param name = "registeredCharacters">Font Atlasへ登録する文字の一覧</param>
    /// <param name = "sourcePixelHeight">Fontを焼き込む基準のPixel高さ</param>
    /// <param name = "atlasWidth">文字Atlasの横Pixel数</param>
    /// <param name = "atlasHeight">文字Atlasの縦Pixel数</param>
    /// <param name = "glyphPadding">Glyphの間に置くPixel余白</param>
    internal void PrepareFontAsset(string fontAssetPath, string registeredCharacters, float sourcePixelHeight,
        uint atlasWidth, uint atlasHeight, uint glyphPadding) {

        using NativeUtf8String nativeFontPath = new(fontAssetPath);
        using NativeUtf8String nativeCharacters = new(registeredCharacters);
        CoreFontCreateData fontData = new() {

            fontAssetPathUtf8 = nativeFontPath.Pointer,
            registeredCharactersUtf8 = nativeCharacters.Pointer,
            sourcePixelHeight = sourcePixelHeight,
            atlasWidth = atlasWidth,
            atlasHeight = atlasHeight,
            glyphPadding = glyphPadding

        };
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetPrepareFont(Handle, &fontData));

    }
    /// <summary>
    /// Key Downかどうかを確認する。
    /// </summary>
    /// <param name = "virtualKey">Win32の仮想キーコード</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    internal bool IsKeyDown(int virtualKey) {

        int isDown = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputIsKeyDown(Handle, virtualKey, &isDown));
        return isDown != 0;

    }
    /// <summary>
    /// Key Pressedかどうかを確認する。
    /// </summary>
    /// <param name = "virtualKey">Win32の仮想キーコード</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    internal bool IsKeyPressed(int virtualKey) {

        int isPressed = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputIsKeyPressed(Handle, virtualKey, &isPressed));
        return isPressed != 0;

    }
    /// <summary>
    /// Key Releasedかどうかを確認する。
    /// </summary>
    /// <param name = "virtualKey">Win32の仮想キーコード</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    internal bool IsKeyReleased(int virtualKey) {

        int isReleased = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputIsKeyReleased(Handle, virtualKey, &isReleased));
        return isReleased != 0;

    }
    /// <summary>
    /// Mouse Deltaを取得する。
    /// </summary>
    /// <returns>現在状態から求めたベクトル値を返す。</returns>
    internal Vector2 GetMouseDelta() {

        float deltaX = 0.0f;
        float deltaY = 0.0f;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputGetMouseDelta(Handle, &deltaX, &deltaY));
        return new Vector2(deltaX, deltaY);

    }
    /// <summary>
    /// 指定Gamepad Slotの現在状態を取得する。
    /// </summary>
    /// <param name = "gamepadIndex">0始まりのGamepad Slot</param>
    /// <returns>Gamepadの現在状態とこのFrameのButton変化を返す。</returns>
    internal NativeGamepadState GetGamepadState(int gamepadIndex) {

        CoreGamepadState native = new() {

            connected = 0,
            buttons = 0,
            pressedButtons = 0,
            releasedButtons = 0,
            leftTrigger = 0.0f,
            rightTrigger = 0.0f,
            leftStickX = 0.0f,
            leftStickY = 0.0f,
            rightStickX = 0.0f,
            rightStickY = 0.0f

        };
        CoreException.ThrowIfFailed(NativeMethods.Core_InputGetGamepadState(Handle, gamepadIndex, &native));
        return new NativeGamepadState(native.connected != 0, native.buttons, native.pressedButtons,
            native.releasedButtons, new Vector2(native.leftStickX, native.leftStickY), new Vector2(native.rightStickX,
            native.rightStickY), native.leftTrigger, native.rightTrigger);

    }
    /// <summary>
    /// 接続中の全GamepadへRumbleを送る。
    /// </summary>
    /// <param name = "lowFrequency">低周波モーターの強さ（0から1）</param>
    /// <param name = "highFrequency">高周波モーターの強さ（0から1）</param>
    /// <param name = "durationMilliseconds">Rumbleの持続時間（ミリ秒）</param>
    internal void SetGamepadRumble(float lowFrequency, float highFrequency,
        uint durationMilliseconds) => CoreException.ThrowIfFailed(NativeMethods.Core_InputSetGamepadRumble(Handle,
        lowFrequency, highFrequency, durationMilliseconds));
    /// <summary>
    /// 読み込み済みMeshから描画用Modelを生成する。
    /// </summary>
    /// <param name = "request">呼び出し時に固定した実行情報</param>
    /// <returns>CreateModelの処理結果</returns>
    internal NativeModel CreateModel(ModelCreation request) {

        string configAssetPath = request.ConfigAssetPath;
        string instanceName = request.InstanceName;
        Transform transform = request.Transform;
        string? initialAnimation = request.InitialAnimation;
        bool useInstancing = request.UseInstancing;
        bool useSkinning = request.UseSkinning;
        bool useMorphTargets = request.UseMorphTargets;
        bool useSway = request.UseSway;
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        using NativeUtf8String nativeConfigPath = new(configAssetPath);
        using NativeUtf8String nativeInstanceName = new(instanceName);
        using NativeUtf8String nativeInitialAnimation = new(initialAnimation);
        CoreModelCreateData createData = new() {

            configAssetPathUtf8 = nativeConfigPath.Pointer,
            instanceNameUtf8 = nativeInstanceName.Pointer,
            transform = NativeModel.ToCoreTransformData(transform),
            initialAnimationUtf8 = nativeInitialAnimation.Pointer,
            useInstancing = useInstancing ? 1 : 0,
            useSkinning = useSkinning ? 1 : 0,
            useMorphTargets = useMorphTargets ? 1 : 0,
            useSway = useSway ? 1 : 0,
            sourceUnitScale = request.SourceUnitScale

        };
        void* modelHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Model_Create(Handle, &createData, &modelHandle));
        return new NativeModel(modelHandle);

    }
    /// <summary>
    /// Materialを生成する。
    /// </summary>
    internal NativeMaterial CreateMaterial() {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        void* materialHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Material_Create(Handle, &materialHandle));
        return new NativeMaterial(materialHandle);

    }
    /// <summary>
    /// Post Processをクリアする。
    /// </summary>
    internal void ClearPostProcess() => CoreException.ThrowIfFailed(NativeMethods.Core_PostProcessClear(Handle));
    /// <summary>
    /// Post Processを追加する。
    /// </summary>
    /// <param name = "material">割り当てまたは更新するMaterial Resource</param>
    internal void AddPostProcess(NativeMaterial material) {

        ArgumentValidation.NotNull(material);
        CoreException.ThrowIfFailed(NativeMethods.Core_PostProcessAdd(Handle, material.DangerousHandle));

    }
    /// <summary>
    /// Spriteを生成する。
    /// </summary>
    /// <param name = "textureAssetPath">textureAssetのLogical PathまたはFile Path</param>
    /// <param name = "spriteData">Spriteへ適用する描画Data</param>
    internal NativeSprite CreateSprite(string textureAssetPath, CoreSpriteData spriteData) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        using NativeUtf8String nativeTexturePath = new(textureAssetPath);
        void* spriteHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Sprite_Create(Handle, nativeTexturePath.Pointer, &spriteData, &spriteHandle));
        return new NativeSprite(spriteHandle);

    }
    /// <summary>
    /// FontとAtlasの設定からNative Fontを生成する。
    /// </summary>
    /// <param name = "fontAssetPath">Pack内のFont FileのPath</param>
    /// <param name = "registeredCharacters">Font Atlasへ登録する文字の一覧</param>
    /// <param name = "sourcePixelHeight">Fontを焼き込む基準のPixel高さ</param>
    /// <param name = "atlasWidth">文字Atlasの横Pixel数</param>
    /// <param name = "atlasHeight">文字Atlasの縦Pixel数</param>
    /// <param name = "glyphPadding">Glyphの間に置くPixel余白</param>
    /// <returns>CreateFontの処理結果</returns>
    internal NativeFont CreateFont(string fontAssetPath, string registeredCharacters, float sourcePixelHeight,
        uint atlasWidth, uint atlasHeight, uint glyphPadding) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        using NativeUtf8String nativeFontPath = new(fontAssetPath);
        using NativeUtf8String nativeCharacters = new(registeredCharacters);
        CoreFontCreateData fontData = new() {

            fontAssetPathUtf8 = nativeFontPath.Pointer,
            registeredCharactersUtf8 = nativeCharacters.Pointer,
            sourcePixelHeight = sourcePixelHeight,
            atlasWidth = atlasWidth,
            atlasHeight = atlasHeight,
            glyphPadding = glyphPadding

        };
        void* fontHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Font_Create(Handle, &fontData, &fontHandle));
        return new NativeFont(fontHandle);

    }
    /// <summary>
    /// Textを生成する。
    /// </summary>
    /// <param name = "font">Textが参照する共有Font Resource</param>
    /// <param name = "text">設定または変換する文字列</param>
    /// <param name = "textData">Textへ適用する描画Data</param>
    internal NativeText CreateText(NativeFont font, string text, CoreTextData textData) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        ArgumentValidation.NotNull(font);
        ArgumentValidation.NotNull(text);
        using NativeUtf8String nativeText = new(text);
        void* textHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Text_Create(Handle, font.DangerousHandle, nativeText.Pointer, &textData, &textHandle));
        return new NativeText(textHandle);

    }
    /// <summary>
    /// Audio Sourceを生成する。
    /// </summary>
    /// <param name = "audioAssetPath">audioAssetのLogical PathまたはFile Path</param>
    /// <param name = "sourceData">Audio Sourceへ適用する再生Data</param>
    internal NativeAudioSource CreateAudioSource(string audioAssetPath, CoreAudioSourceData sourceData) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        using NativeUtf8String nativeAudioPath = new(audioAssetPath);
        void* sourceHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.AudioSource_Create(Handle, nativeAudioPath.Pointer, &sourceData, &sourceHandle));
        return new NativeAudioSource(sourceHandle);

    }
    /// <summary>
    /// Lightを生成する。
    /// </summary>
    /// <param name = "data">処理に使用するData</param>
    internal NativeLight CreateLight(CoreLightData data) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        void* lightHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Light_Create(Handle, &data, &lightHandle));
        return new NativeLight(lightHandle);

    }
    /// <summary>
    /// Physics Bodyを生成する。
    /// </summary>
    /// <param name = "transform">対象Objectへ適用するTransform</param>
    /// <param name = "data">処理に使用するData</param>
    /// <returns>対象Resourceの現在Transformを返す。</returns>
    internal NativePhysicsBody CreatePhysicsBody(Transform transform, CorePhysicsBodyData data) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        CoreTransformData nativeTransform = NativeModel.ToCoreTransformData(transform);
        void* bodyHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_Create(Handle, &nativeTransform, &data, &bodyHandle));
        return new NativePhysicsBody(bodyHandle);

    }
    /// <summary>
    /// 指定したRayと衝突MaskでNative Physicsへ問い合わせる。
    /// </summary>
    /// <param name = "request">呼び出し時に固定した実行情報</param>
    /// <returns>RaycastPhysicsの処理結果</returns>
    internal (bool Hit, Vector3 Position, Vector3 Normal, float Distance, uint CollisionId, ulong UserId) RaycastPhysics(PhysicsRay request) {

        Vector3 origin = request.Origin;
        Vector3 direction = request.Direction;
        float distance = request.Distance;
        uint collisionLayer = request.CollisionLayer;
        uint collisionMask = request.CollisionMask;
        uint collisionId = request.CollisionId;
        uint ignoredCollisionIds = request.IgnoredCollisionIds;
        bool hitTriggers = request.HitTriggers;
        bool hitStatic = request.HitStatic;
        bool hitDynamic = request.HitDynamic;
        CorePhysicsRaycastData data = default;
        data.origin[0] = origin.X;
        data.origin[1] = origin.Y;
        data.origin[2] = origin.Z;
        data.direction[0] = direction.X;
        data.direction[1] = direction.Y;
        data.direction[2] = direction.Z;
        data.distance = distance;
        data.collisionLayer = collisionLayer;
        data.collisionMask = collisionMask;
        data.collisionId = collisionId;
        data.ignoredCollisionIds = ignoredCollisionIds;
        data.hitTriggers = hitTriggers ? 1 : 0;
        data.hitStatic = hitStatic ? 1 : 0;
        data.hitDynamic = hitDynamic ? 1 : 0;
        CorePhysicsRaycastHit hit = default;
        CoreException.ThrowIfFailed(NativeMethods.Core_PhysicsRaycast(Handle, &data, &hit));
        return (hit.hit != 0, new Vector3(hit.position[0], hit.position[1], hit.position[2]), new Vector3(hit.normal[0],
            hit.normal[1], hit.normal[2]), hit.distance, hit.collisionId, hit.userId);

    }
    /// <summary>
    /// Particle Effectを再生する。
    /// </summary>
    /// <param name = "effectAssetPath">Particle Effect JSONのLogical Asset Path</param>
    /// <param name = "position">Effectを発生させるWorld座標</param>
    /// <returns>再生したEffectのNativeハンドルを所有する部品</returns>
    internal NativeParticleEffect PlayParticleEffect(string effectAssetPath, Vector3 position) {

        CoreParticleEffectData data = default;
        data.position[0] = position.X;
        data.position[1] = position.Y;
        data.position[2] = position.Z;
        using NativeUtf8String nativeEffectPath = new(effectAssetPath);
        void* effectHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_Play(Handle, nativeEffectPath.Pointer, &data, &effectHandle));
        return new NativeParticleEffect(effectHandle);

    }
    /// <summary>
    /// Effekseer Effect Assetを読み込む。Pack内のFileだけを読み、Main Threadで呼ぶ。
    /// </summary>
    /// <param name = "effectAssetPath">Effect FileのLogical Asset Path（.efkefcまたは.efk）</param>
    /// <param name = "magnification">読込時にEffect全体へ掛ける拡大率</param>
    /// <returns>読み込んだEffect Assetを所有する部品</returns>
    internal NativeEffekseerEffect LoadEffekseerEffect(string effectAssetPath, float magnification) {

        using NativeUtf8String nativeEffectPath = new(effectAssetPath);
        void* effectHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.EffekseerEffect_Load(Handle, nativeEffectPath.Pointer, magnification, &effectHandle));
        return new NativeEffekseerEffect(effectHandle);

    }
    /// <summary>
    /// Effekseerで再生中のInstanceをすべて停止する。
    /// </summary>
    internal void StopAllEffekseer() => CoreException.ThrowIfFailed(NativeMethods.Effekseer_StopAll(Handle));
    /// <summary>
    /// Effekseerで再生中のすべてのInstanceを一時停止または再開する（ヒットストップ用）。
    /// </summary>
    /// <param name = "paused">一時停止する場合はtrue</param>
    internal void SetEffekseerPaused(bool paused) => CoreException.ThrowIfFailed(NativeMethods.Effekseer_SetAllPaused(Handle,
        paused ? 1 : 0));
    /// <summary>
    /// Native Render Settings形式へ値を変換する。
    /// </summary>
    /// <param name = "settings">適用する設定Data</param>
    /// <returns>Native境界へ渡す描画設定の値Snapshot</returns>
    internal static CoreRenderSettingsData ToNativeRenderSettings(RenderSettings settings) {

        ArgumentValidation.NotNull(settings);
        settings.Validate();
        CoreRenderSettingsData native = default;
        native.clearColor[0] = settings.ClearColor[0];
        native.clearColor[1] = settings.ClearColor[1];
        native.clearColor[2] = settings.ClearColor[2];
        native.clearColor[3] = settings.ClearColor[3];
        native.normalMappingEnabled = settings.NormalMappingEnabled ? 1 : 0;
        native.gpuInstancingEnabled = settings.GpuInstancingEnabled ? 1 : 0;
        native.bloomEnabled = settings.BloomEnabled ? 1 : 0;
        native.particleTrailEnabled = settings.ParticleTrailEnabled ? 1 : 0;
        native.debugUiEnabled = settings.DebugUiEnabled ? 1 : 0;
        native.physicsDebugDrawEnabled = settings.PhysicsDebugDrawEnabled ? 1 : 0;
        native.swayEnabled = settings.SwayEnabled ? 1 : 0;
        native.bloomThreshold = settings.BloomThreshold;
        native.bloomKnee = settings.BloomKnee;
        native.bloomStrength = settings.BloomStrength;
        native.bloomBlurScale = settings.BloomBlurScale;
        native.directionalShadowDistance = settings.DirectionalShadowDistance;
        native.directionalShadowSize = settings.DirectionalShadowSize;
        native.directionalShadowNearZ = settings.DirectionalShadowNearZ;
        native.directionalShadowFarZ = settings.DirectionalShadowFarZ;
        native.directionalShadowViewDistance = settings.DirectionalShadowViewDistance;
        native.directionalShadowNearSplit = settings.DirectionalShadowNearSplit;
        native.directionalShadowMiddleSplit = settings.DirectionalShadowMiddleSplit;
        native.directionalShadowBlendFraction = settings.DirectionalShadowBlendFraction;
        return native;

    }

    /// <summary>
    /// UTF-8 Bufferを確保し、問い合わせの間の機器追加で拡大した場合だけ取り直す。
    /// </summary>
    /// <param name="list">接続一覧ならtrue、現在名ならfalse</param>
    /// <returns>複写済みの機器名</returns>
    private string[] ReadAudioOutputText(bool list) {

        ulong size = 0;
        CoreException.ThrowIfFailed(list
            ? NativeMethods.Core_AudioGetOutputDevices(Handle, null, 0, &size)
            : NativeMethods.Core_AudioGetCurrentOutputDevice(Handle, null, 0, &size));
        for (int attempt = 0; attempt < 3; ++attempt) {

            if (size > int.MaxValue) {

                throw new InvalidDataException("音声出力の一覧が大きすぎます。");

            }
            if (size == 0) {

                return [];

            }
            byte[] data = new byte[(int)size];
            ulong written = 0;
            fixed (byte* destination = data) {

                CoreResult result = list
                    ? NativeMethods.Core_AudioGetOutputDevices(Handle, destination, size, &written)
                    : NativeMethods.Core_AudioGetCurrentOutputDevice(Handle, destination, size, &written);
                if (written > size && result == CoreResult.CoreResult_InvalidArgument) {

                    size = written;
                    continue;

                }
                CoreException.ThrowIfFailed(result);

            }
            return Encoding.UTF8.GetString(data, 0, checked((int)written)).Split('\0', StringSplitOptions.RemoveEmptyEntries);

        }
        throw new IOException("音声出力の列挙中にデバイスの構成が繰り返し変わりました。");

    }
    /// <summary>
    /// 全表示を1回のC ABI呼出しで複写し、前Frameの残りも確実に消す。
    /// </summary>
    private void SynchronizeDecals() {

        CoreDecalData* entries = stackalloc CoreDecalData[128];
        uint count = 0;
        foreach (Decal decal in _decals) {

            if (!decal.Visible) {

                continue;

            }
            decal.Validate();
            entries[count++] = new CoreDecalData {

                material = decal.Material.Bind(this).DangerousHandle,
                transform = NativeModel.ToCoreTransformData(decal.Transform),
                opacity = decal.Opacity,
                normalThreshold = decal.NormalThreshold,
                shape = (CoreDecalShape)decal.Shape,
                sectorAngleDegrees = decal.SectorAngleDegrees,
                sectorDirectionDegrees = decal.SectorDirectionDegrees,
                renderLayer = (CoreRenderLayer)decal.RenderLayer

            };

        }
        CoreException.ThrowIfFailed(NativeMethods.Core_SetDecals(Handle, count == 0 ? null : entries, count));

    }

}
