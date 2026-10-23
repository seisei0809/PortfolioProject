using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 全段階で共通の強化カットインの時間と構図を設定する。
/// </summary>
public sealed class BossEmpowerSettings : IValidatable {

    /// <summary>
    /// 強化の構えを再生するTimelineのPathを取得または設定する。
    /// </summary>
    public string Timeline { get; set; } = string.Empty;
    /// <summary>
    /// 気の放出とカメラの引きを始める秒数を取得または設定する。
    /// </summary>
    public float ReleaseSeconds { get; set; }
    /// <summary>
    /// 咆哮の後に構えを保つ秒数を取得または設定する。
    /// </summary>
    public float HoldSeconds { get; set; }
    /// <summary>
    /// 正面の近景から全身へ引く構図を取得または設定する。
    /// </summary>
    public BossEmpowerCameraSettings Camera { get; set; } = new();
    /// <summary>
    /// 時間と構図の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(Timeline, $"{path}.timeline");
        SettingsValidation.Number(ReleaseSeconds, $"{path}.releaseSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(HoldSeconds, $"{path}.holdSeconds", 0.0f);
        SettingsValidation.Part(Camera, $"{path}.camera");

    }

}
