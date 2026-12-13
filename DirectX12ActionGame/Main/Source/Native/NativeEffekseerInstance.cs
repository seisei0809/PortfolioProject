using System.Numerics;

namespace Seisei3DActionGame.Native;

/// <summary>
/// CoreEffekseerInstanceHandleを所有し、再生中Effectの操作とHandleの解放を行う。
/// </summary>
internal unsafe sealed class NativeEffekseerInstance : IDisposable {

    /// <summary>
    /// Coreが返したHandleを保持する。破棄後はnull。
    /// </summary>
    private void* _handle;

    /// <summary>
    /// 再生中かどうかを取得する。
    /// </summary>
    internal bool IsPlaying {

        get {

            int isPlaying = 0;
            CoreException.ThrowIfFailed(NativeMethods.EffekseerInstance_IsPlaying(Handle, &isPlaying));
            return isPlaying != 0;

        }

    }
    /// <summary>
    /// 破棄していないかを確かめてHandleを取得する。
    /// </summary>
    private void* Handle {

        get {

            ArgumentValidation.NotDisposed(_handle == null, this);
            return _handle;

        }

    }

    /// <summary>
    /// NativeEffekseerInstanceを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeEffekseerInstance(void* handle) {

        _handle = handle != null ? handle : throw new ArgumentException("Effekseerの再生ハンドルにはnullを指定できません。", nameof(handle));

    }

    /// <summary>
    /// 操作用Handleだけを解放する。再生は止めないため、止めたい場合は先にStopを呼ぶ。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null) {

            NativeMethods.EffekseerInstance_Destroy(_handle);
            _handle = null;

        }

        GC.SuppressFinalize(this);

    }
    /// <summary>
    /// 位置を設定する。
    /// </summary>
    /// <param name="position">World空間の位置</param>
    internal void SetPosition(Vector3 position) => CoreException.ThrowIfFailed(NativeMethods.EffekseerInstance_SetPosition(Handle,
        position.X, position.Y, position.Z));
    /// <summary>
    /// Euler角を設定する。
    /// </summary>
    /// <param name="rotationDegrees">X・Y・Z軸のEuler角、度</param>
    internal void SetRotation(Vector3 rotationDegrees) => CoreException.ThrowIfFailed(NativeMethods.EffekseerInstance_SetRotation(Handle,
        rotationDegrees.X, rotationDegrees.Y, rotationDegrees.Z));
    /// <summary>
    /// 拡大率を設定する。
    /// </summary>
    /// <param name="scale">X・Y・Zの拡大率（0より大きい値）</param>
    internal void SetScale(Vector3 scale) => CoreException.ThrowIfFailed(NativeMethods.EffekseerInstance_SetScale(Handle,
        scale.X, scale.Y, scale.Z));
    /// <summary>
    /// このInstanceだけの再生速度を設定する。
    /// </summary>
    /// <param name="speed">再生速度（0で停止、1で通常）</param>
    internal void SetSpeed(float speed) => CoreException.ThrowIfFailed(NativeMethods.EffekseerInstance_SetSpeed(Handle, speed));
    /// <summary>
    /// 即座に停止する。
    /// </summary>
    internal void Stop() => CoreException.ThrowIfFailed(NativeMethods.EffekseerInstance_Stop(Handle));

}
