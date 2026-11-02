using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// オークの登場演出。空から着地して咆哮し、ボス名を出してから戦闘へ入る。
/// 再生する条件はオークのProfileの登場設定（Intro）に従う。
/// </summary>
[SceneComponent("OrcIntro")]
public sealed class OrcIntro : BossIntroSequence {

    /// <summary>
    /// 着地から咆哮までを進める状態を保持する。
    /// </summary>
    private readonly OrcIntroState _state = new();

    /// <summary>
    /// 最初の開始で登場演出を再生するかを取得する。
    /// </summary>
    internal override bool PlaysOnStart => Orc.Profile.Intro.PlayOnStart;
    /// <summary>
    /// 再戦の開始で登場演出を再生するかを取得する。
    /// </summary>
    internal override bool PlaysOnRestart => Orc.Profile.Intro.PlayOnRestart;
    /// <summary>
    /// 共通のStateMachineへ渡す登場の状態を取得する。
    /// </summary>
    internal override IBossState State => Orc.Adapt(_state);

    /// <summary>
    /// 同じGameObjectのオークを取得する。
    /// </summary>
    private OrcBossController Orc => Boss as OrcBossController ??
        throw new InvalidOperationException("OrcIntroは同じGameObjectにOrcBossControllerが必要です。");

}
