using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 空中で相手を狙い、溜めの終端で安全な降下先を確定する。
/// </summary>
internal sealed class DragonDiveHangStep : DragonDiveStep {

    /// <summary>
    /// 狙いを定める段階を急降下一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">急降下一回の所有者・設定・着地点</param>
    internal DragonDiveHangStep(DragonDiveContext context) : base(context) {

    }
    /// <summary>
    /// 空中で構えるClipと、その予兆の音を始める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Context.Play(Motion.HangClip, loop: true);
        if (Motion.HangSound.Length > 0) {

            Owner.Sounds?.Play(Motion.HangSound, Owner.Position);

        }

    }
    /// <summary>
    /// 溜めの終端で着地点を選び、安全に攻撃できる場合だけ降下へ進む。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        Owner.FaceTarget(Motion.TurnSpeed * deltaSeconds);
        return Elapsed >= Motion.HangSeconds && Context.PlanLanding();

    }

}
