namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキルのHPダメージと崩し量を分離する。攻撃の基準値か、距離補正を受けないゲージ量を指定する。
/// </summary>
public sealed class SkillBreakSettings {

    /// <summary>
    /// 崩しの基準にする通常・強攻撃のキーを取得または設定する。空なら指定しない。
    /// </summary>
    public string DamageKey { get; set; } = string.Empty;
    /// <summary>
    /// スキルを最大の威力で当てた時の固定ゲージ量を取得または設定する。nullなら通常の計算を使う。
    /// </summary>
    public float? FixedGauge { get; set; }
    /// <summary>
    /// 基準ダメージと固定ゲージを同時に指定しないこと、参照と数値の有効性を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    /// <param name="attacks">通常・強攻撃の基準値</param>
    public void Validate(string path, PlayerDamageSettings attacks) {

        SettingsValidation.NotNull(DamageKey, path + ".damageKey", "指定しない場合は空文字にしてください。");
        SettingsValidation.Require(DamageKey.Length == 0 || FixedGauge is null, path,
            "攻撃の基準値と固定ゲージ量はどちらか一方を指定してください。");
        if (DamageKey.Length > 0) {

            _ = attacks.Attack(DamageKey);

        }
        if (FixedGauge is float gain) {

            SettingsValidation.Number(gain, path + ".fixedGauge", 0.0f);

        }

    }
    /// <summary>
    /// 通常の崩し式へ渡す攻撃側の倍率を求める。
    /// </summary>
    /// <param name="damage">HPダメージ</param>
    /// <param name="attacks">通常・強攻撃の基準値</param>
    /// <returns>崩し倍率</returns>
    internal float ScaleFor(float damage, PlayerDamageSettings attacks) => DamageKey.Length > 0
        ? damage > 0.0f ? attacks.Attack(DamageKey).Total / damage : 0.0f : 1.0f;
    /// <summary>
    /// スキルから受け取った溜め割合で固定ゲージ量を求める。設定が無ければnullを返す。
    /// </summary>
    /// <param name="powerRatio">最大を1とする溜め割合</param>
    /// <returns>近距離・予兆・空中の補正を受けないゲージ量</returns>
    internal float? GaugeFor(float powerRatio) => FixedGauge is float gain
        ? gain * Math.Clamp(powerRatio, 0.0f, 1.0f) : null;

}
