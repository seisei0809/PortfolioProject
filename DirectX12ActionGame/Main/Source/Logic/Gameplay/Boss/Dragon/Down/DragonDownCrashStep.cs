using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 床への衝突の反応を最後まで見せ、もがく姿勢へ渡す。
/// </summary>
internal sealed class DragonDownCrashStep : DragonDownStep {

    /// <summary>
    /// 撃墜一回の所有者・設定・接地先を受け取る。
    /// </summary>
    /// <param name="context">撃墜の共有データ</param>
    internal DragonDownCrashStep(DragonDownContext context) : base(context) {

    }
    /// <summary>
    /// 床へ叩きつけられたClipを始める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Context.Play(Motion.CrashClip, loop: false);

    }
    /// <summary>
    /// 衝突の反応が終わるまで待ち、もがく姿勢へ進む。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        return Elapsed >= Motion.CrashSeconds;

    }

}
