using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいの接点で再生するEffectのPathと倍率を保持する。
/// </summary>
public sealed class ClashEffectSettings : IValidatable {

    /// <summary>
    /// せめぎあいの火花を取得または設定する。
    /// </summary>
    public string Sparks { get; set; } = string.Empty;
    /// <summary>
    /// 定周期の拍で出す短い火花を保持する。
    /// </summary>
    public string Press { get; set; } = string.Empty;
    /// <summary>
    /// 正しい入力ごとに接点から広がる衝撃波のEffectを取得または設定する。
    /// </summary>
    public string Shock { get; set; } = string.Empty;
    /// <summary>
    /// 衝撃波の倍率を取得または設定する。
    /// </summary>
    public float ShockScale { get; set; } = 1.0f;
    /// <summary>
    /// せめぎあい成功の爆発を取得または設定する。
    /// </summary>
    public string Burst { get; set; } = string.Empty;
    /// <summary>
    /// せめぎあいの火花の倍率を取得または設定する。
    /// </summary>
    public float SparksScale { get; set; } = 1.0f;
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        foreach ((string name, string value) in new[] { ("sparks", Sparks), ("press", Press), ("shock", Shock), ("burst", Burst) }) {

            SettingsValidation.Require(!string.IsNullOrWhiteSpace(value) && value.EndsWith(".efkefc",
                StringComparison.OrdinalIgnoreCase), $"{path}.{name}", ".efkefcのパスを指定してください。");

        }

        SettingsValidation.Number(ShockScale, $"{path}.shockScale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(SparksScale, $"{path}.sparksScale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);

    }

}
