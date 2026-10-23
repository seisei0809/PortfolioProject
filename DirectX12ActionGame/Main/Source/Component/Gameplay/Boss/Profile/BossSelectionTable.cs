namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 距離の帯（近・中・遠）ごとの攻撃IDと重みの表。
/// </summary>
public sealed class BossSelectionTable {

    /// <summary>
    /// 近距離で選ぶ攻撃IDと重みを取得または設定する。
    /// </summary>
    public Dictionary<string, float> Near { get; set; } = [];
    /// <summary>
    /// 中距離で選ぶ攻撃IDと重みを取得または設定する。
    /// </summary>
    public Dictionary<string, float> Mid { get; set; } = [];
    /// <summary>
    /// 遠距離で選ぶ攻撃IDと重みを取得または設定する。
    /// </summary>
    public Dictionary<string, float> Far { get; set; } = [];
    /// <summary>
    /// 距離の帯から重み表を取得する。
    /// </summary>
    /// <param name="band">距離の帯</param>
    /// <returns>攻撃IDから重みの表</returns>
    public Dictionary<string, float> ForBand(BossDistanceBand band) => band switch {

        BossDistanceBand.Near => Near,
        BossDistanceBand.Mid => Mid,
        _ => Far

    };
    /// <summary>
    /// 参照する攻撃IDの存在と重みの範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    /// <param name="attacks">定義済みの攻撃</param>
    public void Validate(string path, List<BossAttackSettings> attacks) {

        SettingsValidation.NotNull(Near, $"{path}.near", "near table required");
        SettingsValidation.NotNull(Mid, $"{path}.mid", "mid table required");
        SettingsValidation.NotNull(Far, $"{path}.far", "far table required");

        foreach ((string band, Dictionary<string, float> table) in new (string, Dictionary<string, float>)[] { ("near", Near), ("mid", Mid), ("far", Far) }) {

            SettingsValidation.Require(table.Count > 0, $"{path}.{band}", "at least one attack required");
            foreach ((string id, float weight) in table) {

                SettingsValidation.Require(attacks.Any(attack => attack.Id == id), $"{path}.{band}.{id}", "unknown attack id");
                SettingsValidation.Number(weight, $"{path}.{band}.{id}", 0.0f);

            }

            SettingsValidation.Require(table.Values.Any(weight => weight > 0.0f), $"{path}.{band}", "at least one positive weight required");

        }

    }

}
