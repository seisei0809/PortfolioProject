using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 魔王（第1形態）の攻撃の間の動き方。地上を歩いて近づく共通の動きをそのまま使い、
/// 向きを変えながら斬る・殴る技（攻撃のstanceがleft / right）は、相手がその側にいる時だけ候補にする。
/// </summary>
internal sealed class DemonKingLocomotion : BossLocomotion {

    /// <summary>
    /// 左側の相手に向き直って出す技のstanceの値。
    /// </summary>
    internal const string LeftStance = "left";
    /// <summary>
    /// 右側の相手に向き直って出す技のstanceの値。
    /// </summary>
    internal const string RightStance = "right";

    /// <summary>
    /// 共通の歩く動きを保持する。
    /// </summary>
    private readonly BossWalkLocomotion _walk = new();

    /// <summary>
    /// 状態の表示名を取得する。
    /// </summary>
    internal override string DisplayName => _walk.DisplayName;
    /// <summary>
    /// 近づき始めてからの秒数を取得する。
    /// </summary>
    internal override float ApproachSeconds => _walk.ApproachSeconds;

    /// <summary>
    /// 左右の向き直りの技は、相手がその側にいる時だけ許可する。他の技は共通の判定に従う。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="attack">候補の攻撃</param>
    /// <returns>候補にできるならtrue</returns>
    internal override bool AllowsAttack(BossController owner, BossAttackSettings attack) {

        if (attack.Stance is not (LeftStance or RightStance)) {

            return _walk.AllowsAttack(owner, attack);

        }

        Vector3 toTarget = GameMath.Flat(owner.Target.Position - owner.Position);
        float side = Vector3.Dot(toTarget, GameMath.RightOf(owner.Forward));
        return attack.Stance == RightStance ? side > 0.0f : side < 0.0f;

    }
    /// <summary>
    /// 歩きを止めて構える。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal override void Begin(BossController owner) => _walk.Begin(owner);
    /// <summary>
    /// 歩きを止める。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal override void End(BossController owner) => _walk.End(owner);
    /// <summary>
    /// その場で構える。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">経過秒数</param>
    internal override void Hold(BossController owner, float deltaSeconds) => _walk.Hold(owner, deltaSeconds);
    /// <summary>
    /// 相手へ向き直る。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">経過秒数</param>
    internal override void Face(BossController owner, float deltaSeconds) => _walk.Face(owner, deltaSeconds);
    /// <summary>
    /// 攻撃を始めてよいかを返す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <returns>始めてよいならtrue</returns>
    internal override bool ReadyToAttack(BossController owner) => _walk.ReadyToAttack(owner);
    /// <summary>
    /// 攻撃の開始位置へ歩いて近づく。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">経過秒数</param>
    /// <param name="distance">相手までの水平距離</param>
    /// <param name="angle">相手への角度差</param>
    internal override void Approach(BossController owner, float deltaSeconds, float distance, float angle) =>
        _walk.Approach(owner, deltaSeconds, distance, angle);
    /// <summary>
    /// 攻撃を始めたことを伝える。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal override void OnAttackStarted(BossController owner) => _walk.OnAttackStarted(owner);
    /// <summary>
    /// 再戦のために歩きの状態を戻す。
    /// </summary>
    internal override void Reset() => _walk.Reset();

}
