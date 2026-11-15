using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 遠方の溜め位置へ移動し、地上からの離陸の高さを二重に加えない。
/// </summary>
internal sealed class DragonCalderaRetreatStep : DragonCalderaTravelStep {

    /// <summary>
    /// 遠方へ移動する秒数を取得する。
    /// </summary>
    protected override float Duration => Motion.RetreatSeconds;

    /// <summary>
    /// 中央の隕石攻撃一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">所有者・設定・残留する場</param>
    internal DragonCalderaRetreatStep(DragonCalderaContext context) : base(context) {

    }
    /// <summary>
    /// 遠方の溜め位置を移動先にし、離陸終端の表示を引き渡す。
    /// </summary>
    public override void Enter() {

        base.Enter();
        float[] distant = Flight.Lanes.CalderaCastPosition;
        BeginPath(Owner.Position, new Vector3(distant[0], distant[1], distant[2]));
        Context.Play(Context.GroundLift ? Flight.HoverClip : Flight.DashClip, true, Context.GroundLift ? 0.0f : Motion.ClipCrossfade);

    }

    /// <summary>
    /// 地上の離陸終端の高さを引き渡した後、次のFrameで移動のClipを始める。
    /// </summary>
    protected override void BeforeAdvance() {

        if (Elapsed == 0 && Context.GroundLift) {

            Context.Play(Flight.DashClip, true);

        }

    }

}
