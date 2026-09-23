namespace Seisei3DActionGame.Native;

/// <summary>
/// CoreTextHandleを所有し、文字列とScreen Text描画DataをC ABIへ同期する。
/// </summary>
internal unsafe sealed class NativeText : IDisposable
{
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null)
        {
            NativeMethods.Text_Destroy(_handle);
            _handle = null;
        }
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// NativeTextを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeText(void* handle)
    {
        _handle = handle != null
            ? handle
            : throw new ArgumentException("Text handle must not be null.", nameof(handle));
    }
    /// <summary>
    /// Textを設定する。
    /// </summary>
    /// <param name="text">設定または変換する文字列</param>
    internal void SetText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        /// <summary>
        /// nativeTextを保持する。
        /// </summary>
        using NativeUtf8String nativeText = new(text);
        CoreException.ThrowIfFailed(NativeMethods.Text_SetText(Handle, nativeText.Pointer));
    }
    /// <summary>
    /// Dataを設定する。
    /// </summary>
    /// <param name="data">処理に使用するData</param>
    internal void SetData(CoreTextData data) =>
        CoreException.ThrowIfFailed(NativeMethods.Text_SetData(Handle, &data));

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
