namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 横薙ぎの軌跡を作る。払いの形は発射するイベントの設定を持つ。
/// </summary>
internal sealed class SweepFairyTrajectory : IFairyTrajectory {

    /// <summary>
    /// 払いの形（角度・時刻・判定の大きさ・爪の間隔）を保持する。
    /// </summary>
    private readonly FairySweepSettings _sweep;

    /// <summary>
    /// 発射するイベントの払いの設定を受け取る。
    /// </summary>
    /// <param name = "sweep">払いの形の設定</param>
    internal SweepFairyTrajectory(FairySweepSettings sweep) {

        _sweep = sweep;

    }

    /// <summary>
    /// 払いの弧に沿う横薙ぎの軌跡を作る。
    /// </summary>
    /// <param name = "volley">発射1回の共有値</param>
    /// <param name = "index">発射の中での妖精の並び番号</param>
    /// <param name = "count">発射する妖精の数</param>
    /// <returns>この妖精の横薙ぎの軌跡</returns>
    public IFairyFlight CreateFlight(FairyVolley volley, int index, int count) => new SweepFairyFlight(volley, _sweep, index, count);

}
