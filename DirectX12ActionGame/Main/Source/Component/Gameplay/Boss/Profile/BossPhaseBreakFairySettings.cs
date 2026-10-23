using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 区切りの叩き込みで、右拳から顎へ撃つ妖精の束の本数・広がり・時間差・飛行時間・大きさを持つ。
/// </summary>
public sealed class BossPhaseBreakFairySettings : IValidatable {

    /// <summary>
    /// 束にする光の数を取得または設定する。
    /// </summary>
    public int Count { get; set; }
    /// <summary>
    /// 群れの中心からの広がりの半径（m）を取得または設定する。
    /// </summary>
    public float Spread { get; set; }
    /// <summary>
    /// 先頭から最後の光までの発射の時間差（秒）を取得または設定する。
    /// </summary>
    public float LaunchWindow { get; set; }
    /// <summary>
    /// 1本の光が発射から顎へ届くまでの秒数を取得または設定する。
    /// </summary>
    public float TravelSeconds { get; set; }
    /// <summary>
    /// 最後の妖精が届いてから軌跡を残す秒数を取得または設定する。
    /// </summary>
    public float TrailSeconds { get; set; }
    /// <summary>
    /// 光の表示の大きさを取得または設定する。
    /// </summary>
    public float Scale { get; set; }
    /// <summary>
    /// 属性色の妖精の軌跡に使うParticle JSONを属性idごとに保持する。
    /// </summary>
    public Dictionary<string, string> Effects { get; set; } = [];
    /// <summary>
    /// 現在の属性に登録された妖精の軌跡を取得する。
    /// </summary>
    /// <param name="element">現在の属性id</param>
    /// <returns>Particle JSONのAsset Path</returns>
    internal string EffectFor(string element) => Effects.TryGetValue(element, out string? found)
        ? found : throw new InvalidDataException("Phase break fairy effect missing for " + element);
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Require(Effects is { Count: > 0 }, $"{path}.effects", "element effects required");
        foreach (KeyValuePair<string, string> effect in Effects) {

            SettingsValidation.Text(effect.Key, $"{path}.effects.key");
            SettingsValidation.Require(!string.IsNullOrWhiteSpace(effect.Value) && effect.Value.EndsWith(".json", StringComparison.OrdinalIgnoreCase),
                $"{path}.effects.{effect.Key}", "particle JSON required");

        }
        SettingsValidation.Require(Count >= 1, $"{path}.count", "must be 1 or more");
        SettingsValidation.Number(Spread, $"{path}.spread", 0.0f);
        SettingsValidation.Number(LaunchWindow, $"{path}.launchWindow", 0.0f);
        SettingsValidation.Number(TravelSeconds, $"{path}.travelSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(TrailSeconds, $"{path}.trailSeconds", 0.0f);
        SettingsValidation.Number(Scale, $"{path}.scale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);

    }

}
