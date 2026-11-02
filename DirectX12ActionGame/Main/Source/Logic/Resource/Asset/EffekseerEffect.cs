using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Assets;

/// <summary>
/// GameAssets.pack内のEffekseer Effect Assetを表す。AssetManager.LoadEffekseerで共有Cacheから取得する。
/// </summary>
public sealed class EffekseerEffect : IDisposable {

    /// <summary>
    /// Native Effect Assetを保持する。
    /// </summary>
    private readonly NativeEffekseerEffect _native;

    /// <summary>
    /// Pack内のEffect File Pathを取得する。
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// EffekseerEffectを初期化する。
    /// </summary>
    /// <param name = "path">Pack内のEffect File Path</param>
    /// <param name = "native">読み込み済みのNative Effect Asset</param>
    internal EffekseerEffect(string path, NativeEffekseerEffect native) {

        Path = path;
        _native = native;

    }

    /// <summary>
    /// Effectを再生する。
    /// </summary>
    /// <param name = "position">World空間の再生位置</param>
    /// <param name = "rotationDegrees">X・Y・Z軸のEuler角、度</param>
    /// <param name = "scale">X・Y・Zの拡大率（0より大きい値）</param>
    /// <param name = "speed">再生速度（0以上、1で通常）</param>
    /// <returns>再生中Effectの操作用Instance</returns>
    public EffekseerInstance Play(Vector3 position, Vector3 rotationDegrees, Vector3 scale,
        float speed = 1.0f) => new(_native.Play(position, rotationDegrees, scale, speed));
    /// <summary>
    /// Effectを回転なし・等倍で再生する。
    /// </summary>
    /// <param name = "position">World空間の再生位置</param>
    /// <returns>再生中Effectの操作用Instance</returns>
    public EffekseerInstance Play(Vector3 position) => Play(position, Vector3.Zero, Vector3.One);
    /// <summary>
    /// Asset Handleを解放する。再生中のInstanceは終了まで再生を続ける。
    /// </summary>
    public void Dispose() => _native.Dispose();

}
