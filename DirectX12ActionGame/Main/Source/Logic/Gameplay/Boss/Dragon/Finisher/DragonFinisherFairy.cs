using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 発射から命中後の火花まで、妖精1体の描画と飛行経路を保持する。
/// </summary>
internal sealed class DragonFinisherFairy {

    /// <summary>
    /// 所有するParticleを取得または設定する。
    /// </summary>
    internal required NativeParticleEffect Particle { get; set; }
    /// <summary>
    /// 発射の台本時刻を取得する。
    /// </summary>
    internal required float StartTime { get; init; }
    /// <summary>
    /// 発射位置を取得する。
    /// </summary>
    internal required Vector3 From { get; init; }
    /// <summary>
    /// 軌道の制御点を取得する。
    /// </summary>
    internal required Vector3 Control { get; init; }
    /// <summary>
    /// 命中位置のずれを取得する。
    /// </summary>
    internal required Vector3 TargetOffset { get; init; }
    /// <summary>
    /// 命中を処理済みかを取得または設定する。
    /// </summary>
    internal bool Arrived { get; set; }

}
