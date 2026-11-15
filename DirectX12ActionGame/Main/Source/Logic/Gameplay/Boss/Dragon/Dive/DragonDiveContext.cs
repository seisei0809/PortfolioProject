using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 構えで決めた着地点を、降下の経路と着地後の接地へ引き渡す。
/// </summary>
internal sealed class DragonDiveContext {

    /// <summary>
    /// この急降下を生成したドラゴン。
    /// </summary>
    internal DragonBossController Owner { get; }
    /// <summary>
    /// 上昇・溜め・降下・着地の設定。
    /// </summary>
    internal DragonDiveSettings Motion { get; }
    /// <summary>
    /// 回廊で攻撃できるかを照合するProfile上の技の設定。
    /// </summary>
    internal BossAttackSettings Attack { get; }
    /// <summary>
    /// 予告と同じ半径で着地時に一度だけ照合する円の判定。
    /// </summary>
    internal StrikeTimelineEvent Impact { get; }
    /// <summary>
    /// 構えの終了時に確定する、回転する床に結び付いた着地点。
    /// </summary>
    internal DragonFloorPoint? FloorPoint { get; private set; }
    /// <summary>
    /// 安全な着地点がなく、通常着地か待機へ引き渡す時だけtrue。
    /// </summary>
    internal bool Aborted { get; private set; }

    /// <summary>
    /// 専用設定と、予告・命中で共有する着地の判定を用意する。
    /// </summary>
    /// <param name="owner">急降下するドラゴン</param>
    /// <param name="motion">読み込み済みの急降下設定</param>
    /// <param name="attack">Profile上の技の設定</param>
    internal DragonDiveContext(DragonBossController owner, DragonDiveSettings motion, BossAttackSettings attack) {

        Owner = owner;
        Motion = motion;
        Attack = attack;
        Impact = new StrikeTimelineEvent() { Type = "strike", Shape = "circle", Radius = motion.ImpactRadius,
            MaxHeight = motion.ImpactHeight, Duration = motion.ImpactDuration, DamageKey = motion.DamageKey, Knockback = motion.Knockback,
            HitStop = motion.HitStop, ShowAreaByDefault = true };

    }
    /// <summary>
    /// 再使用時に前回の着地点と中止状態を解除する。
    /// </summary>
    internal void Reset() {

        FloorPoint = null;
        Aborted = false;

    }
    /// <summary>
    /// 安全な床と攻撃の許可を調べる。回廊へ相手が移った場合は通常着地へ渡す。
    /// </summary>
    /// <returns>攻撃を伴う降下を始められるか</returns>
    internal bool PlanLanding() {

        FloorPoint = Owner.Footing.FindLanding(Owner, Owner.Target.Position, Motion.FloorRadius);
        if (FloorPoint is null) {

            Aborted = true;
            return false;

        }
        if (!Owner.FlightLocomotion.AllowsAttack(Owner, Attack)) {

            Owner.FlightLocomotion.BeginLanding(Owner, FloorPoint);
            Aborted = true;
            return false;

        }
        return true;

    }
    /// <summary>
    /// Clipを最初から再生する。
    /// </summary>
    /// <param name="clip">Clip名</param>
    /// <param name="loop">繰り返すならtrue</param>
    internal void Play(string clip, bool loop) => Owner.Animator.Play(new AnimationPlayback() { Clip = clip, Restart = true, Loop = loop, Speed = 1.0f });

}
