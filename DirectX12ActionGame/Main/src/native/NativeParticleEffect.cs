namespace Seisei3DActionGame.Native;

/// <summary>
/// CoreParticleEffectHandleを所有し、Particle再生Instanceの操作と解放を行う。
/// </summary>
internal unsafe sealed class NativeParticleEffect : IDisposable
{
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null)
        {
            NativeMethods.ParticleEffect_Destroy(_handle);
            _handle = null;
        }
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// NativeParticleEffectを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeParticleEffect(void* handle)
    {
        _handle = handle != null
            ? handle
            : throw new ArgumentException("ParticleEffect handle must not be null.", nameof(handle));
    }

    /// <summary>
    /// Playingかどうかを取得する。
    /// </summary>
    internal bool IsPlaying
    {
        get
        {
            /// <summary>
            /// isPlayingを保持する。
            /// </summary>
            int isPlaying = 0;
            CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_IsPlaying(Handle, &isPlaying));
            return isPlaying != 0;
        }
    }

    /// <summary>
    /// Positionを設定する。
    /// </summary>
    /// <param name="x">X成分</param>
    /// <param name="y">Y成分</param>
    /// <param name="z">Z成分</param>
    internal void SetPosition(float x, float y, float z) =>
        CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_SetPosition(Handle, x, y, z));
    /// <summary>
    /// Flagを設定する。
    /// </summary>
    /// <param name="name">Particle State Machineで更新するFlag名</param>
    /// <param name="value">Particle Flagへ設定するbool値</param>
    internal void SetFlag(string name, bool value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        /// <summary>
        /// nativeNameを保持する。
        /// </summary>
        using NativeUtf8String nativeName = new(name);
        CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_SetFlag(
            Handle,
            nativeName.Pointer,
            value ? 1 : 0));
    }
    /// <summary>
    /// 対象を停止する。
    /// </summary>
    internal void Stop() => CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_Stop(Handle));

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
