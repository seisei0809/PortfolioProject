using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 足踏みClipの回転を論理の正面へ移し、表示の回転中心を補正する。
/// </summary>
internal sealed class DragonTurnPhase : DragonFlightPhase {

    /// <summary>
    /// 開始時に確定した相手までの角度差（度）。
    /// </summary>
    private readonly float _signed;
    /// <summary>
    /// 足踏み開始時の正面、回す角度（度）、Clipの長さ（秒）。
    /// </summary>
    private (Vector3 Facing, float Degrees, float Seconds) _turn;

    /// <summary>
    /// 待機状態へ表示する名前を取得する。
    /// </summary>
    public override string DisplayName => "Turn";
    /// <summary>
    /// 足踏み中も同じ床に留まる。
    /// </summary>
    internal override bool OnFloor => true;
    /// <summary>
    /// 相手が別の床へ移ったら足踏みを終えて離陸する。
    /// </summary>
    internal override bool FollowsTargetFloor => true;
    /// <summary>
    /// 足踏みで回す方向と角度を確定する。
    /// </summary>
    /// <param name="signed">相手までの符号付き角度差（度）</param>
    internal DragonTurnPhase(float signed) => _signed = signed;
    /// <summary>
    /// 角度差に合う足踏みClipを選び、開始方向と回転時間を確定する。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    public override void Enter(DragonFlightContext context) {

        BossController owner = context.Owner;
        DragonLandingSettings landing = context.Settings.Landing;
        bool half = _signed <= -(90.0f + landing.TurnTolerance);
        // FBX内の左回りはWorldの負Yaw。正Yawは右回りのClipを使う。
        string clip = half ? landing.Turn180Clip : _signed > 0.0f ? landing.TurnRightClip : landing.TurnLeftClip;
        float degrees = half ? -180.0f : 90.0f * MathF.Sign(_signed);
        context.TurnSide = MathF.Sign(degrees);
        context.MarkTurn(true);
        _turn = (GameMath.Flat(owner.Forward), degrees, half ? landing.Turn180Seconds : landing.TurnSeconds);
        Elapsed = 0.0f;
        owner.Animator.Play(new AnimationPlayback() { Clip = clip, Restart = true, Loop = false, Speed = 1.0f, Crossfade = 0.0f });
        context.TransitionPlaying = false;

    }
    /// <summary>
    /// 足踏みの回転曲線を論理の正面へ反映し、終端で同じ床の立ち姿へ戻す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    public override void Tick(DragonFlightContext context, float deltaSeconds) {

        BossController owner = context.Owner;
        Elapsed += deltaSeconds;
        Vector3 position = owner.Position;
        owner.Motor.Teleport(new Vector3(position.X, context.GroundHeight + owner.FootOffset, position.Z));
        DragonLandingSettings landing = context.Settings.Landing;
        float progress = Math.Clamp((Elapsed - landing.TurnLeadSeconds) /
            (_turn.Seconds - landing.TurnLeadSeconds - landing.TurnTailSeconds), 0.0f, 1.0f);
        float degrees = _turn.Degrees * GameMath.SmoothStep(progress);
        // 既存Clipの横へずらした回転中心を、通常表示と同じ胴体の基準点へ戻す。論理位置やBossBodyAnchorは動かさない。
        Vector3 anchor = new(0.0f, 0.0f, landing.TurnPivotOffset);
        Vector3 authored = MathF.Abs(_turn.Degrees) == 180.0f ? anchor : new Vector3(
            landing.TurnPivotOffset * MathF.Sign(_turn.Degrees), 0.0f, 0.0f);
        Vector3 difference = anchor - authored;
        Vector3 offset = (difference - DragonFlightContext.Rotate(difference, degrees)) * context.Footing.ModelScale;
        offset = GameMath.RightOf(_turn.Facing) * offset.X + _turn.Facing * offset.Z;
        owner.Motor.FollowAnimatedFacing(DragonFlightContext.Rotate(_turn.Facing, degrees), offset);
        if (Elapsed < _turn.Seconds) {

            return;

        }

        owner.Motor.EndAnimatedFacing();
        context.MarkTurn(false);
        context.ReturnToFloor(Elapsed);
        context.PlayPhaseClip(owner, crossfade: 0.0f);

    }
    /// <summary>
    /// 回転を終えて立ち姿へ戻る最後の区間だけ、床の上と同じ条件で攻撃を始められるようにする。
    /// 周りを回り続ける相手に、足踏みを続けたまま攻撃の機会を逃さないために使う。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>回転を終えていて、床の上の攻撃条件を満たすか</returns>
    internal override bool ReadyToAttack(DragonFlightContext context) => Elapsed >= _turn.Seconds - context.Settings.Landing.TurnTailSeconds
        && context.CanAttackOnFloor();
    /// <summary>
    /// 足踏みの終わりから始めた攻撃も、床の上の攻撃回数として数える。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal override void OnAttackStarted(DragonFlightContext context) => context.CountFloorAttack();
    /// <summary>
    /// 床上で繰り返す立ち姿を返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>地上の立ち姿のClip名</returns>
    internal override string LoopClip(DragonFlightContext context) => context.Settings.Landing.IdleClip;
    /// <summary>
    /// 足踏み開始前の床の姿勢名を返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>地上または回廊専用の姿勢名</returns>
    internal override string Stance(DragonFlightContext context) => context.Footing.Perched ? DragonFlightLocomotion.PerchStance : DragonFlightLocomotion.GroundStance;
    /// <summary>
    /// 足踏みを中断する時に表示補正を解き、回り終えた方向の立ち姿へ戻す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal override void Pause(DragonFlightContext context) {

        StopFacing(context);
        context.MarkTurn(false);
        context.ReturnToFloor(Elapsed);
        context.PlayPhaseClip(context.Owner, crossfade: 0.0f);

    }
    /// <summary>
    /// 再開時は足踏みを続けず、現在の向きで床上の姿勢へ戻す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal override void Resume(DragonFlightContext context) {

        context.ReturnToFloor(Elapsed);
        context.PlayPhaseClip(context.Owner);

    }
    /// <summary>
    /// 論理の正面へ足踏みの表示補正を引き渡す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal override void StopFacing(DragonFlightContext context) => context.Owner.Motor.EndAnimatedFacing();
    /// <summary>
    /// 足場が回った分だけ足踏みの開始方向と、論理・表示の正面を一緒に回す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="pivot">足場の回転中心</param>
    /// <param name="radians">足場が回った角度（ラジアン）</param>
    /// <param name="facing">運ばれた後の正面</param>
    internal override void Carry(DragonFlightContext context, Vector3 pivot, float radians, Vector3 facing) {

        float degrees = GameMath.RadiansToDegrees(radians);
        _turn.Facing = DragonFlightContext.Rotate(_turn.Facing, degrees);
        context.Owner.Motor.CarryFacing(degrees);

    }

}
