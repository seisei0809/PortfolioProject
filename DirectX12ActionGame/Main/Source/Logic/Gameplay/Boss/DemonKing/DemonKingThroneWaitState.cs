using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 登場の前に、魔王が玉座に座ったまま待つ状態。プレイヤーは大階段の下から自由に歩いて上ってくる。
/// 合図（大扉の前の判定へプレイヤーが入る）が来たら、登場の台本の状態へ進む。待つ間は攻撃も被弾も受けない。
/// </summary>
internal sealed class DemonKingThroneWaitState : IBossState {

    /// <summary>
    /// 合図の後に進む登場の状態を保持する。
    /// </summary>
    private readonly IBossState _next;
    /// <summary>
    /// 登場へ進む合図かを返す処理を保持する。
    /// </summary>
    private readonly Func<bool> _released;
    /// <summary>
    /// 座る位置（足元のWorld位置）を保持する。
    /// </summary>
    private readonly Vector3 _seat;
    /// <summary>
    /// 座る向き（度）を保持する。
    /// </summary>
    private readonly float _yaw;
    /// <summary>
    /// 座っている間のClip名を保持する。
    /// </summary>
    private readonly string _clip;

    /// <summary>
    /// 状態の表示名を取得する。
    /// </summary>
    public string DisplayName => "Throne";
    /// <summary>
    /// 待つ間は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 待つ間はBreakを受け付けない。
    /// </summary>
    public bool AcceptsBreak => false;
    /// <summary>
    /// 待つ間は段階の気を出さない。
    /// </summary>
    public BossAuraMode AuraMode => BossAuraMode.Hidden;

    /// <summary>
    /// 待つ間は戦闘時間へ含めない。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>常にfalse</returns>
    public bool CountsBattleTime(BossController owner) => false;

    /// <summary>
    /// 合図の後の状態と、座る位置・向き・Clipを受け取る。
    /// </summary>
    /// <param name="next">合図の後に進む状態</param>
    /// <param name="released">合図ならtrueを返す処理</param>
    /// <param name="seat">座る位置</param>
    /// <param name="yaw">座る向き（度）</param>
    /// <param name="clip">座っている間のClip名</param>
    internal DemonKingThroneWaitState(IBossState next, Func<bool> released, Vector3 seat, float yaw, string clip) {

        _next = next;
        _released = released;
        _seat = seat;
        _yaw = yaw;
        _clip = clip;

    }

    /// <summary>
    /// 玉座に座らせ、ロックオンと被弾を止める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(BossController owner) {

        owner.ScriptedInvulnerable = true;
        owner.ActionPrompt = null;
        owner.Timeline.Stop();
        owner.SuspendGravity = true;
        owner.Motor.Teleport(_seat);
        owner.Motor.FaceImmediately(GameMath.DirectionFromYaw(_yaw));
        owner.Animator.Play(new AnimationPlayback() { Clip = _clip, Restart = true, Loop = true, Speed = 1.0f });
        if (owner.GameObject.GetComponent<LockOnTarget>() is { } target) {

            target.Suspended = true;

        }

    }
    /// <summary>
    /// 座ったまま合図を待つ。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">経過秒数</param>
    public void Tick(BossController owner, float deltaSeconds) {

        owner.Motor.Teleport(_seat);
        if (_released()) {

            owner.ChangeState(_next);

        }

    }
    /// <summary>
    /// 被弾・ロックオン・重力を戻す。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(BossController owner) {

        owner.ScriptedInvulnerable = false;
        owner.SuspendGravity = false;
        if (owner.GameObject.GetComponent<LockOnTarget>() is { } target) {

            target.Suspended = false;

        }

    }

}
