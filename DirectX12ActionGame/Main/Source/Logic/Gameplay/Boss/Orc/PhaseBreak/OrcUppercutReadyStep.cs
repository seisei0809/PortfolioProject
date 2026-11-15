namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// プレイヤーを固定した踏み切り位置へ接近させ、構えを見せる。
/// </summary>
internal sealed class OrcUppercutReadyStep : OrcPhaseBreakStep {

    /// <summary>
    /// 同じ区切りの演出の状態を受け取る。
    /// </summary>
    /// <param name="context">演出全体が所有する接続先</param>
    internal OrcUppercutReadyStep(OrcPhaseBreakContext context) : base(context) {

    }
    /// <summary>
    /// この段階の時計を戻して、姿勢と表示を準備する。
    /// </summary>
    public override void Enter() {

        base.Enter();
        Context.BeginReady();

    }
    /// <summary>
    /// 現在の段階を進め、次へ移れるかを返す。
    /// </summary>
    /// <param name="deltaSeconds">ヒットストップを除いた行動秒数</param>
    /// <returns>次の段階へ進めるか</returns>
    public override bool Tick(float deltaSeconds) {

        Elapsed += deltaSeconds;
        Context.Approach.Move(Owner, Elapsed / Settings.ApproachSeconds);
        return Elapsed >= Settings.ReadySeconds;

    }

}
