using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 怯み（スーパーアーマー）とBreakゲージの設定。
/// </summary>
public sealed class BossDefenseSettings : IValidatable {

    /// <summary>
    /// 怯みが起きるダメージの累積量を取得または設定する。これを超えるまでは攻撃を受けても動作を止めない。
    /// </summary>
    public float ArmorThreshold { get; set; }
    /// <summary>
    /// 怯みの累積量が1秒に減る量を取得または設定する。
    /// </summary>
    public float ArmorDecayPerSecond { get; set; }
    /// <summary>
    /// Breakゲージの最大値を取得または設定する。
    /// </summary>
    public float BreakMaximum { get; set; }
    /// <summary>
    /// 受けたダメージ1あたりに溜まるBreakゲージの量を取得または設定する。
    /// </summary>
    public float BreakPerDamage { get; set; }
    /// <summary>
    /// 攻撃の予兆中に受けたダメージで溜まるBreakゲージへ掛ける倍率を取得または設定する。
    /// </summary>
    public float BreakTelegraphMultiplier { get; set; } = 1.0f;
    /// <summary>
    /// 最後にダメージを受けてからBreakゲージが減り始めるまでの秒数を取得または設定する。
    /// </summary>
    public float BreakDecayDelay { get; set; }
    /// <summary>
    /// Breakゲージが1秒に減る量を取得または設定する。
    /// </summary>
    public float BreakDecayPerSecond { get; set; }
    /// <summary>
    /// 崩れた姿勢で息をつく秒数を取得または設定する。
    /// </summary>
    public float BreakSeconds { get; set; }
    /// <summary>
    /// Break中に受けるダメージの倍率を取得または設定する。
    /// </summary>
    public float BreakDamageMultiplier { get; set; } = 1.0f;
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(ArmorThreshold, $"{path}.armorThreshold", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(ArmorDecayPerSecond, $"{path}.armorDecayPerSecond", 0.0f);
        SettingsValidation.Number(BreakMaximum, $"{path}.breakMaximum", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(BreakPerDamage, $"{path}.breakPerDamage", 0.0f);
        SettingsValidation.Number(BreakTelegraphMultiplier, $"{path}.breakTelegraphMultiplier", 1.0f);
        SettingsValidation.Number(BreakDecayDelay, $"{path}.breakDecayDelay", 0.0f);
        SettingsValidation.Number(BreakDecayPerSecond, $"{path}.breakDecayPerSecond", 0.0f);
        SettingsValidation.Number(BreakSeconds, $"{path}.breakSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(BreakDamageMultiplier, $"{path}.breakDamageMultiplier", 1.0f);

    }

}
