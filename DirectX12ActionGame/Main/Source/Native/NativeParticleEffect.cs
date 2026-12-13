using System.Numerics;

namespace Seisei3DActionGame.Native;

/// <summary>
/// CoreParticleEffectHandleを所有し、Particle再生Instanceの操作と解放を行う。
/// </summary>
internal unsafe sealed class NativeParticleEffect : IDisposable {

    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null) {

            NativeMethods.ParticleEffect_Destroy(_handle);
            _handle = null;

        }

        GC.SuppressFinalize(this);

    }

    /// <summary>
    /// NativeParticleEffectを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeParticleEffect(void* handle) {

        _handle = handle != null ? handle : throw new ArgumentException("パーティクルエフェクトのハンドルにはnullを指定できません。", nameof(handle));

    }

    /// <summary>
    /// Playingかどうかを取得する。
    /// </summary>
    internal bool IsPlaying {

        get {

            int isPlaying = 0;
            CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_IsPlaying(Handle, &isPlaying));
            return isPlaying != 0;

        }

    }

    /// <summary>
    /// 粒子の所有者がハンドルを解放したかを取得する。
    /// </summary>
    internal bool IsDisposed => _handle == null;
    /// <summary>
    /// 再生位置を動かす。
    /// </summary>
    /// <param name="x">X成分</param>
    /// <param name="y">Y成分</param>
    /// <param name="z">Z成分</param>
    internal void SetPosition(float x, float y,
        float z) => CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_SetPosition(Handle, x, y, z));
    /// <summary>
    /// Effect位置を中心に、広がりと粒の大きさへ掛ける倍率を設定する。
    /// </summary>
    /// <param name="scale">倍率（0より大きい値）</param>
    internal void SetScale(float scale) => CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_SetScale(Handle, scale));
    /// <summary>
    /// Instance位置を中心にParticle本体とTrailをEuler角で回転する。
    /// </summary>
    /// <param name="rotation">X・Y・ZのEuler角、度</param>
    internal void SetRotation(Vector3 rotation) => CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_SetRotation(Handle,
        rotation.X, rotation.Y, rotation.Z));
    /// <summary>
    /// このEffect Instanceだけの時間倍率を設定する。
    /// </summary>
    /// <param name="timeScale">時間倍率（0で停止、1で通常速度）</param>
    internal void SetTimeScale(float timeScale) => CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_SetTimeScale(Handle,
        timeScale));
    /// <summary>
    /// エフェクトのStateを切り替えるFlagを設定する。
    /// </summary>
    /// <param name="name">Particle State Machineで更新するFlag名</param>
    /// <param name="value">Particle Flagへ設定するbool値</param>
    internal void SetFlag(string name, bool value) {

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        using NativeUtf8String nativeName = new(name);
        CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_SetFlag(Handle, nativeName.Pointer, value ? 1 : 0));

    }
    /// <summary>
    /// 対象を停止する。
    /// </summary>
    internal void Stop() => CoreException.ThrowIfFailed(NativeMethods.ParticleEffect_Stop(Handle));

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
