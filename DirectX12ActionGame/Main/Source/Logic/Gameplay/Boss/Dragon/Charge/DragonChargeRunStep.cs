using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 予告した直線を走り、体当たりを一度だけ照合して転倒へつなぐ。
/// </summary>
internal sealed class DragonChargeRunStep : DragonChargeStep {

    /// <summary>
    /// 今回の走行で相手へ体当たり済みか。同じ突進の重複ヒットを防ぐ。
    /// </summary>
    private bool _hit;

    /// <summary>
    /// 走行中は小さな被弾で中断しない。
    /// </summary>
    internal override bool IsUninterruptible => true;

    /// <summary>
    /// 固定した進路を走る段階を共有データへ接続する。
    /// </summary>
    /// <param name="context">突進一回の所有者・設定・固定進路</param>
    internal DragonChargeRunStep(DragonChargeContext context) : base(context) {

    }
    /// <summary>
    /// 走行の時計と命中済み状態を初期化し、走行Clipを始める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        _hit = false;
        Context.Play(Motion.RunClip, loop: true, Motion.RunAnimationSpeed);

    }
    /// <summary>
    /// 固定進路を走り、床の縁・残り距離・時間の上限で転倒へ進む。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        // 踏み出しから最高速まで加速し、構えから走りへの速度の跳びをなくす。
        float ramp = Motion.AccelerationSeconds > 0.0f ? Math.Clamp(Elapsed / Motion.AccelerationSeconds, 0.0f, 1.0f) : 1.0f;
        float step = MathF.Min(Motion.Speed * ramp * deltaSeconds, Context.Remaining);
        Vector3 next = Owner.Position + Context.Direction * step;
        Vector3 limited = Footing.LimitFloorMotion(Owner, Owner.Position, next);
        bool edge = Vector3.DistanceSquared(limited, next) > 1.0e-6f;
        if (!edge) {

            Owner.Motor.Teleport(next + Vector3.UnitY * Owner.FootOffset);
            Context.Remaining -= step;

        }

        if (!_hit) {

            _hit = DragonContact.TryHit(Owner, Owner.Position + Context.Direction * Motion.HitForward + Vector3.UnitY * 1.0f, Motion.HitRadius,
                Motion.DamageKey, Context.Direction * Motion.Knockback, Motion.HitStop);

        }

        return edge || Context.Remaining <= 1.0e-3f || Elapsed >= Motion.MaximumRunSeconds;

    }

}
