using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Actorの経路と演出の合図を時刻順に持つ台本。区切り・QTE・撃破の各演出が読み込む。
/// </summary>
public sealed class BossCinematicScript : IValidatable {

    /// <summary>
    /// 演出全体の秒数を取得または設定する。
    /// </summary>
    public float Duration { get; set; }
    /// <summary>
    /// ボスの経路の点を時刻の順に取得または設定する。空ならボスを動かさない。
    /// </summary>
    public List<CinematicPathKey> Dragon { get; set; } = [];
    /// <summary>
    /// プレイヤーの足元の経路の点を時刻の順に取得または設定する。空ならプレイヤーを動かさない。
    /// </summary>
    public List<CinematicPathKey> Player { get; set; } = [];
    /// <summary>
    /// カメラのショットを時刻の順に取得または設定する。空ならカメラを動かさない。
    /// </summary>
    public List<CinematicShot> Shots { get; set; } = [];
    /// <summary>
    /// 時間の速さの点を時刻の順に取得または設定する。
    /// </summary>
    public List<CinematicSpeedKey> TimeWarp { get; set; } = [];
    /// <summary>
    /// 台本を進める時間グループを取得または設定する。
    /// </summary>
    public string TimeGroup { get; set; } = TimeGroups.Cinematic;
    /// <summary>
    /// 台本の時刻で始める時間停止を取得または設定する。
    /// </summary>
    public List<CinematicTimeStopCue> TimeStops { get; set; } = [];
    /// <summary>
    /// 決めた時刻に再生する画面効果を取得または設定する。
    /// </summary>
    public List<CinematicScreenCue> ScreenCues { get; set; } = [];
    /// <summary>
    /// 周りを暗くしてプレイヤーだけを浮かび上がらせる区間を取得または設定する。
    /// </summary>
    public List<CinematicSpotlightCue> Spotlights { get; set; } = [];
    /// <summary>
    /// 決めた時刻に切り替えるボスのアニメーションを取得または設定する。
    /// </summary>
    public List<CinematicAnimationCue> DragonAnimations { get; set; } = [];
    /// <summary>
    /// 決めた時刻に切り替えるプレイヤーのアニメーションを取得または設定する。
    /// </summary>
    public List<CinematicAnimationCue> PlayerAnimations { get; set; } = [];
    /// <summary>
    /// 決めた時刻に切り替えるプレイヤーの表情を取得または設定する。
    /// </summary>
    public List<CinematicExpressionCue> PlayerExpressions { get; set; } = [];
    /// <summary>
    /// 決めた時刻に出すエフェクト（Effekseerまたは粒子）を取得または設定する。
    /// </summary>
    public List<CinematicEffectCue> Effects { get; set; } = [];
    /// <summary>
    /// 決めた時刻から撃ち出す妖精の連射を取得または設定する。
    /// </summary>
    public List<CinematicVolleyCue> Volleys { get; set; } = [];
    /// <summary>
    /// 決めた時刻に鳴らす音を取得または設定する。
    /// </summary>
    public List<CinematicSoundCue> Sounds { get; set; } = [];
    /// <summary>
    /// コード側の処理（命中・勝利の開始など）の時刻を取得または設定する。
    /// </summary>
    public List<CinematicMarker> Markers { get; set; } = [];
    /// <summary>
    /// ボスのアニメーションを切り替える時に前のClipと混ぜる秒数を取得または設定する。
    /// </summary>
    public float AnimationCrossfade { get; set; }
    /// <summary>
    /// 繰り返さないClipが次の合図より先に終わった時に移る、繰り返しのClip名を取得または設定する。
    /// 時間の伸び縮み（timeWarp）の間もClipは実時間で進むので、空中の演出で翼を最後の姿勢のまま止めないために使う。空なら移さない。
    /// </summary>
    public string ContinueClip { get; set; } = string.Empty;
    /// <summary>
    /// 時間の伸び縮み（timeWarp）を、ボスとプレイヤーのClipの再生にも掛けるかを取得または設定する。
    /// trueなら演出のスローや全体の速さに体の動きもそろう。falseならClipは実時間で進む。
    /// </summary>
    public bool AnimationsFollowTimeWarp { get; set; }
    /// <summary>
    /// continueClipへ移る時に混ぜる秒数を取得または設定する。終わった姿勢は移る先の始まりに合わせてあるので短くする。
    /// </summary>
    public float ContinueCrossfade { get; set; }
    /// <summary>
    /// 再生の間だけプレイヤーの周りを飛ぶ妖精を隠すかを取得または設定する。プレイヤーに寄る画で妖精がカメラの前を覆う演出に使う。
    /// </summary>
    public bool HidePlayerFairies { get; set; }

