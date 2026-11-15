using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 中央や回廊で立ち止まり、相手の方向と距離に応じて足踏み・小跳び・離陸を選ぶ。
/// </summary>
internal sealed class DragonGroundPhase : DragonFlightPhase {

    /// <summary>
    /// 待機状態へ表示する名前を取得する。
    /// </summary>
    public override string DisplayName => "Ground";
    /// <summary>
    /// 地上の移動範囲を使う。
    /// </summary>
    internal override bool OnFloor => true;
    /// <summary>
    /// 別の床の相手には離陸して追う。
    /// </summary>
    internal override bool FollowsTargetFloor => true;
    /// <summary>
    /// 直前の地上動作の経過秒数を引き継ぐ。
    /// </summary>
    /// <param name="elapsed">直前の動作の経過秒数</param>
    internal DragonGroundPhase(float elapsed = 0.0f) : base(elapsed) {

    }
    /// <summary>
    /// 地上の滞在時間を進め、相手との向きと間合いから足踏み・小跳び・離陸を選ぶ。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    public override void Tick(DragonFlightContext context, float deltaSeconds) {

        BossController owner = context.Owner;
        bool reposition = context.Reposition;
        DragonLandingSettings landing = context.Settings.Landing;
        Elapsed += deltaSeconds;
        context.GroundIdle += deltaSeconds;
        // 攻撃を出し切ったか、長く居すぎたか、プレイヤーが届かない所にいて攻撃できないまま時間が経ったら飛び立つ。
        if (context.GroundAttacksLeft <= 0 || Elapsed >= landing.MaximumSeconds || context.GroundIdle >= landing.IdleSeconds) {

            context.Change(new DragonTakeOffPhase());
            return;

        }

        Vector3 position = owner.Position;
        owner.Motor.Teleport(new Vector3(position.X, context.GroundHeight + owner.FootOffset, position.Z));
        Vector3 toTarget = GameMath.Flat(owner.Target.Position - position);
        if (!reposition || toTarget.LengthSquared() < 1.0e-4f) {

            return;

        }

        if (toTarget.Length() > landing.HopReach) {

            context.Change(DragonHopPhase.Create(context, toTarget));

        }
        else {

            context.FaceOnFloor(owner, toTarget);

        }

    }

    /// <summary>
    /// 地上攻撃の姿勢名を返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>地上の姿勢名</returns>
    internal override string Stance(DragonFlightContext context) => DragonFlightLocomotion.GroundStance;
    /// <summary>
    /// 同じ床の相手へ攻撃できるかを返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>攻撃回数と接地条件を満たすか</returns>
    internal override bool ReadyToAttack(DragonFlightContext context) => context.CanAttackOnFloor();
    /// <summary>
    /// 床上で繰り返す立ち姿を返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>地上の立ち姿のClip名</returns>
    internal override string LoopClip(DragonFlightContext context) => context.Settings.Landing.IdleClip;
    /// <summary>
    /// 地上の攻撃回数を消費し、攻撃を待つ時間を0へ戻す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal override void OnAttackStarted(DragonFlightContext context) => context.CountFloorAttack();

}
