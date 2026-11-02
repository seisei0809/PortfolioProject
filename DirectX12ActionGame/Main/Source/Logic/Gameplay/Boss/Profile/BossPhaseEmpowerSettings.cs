using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 段階ごとの持続する気と、放出時の衝撃波を設定する。
/// </summary>
public sealed class BossPhaseEmpowerSettings : IValidatable {

    /// <summary>
    /// 身にまとう持続EffectのPathを取得または設定する。
    /// </summary>
    public string Aura { get; set; } = string.Empty;
    /// <summary>
    /// 持続Effectの拡大率を取得または設定する。
    /// </summary>
    public float AuraScale { get; set; } = 1.0f;
    /// <summary>
    /// 放出の瞬間のEffectのPathを取得または設定する。
    /// </summary>
    public string Burst { get; set; } = string.Empty;
    /// <summary>
    /// 放出Effectの拡大率を取得または設定する。
    /// </summary>
    public float BurstScale { get; set; } = 1.0f;
    /// <summary>
    /// Effectの参照と拡大率を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Require(Aura is not null && Aura.EndsWith(".efkefc", StringComparison.OrdinalIgnoreCase),
            $"{path}.aura", ".efkefcのパスを指定してください。");
        SettingsValidation.Require(Burst is not null && Burst.EndsWith(".efkefc", StringComparison.OrdinalIgnoreCase),
            $"{path}.burst", ".efkefcのパスを指定してください。");
        SettingsValidation.Number(AuraScale, $"{path}.auraScale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(BurstScale, $"{path}.burstScale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);

    }

}
