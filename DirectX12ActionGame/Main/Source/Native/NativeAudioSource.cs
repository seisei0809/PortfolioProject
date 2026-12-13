namespace Seisei3DActionGame.Native;

/// <summary>
/// CoreAudioSourceHandleを所有し、DisposeでNative Audio Sourceを解放する。
/// </summary>
internal unsafe sealed class NativeAudioSource : IDisposable {

    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null) {

            NativeMethods.AudioSource_Destroy(_handle);
            _handle = null;

        }

        GC.SuppressFinalize(this);

    }

    /// <summary>
    /// NativeAudioSourceを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeAudioSource(void* handle) {

        _handle = handle != null ? handle : throw new ArgumentException("AudioSourceのハンドルにはnullを指定できません。", nameof(handle));

    }
    /// <summary>
    /// 描く値をまとめて差し替える。
    /// </summary>
    /// <param name="data">新しい位置・音量・高さ</param>
    internal void SetData(CoreAudioSourceData data) => CoreException.ThrowIfFailed(NativeMethods.AudioSource_SetData(Handle, &data));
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
    /// 再生中の音声素材の先頭からの秒数を取得する。
    /// </summary>
    /// <returns>素材内の秒数</returns>
    internal float GetPlaybackSeconds() {

        float seconds;
        CoreException.ThrowIfFailed(NativeMethods.AudioSource_GetPlaybackSeconds(Handle, &seconds));
        return seconds;

    }

    /// <summary>
    /// Coreが返したHandleを保持する。破棄後はnull。
    /// </summary>
    private void* _handle;

    /// <summary>
    /// 破棄していないかを確かめてHandleを取得する。
    /// </summary>
    private void* Handle {

        get {

            ArgumentValidation.NotDisposed(_handle == null, this);
            return _handle;

        }

    }

}
