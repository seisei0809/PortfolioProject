namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 直線の突撃の軌跡を作る。隣り合う妖精は扇状にずれる。状態を持たないため共有Instanceを使う。
/// </summary>
internal sealed class StrikeFairyTrajectory : IFairyTrajectory {

    /// <summary>
    /// 状態を持たない共有Instanceを取得する。
    /// </summary>
    internal static StrikeFairyTrajectory Instance { get; } = new();

    /// <summary>
    /// 中央を基準に、イベントの扇の角度で左右へずらした突撃の軌跡を作る。
    /// </summary>
    /// <param name = "volley">発射1回の共有値</param>
    /// <param name = "index">発射の中での妖精の並び番号</param>
    /// <param name = "count">発射する妖精の数</param>
    /// <returns>この妖精の突撃の軌跡</returns>
    public IFairyFlight CreateFlight(FairyVolley volley, int index, int count) {

        float fan = (index - (count - 1) * 0.5f) * volley.TimelineEvent.Fan;
        return new StrikeFairyFlight(volley, fan, index == count - 1);

    }

}
