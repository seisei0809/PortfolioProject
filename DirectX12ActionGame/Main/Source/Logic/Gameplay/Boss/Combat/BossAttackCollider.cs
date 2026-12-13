using System.Numerics;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1つのstrikeの実体を所有し、表示と同じ範囲でPhysXへ問い合わせる。
/// </summary>
internal sealed class BossAttackCollider : IDisposable {

    /// <summary>
    /// 借りている実体を保持する。
    /// </summary>
    private readonly CombatColliderLease _lease;
    /// <summary>
    /// このFrameの移動前中心を保持する。
    /// </summary>
    private Vector3 _previous;
    /// <summary>
    /// 前回配置した中心を保持する。
    /// </summary>
    private Vector3 _lastCenter;
    /// <summary>
    /// 開始位置を配置済みかを保持する。
    /// </summary>
    private bool _hasPose;
    /// <summary>
    /// 掃引が必要かを保持する。
    /// </summary>
    private readonly bool _swept;

    /// <summary>
    /// 必要な実体を借りる。
    /// </summary>
    /// <param name="pool">事前確保したActor</param>
    /// <param name="shape">形状担当</param>
    internal BossAttackCollider(CombatColliderPool pool, HitShape shape) {

        _lease = pool.Rent(shape.ColliderShape);
        _swept = shape.Swept;

    }

    /// <summary>
    /// Actorを無効化して返す。
    /// </summary>
    public void Dispose() => _lease.Dispose();

    /// <summary>
    /// 現在の表示範囲を実体へ反映する。
    /// </summary>
    /// <param name="shape">形状担当</param>
    /// <param name="volume">現在の範囲</param>
    /// <param name="height">当たる高さ</param>
    internal void Update(HitShape shape, in StrikeVolume volume, float height, float depthBelow = 0.0f) {

        if (!_lease.IsActive) {

            return;

        }
        // 下へ伸ばす分は中心を下げ、その分だけ高さを足して上端を保つ。
        StrikeVolume lowered = depthBelow > 0.0f ? volume with { Origin = volume.Origin - Vector3.UnitY * depthBelow } : volume;
        ColliderPose pose = shape.GetCollider(lowered, Math.Max(height + depthBelow, 0.001f));
        // 攻撃開始位置からの全経路ではなく、直前に配置した位置からだけ掃引する。
        _previous = _hasPose ? _lastCenter : pose.Previous;
        _lastCenter = pose.Center;
        _hasPose = true;
        _lease.Trigger.Place(pose.Center, pose.Size, GameMath.YawDegreesOf(volume.Forward));
        _lease.Trigger.SetEnabled(true);

    }
    /// <summary>
    /// 実体の重なりか高速移動の掃引を調べる。
    /// </summary>
    /// <param name="target">相手</param>
    /// <returns>接触したか</returns>
    internal bool Touches(Character target) => _lease.IsActive && target.SyncHurtBody() is Rigidbody body &&
        (_swept ? _lease.Trigger.Sweep(body, _previous, out _) : _lease.Trigger.Overlaps(body));

}

/// <summary>
/// PhysXへ渡す配置。
/// </summary>
/// <param name="Center">現在の中心</param>
/// <param name="Size">全寸法</param>
/// <param name="Previous">移動前の中心</param>
internal readonly record struct ColliderPose(Vector3 Center, Vector3 Size, Vector3 Previous);
