using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// キャラクターのClipと音の接続を保持する。
/// </summary>
public sealed class AnimationSoundSettings : IValidatable {

    /// <summary>
    /// 接続する音の一覧を取得または設定する。
    /// </summary>
    public AnimationSoundTrack[] Tracks { get; set; } = [];

    /// <summary>
    /// 単発の印と区間が有効なClip内秒であることを確かめる。
    /// </summary>
    /// <param name="path">設定元</param>
    public void Validate(string path) {

        if (Tracks is null || Tracks.Any(track => track is null)) {

            throw new InvalidDataException($"音の接続一覧には配列を指定してください: {path}");

        }
        foreach (AnimationSoundTrack track in Tracks) {

            SettingsValidation.Text(track.Clip, path + ".tracks.clip");
            SettingsValidation.Text(track.Cue, path + ".tracks.cue");
            if (track.Times is null) {

                throw new InvalidDataException($"音の時刻には配列を指定してください: {path}");

            }
            SettingsValidation.Require(track.Times.All(time => float.IsFinite(time) && time >= 0)
                && track.Times.SequenceEqual(track.Times.Order().Distinct()), path + ".tracks.times", "音の時刻は0以上の有限値を昇順で指定してください。");
            SettingsValidation.Number(track.Start, path + ".tracks.start", 0);
            SettingsValidation.Number(track.End, path + ".tracks.end", 0);
            SettingsValidation.Require((track.Sustain || track.Times.Length > 0) && (track.End == 0 || track.End > track.Start), path, "音の時刻か開始と終了の区間を指定してください。");

        }

    }

}
