using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// キャラクターの足音と、アニメーションごとの接地時刻を共通で保持する。
/// </summary>
public sealed class FootstepSettings : IValidatable {

    /// <summary>
    /// 固有の歩行音を取得する。空ならステージの床材を使う。
    /// </summary>
    public string StepCue { get; set; } = string.Empty;
    /// <summary>
    /// 固有の踏み切り音を取得する。空なら歩行音を使う。
    /// </summary>
    public string JumpCue { get; set; } = string.Empty;
    /// <summary>
    /// 固有の着地音を取得する。空なら歩行音を使う。
    /// </summary>
    public string LandCue { get; set; } = string.Empty;
    /// <summary>
    /// 空中で再び跳ぶときの音を取得する。
    /// </summary>
    public string AirJumpCue { get; set; } = string.Empty;
    /// <summary>
    /// 跳躍と着地を自動で通知するかを取得する。
    /// </summary>
    public bool Transitions { get; set; } = true;
    /// <summary>
    /// アニメーション別の接地時刻を取得する。
    /// </summary>
    public FootstepAnimation[] Animations { get; set; } = [];

    /// <summary>
    /// 音の識別子と、重複しない接地時刻の一覧を検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Require(StepCue is not null && JumpCue is not null && LandCue is not null && AirJumpCue is not null,
            path, "音の識別子にはnullを指定できません。");
        SettingsValidation.NotNull(Animations,
            path + ".animations", "接地時刻の一覧が設定されていません。");
        SettingsValidation.Require(Animations.All(track => track is not null),
            path + ".animations", "接地時刻の一覧が設定されていません。");
        HashSet<string> clips = new(StringComparer.Ordinal);
        foreach (FootstepAnimation track in Animations) {

            SettingsValidation.Text(track.Clip, path + ".animations.clip");
            SettingsValidation.Require(track.Contacts is { Length: > 0 }
                && track.Contacts.All(time => float.IsFinite(time) && time >= 0)
                && track.Contacts.SequenceEqual(track.Contacts.Order().Distinct()) && clips.Add(track.Clip),
                path + ".animations", "アニメーション名を重複させず、接地時刻を0以上の昇順で指定してください。");

        }

    }

}
