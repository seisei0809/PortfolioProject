using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 再生中のEffectと、その持ち主・今の時間倍率。
/// </summary>
internal sealed class ActiveParticleEffect {

    /// <summary>
    /// 再生中のNative Effectを保持する。
    /// </summary>
    public required NativeParticleEffect Effect { get; init; }
    /// <summary>
    /// Effectを出したCharacterを保持する。持ち主がいなければnull。
    /// </summary>
    public Character? Owner { get; init; }
    /// <summary>
    /// 所有者のない粒子の基準再生速度を取得する。
    /// </summary>
    public float BaseTimeScale { get; init; }
    /// <summary>
    /// Effectへ設定済みの時間倍率を取得または設定する。
    /// </summary>
    public float TimeScale { get; set; }

}
