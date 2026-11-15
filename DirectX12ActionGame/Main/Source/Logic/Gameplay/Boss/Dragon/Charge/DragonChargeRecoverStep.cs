using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 起き上がりClipを最後まで流して、通常の待機へ返す。
/// </summary>
internal sealed class DragonChargeRecoverStep : DragonChargeStep {

    /// <summary>
    /// 起き上がりの段階を共有データへ接続する。
    /// </summary>
    /// <param name="context">突進一回の所有者・設定・固定進路</param>
    internal DragonChargeRecoverStep(DragonChargeContext context) : base(context) {

    }
    /// <summary>
    /// 起き上がりの時計とClipを開始する。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Context.Play(Motion.RecoverClip, loop: false, Motion.RecoverAnimationSpeed);

    }
    /// <summary>
    /// 起き上がりの終端で突進一回の実行を終える。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        return Elapsed >= Motion.RecoverSeconds;

    }

}
