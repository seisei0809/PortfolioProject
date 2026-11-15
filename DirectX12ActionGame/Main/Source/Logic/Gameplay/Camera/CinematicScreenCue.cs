using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 演出の決めた時刻に再生する画面効果（閃光・放射状のぶれなど）。
/// </summary>
public sealed class CinematicScreenCue : IValidatable {

    /// <summary>
    /// 再生する演出の時計の秒数を取得する。
    /// </summary>
    public float Time { get; set; }
    /// <summary>
    /// 再生する画面効果のPack内Pathを取得する。
    /// </summary>
    public string Effect { get; set; } = string.Empty;
    /// <summary>
    /// 再生する実時間の秒数を取得する。0なら画面効果の既定の尺で再生する。
    /// </summary>
    public float Duration { get; set; }

    /// <summary>
    /// 時刻・Path・尺を検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Number(Time, path + ".time");
        SettingsValidation.Text(Effect, path + ".effect");
        SettingsValidation.Number(Duration, path + ".duration");

    }

}
