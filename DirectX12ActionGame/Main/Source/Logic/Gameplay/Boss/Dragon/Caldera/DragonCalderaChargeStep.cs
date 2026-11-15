using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 遠方で力を集め、咆哮で放つまで溜めの効果を保持する。
/// </summary>
internal sealed class DragonCalderaChargeStep : DragonCalderaStep {

    /// <summary>
    /// 中央の隕石攻撃一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">所有者・設定・残留する場</param>
    internal DragonCalderaChargeStep(DragonCalderaContext context) : base(context) {

    }
    /// <summary>
    /// 帰還先の方向を向き、溜めのClipと大きな効果、遠くまで届く溜めの音を始める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Owner.Motor.FaceImmediately(Context.ReturnPoint - Owner.Position);
        Context.Play(Motion.ChargeClip, true);
        Context.BeginCharge();
        Owner.Sounds?.Play(Motion.ChargeSound, Owner.AimPoint);

    }

    /// <summary>
    /// 溜めの効果をActorへ合わせ、指定秒数の後に咆哮へ進む。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>溜めを終えたか</returns>
    protected override bool Advance(float deltaSeconds) {

        Context.FollowCharge();
        return Elapsed >= Motion.ChargeSeconds;

    }

}
