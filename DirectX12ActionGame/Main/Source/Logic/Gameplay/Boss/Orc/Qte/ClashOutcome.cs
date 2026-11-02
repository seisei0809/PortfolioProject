namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいで負けた時のボスのHPの計算。回復量を、Health本体から切り離した純粋な計算にまとめる。
/// </summary>
internal static class ClashOutcome {

    /// <summary>
    /// 失敗した時のHPを求める。現在のHPに回復量を足し、段階の上限を超えない値にする。
    /// </summary>
    /// <param name="current">現在のHP</param>
    /// <param name="maximum">最大HP</param>
    /// <param name="recoverRatio">回復量の最大HPに対する割合</param>
    /// <param name="ceiling">この段階で回復できる上限のHP</param>
    /// <returns>失敗後のHP</returns>
    internal static float HealthAfterFailure(float current, float maximum, float recoverRatio,
        float ceiling) => Math.Min(ceiling, current + maximum * recoverRatio);

}
