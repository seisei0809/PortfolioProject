using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// フィニッシュの移動設定を保持する。
/// </summary>
public sealed class OrcFinishMotion : IValidatable {

    /// <summary>
    /// ボス背後への距離を取得または設定する。
    /// </summary>
    public float BackDistance { get; set; }
    /// <summary>
    /// 倒れる体を避けて着地する横方向の距離を取得または設定する。
    /// </summary>
    public float LandSide { get; set; }
    /// <summary>
    /// すれ違う横方向の距離を取得または設定する。
    /// </summary>
    public float PassSide { get; set; }
    /// <summary>
    /// 足元が上昇する高さを取得または設定する。
    /// </summary>
    public float JumpHeight { get; set; }
    /// <summary>
    /// 両者を収める構図の余白倍率を取得または設定する。
    /// </summary>
    public float PairMargin { get; set; }
    /// <summary>
    /// 命中の揺れの振幅を取得または設定する。
    /// </summary>
    public float Shake { get; set; }
    /// <summary>
    /// 必須値を検証する。
    /// </summary>
    /// <param name="path">設定元</param>
    public void Validate(string path) {

        SettingsValidation.Number(BackDistance, path + ".backDistance", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(LandSide, path + ".landSide", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(PassSide, path + ".passSide", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(JumpHeight, path + ".jumpHeight", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(PairMargin, path + ".pairMargin", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(Shake, path + ".shake", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Require(PairMargin > 1.0f, path, "pairMarginには1より大きい値を指定してください。");

    }

}

