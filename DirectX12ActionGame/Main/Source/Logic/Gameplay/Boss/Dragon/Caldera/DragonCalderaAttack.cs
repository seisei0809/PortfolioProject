using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 遠方で溜めて咆哮し、中央の隕石を場へ引き渡して戦闘位置へ戻る。
/// </summary>
internal sealed class DragonCalderaAttack : DragonAttack {

    /// <summary>
    /// 離陸の開始状態・帰還先・溜めの効果を共有する。
    /// </summary>
    private readonly DragonCalderaContext _context;
    /// <summary>
    /// 離陸・遠方への移動・溜め・咆哮・帰還の順序。
    /// </summary>
    private readonly StepSequence<DragonCalderaStep> _steps;

    /// <summary>
    /// 隕石を呼ぶ間は被弾で中断せず、蓄積したBreakは攻撃後に処理する。
    /// </summary>
    internal override bool IsUninterruptible => true;
    /// <summary>
    /// 各段階が論理位置の高さを決めるため、通常の重力を重ねない。
    /// </summary>
    internal override bool UsesGravity => false;
    /// <summary>
    /// 拘束の間は、遠方の溜め位置へ着く前に溜めや咆哮へ進まないよう、段階と予兆の時計を止める。
    /// </summary>
    internal override bool PausesWhenRestricted => _steps.Current?.PausesWhenHeld ?? false;

    /// <summary>
    /// Controllerが所有する場と、攻撃を進める5段階を接続する。
    /// </summary>
    /// <param name="owner">攻撃するドラゴン</param>
    /// <param name="settings">Profile上の技の設定</param>
    internal DragonCalderaAttack(DragonBossController owner, BossAttackSettings settings) : base(owner, settings) {

        _context = new DragonCalderaContext(owner, settings);
        _steps = new StepSequence<DragonCalderaStep>([new DragonCalderaLiftStep(_context), new DragonCalderaRetreatStep(_context),
            new DragonCalderaChargeStep(_context), new DragonCalderaRoarStep(_context), new DragonCalderaReturnStep(_context)]);

    }
    /// <summary>
    /// 専用設定の参照を検証する。
    /// </summary>
    /// <param name="settings">Profile上の技の設定</param>
    /// <param name="path">設定元のPath</param>
    internal static void Validate(BossAttackSettings settings, string path) => SettingsValidation.Text(settings.Settings, path + ".settings");
    /// <summary>
    /// 足場からの離陸の段階を始める。
    /// </summary>
    internal override void Enter() => _steps.Begin();
    /// <summary>
    /// 現在の段階を進め、戦闘位置へ戻り終えたかを返す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameのボスの行動秒数</param>
    /// <returns>帰還を完了したか</returns>
    internal override bool Tick(float deltaSeconds) => _steps.Tick(deltaSeconds);
    /// <summary>
    /// 溜めだけを解放する。発動後の隕石とマグマはController所有の場が継続する。
    /// </summary>
    internal override void Exit() {

        _steps.Stop();
        _context.StopCharge();

    }
    /// <summary>
    /// 拘束で動かされた今の位置から、現在の段階の移動を続ける。
    /// </summary>
    internal override void ResumeAfterHold() => _steps.Current?.ResumeAfterHold();

}
