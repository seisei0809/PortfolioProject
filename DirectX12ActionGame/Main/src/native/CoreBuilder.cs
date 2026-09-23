using Seisei3DActionGame.Configuration;

namespace Seisei3DActionGame.Native;

/// <summary>
/// Core生成前の設定を蓄積し、互換API Versionを確認してCore Runtimeを構築する。
/// </summary>
public unsafe sealed class CoreBuilder : IDisposable
{
    /// <summary>
    /// CoreBuilderを初期化する。
    /// </summary>
    public CoreBuilder()
    {
        /// <summary>
        /// builderHandleを保持する。
        /// </summary>
        void* builderHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_Create(&builderHandle));
        _handle = builderHandle;
    }
    /// <summary>
    /// 対象を適用する。
    /// </summary>
    /// <param name="settings">適用する設定Data</param>
    /// <param name="assetPackPath">assetPackのLogical PathまたはFile Path</param>
    /// <returns>現在状態を表す文字列を返す。</returns>
    public CoreBuilder Apply(BuildSettings settings, string assetPackPath)
    {
        /// <summary>
        /// nativeWindowTitleを保持する。
        /// </summary>
        using NativeUtf8String nativeWindowTitle = new(settings.WindowTitle);
        /// <summary>
        /// nativeAssetPackPathを保持する。
        /// </summary>
        using NativeUtf8String nativeAssetPackPath = new(assetPackPath);
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetWindowTitle(
            Handle,
            nativeWindowTitle.Pointer));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetWindowSize(
            Handle,
            settings.WindowWidth,
            settings.WindowHeight));
        /// <summary>
        /// windowModeを保持する。
        /// </summary>
        CoreWindowMode windowMode = settings.WindowMode.Equals(
            "Fullscreen",
            StringComparison.OrdinalIgnoreCase)
            ? CoreWindowMode.CoreWindowMode_Fullscreen
            : CoreWindowMode.CoreWindowMode_Windowed;
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetWindowMode(Handle, windowMode));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetVSync(Handle, settings.VSync ? 1 : 0));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetBackBufferCount(
            Handle,
            settings.BackBufferCount));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetShadowMapSize(
            Handle,
            settings.ShadowMapSize));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetPhysicsSettings(
            Handle,
            settings.Physics.Gravity[0],
            settings.Physics.Gravity[1],
            settings.Physics.Gravity[2],
            settings.Physics.FixedDeltaSeconds));
        /// <summary>
        /// renderSettingsを保持する。
        /// </summary>
        CoreRenderSettingsData renderSettings = CoreRuntime.ToNativeRenderSettings(settings.Rendering);
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetRenderSettings(
            Handle,
            &renderSettings));
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_SetAssetPackPath(
            Handle,
            nativeAssetPackPath.Pointer));
        return this;
    }
    /// <summary>
    /// 対象を構築する。
    /// </summary>
    /// <returns>構築した値を返す。</returns>
    public CoreRuntime Build()
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        /// <summary>
        /// loadedApiVersionを保持する。
        /// </summary>
        uint loadedApiVersion = NativeMethods.Core_GetApiVersion();
        if (NativeMethods.Core_IsApiCompatible(ExpectedCoreApiVersion) == 0)
        {
            throw new InvalidOperationException(
                $"The loaded Core API is incompatible with Main. " +
                $"Main requires API {ExpectedCoreApiVersion}, loaded Core reports API {loadedApiVersion}.");
        }

        /// <summary>
        /// coreHandleを保持する。
        /// </summary>
        void* coreHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.CoreBuilder_Build(
            Handle,
            ExpectedCoreApiVersion,
            &coreHandle));
        return new CoreRuntime(coreHandle);
    }
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null)
        {
            NativeMethods.CoreBuilder_Destroy(_handle);
            _handle = null;
        }
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// MainがBuildされた時点で要求するC ABI世代。
    /// DLL自身から取得したVersionをそのまま戻すのではなく、Main側の期待値と照合する。
    /// </summary>
    internal const uint ExpectedCoreApiVersion = 1;

    /// <summary>
    /// Handleを保持する。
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
