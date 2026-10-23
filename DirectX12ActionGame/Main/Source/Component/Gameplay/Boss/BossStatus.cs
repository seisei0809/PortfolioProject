namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// HUDが読むボスの表示用の状態。HUDの部品はこの値だけを読み、ボスのStateや内部の部品には触れない。
/// </summary>
/// <param name="Name">ボス名</param>
/// <param name="Visible">ゲージを表示するか（登場演出が終わるまでは隠す）</param>
/// <param name="BannerRemaining">ボス名の大きな表示を続ける残り秒数</param>
/// <param name="HealthRatio">今の形態のHPの割合（0から1）</param>
/// <param name="Barrier">バリアを張っているか</param>
/// <param name="BreakRatio">Breakゲージの割合（0から1）</param>
/// <param name="Broken">崩れている最中か</param>
/// <param name="Clash">せめぎあい中の押し合いの状態。せめぎあい中でなければnull</param>
/// <param name="Debuffs">有効なデバフ。演出中は空</param>
internal readonly record struct BossStatusSnapshot(string Name, bool Visible, float BannerRemaining, float HealthRatio, bool Barrier, float BreakRatio, bool Broken, ClashModel? Clash, IReadOnlyList<DebuffStatus> Debuffs) {

    /// <summary>
    /// 数値表示に使う今の形態の現在HP（形態の下限からの量）を取得する。
    /// </summary>
    public float HealthCurrent { get; init; }
    /// <summary>
    /// 数値表示に使う今の形態のHPの幅（上限から下限を引いた量）を取得する。
    /// </summary>
    public float HealthMaximum { get; init; }
    /// <summary>
    /// 数値表示に使う現在のBreak蓄積を取得する。
    /// </summary>
    public float BreakCurrent { get; init; }
    /// <summary>
    /// 数値表示に使うBreakの最大値を取得する。
    /// </summary>
    public float BreakMaximum { get; init; }
    /// <summary>
    /// タイミング判定を持たない演出用ボタンの表示を取得する。
    /// </summary>
    internal BossActionPrompt? ActionPrompt { get; init; }

}
