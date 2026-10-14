using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// Clipの再生条件をまとめた変更不能な値。
/// </summary>
public readonly record struct AnimationPlayback {

    /// <summary>
    /// Clipの再生条件のClipを取得する。
    /// </summary>
    public required string Clip { get; init; }
    /// <summary>
    /// 同じClipでも先頭から再開するかを取得する。
    /// </summary>
    public bool Restart { get; init; } = true;
    /// <summary>
    /// Clipを繰り返し再生するかを取得する。
    /// </summary>
    public bool Loop { get; init; } = true;
    /// <summary>
    /// Clipの基準速度に掛ける再生倍率を取得する。
    /// </summary>
    public float Speed { get; init; } = 1.0f;

    /// <summary>
    /// 任意の再生・合成値を従来の既定値で初期化する。
    /// </summary>
    public AnimationPlayback() {

    }

}


