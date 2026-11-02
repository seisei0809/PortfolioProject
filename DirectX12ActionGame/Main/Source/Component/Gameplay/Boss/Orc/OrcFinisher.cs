using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// オークの撃破演出。中央への跳躍、飛ぶ斬撃のジャスト回避、背後からの妖精の塊の一撃、着地と勝利までを進める。
/// </summary>
[SceneComponent("OrcFinisher")]
public sealed class OrcFinisher : BossFinisherSequence {

    /// <summary>
    /// 撃破演出を進める状態を保持する。
    /// </summary>
    private readonly OrcFinisherState _state = new();

    /// <summary>
    /// 共通のStateMachineへ渡す撃破の状態を取得する。
    /// </summary>
    internal override IBossState State => Orc.Adapt(_state);

    /// <summary>
    /// 同じGameObjectのオークを取得する。
    /// </summary>
    private OrcBossController Orc => Boss as OrcBossController ??
        throw new InvalidOperationException("OrcFinisherは同じGameObjectにOrcBossControllerが必要です。");

}
