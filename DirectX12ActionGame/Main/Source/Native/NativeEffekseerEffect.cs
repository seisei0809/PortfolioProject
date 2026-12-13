using System.Numerics;

namespace Seisei3DActionGame.Native;

/// <summary>
/// CoreEffekseerEffectHandleを所有し、Effect Assetの再生と解放を行う。
/// </summary>
internal unsafe sealed class NativeEffekseerEffect : IDisposable {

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

    /// <summary>
    /// NativeEffekseerEffectを初期化する。
    /// </summary>
    /// <param name="handle">対象Native ResourceのHandle</param>
    internal NativeEffekseerEffect(void* handle) {

        _handle = handle != null ? handle : throw new ArgumentException("Effekseerエフェクトのハンドルにはnullを指定できません。", nameof(handle));

    }

    /// <summary>
    /// 所有しているResourceを解放する。再生中のInstanceは終了まで再生を続ける。
    /// </summary>
    public void Dispose() {

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        if (_handle != null) {

            NativeMethods.EffekseerEffect_Destroy(_handle);
            _handle = null;

        }

        GC.SuppressFinalize(this);

    }
    /// <summary>
    /// Effectを再生する。
    /// </summary>
    /// <param name="position">World空間の再生位置</param>
    /// <param name="rotationDegrees">X・Y・Z軸のEuler角、度</param>
    /// <param name="scale">X・Y・Zの拡大率</param>
    /// <param name="speed">再生速度（0以上、1で通常）</param>
    /// <returns>再生Instanceを所有する部品</returns>
    internal NativeEffekseerInstance Play(Vector3 position, Vector3 rotationDegrees, Vector3 scale, float speed) {

        CoreEffekseerPlayData data = default;
        data.position[0] = position.X;
        data.position[1] = position.Y;
        data.position[2] = position.Z;
        data.rotationDegrees[0] = rotationDegrees.X;
        data.rotationDegrees[1] = rotationDegrees.Y;
        data.rotationDegrees[2] = rotationDegrees.Z;
        data.scale[0] = scale.X;
        data.scale[1] = scale.Y;
        data.scale[2] = scale.Z;
        data.speed = speed;
        void* instanceHandle = null;
        CoreException.ThrowIfFailed(NativeMethods.EffekseerEffect_Play(Handle, &data, &instanceHandle));
        return new NativeEffekseerInstance(instanceHandle);

    }

}
