using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 地上で短い距離を跳び、足が浮いている時刻だけ相手へ向き直る。
/// </summary>
internal sealed class DragonHopPhase : DragonFlightPhase {

    // 空中にいる間に向き直りを確実に終えるため、必要な旋回速度に足す余裕の割合。
    private const float TurnSpeedMargin = 1.05f;

    /// <summary>
    /// 小跳びの開始位置と移動先。床が回った分も両端へ加える。
    /// </summary>
    private (Vector3 From, Vector3 To) _hop;
    /// <summary>
    /// 浮いている間に向く方向と回転速度（度/秒）。
    /// </summary>
    private (Vector3 Facing, float TurnSpeed) _hopTurn;

    /// <summary>
    /// 待機状態へ表示する名前を取得する。
    /// </summary>
    public override string DisplayName => "Hop";
    /// <summary>
    /// 跳んでいる間も同じ床の範囲に移動を収める。
    /// </summary>
    internal override bool OnFloor => true;
    /// <summary>
    /// 相手が別の床へ移ったら離陸を優先する。
    /// </summary>
    internal override bool FollowsTargetFloor => true;
    /// <summary>
    /// 同じ床の範囲に収めた跳びの経路を受け取る。
    /// </summary>
    /// <param name="hop">経路の開始位置と移動先</param>
    /// <param name="turn">空中で向く方向と回転速度（度/秒）</param>
    private DragonHopPhase((Vector3 From, Vector3 To) hop, (Vector3 Facing, float TurnSpeed) turn) {

        _hop = hop;
        _hopTurn = turn;

    }
    /// <summary>
    /// 小跳びのClipを始める。経路は生成時に床の範囲へ収めてある。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    public override void Enter(DragonFlightContext context) {

        BossController owner = context.Owner;
        owner.Animator.Play(new AnimationPlayback() { Clip = context.Settings.Landing.HopClip, Restart = true, Loop = false, Speed = 1.0f });
        context.TransitionPlaying = false;

    }
    /// <summary>
    /// 足が浮いている時間だけ移動と向き直りを行い、着地後に立ち姿へ戻す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    public override void Tick(DragonFlightContext context, float deltaSeconds) {

        BossController owner = context.Owner;
        DragonLandingSettings landing = context.Settings.Landing;
        Elapsed += deltaSeconds;
        float t = Math.Clamp((Elapsed - landing.HopLiftTime) / (landing.HopTouchTime - landing.HopLiftTime), 0.0f, 1.0f);
        Vector3 position = Vector3.Lerp(_hop.From, _hop.To, GameMath.SmoothStep(t));
        owner.Motor.Teleport(new Vector3(position.X, context.GroundHeight + owner.FootOffset, position.Z));
        if (Elapsed > landing.HopLiftTime && Elapsed < landing.HopTouchTime) {

            owner.Motor.Face(_hopTurn.Facing, _hopTurn.TurnSpeed * deltaSeconds);

        }

        if (Elapsed >= landing.HopSeconds) {

            context.ReturnToFloor(Elapsed);
            context.PlayPhaseClip(owner);

        }

    }
    /// <summary>
    /// 小ジャンプの途中で拘束された場合は、1回だけのClipが先に進んでいるので、跳び直さずに今の床で待機へ戻る。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal override void ResumeAfterHold(DragonFlightContext context) {

        context.ReturnToFloor(Elapsed);
        context.PlayPhaseClip(context.Owner);

    }

    /// <summary>
    /// 跳ぶ先を床の範囲へ収める。進める距離が無ければ、離陸の段階を返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="toTarget">相手への水平ベクトル</param>
    /// <returns>小跳びまたは離陸の段階</returns>
    internal static DragonFlightPhase Create(DragonFlightContext context, Vector3 toTarget) {

        BossController owner = context.Owner;
        DragonLandingSettings landing = context.Settings.Landing;
        Vector3 forward = GameMath.Flat(owner.Forward);
        Vector3 desired = Vector3.Normalize(toTarget);
        float limit = GameMath.DegreesToRadians(landing.HopMaxTurn);
        float turn = Math.Clamp(GameMath.DegreesToRadians(DragonFlightContext.SignedAngle(forward, desired)), -limit, limit);
        Vector3 facing = DragonFlightContext.Rotate(forward, GameMath.RadiansToDegrees(turn));
        float airborne = MathF.Max(landing.HopTouchTime - landing.HopLiftTime, 0.01f);
        var hopTurn = (facing, GameMath.RadiansToDegrees(MathF.Abs(turn)) / airborne * TurnSpeedMargin);
        // 近づく距離は、プレイヤーとの間合いを詰める分だけ（上限hopDistance）。
        float step = Math.Clamp(toTarget.Length() - landing.HopReach * 0.5f, 0.0f, landing.HopDistance);
        Vector3 from = owner.Position;
        Vector3 to = from + desired * step;
        to = context.Footing.LimitFloorMotion(owner, from, to);
        if (Vector3.DistanceSquared(from, to) < context.Settings.ArriveTolerance * context.Settings.ArriveTolerance) {

            // 同じ回廊でも欠け目や内側の空洞で進めない場合は、その場で跳び続けず飛んで回り込む。
            return new DragonTakeOffPhase();

        }

        return new DragonHopPhase((from, to), hopTurn);

    }
    /// <summary>
    /// 床上で繰り返す立ち姿を返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>地上の立ち姿のClip名</returns>
    internal override string LoopClip(DragonFlightContext context) => context.Settings.Landing.IdleClip;
    /// <summary>
    /// 小跳びを中断して待機へ戻る時は、現在の位置から立ち姿へ戻す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal override void Resume(DragonFlightContext context) {

        context.ReturnToFloor(Elapsed);
        context.PlayPhaseClip(context.Owner);

    }
    /// <summary>
    /// 小跳びの間は地上攻撃の姿勢を使う。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>地上の姿勢名</returns>
    internal override string Stance(DragonFlightContext context) => DragonFlightLocomotion.GroundStance;
    /// <summary>
    /// 回廊の回転を跳びの両端と目標の向きへ加える。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="pivot">足場の回転中心</param>
    /// <param name="radians">足場が回った角度（ラジアン）</param>
    /// <param name="facing">運ばれた後の正面</param>
    internal override void Carry(DragonFlightContext context, Vector3 pivot, float radians, Vector3 facing) {

        _hop = (pivot + Vector3.Transform(_hop.From - pivot, Quaternion.CreateFromAxisAngle(Vector3.UnitY, radians)),
            pivot + Vector3.Transform(_hop.To - pivot, Quaternion.CreateFromAxisAngle(Vector3.UnitY, radians)));
        _hopTurn.Facing = DragonFlightContext.Rotate(_hopTurn.Facing, GameMath.RadiansToDegrees(radians));
        base.Carry(context, pivot, radians, facing);

    }

}
