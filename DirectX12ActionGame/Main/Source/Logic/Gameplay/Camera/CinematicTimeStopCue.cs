using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 指定位置で時間グループを止める合図。同時刻の通常の合図は停止明けに再生する。
/// </summary>
public sealed class CinematicTimeStopCue : IValidatable {

    /// <summary>
    /// 停止する台本上の秒数を取得または設定する。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// 時間停止の保持と復帰に使う実時間を取得または設定する。
    /// </summary>
    public TimeStopTiming Timing { get; set; } = new();
    /// <summary>
    /// 停止から除外する時間グループを取得または設定する。
    /// </summary>
    public List<string> ExemptGroups { get; set; } = [];
    /// <summary>
    /// 停止開始を通知する合図を取得または設定する。空なら通知しない。
    /// </summary>
    public string StartMarker { get; set; } = string.Empty;
    /// <summary>
    /// 停止と同時に再生する画面効果を取得または設定する。
    /// </summary>
    public string ScreenEffect { get; set; } = string.Empty;

    /// <summary>
    /// 停止する時刻と、保持・復帰の長さを検証する。
    /// </summary>
    /// <param name="path">台本内の設定位置</param>
    public void Validate(string path) {

        SettingsValidation.Number(Time, path + ".time", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Part(Timing, path + ".timing");
        SettingsValidation.Number(Timing.HoldSeconds, path + ".timing.holdSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(ExemptGroups is not null && ExemptGroups.All(group => !string.IsNullOrWhiteSpace(group)),
            path + ".exemptGroups", "時間グループ名を指定してください。");

    }

}
