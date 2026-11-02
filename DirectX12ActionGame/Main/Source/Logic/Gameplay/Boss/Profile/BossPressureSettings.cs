using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 離れて削るだけの戦い方を弱め、近づく・跳ぶ・隙を突くことを報いるための倍率と距離の設定。
/// Breakゲージの回復の距離条件、近距離・空中の命中の補正、攻撃後の隙の見た目をまとめる。
/// </summary>
public sealed class BossPressureSettings : IValidatable {

    /// <summary>
    /// Breakゲージが減らなくなる、Playerとの水平距離の上限（m）を取得または設定する。
    /// </summary>
    public float BreakHoldDistance { get; set; }
    /// <summary>
    /// Breakゲージが速く減るようになる、Playerとの水平距離の下限（m）を取得または設定する。
    /// </summary>
    public float BreakFastDistance { get; set; }
    /// <summary>
    /// 遠くにいる間のBreakゲージの減少速度へ掛ける倍率を取得または設定する。
    /// </summary>
    public float BreakFastDecayMultiplier { get; set; } = 1.0f;
    /// <summary>
    /// 近距離の命中とみなす、Playerとの水平距離の上限（m）を取得または設定する。
    /// </summary>
    public float CloseRange { get; set; }
    /// <summary>
    /// 近距離の命中でBreakゲージの溜まりへ掛ける倍率を取得または設定する。
    /// </summary>
    public float CloseBreakMultiplier { get; set; } = 1.0f;
    /// <summary>
    /// Playerが空中から当てた時にBreakゲージの溜まりへ掛ける倍率を取得または設定する。
    /// </summary>
    public float AirborneBreakMultiplier { get; set; } = 1.0f;
    /// <summary>
    /// Playerが空中から当てた時のDamageへ掛ける倍率を取得または設定する。
    /// </summary>
    public float AirborneDamageMultiplier { get; set; } = 1.0f;
    /// <summary>
    /// 攻撃後の隙（Timelineのopening窓）の間に受けるDamageへ掛ける倍率を取得または設定する。
    /// </summary>
    public float OpeningDamageMultiplier { get; set; } = 1.0f;
    /// <summary>
    /// 隙の間にボスの色へ掛ける倍率（RGBA）を取得または設定する。1より大きい値で明るく光る。
    /// </summary>
    public float[] OpeningTint { get; set; } = [2.0f, 1.0f, 0.5f, 1.0f];
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(BreakHoldDistance, $"{path}.breakHoldDistance", 0.0f);
        SettingsValidation.Number(BreakFastDistance, $"{path}.breakFastDistance", BreakHoldDistance);
        SettingsValidation.Number(BreakFastDecayMultiplier, $"{path}.breakFastDecayMultiplier", 1.0f);
        SettingsValidation.Number(CloseRange, $"{path}.closeRange", 0.0f);
        SettingsValidation.Number(CloseBreakMultiplier, $"{path}.closeBreakMultiplier", 1.0f);
        SettingsValidation.Number(AirborneBreakMultiplier, $"{path}.airborneBreakMultiplier", 1.0f);
        SettingsValidation.Number(AirborneDamageMultiplier, $"{path}.airborneDamageMultiplier", 1.0f);
        SettingsValidation.Number(OpeningDamageMultiplier, $"{path}.openingDamageMultiplier", 1.0f);
        SettingsValidation.Require(OpeningTint is { Length: 4 } && OpeningTint.All(value => float.IsFinite(value) && value >= 0.0f),
            $"{path}.openingTint", "RGBAには四つの有限値を指定してください。");

    }

}
