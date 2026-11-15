using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 地上を歩くボスの動き方。構えの間は止まり、相手の方へ向き直ってから、攻撃の開始距離まで鈍足で歩いて近づく。
/// </summary>
internal sealed class BossWalkLocomotion : BossLocomotion {

    /// <summary>
    /// 歩き出す前に正面から外れていてもよい角度の上限（度）。
    /// </summary>
    private const float WalkAngleLimit = 60.0f;
    /// <summary>
    /// 歩いているかを保持する。
    /// </summary>
    private bool _walking;
    /// <summary>
    /// 攻撃の開始距離まで歩いて近づいた累計の秒数を保持する。
    /// </summary>
    private float _approachSeconds;

    /// <summary>
    /// 歩いていればApproach、止まっていればIdleを取得する。
    /// </summary>
    internal override string DisplayName => _walking ? "Approach" : "Idle";
    /// <summary>
    /// 歩いて近づいた累計の秒数を取得する。
    /// </summary>
    internal override float ApproachSeconds => _approachSeconds;

    /// <summary>
    /// 歩きを止めて待機のAnimationを始め、近づいた秒数を数え直す。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal override void Begin(BossController owner) {

        _walking = false;
        _approachSeconds = 0.0f;
        PlayClip(owner, owner.Profile.Model.IdleClip, 1.0f);

    }
    /// <summary>
    /// 歩きを止める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    internal override void Hold(BossController owner, float deltaSeconds) => SetWalking(owner, false);
    /// <summary>
    /// 攻撃用の速い旋回で相手の方へ向く。静止中（構えの間）は呼ばれない。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    internal override void Face(BossController owner, float deltaSeconds) => owner.FaceTarget(owner.Profile.Movement.AttackTurnSpeed * deltaSeconds);
    /// <summary>
    /// 地上のボスは、開始距離と角度を満たせばいつでも攻撃を始めてよい。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>常にtrue</returns>
    internal override bool ReadyToAttack(BossController owner) => true;
    /// <summary>
    /// 正面を向き切るまでは旋回だけを続け、向いたら止まる距離まで歩く。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    /// <param name="distance">相手との水平距離</param>
    /// <param name="angle">ボスの正面と相手の方向の角度（度）</param>
    internal override void Approach(BossController owner, float deltaSeconds, float distance, float angle) {

        BossMovementSettings movement = owner.Profile.Movement;
        bool canWalk = angle <= WalkAngleLimit && distance > movement.StopDistance;
        SetWalking(owner, canWalk);
        if (!canWalk) {

            return;

        }

        _approachSeconds += deltaSeconds;
        float step = MathF.Min(owner.Phase.WalkSpeed * deltaSeconds, distance - movement.StopDistance);
        owner.Motor.MoveHorizontal(owner.Forward * step);

    }

    /// <summary>
    /// 歩きと待機のAnimationを切り替える。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="walking">歩くか</param>
    private void SetWalking(BossController owner, bool walking) {

        if (walking == _walking) {

            return;

        }

        _walking = walking;
        float speed = walking ? owner.Phase.WalkSpeed / owner.Profile.Movement.WalkClipSpeed : 1.0f;
        PlayClip(owner, walking ? owner.Profile.Model.WalkClip : owner.Profile.Model.IdleClip, speed);

    }
    /// <summary>
    /// 繰り返すClipを再生する。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="clip">Clip名</param>
    /// <param name="speed">再生倍率</param>
    private static void PlayClip(BossController owner, string clip,
        float speed) => owner.Animator.Play(new AnimationPlayback() { Clip = clip, Restart = false, Loop = true, Speed = speed });

}
