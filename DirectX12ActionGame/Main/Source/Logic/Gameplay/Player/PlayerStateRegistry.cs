using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 標準Stateの型と、各Builderの生成手順の登録窓口を一覧にする。
/// </summary>
internal static class PlayerStateRegistry {

    /// <summary>
    /// Profileが検証する登録済みStateの型を保持する。
    /// </summary>
    internal static IReadOnlyList<Type> StateTypes { get; } = [typeof(AttackState), typeof(DodgeState),
        typeof(HeavyAttackState), typeof(JustDodgeState), typeof(PlayerAirState), typeof(PlayerBlackHoleState),
        typeof(PlayerBurnState), typeof(PlayerDeadState), typeof(PlayerHitState), typeof(PlayerLocomotionState),
        typeof(PlayerOrbState), typeof(PlayerRideState)];
    /// <summary>
    /// 各StateのBuilderへ登録を委譲し、生成手順を各State側に置く。
    /// </summary>
    /// <param name = "states">生成関数の登録先</param>
    /// <param name = "parts">完成した実行部品</param>
    internal static void Register(PlayerStateFactory states, PlayerStateServices parts) {

        AttackState.Builder.Register(states, parts);
        DodgeState.Builder.Register(states, parts);
        HeavyAttackState.Builder.Register(states, parts);
        JustDodgeState.Builder.Register(states, parts);
        PlayerAirState.Builder.Register(states, parts);
        PlayerBlackHoleState.Builder.Register(states, parts);
        PlayerBurnState.Builder.Register(states, parts);
        PlayerDeadState.Builder.Register(states, parts);
        PlayerHitState.Builder.Register(states, parts);
        PlayerLocomotionState.Builder.Register(states, parts);
        PlayerOrbState.Builder.Register(states, parts);
        PlayerRideState.Builder.Register(states, parts);

    }

}

/// <summary>
/// 状態開始時の引数が不要であることを表す。
/// </summary>
internal readonly record struct NoStateArguments;
/// <summary>
/// 攻撃開始時に固定するTimeline・段・標的。
/// </summary>
internal readonly record struct AttackArguments(ActionTimeline Timeline, int ComboIndex, Character? Target);
/// <summary>
/// 回避開始時に固定するTimelineと移動方向。
/// </summary>
internal readonly record struct DodgeArguments(ActionTimeline Timeline, Vector3 Direction);
/// <summary>
/// ジャスト回避開始時に固定するTimeline・移動・向き。
/// </summary>
internal readonly record struct JustDodgeArguments(ActionTimeline Timeline, Vector3 Direction, Vector3 Facing);
/// <summary>
/// 被弾開始時に固定するDamageとTimeline。
/// </summary>
internal readonly record struct HitArguments(DamageInfo Damage, ActionTimeline HitTimeline);
/// <summary>
/// 紅炎発動時に固定するスキルと標的。
/// </summary>
internal readonly record struct BurnArguments(BurnSkill Skill, Character? Target);
/// <summary>
/// 空中状態の開始時に固定する段階（踏み切り・上昇・二段目・落下・着地）。
/// </summary>
internal readonly record struct AirArguments(AirPhase Phase);
