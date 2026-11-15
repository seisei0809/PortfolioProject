using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 離陸Clipの上昇を終えてから論理位置の高さを引き渡し、次の周回経路へ進む。
/// </summary>
internal sealed class DragonTakeOffPhase : DragonFlightPhase {

    /// <summary>
    /// 待機状態へ表示する名前を取得する。
    /// </summary>
    public override string DisplayName => "TakeOff";
    /// <summary>
    /// 床上の論理位置を保ったまま、離陸Clipを始める。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    public override void Enter(DragonFlightContext context) {

        BossController owner = context.Owner;
        Elapsed = 0.0f;
        owner.Animator.Play(new AnimationPlayback() { Clip = context.Settings.Landing.TakeOffClip, Restart = true, Loop = false, Speed = 1.0f });
        context.TransitionPlaying = false;

    }
    /// <summary>
    /// 離陸Clipの終端で論理高さを引き渡し、次の周回先へ飛び移る。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    public override void Tick(DragonFlightContext context, float deltaSeconds) {

        BossController owner = context.Owner;
        DragonLandingSettings landing = context.Settings.Landing;
        Elapsed += deltaSeconds;
        Vector3 position = owner.Position;
        owner.Motor.Teleport(new Vector3(position.X, context.GroundHeight + owner.FootOffset, position.Z));
        if (Elapsed < landing.TakeOffSeconds) {

            return;

        }

        owner.Motor.Teleport(new Vector3(position.X, context.GroundHeight + context.LandDrop + owner.FootOffset, position.Z));
        owner.Animator.Play(new AnimationPlayback() { Clip = context.Settings.HoverClip, Restart = false, Loop = true, Speed = 1.0f });
        context.TransitionPlaying = false;
        context.HoversSinceGround = 0;
        context.Footing.Reset();
        context.StartDash(owner, context.ChooseDestination(owner), context.Settings.OrbitHeight, DragonFlightArrival.None);

    }

}
