using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 現在の空中位置から床へ加速して落ち、衝突の演出へつなぐ。
/// </summary>
internal sealed class DragonDownFallStep : DragonDownStep {

    /// <summary>
    /// 拘束解除後も取り直す、落下の始点と着地点の論理位置。
    /// </summary>
    private (Vector3 From, Vector3 To) _fall;
    /// <summary>
    /// 高さと重力から求めた今回の落下秒数。
    /// </summary>
    private float _fallSeconds;
    /// <summary>
    /// 動く床に結び付いた今回の落下先。
    /// </summary>
    private DragonFloorPoint? _floorPoint;

    /// <summary>
    /// 落下中の拘束が解けたら、現在地と床から経路を取り直す。
    /// </summary>
    internal override bool FallsAfterHold => true;

    /// <summary>
    /// 撃墜一回の所有者・設定・接地先を受け取る。
    /// </summary>
    /// <param name="context">撃墜の共有データ</param>
    internal DragonDownFallStep(DragonDownContext context) : base(context) {

    }
    /// <summary>
    /// 足場への接続を外し、現在地から安全な床へ落ちる経路と秒数を決める。
    /// </summary>
    public override void Enter() {

        base.Enter();
        DragonFooting footing = Footing;
        footing.LeaveFloor(Owner);
        Vector3 from = Owner.Position;
        _floorPoint = footing.FindLanding(Owner, from, Motion.CenterRadius)
            ?? footing.FindLanding(Owner, footing.FloorCenter, Motion.CenterRadius);
        Vector3 point = _floorPoint?.Position ?? footing.FloorCenter;
        Context.Floor = (point.Y, false);
        Vector3 to = point + Vector3.UnitY * footing.StandOffset;
        float height = MathF.Max(from.Y - to.Y, 0.0f);
        _fallSeconds = MathF.Max(MathF.Sqrt(2.0f * height / Motion.Gravity), Motion.MinimumFallSeconds);
        _fall = (from, to);

        Context.Play(Motion.FallClip, loop: true);

    }
    /// <summary>
    /// 水平は滑らかに床へ寄せ、高さは重力で加速して落とし、到着時に衝突の合図を出す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        float t = Math.Clamp(Elapsed / _fallSeconds, 0.0f, 1.0f);
        if (_floorPoint is { } point) {

            _fall.To = point.Position + Vector3.UnitY * Footing.StandOffset;

        }
        Vector3 position = Vector3.Lerp(_fall.From, _fall.To, GameMath.SmoothStep(t));
        position.Y = float.Lerp(_fall.From.Y, _fall.To.Y, t * t);
        Owner.Motor.Teleport(position + Vector3.UnitY * Owner.FootOffset);
        if (t < 1.0f) {

            return false;

        }

        if (_floorPoint is { } landed) {

            Footing.BindFloor(landed);

        }
        Vector3 feet = new(position.X, Context.Floor.Height, position.Z);
        if (Motion.CrashEffect.Length > 0) {

            Owner.Effects.Spawn(Motion.CrashEffect, feet, Vector3.Zero);

        }

        if (Motion.CrashSound.Length > 0) {

            Owner.Sounds?.Play(Motion.CrashSound, feet);

        }

        if (Motion.CrashShake > 0.0f) {

            Owner.Dispatcher.Dispatch(new TimelineDispatch() {
                TimelineEvent = new CameraTimelineEvent() { Type = "camera", Duration = 0.5f, Shake = Motion.CrashShake }, Target = null });

        }

        return true;

    }

}
