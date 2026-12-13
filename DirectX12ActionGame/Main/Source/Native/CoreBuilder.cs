using Seisei3DActionGame.Configuration;

namespace Seisei3DActionGame.Native;

/// <summary>
/// Core生成前の設定を蓄積し、互換API Versionを確認してCore Runtimeを構築する。
/// </summary>
public unsafe sealed class CoreBuilder : IDisposable {

    /// <summary>
    /// MainがBuildされた時点で要求するC ABI世代。 DLL自身から取得したVersionをそのまま戻すのではなく、Main側の期待値と照合する。
    /// </summary>
    internal const uint ExpectedCoreApiVersion = 58;

    /// <summary>
    /// C APIのCoreBuilderのHandleを保持する。破棄後はnull。
    /// </summary>
    private void* _handle;
    /// <summary>
    /// 起動時のWindow ModeがFullscreenかを保持する。構築したCoreRuntimeへ現在の状態として渡す。
    /// </summary>
    private bool _fullscreen;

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
    /// CoreBuilderを初期化する。
    /// </summary>
    public CoreBuilder() {

        void* builderHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_Create(&builderHandle));
        _handle = builderHandle;

    }
    /// <summary>
    /// Window・描画・物理・Asset Packの起動設定をBuilderへ渡す。
    /// </summary>
    /// <param name="settings">検証済みのCore起動設定</param>
    /// <param name="assetPackPath">読み込むAsset PackのFile Path</param>
    /// <returns>チェーンを続ける同じCoreBuilder</returns>
    public CoreBuilder Apply(BuildSettings settings, string assetPackPath) {

        SetWindowIcon(settings.WindowIcon);
        using NativeUtf8String nativeWindowTitle = new(settings.WindowTitle);
        using NativeUtf8String nativeAssetPackPath = new(assetPackPath);
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetWindowTitle(Handle, nativeWindowTitle.Pointer));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetWindowSize(Handle, settings.WindowWidth, settings.WindowHeight));
        CoreWindowMode windowMode = settings.WindowMode.Equals("Fullscreen",
            StringComparison.OrdinalIgnoreCase) ? CoreWindowMode.CoreWindowMode_Fullscreen : CoreWindowMode.CoreWindowMode_Windowed;
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetWindowMode(Handle, windowMode));
        _fullscreen = windowMode == CoreWindowMode.CoreWindowMode_Fullscreen;
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetVSync(Handle, settings.VSync ? 1 : 0));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetBackBufferCount(Handle, settings.BackBufferCount));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetShadowMapSize(Handle, settings.ShadowMapSize));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetRenderCapacity(Handle, settings.Capacity.Textures,
            settings.Capacity.Sprites));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetEffectCapacity(Handle, settings.Capacity.ParticleEffects,
            settings.Capacity.ParticlesPerEffect, settings.Capacity.Particles, settings.Capacity.EffekseerInstances));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetPhysicsSettings(Handle, settings.Physics.Gravity[0],
            settings.Physics.Gravity[1], settings.Physics.Gravity[2], settings.Physics.FixedDeltaSeconds));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetAudioSettings(Handle, settings.Audio.DopplerFactor));
        CoreRenderSettingsData renderSettings = CoreRuntime.ToNativeRenderSettings(settings.Rendering);
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetRenderSettings(Handle, &renderSettings));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetAssetPackPath(Handle, nativeAssetPackPath.Pointer));
        return this;

    }
    /// <summary>
    /// Window Iconに使うPack内PNGを指定する。空文字なら既定表示へ戻す。
    /// </summary>
    /// <param name="logicalPath">Pack内のPNG Path</param>
    /// <returns>チェーンを続ける同じCoreBuilder</returns>
    public CoreBuilder SetWindowIcon(string logicalPath) {

        ArgumentValidation.NotNull(logicalPath);
        if (logicalPath.Contains('\0')) {

            throw new ArgumentException("ウィンドウアイコンのパスにNUL文字を含めることはできません。", nameof(logicalPath));

        }
        using NativeUtf8String path = new(logicalPath);
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetWindowIcon(Handle, path.Pointer));
        return this;

    }
    /// <summary>
    /// Core APIの互換性を確認し、Native Runtimeを生成する。
    /// </summary>
    /// <returns>生成したCore Runtime</returns>
    public CoreRuntime Build() {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        uint loadedApiVersion = NativeMethods.Core_GetApiVersion();
        if (NativeMethods.Core_IsApiCompatible(ExpectedCoreApiVersion) == 0) {

            throw new InvalidOperationException($"読み込まれたCoreのAPIにMainとの互換性がありません。" + $"Mainが必要とするAPIは{ExpectedCoreApiVersion}ですが、読み込まれたCoreのAPIは{loadedApiVersion}です。");

        }

        void* coreHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_Build(Handle, ExpectedCoreApiVersion, &coreHandle));
        return new CoreRuntime(coreHandle, _fullscreen);

    }
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null) {

            NativeMethods.CoreBuilder_Destroy(_handle);
            _handle = null;

        }

        GC.SuppressFinalize(this);

    }

}
