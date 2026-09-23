namespace Seisei3DActionGame.Native;

/// <summary>
/// SpriteHandleを所有し、Screen Sprite描画DataをC ABIへ同期する。
/// </summary>
internal unsafe sealed class NativeSprite : IDisposable
{
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null)
        {
            NativeMethods.Sprite_Destroy(_handle);
            _handle = null;
        }
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// NativeSpriteを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeSprite(void* handle)
    {
        _handle = handle != null
            ? handle
            : throw new ArgumentException("Sprite handle must not be null.", nameof(handle));
    }
    /// <summary>
    /// Dataを設定する。
    /// </summary>
    /// <param name="data">処理に使用するData</param>
    internal void SetData(CoreSpriteData data) =>
        CoreException.ThrowIfFailed(NativeMethods.Sprite_SetData(Handle, &data));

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
