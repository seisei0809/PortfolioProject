using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Assets;

/// <summary>
/// 再生中のEffekseer Effectを操作する。Disposeは操作用Handleを手放すだけで、再生は止めない。
/// </summary>
public sealed class EffekseerInstance : IDisposable {

    /// <summary>
    /// Native Instanceを保持する。
    /// </summary>
    private readonly NativeEffekseerInstance _native;

    /// <summary>
    /// 再生中かどうかを取得する。
    /// </summary>
    public bool IsPlaying => _native.IsPlaying;

    /// <summary>
    /// EffekseerInstanceを初期化する。
    /// </summary>
    /// <param name = "native">再生中のNative Instance</param>
    internal EffekseerInstance(NativeEffekseerInstance native) {

        _native = native;

    }

    /// <summary>
    /// 位置を設定する。
    /// </summary>
    /// <param name = "position">World空間の位置</param>
    public void SetPosition(Vector3 position) => _native.SetPosition(position);
    /// <summary>
    /// Euler角を設定する。
    /// </summary>
    /// <param name = "rotationDegrees">X・Y・Z軸のEuler角、度</param>
    public void SetRotation(Vector3 rotationDegrees) => _native.SetRotation(rotationDegrees);
    /// <summary>
    /// 拡大率を設定する。
    /// </summary>
    /// <param name = "scale">X・Y・Zの拡大率（0より大きい値）</param>
    public void SetScale(Vector3 scale) => _native.SetScale(scale);
    /// <summary>
    /// このInstanceだけの再生速度を設定する。
    /// </summary>
    /// <param name = "speed">再生速度（0で停止、1で通常）</param>
    public void SetSpeed(float speed) => _native.SetSpeed(speed);
    /// <summary>
    /// 即座に停止する。
    /// </summary>
    public void Stop() => _native.Stop();
    /// <summary>
    /// 操作用Handleを手放す。再生は止めないため、止める場合は先にStopを呼ぶ。
    /// </summary>
    public void Dispose() => _native.Dispose();

}
