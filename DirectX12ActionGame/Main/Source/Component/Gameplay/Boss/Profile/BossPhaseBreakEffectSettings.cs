using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 区切りの演出で1回出すParticle EffectのPack内Pathと大きさの倍率を持つ。
/// </summary>
public sealed class BossPhaseBreakEffectSettings : IValidatable {

    /// <summary>
    /// 出すParticle Effect JSONのPack内Pathを取得または設定する。
    /// </summary>
    public string Effect { get; set; } = string.Empty;
    /// <summary>
    /// エフェクトの大きさの倍率を取得または設定する。
    /// </summary>
    public float Scale { get; set; } = 1.0f;
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(Effect, $"{path}.effect");
        SettingsValidation.Number(Scale, $"{path}.scale", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);

    }

}
