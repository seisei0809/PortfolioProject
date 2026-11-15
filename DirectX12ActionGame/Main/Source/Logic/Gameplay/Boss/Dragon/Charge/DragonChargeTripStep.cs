using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 床の縁を越えない範囲で減速して滑り、倒れた反撃の時間を作る。
/// </summary>
internal sealed class DragonChargeTripStep : DragonChargeStep {

    /// <summary>
    /// 転倒で滑る両端。開始時に同じ床の範囲へ収める。
    /// </summary>
    private (Vector3 From, Vector3 To) _slide;

    /// <summary>
    /// 転倒して滑る段階を共有データへ接続する。
    /// </summary>
    /// <param name="context">突進一回の所有者・設定・固定進路</param>
    internal DragonChargeTripStep(DragonChargeContext context) : base(context) {

    }
    /// <summary>
    /// 滑る先を床の範囲へ収め、転倒のClip・土煙・音・カメラの合図を出す。
    /// </summary>
    public override void Enter() {

        Vector3 from = Owner.Position;
        Vector3 to = from + Context.Direction * Motion.SlideDistance;
        to = Footing.LimitFloorMotion(Owner, from, to);

        _slide = (from, to);
        base.Enter();
        Context.Play(Motion.TripClip, loop: false, Motion.TripAnimationSpeed);
        Vector3 feet = new(from.X, Footing.Floor, from.Z);
        if (Motion.TripEffect.Length > 0) {

            Owner.Effects.Spawn(Motion.TripEffect, feet + Context.Direction * Motion.TripEffectForward, Vector3.Zero);

        }

        if (Motion.TripSound.Length > 0) {

            Owner.Sounds?.Play(Motion.TripSound, feet);

        }

        if (Motion.TripShake > 0.0f) {

            Owner.Dispatcher.Dispatch(new TimelineDispatch() {
                TimelineEvent = new CameraTimelineEvent() { Type = "camera", Duration = Motion.TripShakeSeconds, Shake = Motion.TripShake }, Target = null });

        }

    }
    /// <summary>
    /// 滑りを進め、転倒Clipの長さを待って起き上がりへ進む。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        Slide();
        return Elapsed >= Motion.TripSeconds;

    }
    /// <summary>
    /// 転んだ後、減速しながら滑る。
    /// </summary>
    private void Slide() {

        float t = Math.Clamp(Elapsed / Motion.SlideSeconds, 0.0f, 1.0f);
        float eased = 1.0f - (1.0f - t) * (1.0f - t);
        Vector3 next = Vector3.Lerp(_slide.From, _slide.To, eased);
        next = Footing.LimitFloorMotion(Owner, Owner.Position, next);
        Owner.Motor.Teleport(next + Vector3.UnitY * Owner.FootOffset);

    }

}
