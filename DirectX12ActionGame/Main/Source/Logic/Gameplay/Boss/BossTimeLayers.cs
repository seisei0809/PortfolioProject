namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスが時間倍率を掛けるWorldTimeのレイヤー名をまとめる。
/// </summary>
internal static class BossTimeLayers {

    /// <summary>
    /// ボスの時間の遅れ（せめぎあいの減速など）に使うWorldTimeのレイヤー名。
    /// </summary>
    internal const string Timing = "boss-timing";

    /// <summary>
    /// 区切りの決めの一撃で命中の後に一瞬遅くする時間倍率のレイヤー名。
    /// </summary>
    internal const string PhaseBreakImpact = "boss-phase-break-impact";

}