    /// <summary>
    /// Pack内PathのJSONを読み、値を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">Packから読むAssetの相対Path</param>
    /// <returns>検証済みの台本</returns>
    public static BossCinematicScript Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "dragonCinematic");
        BossCinematicScript script = DataSerializer.Load<BossCinematicScript>(assets, path);
        script.Validate(path);
        return script;

    }
    /// <summary>
    /// 時刻の並びと各合図の内容を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(Duration, path + ".duration", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(AnimationCrossfade, path + ".animationCrossfade", 0.0f);
        SettingsValidation.Number(ContinueCrossfade, path + ".continueCrossfade", 0.0f);
        ValidateKeys(Dragon, path + ".dragon");
        ValidateKeys(Player, path + ".player");
        float previous = float.NegativeInfinity;
        for (int index = 0; index < Shots.Count; ++index) {

            Shots[index].Validate($"{path}.shots[{index}]");
            SettingsValidation.Require(Shots[index].Start >= previous, $"{path}.shots[{index}].start", "開始時刻の順に並べてください。");
            previous = Shots[index].Start;

        }

        ValidateAll(TimeWarp, path + ".timeWarp");
        SettingsValidation.Text(TimeGroup, path + ".timeGroup");
        ValidateAll(TimeStops, path + ".timeStops");
        previous = 0.0f;
        foreach (CinematicTimeStopCue stop in TimeStops) {

            SettingsValidation.Require(stop.Time > previous && stop.Time < Duration, path + ".timeStops", "停止時刻は演出の範囲内で、早い順に指定してください。");
            SettingsValidation.Require(!stop.ExemptGroups.Contains(TimeGroup, StringComparer.Ordinal), path + ".timeStops", "台本の時間グループを停止対象に含めてください。");
            previous = stop.Time;

        }

        ValidateAll(ScreenCues, path + ".screenCues");
        ValidateAll(Spotlights, path + ".spotlights");
        ValidateAll(DragonAnimations, path + ".dragonAnimations");
        ValidateAll(PlayerAnimations, path + ".playerAnimations");
        ValidateAll(PlayerExpressions, path + ".playerExpressions");
        ValidateAll(Effects, path + ".effects");
        ValidateAll(Volleys, path + ".volleys");
        ValidateAll(Sounds, path + ".sounds");
        SettingsValidation.Require(Sounds.All(cue => cue.Time <= Duration && cue.Stop <= Duration),
            path + ".sounds", "音の開始・終了は台本の長さ以内で指定してください。");
        ValidateAll(Markers, path + ".markers");

    }
    /// <summary>
    /// 指定した名前の合図の時刻を取得する。無ければnull。
    /// </summary>
    /// <param name="name">合図の名前</param>
    /// <returns>合図の時刻</returns>
    internal float? MarkerTime(string name) => Markers.FirstOrDefault(marker => marker.Name == name)?.Time
        ?? TimeStops.FirstOrDefault(stop => stop.StartMarker == name)?.Time;

    /// <summary>
    /// 経路の点を検証し、時刻の順に並んでいることを確かめる。
    /// </summary>
    /// <param name="keys">経路の点</param>
    /// <param name="path">設定元のPath</param>
    private static void ValidateKeys(List<CinematicPathKey> keys, string path) {

        float previous = float.NegativeInfinity;
        for (int index = 0; index < keys.Count; ++index) {

            keys[index].Validate($"{path}[{index}]");
            SettingsValidation.Require(keys[index].Time >= previous, $"{path}[{index}].time", "時刻の順に並べてください。");
            previous = keys[index].Time;

        }

    }
    /// <summary>
    /// 一覧の要素をすべて検証する。
    /// </summary>
    /// <typeparam name="T">要素の型</typeparam>
    /// <param name="items">検証する一覧</param>
    /// <param name="path">設定元のPath</param>
    private static void ValidateAll<T>(List<T> items, string path) where T : IValidatable {

        for (int index = 0; index < items.Count; ++index) {

            items[index].Validate($"{path}[{index}]");

        }

    }

}
