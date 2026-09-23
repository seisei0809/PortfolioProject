namespace Seisei3DActionGame.Native;

/// <summary>
/// MaterialHandleを所有し、Shader・Texture・Parameter変更をC ABIへ渡す。
/// </summary>
internal unsafe sealed class NativeMaterial : IDisposable
{
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null)
        {
            NativeMethods.Material_Destroy(_handle);
            _handle = null;
        }
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// NativeMaterialを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeMaterial(void* handle)
    {
        _handle = handle != null
            ? handle
            : throw new ArgumentException("Material handle must not be null.", nameof(handle));
    }

    /// <summary>
    /// Dangerous Handleを取得する。
    /// </summary>
    internal void* DangerousHandle => Handle;

    /// <summary>
    /// Builtin Shaderを設定する。
    /// </summary>
    /// <param name="name">Custom Shader登録を識別する名前</param>
    internal void SetBuiltinShader(string name)
    {
        /// <summary>
        /// nativeNameを保持する。
        /// </summary>
        using NativeUtf8String nativeName = new(name);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetBuiltinShader(Handle, nativeName.Pointer));
    }
    /// <summary>
    /// Custom Shaderを設定する。
    /// </summary>
    /// <param name="compiledAssetPath">compiledAssetのLogical PathまたはFile Path</param>
    internal void SetCustomShader(string compiledAssetPath)
    {
        /// <summary>
        /// nativePathを保持する。
        /// </summary>
        using NativeUtf8String nativePath = new(compiledAssetPath);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetCustomShader(Handle, nativePath.Pointer));
    }
    /// <summary>
    /// Floatを設定する。
    /// </summary>
    /// <param name="name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name="value">Material float Parameterへ設定する値</param>
    internal void SetFloat(string name, float value)
    {
        /// <summary>
        /// nativeNameを保持する。
        /// </summary>
        using NativeUtf8String nativeName = new(name);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetFloat(Handle, nativeName.Pointer, value));
    }
    /// <summary>
    /// Vector4を設定する。
    /// </summary>
    /// <param name="name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name="x">X成分</param>
    /// <param name="y">Y成分</param>
    /// <param name="z">Z成分</param>
    /// <param name="w">float4 ParameterのW成分</param>
    internal void SetVector4(string name, float x, float y, float z, float w)
    {
        /// <summary>
        /// nativeNameを保持する。
        /// </summary>
        using NativeUtf8String nativeName = new(name);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetVector4(
            Handle,
            nativeName.Pointer,
            x,
            y,
            z,
            w));
    }
    /// <summary>
    /// Textureを設定する。
    /// </summary>
    /// <param name="name">Material ParameterまたはTexture Slotを識別する名前</param>
    /// <param name="logicalPath">対象AssetのPath</param>
    internal void SetTexture(string name, string logicalPath)
    {
        /// <summary>
        /// nativeNameを保持する。
        /// </summary>
        using NativeUtf8String nativeName = new(name);
        /// <summary>
        /// nativePathを保持する。
        /// </summary>
        using NativeUtf8String nativePath = new(logicalPath);
        CoreException.ThrowIfFailed(NativeMethods.Material_SetTexture(
            Handle,
            nativeName.Pointer,
            nativePath.Pointer));
    }
    /// <summary>
    /// Visibleを設定する。
    /// </summary>
    /// <param name="visible">描画対象にする場合はtrue</param>
    internal void SetVisible(bool visible) =>
        CoreException.ThrowIfFailed(NativeMethods.Material_SetVisible(Handle, visible ? 1 : 0));
    /// <summary>
    /// Blend Modeを設定する。
    /// </summary>
    /// <param name="blendMode">適用するOpaque / Transparent Blend Mode</param>
    internal void SetBlendMode(CoreBlendMode blendMode) =>
        CoreException.ThrowIfFailed(NativeMethods.Material_SetBlendMode(Handle, blendMode));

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
