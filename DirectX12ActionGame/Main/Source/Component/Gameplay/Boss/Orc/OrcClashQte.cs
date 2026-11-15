using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// オークの最後の区切りのせめぎあい（連打QTE）。妖精の塊と斧がぶつかり合い、ゲージを押し切ると撃破へ進む。
/// 負けるとボスが少し回復して再挑戦になる。最後の区切りで残すHPはオーク戦の演出設定（Qte）に従う。
/// </summary>
[SceneComponent("OrcClashQte")]
public sealed class OrcClashQte : BossSequence<OrcBossController>, IBossQteSequence {

    /// <summary>
    /// せめぎあいを進める状態を保持する。
    /// </summary>
    private readonly OrcClashQteState _state = new();

    /// <summary>
    /// 最後の区切りで残すHPを取得する。
    /// </summary>
    float IBossQteSequence.FinalHealth => Boss.Encounter.Qte.FinalHealth;
    /// <summary>
    /// 共通のStateMachineへ渡すせめぎあいの状態を取得する。
    /// </summary>
    internal override IBossState State => Boss.Adapt(_state);

}
