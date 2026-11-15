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
    /// この切り替えだけに使う補間秒数を取得する。nullなら通常の補間秒数。
    /// 体の向きをClipの中で回し、終わりに論理の向きをまとめて切り替える時は0にして、前の姿勢が回った向きで混ざらないようにする。
    /// </summary>
    public float? Crossfade { get; init; }

    /// <summary>
    /// 指定を省略した再生・合成項目へ既定値を設定する。
    /// </summary>
    public AnimationPlayback() {

    }

}


