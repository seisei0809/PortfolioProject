using System.Numerics;
using System.Text;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Native;

/// <summary>
/// AssetPackを所有し、C ABIからNative Runtime BackendへEngine操作を配送する。
/// </summary>
public unsafe sealed class CoreRuntime : IDisposable
{
    /// <summary>
    /// Coreが直近の計測区間で保持しているFrames Per Secondを取得する。
    /// </summary>
    public double Fps
    {
        get
        {
            /// <summary>
            /// fpsを保持する。
            /// </summary>
            double fps = 0.0;
            CoreException.ThrowIfFailed(NativeMethods.Core_GetFps(Handle, &fps));
            return fps;
        }
    }

    /// <summary>
    /// Win32 Message Queueを処理し、Window Close後はMain Loop終了を通知する。
    /// </summary>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool PumpEvents()
    {
        /// <summary>
        /// shouldContinueを保持する。
        /// </summary>
        int shouldContinue = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_PumpEvents(Handle, &shouldContinue));
        return shouldContinue != 0;
    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public void Update(float deltaSeconds) =>
        CoreException.ThrowIfFailed(NativeMethods.Core_Update(Handle, deltaSeconds));
    /// <summary>
    /// Frameを開始するための状態を準備する。
    /// </summary>
    public void BeginFrame() =>
        CoreException.ThrowIfFailed(NativeMethods.Core_BeginFrame(Handle));
    /// <summary>
    /// Frameを完了し、結果を確定する。
    /// </summary>
    public void EndFrame() =>
        CoreException.ThrowIfFailed(NativeMethods.Core_EndFrame(Handle));
    /// <summary>
    /// Fullscreenを設定する。
    /// </summary>
    /// <param name="enabled">有効にする場合はtrue</param>
    public void SetFullscreen(bool enabled) =>
        CoreException.ThrowIfFailed(NativeMethods.Core_SetWindowMode(
            Handle,
            enabled ? CoreWindowMode.CoreWindowMode_Fullscreen : CoreWindowMode.CoreWindowMode_Windowed));
    /// <summary>
    /// Client Sizeを取得する。
    /// </summary>
    /// <returns>ClientSizeの現在値を返す。</returns>
    public (uint Width, uint Height) GetClientSize()
    {
        /// <summary>
        /// widthを保持する。
        /// </summary>
        uint width = 0;
        /// <summary>
        /// heightを保持する。
        /// </summary>
        uint height = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_GetClientSize(
            Handle,
            &width,
            &height));
        return (width, height);
    }
    /// <summary>
    /// Cameraを設定する。
    /// </summary>
    /// <param name="position">対象のWorldまたはScreen Position</param>
    /// <param name="forward">CameraまたはListenerの前方向Vector</param>
    /// <param name="up">CameraまたはListenerの上方向Vector</param>
    /// <param name="fovYDegrees">Vertical FOV（degree）</param>
    /// <param name="nearZ">ProjectionのNear Clip距離</param>
    /// <param name="farZ">ProjectionのFar Clip距離</param>
    public void SetCamera(
        Vector3 position,
        Vector3 forward,
        Vector3 up,
        float fovYDegrees,
        float nearZ,
        float farZ)
    {
        /// <summary>
        /// cameraを保持する。
        /// </summary>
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
    /// <param name="settings">適用する設定Data</param>
    public void SetRenderSettings(RenderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        /// <summary>
        /// nativeSettingsを保持する。
        /// </summary>
        CoreRenderSettingsData nativeSettings = ToNativeRenderSettings(settings);
        CoreException.ThrowIfFailed(NativeMethods.Core_SetRenderSettings(Handle, &nativeSettings));
    }
    /// <summary>
    /// 指定Logical Pathが読み込み済みGameAssets.packに存在するか判定する。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool AssetExists(string logicalPath)
    {
        /// <summary>
        /// nativePathを保持する。
        /// </summary>
        using NativeUtf8String nativePath = new(logicalPath);
        /// <summary>
        /// existsを保持する。
        /// </summary>
        int exists = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetExists(Handle, nativePath.Pointer, &exists));
        return exists != 0;
    }
    /// <summary>
    /// Assetを読み取る。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>読み取ったDataを返す。</returns>
    public byte[] ReadAsset(string logicalPath)
    {
        /// <summary>
        /// nativePathを保持する。
        /// </summary>
        using NativeUtf8String nativePath = new(logicalPath);
        /// <summary>
        /// sizeを保持する。
        /// </summary>
        ulong size = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetGetSize(Handle, nativePath.Pointer, &size));
        if (size > int.MaxValue)
        {
            throw new InvalidDataException($"Asset is too large for a managed array: {logicalPath}");
        }
        /// <summary>
        /// dataを保持する。
        /// </summary>
        byte[] data = new byte[(int)size];
        if (data.Length > 0)
        {
            fixed (byte* destination = data)
            {
                CoreException.ThrowIfFailed(NativeMethods.Core_AssetRead(
                    Handle,
                    nativePath.Pointer,
                    destination,
                    size));
            }
        }
        return data;
    }
    /// <summary>
    /// Asset Textを読み取る。
    /// </summary>
    /// <param name="logicalPath">対象AssetのPath</param>
    /// <returns>読み取ったDataを返す。</returns>
    public string ReadAssetText(string logicalPath) => Encoding.UTF8.GetString(ReadAsset(logicalPath));
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null)
        {
            NativeMethods.Core_Destroy(_handle);
            _handle = null;
        }
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// CoreRuntimeを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal CoreRuntime(void* handle)
    {
        _handle = handle != null
            ? handle
            : throw new ArgumentException("Core handle must not be null.", nameof(handle));
    }
    // Worker ThreadではCPU側の解析/Decodeだけを行う。
    // Model/Sprite/AudioSourceのNative Resource生成はComponentがMain Threadで行う。
    /// <summary>
    /// Model Assetを事前準備する。
    /// </summary>
    /// <param name="configAssetPath">configAssetのLogical PathまたはFile Path</param>
    /// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
    /// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
    internal void PrepareModelAsset(
        string configAssetPath,
        bool useSkinning,
        bool useMorphTargets)
    {
        /// <summary>
        /// nativePathを保持する。
        /// </summary>
        using NativeUtf8String nativePath = new(configAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetPrepareModel(
            Handle,
            nativePath.Pointer,
            useSkinning ? 1 : 0,
            useMorphTargets ? 1 : 0));
    }
    /// <summary>
    /// Texture Assetを事前準備する。
    /// </summary>
    /// <param name="textureAssetPath">textureAssetのLogical PathまたはFile Path</param>
    internal void PrepareTextureAsset(string textureAssetPath)
    {
        /// <summary>
        /// nativePathを保持する。
        /// </summary>
        using NativeUtf8String nativePath = new(textureAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetPrepareTexture(
            Handle,
            nativePath.Pointer));
    }
    /// <summary>
    /// Audio Assetを事前準備する。
    /// </summary>
    /// <param name="audioAssetPath">audioAssetのLogical PathまたはFile Path</param>
    /// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
    internal void PrepareAudioAsset(string audioAssetPath, bool spatial)
    {
        /// <summary>
        /// nativePathを保持する。
        /// </summary>
        using NativeUtf8String nativePath = new(audioAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Core_AssetPrepareAudio(
            Handle,
            nativePath.Pointer,
            spatial ? 1 : 0));
    }
    /// <summary>
    /// Font Assetを事前準備する。
    /// </summary>
    /// <param name="fontAssetPath">fontAssetのLogical PathまたはFile Path</param>
    /// <param name="registeredCharacters">SDF Atlasへ登録する文字集合</param>
    /// <param name="sourcePixelHeight">SDF生成元Glyphの高さ（pixel）</param>
    /// <param name="atlasWidth">SDF Font Atlasの幅（pixel）</param>
    /// <param name="atlasHeight">SDF Font Atlasの高さ（pixel）</param>
    /// <param name="glyphPadding">SDF Glyph間のPadding（pixel）</param>
    internal void PrepareFontAsset(
        string fontAssetPath,
        string registeredCharacters,
        float sourcePixelHeight,
        uint atlasWidth,
        uint atlasHeight,
        uint glyphPadding)
    {
        /// <summary>
        /// nativeFontPathを保持する。
        /// </summary>
        using NativeUtf8String nativeFontPath = new(fontAssetPath);
        /// <summary>
        /// nativeCharactersを保持する。
        /// </summary>
        using NativeUtf8String nativeCharacters = new(registeredCharacters);
        /// <summary>
        /// fontDataを保持する。
        /// </summary>
        CoreFontCreateData fontData = new()
        {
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
    /// <param name="virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    internal bool IsKeyDown(int virtualKey)
    {
        /// <summary>
        /// isDownを保持する。
        /// </summary>
        int isDown = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputIsKeyDown(Handle, virtualKey, &isDown));
        return isDown != 0;
    }
    /// <summary>
    /// Key Pressedかどうかを確認する。
    /// </summary>
    /// <param name="virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    internal bool IsKeyPressed(int virtualKey)
    {
        /// <summary>
        /// isPressedを保持する。
        /// </summary>
        int isPressed = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputIsKeyPressed(Handle, virtualKey, &isPressed));
        return isPressed != 0;
    }
    /// <summary>
    /// Mouse Deltaを取得する。
    /// </summary>
    /// <returns>現在状態から求めたベクトル値を返す。</returns>
    internal Vector2 GetMouseDelta()
    {
        /// <summary>
        /// deltaXを保持する。
        /// </summary>
        float deltaX = 0.0f;
        /// <summary>
        /// deltaYを保持する。
        /// </summary>
        float deltaY = 0.0f;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputGetMouseDelta(
            Handle,
            &deltaX,
            &deltaY));
        return new Vector2(deltaX, deltaY);
    }
    /// <summary>
    /// Modelを生成する。
    /// </summary>
    /// <param name="configAssetPath">configAssetのLogical PathまたはFile Path</param>
    /// <param name="instanceName">対象を識別するinstance名</param>
    /// <param name="transform">対象Objectへ適用するTransform</param>
    /// <param name="initialAnimation">Model生成直後に選択するAnimation Clip名</param>
    /// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
    /// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
    /// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
    /// <param name="useSway">Sway機能を有効にする場合はtrue</param>
    /// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
    internal NativeModel CreateModel(
        string configAssetPath,
        string instanceName,
        Transform transform,
        string? initialAnimation,
        bool useInstancing,
        bool useSkinning,
        bool useMorphTargets,
        bool useSway)
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        /// <summary>
        /// nativeConfigPathを保持する。
        /// </summary>
        using NativeUtf8String nativeConfigPath = new(configAssetPath);
        /// <summary>
        /// nativeInstanceNameを保持する。
        /// </summary>
        using NativeUtf8String nativeInstanceName = new(instanceName);
        /// <summary>
        /// nativeInitialAnimationを保持する。
        /// </summary>
        using NativeUtf8String nativeInitialAnimation = new(initialAnimation);
        /// <summary>
        /// createDataを保持する。
        /// </summary>
        CoreModelCreateData createData = new()
        {
            configAssetPathUtf8 = nativeConfigPath.Pointer,
            instanceNameUtf8 = nativeInstanceName.Pointer,
            transform = NativeModel.ToCoreTransformData(transform),
            initialAnimationUtf8 = nativeInitialAnimation.Pointer,
            useInstancing = useInstancing ? 1 : 0,
            useSkinning = useSkinning ? 1 : 0,
            useMorphTargets = useMorphTargets ? 1 : 0,
            useSway = useSway ? 1 : 0
        };
        /// <summary>
        /// modelHandleを保持する。
        /// </summary>
        void* modelHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Model_Create(Handle, &createData, &modelHandle));
        return new NativeModel(modelHandle);
    }
    /// <summary>
    /// Materialを生成する。
    /// </summary>
    internal NativeMaterial CreateMaterial()
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        /// <summary>
        /// materialHandleを保持する。
        /// </summary>
        void* materialHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Material_Create(Handle, &materialHandle));
        return new NativeMaterial(materialHandle);
    }
    /// <summary>
    /// Post Processをクリアする。
    /// </summary>
    internal void ClearPostProcess() =>
        CoreException.ThrowIfFailed(NativeMethods.Core_PostProcessClear(Handle));
    /// <summary>
    /// Post Processを追加する。
    /// </summary>
    /// <param name="material">割り当てまたは更新するMaterial Resource</param>
    internal void AddPostProcess(NativeMaterial material)
    {
        ArgumentNullException.ThrowIfNull(material);
        CoreException.ThrowIfFailed(NativeMethods.Core_PostProcessAdd(
            Handle,
            material.DangerousHandle));
    }
    /// <summary>
    /// Spriteを生成する。
    /// </summary>
    /// <param name="textureAssetPath">textureAssetのLogical PathまたはFile Path</param>
    /// <param name="spriteData">Spriteへ適用する描画Data</param>
    internal NativeSprite CreateSprite(string textureAssetPath, CoreSpriteData spriteData)
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        /// <summary>
        /// nativeTexturePathを保持する。
        /// </summary>
        using NativeUtf8String nativeTexturePath = new(textureAssetPath);
        /// <summary>
        /// spriteHandleを保持する。
        /// </summary>
        void* spriteHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Sprite_Create(
            Handle,
            nativeTexturePath.Pointer,
            &spriteData,
            &spriteHandle));
        return new NativeSprite(spriteHandle);
    }
    /// <summary>
    /// Fontを生成する。
    /// </summary>
    /// <param name="fontAssetPath">fontAssetのLogical PathまたはFile Path</param>
    /// <param name="registeredCharacters">SDF Atlasへ登録する文字集合</param>
    /// <param name="sourcePixelHeight">SDF生成元Glyphの高さ（pixel）</param>
    /// <param name="atlasWidth">SDF Font Atlasの幅（pixel）</param>
    /// <param name="atlasHeight">SDF Font Atlasの高さ（pixel）</param>
    /// <param name="glyphPadding">SDF Glyph間のPadding（pixel）</param>
    internal NativeFont CreateFont(
        string fontAssetPath,
        string registeredCharacters,
        float sourcePixelHeight,
        uint atlasWidth,
        uint atlasHeight,
        uint glyphPadding)
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        /// <summary>
        /// nativeFontPathを保持する。
        /// </summary>
        using NativeUtf8String nativeFontPath = new(fontAssetPath);
        /// <summary>
        /// nativeCharactersを保持する。
        /// </summary>
        using NativeUtf8String nativeCharacters = new(registeredCharacters);
        /// <summary>
        /// fontDataを保持する。
        /// </summary>
        CoreFontCreateData fontData = new()
        {
            fontAssetPathUtf8 = nativeFontPath.Pointer,
            registeredCharactersUtf8 = nativeCharacters.Pointer,
            sourcePixelHeight = sourcePixelHeight,
            atlasWidth = atlasWidth,
            atlasHeight = atlasHeight,
            glyphPadding = glyphPadding
        };
        /// <summary>
        /// fontHandleを保持する。
        /// </summary>
        void* fontHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Font_Create(
            Handle,
            &fontData,
            &fontHandle));
        return new NativeFont(fontHandle);
    }
    /// <summary>
    /// Textを生成する。
    /// </summary>
    /// <param name="font">Textが参照する共有Font Resource</param>
    /// <param name="text">設定または変換する文字列</param>
    /// <param name="textData">Textへ適用する描画Data</param>
    internal NativeText CreateText(NativeFont font, string text, CoreTextData textData)
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(text);
        /// <summary>
        /// nativeTextを保持する。
        /// </summary>
        using NativeUtf8String nativeText = new(text);
        /// <summary>
        /// textHandleを保持する。
        /// </summary>
        void* textHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Text_Create(
            Handle,
            font.DangerousHandle,
            nativeText.Pointer,
            &textData,
            &textHandle));
        return new NativeText(textHandle);
    }
    /// <summary>
    /// Audio Sourceを生成する。
    /// </summary>
    /// <param name="audioAssetPath">audioAssetのLogical PathまたはFile Path</param>
    /// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
    internal NativeAudioSource CreateAudioSource(
        string audioAssetPath,
        CoreAudioSourceData sourceData)
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        /// <summary>
        /// nativeAudioPathを保持する。
        /// </summary>
        using NativeUtf8String nativeAudioPath = new(audioAssetPath);
        /// <summary>
        /// sourceHandleを保持する。
        /// </summary>
        void* sourceHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.AudioSource_Create(
            Handle,
            nativeAudioPath.Pointer,
            &sourceData,
            &sourceHandle));
        return new NativeAudioSource(sourceHandle);
    }
    /// <summary>
    /// Lightを生成する。
    /// </summary>
    /// <param name="data">処理に使用するData</param>
    internal NativeLight CreateLight(CoreLightData data)
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        /// <summary>
        /// lightHandleを保持する。
        /// </summary>
        void* lightHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.Light_Create(Handle, &data, &lightHandle));
        return new NativeLight(lightHandle);
    }
    /// <summary>
    /// Physics Bodyを生成する。
    /// </summary>
    /// <param name="transform">対象Objectへ適用するTransform</param>
    /// <param name="data">処理に使用するData</param>
    /// <returns>対象Resourceの現在Transformを返す。</returns>
    internal NativePhysicsBody CreatePhysicsBody(
        Transform transform,
        CorePhysicsBodyData data)
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        /// <summary>
        /// nativeTransformを保持する。
        /// </summary>
        CoreTransformData nativeTransform = NativeModel.ToCoreTransformData(transform);
        /// <summary>
        /// bodyHandleを保持する。
        /// </summary>
        void* bodyHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.PhysicsBody_Create(
            Handle,
            &nativeTransform,
            &data,
            &bodyHandle));
        return new NativePhysicsBody(bodyHandle);
    }
    /// <summary>
    /// Particle Effectを再生する。
    /// </summary>
    /// <param name="effectAssetPath">Particle Effect JSONのLogical Asset Path</param>
    /// <param name="x">X成分</param>
    /// <param name="y">Y成分</param>
    /// <param name="z">Z成分</param>
    /// <returns>現在状態を表す文字列を返す。</returns>
    internal NativeParticleEffect PlayParticleEffect(
        string effectAssetPath,
        float x,
        float y,
        float z)
    {
        /// <summary>
        /// dataを保持する。
        /// </summary>
        CoreParticleEffectData data = default;
        data.position[0] = x;
        data.position[1] = y;
        data.position[2] = z;
        /// <summary>
        /// nativeEffectPathを保持する。
        /// </summary>
        using NativeUtf8String nativeEffectPath = new(effectAssetPath);
        /// <summary>
        /// effectHandleを保持する。
        /// </summary>
        void* effectHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_Play(
            Handle,
            nativeEffectPath.Pointer,
            &data,
            &effectHandle));
        return new NativeParticleEffect(effectHandle);
    }
    /// <summary>
    /// Native Render Settings形式へ値を変換する。
    /// </summary>
    /// <param name="settings">適用する設定Data</param>
    /// <returns>変換後の値を返す。</returns>
    internal static CoreRenderSettingsData ToNativeRenderSettings(RenderSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();
        /// <summary>
        /// nativeを保持する。
        /// </summary>
        CoreRenderSettingsData native = default;
        native.clearColor[0] = settings.ClearColor[0];
        native.clearColor[1] = settings.ClearColor[1];
        native.clearColor[2] = settings.ClearColor[2];
        native.clearColor[3] = settings.ClearColor[3];
        native.normalMappingEnabled = settings.NormalMappingEnabled ? 1 : 0;
        native.gpuInstancingEnabled = settings.GpuInstancingEnabled ? 1 : 0;
        native.bloomEnabled = settings.BloomEnabled ? 1 : 0;
        native.particleTrailEnabled = settings.ParticleTrailEnabled ? 1 : 0;
        native.swayEnabled = settings.SwayEnabled ? 1 : 0;
        native.bloomThreshold = settings.BloomThreshold;
        native.bloomKnee = settings.BloomKnee;
        native.bloomStrength = settings.BloomStrength;
        native.bloomBlurScale = settings.BloomBlurScale;
        native.directionalShadowDistance = settings.DirectionalShadowDistance;
        native.directionalShadowSize = settings.DirectionalShadowSize;
        native.directionalShadowNearZ = settings.DirectionalShadowNearZ;
        native.directionalShadowFarZ = settings.DirectionalShadowFarZ;
        native.directionalShadowStrength = settings.DirectionalShadowStrength;
        return native;
    }

    /// <summary>
    /// handleを保持する。
    /// </summary>
    private void* _handle;
    /// <summary>
    /// Handleを取得する。
    /// </summary>
    private void* Handle
    {
        get
        {
            ObjectDisposedException.ThrowIf(_handle == null, this);
            return _handle;
        }
    }
}
