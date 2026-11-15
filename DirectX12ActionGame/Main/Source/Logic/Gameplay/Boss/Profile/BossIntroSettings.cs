using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 登場演出の設定。闘技場の外から跳んで着地点へ降りる。着地点はSceneに置いたボスの初期位置。
/// </summary>
public sealed class BossIntroSettings : IValidatable {

    /// <summary>
    /// 最初の起動で登場演出を再生するかを取得または設定する。
    /// </summary>
    public bool PlayOnStart { get; set; }
    /// <summary>
    /// 再戦でも登場演出を再生するかを取得または設定する。
    /// </summary>
    public bool PlayOnRestart { get; set; }
    /// <summary>
    /// 着地点から見た跳び始めの位置（X・Y・Z）を取得または設定する。
    /// </summary>
    public float[] StartOffset { get; set; } = [0.0f, 0.0f, 0.0f];
    /// <summary>
    /// 跳んでいる秒数を取得または設定する。
    /// </summary>
    public float FlightSeconds { get; set; }
    /// <summary>
    /// 放物線の頂点が直線より高くなる量（m）を取得または設定する。
    /// </summary>
    public float ApexHeight { get; set; }
    /// <summary>
    /// 着地の叩きつけTimelineの Pack内Pathを取得または設定する。
    /// </summary>
    public string LandingTimeline { get; set; } = string.Empty;
    /// <summary>
    /// 着地の何秒前に着地Timelineを始めるかを取得または設定する。叩きつけのClipの接触時刻へ合わせる。
    /// </summary>
    public float LandingLeadSeconds { get; set; }
    /// <summary>
    /// 咆哮のTimelineを始めてから、称号と名前を出すまでの秒数を取得または設定する。吠える声に合わせ、登場の終わりで消す。
    /// </summary>
    public float NameDelay { get; set; }
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Require(StartOffset is { Length: 3 } && StartOffset.All(float.IsFinite),
            $"{path}.startOffset", "三つの数値を指定してください。");
        SettingsValidation.Number(FlightSeconds, $"{path}.flightSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(ApexHeight, $"{path}.apexHeight", 0.0f);
        SettingsValidation.Text(LandingTimeline, $"{path}.landingTimeline");
        SettingsValidation.Number(LandingLeadSeconds, $"{path}.landingLeadSeconds", 0.0f, FlightSeconds,
            inclusiveMinimum: true, inclusiveMaximum: false);
        SettingsValidation.Number(NameDelay, $"{path}.nameDelay", 0.0f);

    }

}
