namespace Seisei3DActionGame.Native;

/// <summary>
/// CoreLightHandleを所有し、Light DataとEnabled状態をC ABIへ同期する。
/// </summary>
internal unsafe sealed class NativeLight : IDisposable
{
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null)
        {
            NativeMethods.Light_Destroy(_handle);
            _handle = null;
        }
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// NativeLightを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeLight(void* handle)
    {
        _handle = handle != null
            ? handle
            : throw new ArgumentException("Light handle must not be null.", nameof(handle));
    }
    /// <summary>
    /// Dataを設定する。
    /// </summary>
    /// <param name="data">処理に使用するData</param>
    internal void SetData(CoreLightData data) =>
        CoreException.ThrowIfFailed(NativeMethods.Light_SetData(Handle, &data));
    /// <summary>
    /// false中はLight Dataを保持したままScene照明から除外する。
    /// </summary>
    internal void SetEnabled(bool enabled) =>
        CoreException.ThrowIfFailed(NativeMethods.Light_SetEnabled(Handle, enabled ? 1 : 0));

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
