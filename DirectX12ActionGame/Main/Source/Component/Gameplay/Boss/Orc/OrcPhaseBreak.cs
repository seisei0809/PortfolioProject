using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// オークの途中の区切り。膝つき→Playerのアッパー→のけぞりの後、強化のある形態なら覚醒の演出を挟んで次の段階へ進む。
/// </summary>
[SceneComponent("OrcPhaseBreak")]
public sealed class OrcPhaseBreak : BossPhaseBreakSequence {

    /// <summary>
    /// 区切りの後に入る覚醒の状態を保持する。
    /// </summary>
    private readonly OrcEmpowerState _empower = new();
    /// <summary>
    /// 膝つきからのけぞりまでを進める状態を保持する。
    /// </summary>
    private readonly OrcPhaseBreakState _state;

    /// <summary>
    /// 共通のStateMachineへ渡す区切りの状態を取得する。
    /// </summary>
    internal override IBossState State => Orc.Adapt(_state);

    /// <summary>
    /// 同じGameObjectのオークを取得する。
    /// </summary>
    private OrcBossController Orc => Boss as OrcBossController ??
        throw new InvalidOperationException("OrcPhaseBreakは同じGameObjectにOrcBossControllerが必要です。");

    /// <summary>
    /// 区切りの状態へ、続けて入る覚醒の状態を渡して作る。
    /// </summary>
    public OrcPhaseBreak() {

        _state = new OrcPhaseBreakState(_empower);

    }

}
