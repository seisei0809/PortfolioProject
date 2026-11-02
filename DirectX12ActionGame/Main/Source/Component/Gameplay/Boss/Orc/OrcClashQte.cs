using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// オークの最後の区切りのせめぎあい（連打QTE）。妖精の塊と斧がぶつかり合い、ゲージを押し切ると撃破へ進む。
/// 負けるとボスが少し回復して再挑戦になる。最後の区切りで残すHPはオーク戦の演出設定（Qte）に従う。
/// </summary>
[SceneComponent("OrcClashQte")]
public sealed class OrcClashQte : BossQteSequence {

    /// <summary>
    /// せめぎあいを進める状態を保持する。
    /// </summary>
    private readonly OrcClashQteState _state = new();

    /// <summary>
    /// 最後の区切りで残すHPを取得する。
    /// </summary>
    internal override float FinalHealth => Orc.Encounter.Qte.FinalHealth;
    /// <summary>
    /// 共通のStateMachineへ渡すせめぎあいの状態を取得する。
    /// </summary>
    internal override IBossState State => Orc.Adapt(_state);

    /// <summary>
    /// 同じGameObjectのオークを取得する。
    /// </summary>
    private OrcBossController Orc => Boss as OrcBossController ??
        throw new InvalidOperationException("OrcClashQteは同じGameObjectにOrcBossControllerが必要です。");

}
