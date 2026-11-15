using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 開始時の足場に合うClipで真上へ離陸し、遠方への移動へつなぐ。
/// </summary>
internal sealed class DragonCalderaLiftStep : DragonCalderaTravelStep {

    /// <summary>
    /// 地上なら離陸Clip、空中なら専用の上昇時間を使う。
    /// </summary>
    protected override float Duration => Context.GroundLift ? Flight.Landing.TakeOffSeconds : Motion.LiftSeconds;
    /// <summary>
    /// 真上へ上がる間は正面を変えない。
    /// </summary>
    protected override bool FacesTravel => false;
    /// <summary>
    /// 地上の離陸ではClipの上昇を使う。
    /// </summary>
    protected override bool UsesAuthoredLift => true;

    /// <summary>
    /// 中央の隕石攻撃一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">所有者・設定・残留する場</param>
    internal DragonCalderaLiftStep(DragonCalderaContext context) : base(context) {

    }
    /// <summary>
    /// 開始位置と帰還先を決め、足場の接続を外して真上への離陸を始める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Vector3 from = Owner.Position;
        Context.Prepare();
        float lift = Context.GroundLift ? Flight.Landing.LandDrop * Owner.GameObject.Transform.Scale[1] : Motion.LiftHeight;
        BeginPath(from, from + Vector3.UnitY * lift);
        Owner.Footing.LeaveFloor(Owner);
        Owner.Timeline.Start(Context.Timeline);
        Context.Play(Context.GroundLift ? Flight.Landing.TakeOffClip : Motion.ChargeClip, !Context.GroundLift);

    }

}
