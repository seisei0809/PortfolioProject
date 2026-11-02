namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 跳躍攻撃の飛び方と着地Timelineの設定。
/// </summary>
public sealed class BossLeapSettings {

    /// <summary>
    /// 着地して叩きつけるTimelineの Pack内Pathを取得または設定する。
    /// </summary>
    public string SlamTimeline { get; set; } = string.Empty;
    /// <summary>
    /// 空中にいる秒数を取得または設定する。
    /// </summary>
    public float FlightSeconds { get; set; }
    /// <summary>
    /// 放物線の頂点の高さ（m）を取得または設定する。
    /// </summary>
    public float ApexHeight { get; set; }
    /// <summary>
    /// 空中でPlayerを追う旋回の速さ（度/秒）を取得または設定する。
    /// </summary>
    public float AirTurnSpeed { get; set; }
    /// <summary>
    /// 着地の何秒前に叩きつけのTimelineを始めるかを取得または設定する。Clipの接触とTimelineの命中時刻へ合わせる。
    /// </summary>
    public float SlamLeadSeconds { get; set; }
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(SlamTimeline, $"{path}.slamTimeline");
        SettingsValidation.Number(FlightSeconds, $"{path}.flightSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(ApexHeight, $"{path}.apexHeight", 0.0f);
        SettingsValidation.Number(AirTurnSpeed, $"{path}.airTurnSpeed", 0.0f);
        SettingsValidation.Number(SlamLeadSeconds, $"{path}.slamLeadSeconds", 0.0f, FlightSeconds,
            inclusiveMinimum: true, inclusiveMaximum: false);

    }

}
