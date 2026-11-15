namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// HPの区切りで膝をつくTimelineを最後まで再生する。
/// </summary>
internal sealed class OrcKneelStep : OrcPhaseBreakStep {

    /// <summary>
    /// 同じ区切りの演出の状態を受け取る。
    /// </summary>
    /// <param name="context">演出全体が所有する接続先</param>
    internal OrcKneelStep(OrcPhaseBreakContext context) : base(context) {

    }
    /// <summary>
    /// この段階の時計を戻して、姿勢と表示を準備する。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Owner.Strikes.Clear();
        Owner.ScriptedInvulnerable = true;
        Owner.Timeline.Start(ActionTimeline.Load(Owner.AssetManager, Owner.Profile.Timelines.BreakDown));

    }
    /// <summary>
    /// 現在の段階を進め、次へ移れるかを返す。
    /// </summary>
    /// <param name="deltaSeconds">ヒットストップを除いた行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        return Owner.Timeline.Tick(deltaSeconds);

    }

}
