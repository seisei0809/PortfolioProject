namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 踏み切りと拳の評価後の放出を進め、先頭の妖精が顎へ着くのを待つ。
/// </summary>
internal sealed class OrcUppercutStrikeStep : OrcPhaseBreakStep {

    /// <summary>
    /// 同じ区切りの演出の状態を受け取る。
    /// </summary>
    /// <param name="context">演出全体が所有する接続先</param>
    internal OrcUppercutStrikeStep(OrcPhaseBreakContext context) : base(context) {

    }
    /// <summary>
    /// この段階の時計を戻して、姿勢と表示を準備する。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Context.BeginUppercut();

    }
    /// <summary>
    /// 現在の段階を進め、次へ移れるかを返す。
    /// </summary>
    /// <param name="deltaSeconds">ヒットストップを除いた行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Context.Uppercut.AdvancePlayer(deltaSeconds);
        Context.Uppercut.UpdateGlow(deltaSeconds);
        return Context.Uppercut.ReachChin();

    }
    /// <summary>
    /// 現在の拳が確定してから、妖精の放出を始める。
    /// </summary>
    public override void Sync() => Context.Uppercut.SyncLaunch();

}
