using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボス自身の攻撃が相手に命中した時の表示を保持する。
/// </summary>
public sealed class BossImpactSettings : IValidatable {

    /// <summary>
    /// 命中時のEffect Pathを保持する。
    /// </summary>
    public string Effect { get; set; } = string.Empty;
    /// <summary>
    /// Effectの倍率を保持する。
    /// </summary>
    public float Scale { get; set; } = 1.0f;

    /// <summary>
    /// Pathと倍率の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Require(
            !string.IsNullOrWhiteSpace(Effect) && Effect.EndsWith(".efkefc", StringComparison.OrdinalIgnoreCase),
            path + ".effect",
            ".efkefcのパスを指定してください。");
        SettingsValidation.Number(Scale, path + ".scale", 0.0f, inclusiveMinimum: false);

    }

}
