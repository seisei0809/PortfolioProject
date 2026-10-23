using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 画面外周から掌へ吸収する光の数・時間・らせんを保持する。
/// </summary>
public sealed class BossFinishAbsorptionSettings : IValidatable {

    /// <summary>
    /// 同時に吸収する筋の数を取得または設定する。
    /// </summary>
    public int Count { get; set; }
    /// <summary>
    /// 外周から掌へ届く実秒数を取得または設定する。
    /// </summary>
    public float TravelSeconds { get; set; }
    /// <summary>
    /// 吸収するまでの周回数を取得または設定する。
    /// </summary>
    public float Turns { get; set; }
    /// <summary>
    /// 画面外周より外へ出す倍率を取得または設定する。
    /// </summary>
    public float EdgeScale { get; set; }
    /// <summary>
    /// 正の本数・時間と画面を覆う有限の広がりを検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Require(Count > 0, path + ".count", "positive stream count required");
        SettingsValidation.Number(TravelSeconds, path + ".travelSeconds", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(Turns, path + ".turns", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(EdgeScale, path + ".edgeScale", 1);

    }

}
