using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// コードから再生するEffekseer Effectの Pack内Path。Timelineから出す攻撃のEffectはTimeline側に書く。
/// </summary>
public sealed class BossEffectSettings : IValidatable {

    /// <summary>
    /// せめぎあいの火花を取得または設定する。
    /// </summary>
    public string ClashSparks { get; set; } = string.Empty;
    /// <summary>
    /// 正しいせめぎあい入力ごとに出す短い火花を取得または設定する。
    /// </summary>
    public string ClashPress { get; set; } = string.Empty;
    /// <summary>
    /// 正しい入力ごとに接点から広がる衝撃波のEffectを取得または設定する。
    /// </summary>
    public string ClashShock { get; set; } = string.Empty;
    /// <summary>
    /// 衝撃波の倍率を取得または設定する。
    /// </summary>
    public float ClashShockScale { get; set; } = 1.0f;
    /// <summary>
    /// ボスの攻撃がPlayerに当たった時の重い命中のEffectを取得または設定する。
    /// </summary>
    public string HitHeavy { get; set; } = string.Empty;
    /// <summary>
    /// 重い命中のEffectの倍率を取得または設定する。
    /// </summary>
    public float HitHeavyScale { get; set; } = 1.0f;
    /// <summary>
    /// せめぎあい成功の爆発を取得または設定する。
    /// </summary>
    public string ClashBurst { get; set; } = string.Empty;
    /// <summary>
    /// せめぎあいの火花の倍率を取得または設定する。
    /// </summary>
    public float ClashSparksScale { get; set; } = 1.0f;
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        foreach ((string name, string value) in new[] { ("clashSparks", ClashSparks), ("clashPress", ClashPress), ("clashShock", ClashShock), ("clashBurst", ClashBurst), ("hitHeavy", HitHeavy) }) {

            SettingsValidation.Require(!string.IsNullOrWhiteSpace(value) && value.EndsWith(".efkefc", StringComparison.OrdinalIgnoreCase), $"{path}.{name}", ".efkefc path required");

        }

        SettingsValidation.Number(ClashShockScale, $"{path}.clashShockScale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(HitHeavyScale, $"{path}.hitHeavyScale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(ClashSparksScale, $"{path}.clashSparksScale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);

    }
    /// <summary>
    /// 事前に読み込むべきEffectのPathをすべて返す。
    /// </summary>
    /// <returns>Effectの Pack内Path</returns>
    public IEnumerable<string> All() => [ClashSparks, ClashPress, ClashShock, ClashBurst, HitHeavy];

}
