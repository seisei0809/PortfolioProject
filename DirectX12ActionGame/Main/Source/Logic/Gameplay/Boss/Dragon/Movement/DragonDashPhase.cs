using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 角度・半径・高さの経路を補間し、回廊を越えて次のホバーや着地へ進む。
/// </summary>
internal sealed class DragonDashPhase : DragonFlightPhase {

    // 到着の許容距離の何倍まで半径が変われば「回廊を横切る」とみなすか。同じ回廊の上での小さな寄りを山なりにしない。
    private const float CrossingToleranceScale = 4.0f;

    /// <summary>
    /// 開始時に確定する角度差（ラジアン）と周回半径（m）。
    /// </summary>
    private readonly (float Turn, float Radius) _destination;
    /// <summary>
    /// 飛び移る先の高さ（m）。
    /// </summary>
    private readonly float _height;
    /// <summary>
    /// 移動後の着地姿勢。
    /// </summary>
    private readonly DragonFlightArrival _arrival;
    /// <summary>
    /// 今回の経路を飛び切る秒数。
    /// </summary>
    private float _dashSeconds;
    /// <summary>
    /// 経路の始点の角度・半径・高さ。
    /// </summary>
    private (float Angle, float Radius, float Height) _from;
    /// <summary>
    /// 始点からの角度差と終点の半径・高さ。
    /// </summary>
    private (float Turn, float Radius, float Height) _to;
    /// <summary>
    /// 回廊を横切る途中に加える高さ（m）。
    /// </summary>
    private float _crossing;

    /// <summary>
    /// 待機状態へ表示する名前を取得する。
    /// </summary>
    public override string DisplayName => "Dash";
    /// <summary>
    /// 移動先と移動後の着地方法を固定する。
    /// </summary>
    /// <param name="destination">角度差（ラジアン）と半径（m）</param>
    /// <param name="height">移動先の高さ（m）</param>
    /// <param name="arrival">移動後の着地方法</param>
    internal DragonDashPhase((float Turn, float Radius) destination, float height, DragonFlightArrival arrival) {

        _destination = destination;
        _height = height;
        _arrival = arrival;

    }
    /// <summary>
    /// 始点と終点から所要時間を求め、飛び移りのClipを始める。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    public override void Enter(DragonFlightContext context) {

        Plan(context, _destination.Turn);
        context.StartPhaseClip(context.Owner, context.Settings.DashTransitionClip);

    }
    /// <summary>
    /// 角度・半径・高さを補間し、終点でホバーか着地へ切り替える。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    public override void Tick(DragonFlightContext context, float deltaSeconds) {

        BossController owner = context.Owner;
        Elapsed += deltaSeconds;
        float t = Math.Clamp(Elapsed / _dashSeconds, 0.0f, 1.0f);
        float eased = GameMath.SmoothStep(t);
        if (_arrival != DragonFlightArrival.None && context.LandingPoint is { } point) {

            Vector3 offset = point.Position - new Vector3(context.Center().X, 0.0f, context.Center().Y);
            _to.Turn = DragonFlightContext.WrapAngle(MathF.Atan2(offset.Z, offset.X) - _from.Angle);

        }
        float angle = _from.Angle + _to.Turn * eased;
        float radius = float.Lerp(_from.Radius, _to.Radius, eased);
        // 山なりの上下も、飛び始めと着く時に速度が0になる形にする。
        float height = float.Lerp(_from.Height, _to.Height, eased) + _crossing * 4.0f * eased * (1.0f - eased);
        Vector3 previous = owner.Position;
        Vector3 next = context.Polar(angle, radius, height);
        owner.Motor.Teleport(next + Vector3.UnitY * owner.FootOffset);
        Vector3 travel = GameMath.Flat(next - previous);
        if (travel.LengthSquared() > 1.0e-6f) {

            owner.Motor.Face(Vector3.Normalize(travel), context.Settings.DashTurnSpeed * deltaSeconds);

        }

        if (t < 1.0f) {

            return;

        }

        if (_arrival != DragonFlightArrival.None) {

            context.StartLand(owner, _arrival == DragonFlightArrival.Perch);
            return;

        }

        context.Change(new DragonHoverPhase());
        context.StartPhaseClip(owner, context.Settings.ArriveTransitionClip);

    }
    /// <summary>
    /// 拘束で動かされた今の位置から、同じ角度の移動先へ飛び直す。飛び移りのClipはそのまま続ける。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal override void ResumeAfterHold(DragonFlightContext context) {

        Vector2 offset = new Vector2(context.Owner.Position.X, context.Owner.Position.Z) - context.Center();
        float targetAngle = _from.Angle + _to.Turn;
        Plan(context, DragonFlightContext.WrapAngle(targetAngle - MathF.Atan2(offset.Y, offset.X)));

    }
    /// <summary>
    /// 飛び移る間の繰り返しClipを返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>飛び移りのClip名</returns>
    internal override string LoopClip(DragonFlightContext context) => context.Settings.DashClip;

    /// <summary>
    /// 今の位置を始点に、角度差・半径・高さの経路と所要時間を決める。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="turn">今の位置からの角度差（ラジアン）</param>
    private void Plan(DragonFlightContext context, float turn) {

        BossController owner = context.Owner;
        Vector2 offset = new Vector2(owner.Position.X, owner.Position.Z) - context.Center();
        float radius = offset.Length();
        _from = (MathF.Atan2(offset.Y, offset.X), radius, owner.Position.Y);
        _to = (turn, _destination.Radius, _height);
        // 回廊のある範囲（外側の回廊の外縁より内）で半径を変える（回廊を横切る）時だけ山なりに越える。
        float outer = context.Settings.Lanes.Lanes[^1].Outer;
        bool crossesLanes = MathF.Abs(_destination.Radius - radius) > context.Settings.ArriveTolerance * CrossingToleranceScale;
        _crossing = crossesLanes && MathF.Min(radius, _destination.Radius) < outer ? context.Settings.CrossingHeight : 0.0f;
        float length = MathF.Abs(turn) * MathF.Max(radius, _destination.Radius) + MathF.Abs(_destination.Radius - radius);
        _dashSeconds = Math.Clamp(length / context.Settings.DashSpeed, context.Settings.DashMinSeconds, context.Settings.DashMaxSeconds);
        Elapsed = 0.0f;

    }

}
