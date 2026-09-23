namespace Seisei3DActionGame.Native;

/// <summary>
/// CoreFontHandleを所有し、共有SDF Font Resourceの生存期間を管理する。
/// </summary>
internal unsafe sealed class NativeFont : IDisposable
{
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null)
        {
            NativeMethods.Font_Destroy(_handle);
            _handle = null;
        }
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// NativeFontを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeFont(void* handle)
    {
        _handle = handle != null
            ? handle
            : throw new ArgumentException("Font handle must not be null.", nameof(handle));
    }

    /// <summary>
    /// Dangerous Handleを取得する。
    /// </summary>
    internal void* DangerousHandle => Handle;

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
