namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 発射1回の軌跡（直線の突撃・横薙ぎなど）を妖精ごとに作る部品。種類ごとの差はこの実装へ閉じ込める。
/// </summary>
internal interface IFairyTrajectory {

    /// <summary>
    /// 発射する妖精のうち、index番目の1体分の軌跡を作る。
    /// </summary>
    /// <param name = "volley">発射1回の共有値</param>
    /// <param name = "index">発射の中での妖精の並び番号</param>
    /// <param name = "count">発射する妖精の数</param>
    /// <returns>この妖精の軌跡</returns>
    IFairyFlight CreateFlight(FairyVolley volley, int index, int count);

}
