using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 着地のClipが終わるまで待ち、通常移動と同じ床へ接続する。
/// </summary>
internal sealed class DragonDiveLandStep : DragonDiveStep {

    /// <summary>
    /// 着地の段階を急降下一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">急降下一回の所有者・設定・着地点</param>
    /// <summary>
    /// 着地した後は床の上にいるので、拘束されても進行を止めない。
    /// </summary>
    internal override bool PausesWhenHeld => false;

    /// <summary>
    /// 急降下一回の共有データへ接続する。
    /// </summary>
    /// <param name="context">所有者・設定・着地点</param>
    internal DragonDiveLandStep(DragonDiveContext context) : base(context) {

    }
    /// <summary>
    /// 着地の時計とClipを始める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Context.Play(Motion.LandClip, loop: false);

    }
    /// <summary>
    /// 着地Clipの終端で同じ床へ接続し、通常の地上戦へ返す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        if (Elapsed < Motion.LandSeconds) {

            return false;

        }
        Footing.SettleOnFloor(Owner, Context.FloorPoint?.Height ?? 0.0f, false);
        return true;

    }

}
