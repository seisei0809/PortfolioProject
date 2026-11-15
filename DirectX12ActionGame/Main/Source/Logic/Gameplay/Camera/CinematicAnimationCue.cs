using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出の決めた時刻に、登場するモデルへ切り替えるアニメーション。
/// </summary>
public sealed class CinematicAnimationCue : IValidatable {

    /// <summary>
    /// 切り替える演出の時計の秒数を取得する。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// 再生するClip名を取得する。
    /// </summary>
    public string Clip { get; set; } = string.Empty;
    /// <summary>
    /// Clipを繰り返すかを取得する。
    /// </summary>
    public bool Loop { get; set; } = true;
    /// <summary>
    /// Clipの基準速度に掛ける倍率を取得する。
    /// </summary>
    public float Speed { get; set; } = 1.0f;
    /// <summary>
    /// Clipの途中から始める場合の、Clip内の秒数を取得する。
    /// </summary>
    public float StartTime { get; set; }

    /// <summary>
    /// 時刻・Clip名・速さ・開始位置を検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Number(Time, path + ".time");
        SettingsValidation.Text(Clip, path + ".clip");
        SettingsValidation.Require(float.IsFinite(Speed) && Speed > 0.0f, path + ".speed", "0より大きい有限値を指定してください。");
        SettingsValidation.Number(StartTime, path + ".startTime");

    }

}
