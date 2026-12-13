using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンの登場演出の台本。ドラゴンの飛行経路と、カメラのショットの並びを保持する。
/// </summary>
public sealed class DragonIntroSettings : IValidatable {

    /// <summary>
    /// 演出全体の秒数を取得する。この時刻でカメラと操作を戻す。
    /// </summary>
    public float Duration { get; set; }
    /// <summary>
    /// ドラゴンの飛行経路の点を、時刻の順に取得する。
    /// </summary>
    public List<CinematicPathKey> Flight { get; set; } = [];
    /// <summary>
    /// カメラのショットを、時刻の順に取得する。
    /// </summary>
    public List<CinematicShot> Shots { get; set; } = [];
    /// <summary>
    /// 時間の速さの点を、時刻の順に取得する。空なら通常の速さのまま進める。
    /// </summary>
    public List<CinematicSpeedKey> TimeWarp { get; set; } = [];
    /// <summary>
    /// 決めた時刻に再生する画面効果を取得する。
    /// </summary>
    public List<CinematicScreenCue> ScreenCues { get; set; } = [];
    /// <summary>
    /// 決めた時刻に切り替えるドラゴンのアニメーションを取得する。
    /// </summary>
    public List<CinematicAnimationCue> Animations { get; set; } = [];
    /// <summary>
    /// 演出の後の待機中に繰り返すClip名を取得する。空なら最後のClipのまま。
    /// </summary>
    public string HoverAnimation { get; set; } = string.Empty;
    /// <summary>
    /// アニメーションを切り替える時に前のClipと混ぜる秒数を取得する。
    /// </summary>
    public float AnimationCrossfade { get; set; }
    /// <summary>
    /// 演出の最後のClipから待機のClipへ移る時に混ぜる秒数を取得する。姿勢の差が大きい時に長くする。
    /// </summary>
    public float HoverCrossfade { get; set; }
    /// <summary>
    /// 繰り返さないClipが次の合図や演出の終わりより先に終わった時、最後の姿勢で止まらないよう待機のClipへ移す時に混ぜる秒数を取得する。
    /// 終わった姿勢は待機の始まりに合わせてあるので短くする。負なら移さない。
    /// </summary>
    public float FinishedCrossfade { get; set; }
    /// <summary>
    /// 演出の後、待機中にゆっくり上下する幅（m）を取得する。
    /// </summary>
    public float HoverBob { get; set; }
    /// <summary>
    /// 待機中に上下する1往復の秒数を取得する。
    /// </summary>
    public float HoverPeriod { get; set; }

    /// <summary>
    /// 時刻の並びと、経路・ショットの内容を検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        SettingsValidation.Require(float.IsFinite(Duration) && Duration > 0.0f, path + ".duration", "0より大きい有限値を指定してください。");
        SettingsValidation.Require(Flight.Count >= 2, path + ".flight", "経路の点を2個以上指定してください。");
        SettingsValidation.Require(Shots.Count >= 1, path + ".shots", "ショットを1個以上指定してください。");
        for (int i = 0; i < Flight.Count; ++i) {

            SettingsValidation.Part(Flight[i], $"{path}.flight[{i}]");
            SettingsValidation.Require(i == 0 || Flight[i].Time >= Flight[i - 1].Time, $"{path}.flight[{i}].time", "前の点以降の時刻にしてください。");

        }
        for (int i = 0; i < Shots.Count; ++i) {

            SettingsValidation.Part(Shots[i], $"{path}.shots[{i}]");
            SettingsValidation.Require(i == 0 || Shots[i].Start >= Shots[i - 1].Start, $"{path}.shots[{i}].start", "前のショット以降の時刻にしてください。");

        }
        for (int i = 0; i < TimeWarp.Count; ++i) {

            SettingsValidation.Part(TimeWarp[i], $"{path}.timeWarp[{i}]");
            SettingsValidation.Require(i == 0 || TimeWarp[i].Time >= TimeWarp[i - 1].Time, $"{path}.timeWarp[{i}].time", "前の点以降の時刻にしてください。");

        }
        for (int i = 0; i < ScreenCues.Count; ++i) {

            SettingsValidation.Part(ScreenCues[i], $"{path}.screenCues[{i}]");

        }
        for (int i = 0; i < Animations.Count; ++i) {

            SettingsValidation.Part(Animations[i], $"{path}.animations[{i}]");

        }
        SettingsValidation.Number(AnimationCrossfade, path + ".animationCrossfade");
        SettingsValidation.Number(HoverCrossfade, path + ".hoverCrossfade");
        SettingsValidation.Finite(FinishedCrossfade, path + ".finishedCrossfade");
        SettingsValidation.Number(HoverBob, path + ".hoverBob");
        SettingsValidation.Require(float.IsFinite(HoverPeriod) && HoverPeriod > 0.0f, path + ".hoverPeriod", "0より大きい有限値を指定してください。");

    }

}
