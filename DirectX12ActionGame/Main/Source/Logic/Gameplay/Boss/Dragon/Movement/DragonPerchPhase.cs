using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 回廊と一緒に回りながら専用の火球を撃ち、攻撃回数か滞在時間で離陸する。
/// </summary>
internal sealed class DragonPerchPhase : DragonFlightPhase {

    /// <summary>
    /// 待機状態へ表示する名前を取得する。
    /// </summary>
    public override string DisplayName => "Perch";
    /// <summary>
    /// 回廊の移動範囲を使う。
    /// </summary>
    internal override bool OnFloor => true;
    /// <summary>
    /// 直前の足踏みの経過秒数を引き継ぐ。
    /// </summary>
    /// <param name="elapsed">直前の動作の経過秒数</param>
    internal DragonPerchPhase(float elapsed = 0.0f) : base(elapsed) {

    }
    /// <summary>
    /// 回廊で相手へ向き直り、攻撃回数か滞在時間の上限で離陸する。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <param name="deltaSeconds">このFrameの行動秒数</param>
    public override void Tick(DragonFlightContext context, float deltaSeconds) {

        BossController owner = context.Owner;
        bool reposition = context.Reposition;
        Elapsed += deltaSeconds;
        if (context.GroundAttacksLeft <= 0 || Elapsed >= context.Settings.Perch.MaximumSeconds) {

            context.Change(new DragonTakeOffPhase());
            return;

        }

        if (reposition) {

            context.FaceOnFloor(owner, GameMath.Flat(owner.Target.Position - owner.Position));

        }

    }

    /// <summary>
    /// 回廊専用の攻撃姿勢を返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>回廊専用の姿勢名</returns>
    internal override string Stance(DragonFlightContext context) => DragonFlightLocomotion.PerchStance;
    /// <summary>
    /// 残りの攻撃回数と接地を確かめる。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>回廊専用の攻撃を開始できるか</returns>
    internal override bool ReadyToAttack(DragonFlightContext context) => context.CanAttackOnFloor();
    /// <summary>
    /// 床上で繰り返す立ち姿を返す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    /// <returns>地上の立ち姿のClip名</returns>
    internal override string LoopClip(DragonFlightContext context) => context.Settings.Landing.IdleClip;
    /// <summary>
    /// 地上の攻撃回数を消費し、攻撃を待つ時間を0へ戻す。
    /// </summary>
    /// <param name="context">移動の所有者と共有データ</param>
    internal override void OnAttackStarted(DragonFlightContext context) => context.CountFloorAttack();

}
