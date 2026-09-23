namespace Seisei3DActionGame.Native;

/// <summary>
/// CoreAudioSourceHandleを所有し、DisposeでNative Audio Sourceを解放する。
/// </summary>
internal unsafe sealed class NativeAudioSource : IDisposable
{
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null)
        {
            NativeMethods.AudioSource_Destroy(_handle);
            _handle = null;
        }
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// NativeAudioSourceを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeAudioSource(void* handle)
    {
        _handle = handle != null
            ? handle
            : throw new ArgumentException("AudioSource handle must not be null.", nameof(handle));
    }
    /// <summary>
    /// Dataを設定する。
    /// </summary>
    /// <param name="data">処理に使用するData</param>
    internal void SetData(CoreAudioSourceData data) =>
        CoreException.ThrowIfFailed(NativeMethods.AudioSource_SetData(Handle, &data));
    /// <summary>
    /// 対象を再生する。
    /// </summary>
    internal void Play() => CoreException.ThrowIfFailed(NativeMethods.AudioSource_Play(Handle));
    /// <summary>
    /// NativeAudioSourceの進行状態を保持したまま一時停止する。
    /// </summary>
    internal void Pause() => CoreException.ThrowIfFailed(NativeMethods.AudioSource_Pause(Handle));
    /// <summary>
    /// 対象を停止する。
    /// </summary>
    internal void Stop() => CoreException.ThrowIfFailed(NativeMethods.AudioSource_Stop(Handle));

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
