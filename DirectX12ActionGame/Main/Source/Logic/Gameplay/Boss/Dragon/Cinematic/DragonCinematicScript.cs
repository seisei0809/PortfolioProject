using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Actorの経路と演出の合図を時刻順に持つ台本。区切り・QTE・撃破の各演出が読み込む。
/// </summary>
public sealed class DragonCinematicScript : IValidatable {

    /// <summary>
    /// 演出全体の秒数を取得または設定する。
    /// </summary>
    public float Duration { get; set; }
    /// <summary>
    /// ドラゴンの経路の点を時刻の順に取得または設定する。空ならドラゴンを動かさない。
    /// </summary>
    public List<DragonFlightKey> Dragon { get; set; } = [];
    /// <summary>
    /// プレイヤーの足元の経路の点を時刻の順に取得または設定する。空ならプレイヤーを動かさない。
    /// </summary>
    public List<DragonFlightKey> Player { get; set; } = [];
    /// <summary>
    /// カメラのショットを時刻の順に取得または設定する。空ならカメラを動かさない。
    /// </summary>
    public List<CinematicShot> Shots { get; set; } = [];
    /// <summary>
    /// 時間の速さの点を時刻の順に取得または設定する。
    /// </summary>
    public List<CinematicSpeedKey> TimeWarp { get; set; } = [];
    /// <summary>
    /// 決めた時刻に再生する画面効果を取得または設定する。
    /// </summary>
    public List<CinematicScreenCue> ScreenCues { get; set; } = [];
    /// <summary>
    /// 決めた時刻に切り替えるドラゴンのアニメーションを取得または設定する。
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
    /// 決めた時刻に鳴らす音を取得または設定する。
    /// </summary>
    public List<CinematicSoundCue> Sounds { get; set; } = [];
    /// <summary>
    /// コード側の処理（命中・勝利の開始など）の時刻を取得または設定する。
    /// </summary>
    public List<CinematicMarker> Markers { get; set; } = [];
    /// <summary>
    /// ドラゴンのアニメーションを切り替える時に前のClipと混ぜる秒数を取得または設定する。
    /// </summary>
    public float AnimationCrossfade { get; set; }
    /// <summary>
    /// 繰り返さないClipが次の合図より先に終わった時に移る、繰り返しのClip名を取得または設定する。
    /// 時間の伸び縮み（timeWarp）の間もClipは実時間で進むので、空中の演出で翼を最後の姿勢のまま止めないために使う。空なら移さない。
    /// </summary>
    public string ContinueClip { get; set; } = string.Empty;
    /// <summary>
    /// continueClipへ移る時に混ぜる秒数を取得または設定する。終わった姿勢は移る先の始まりに合わせてあるので短くする。
    /// </summary>
    public float ContinueCrossfade { get; set; }

    /// <summary>
    /// Pack内PathのJSONを読み、値を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">Packから読むAssetの相対Path</param>
    /// <returns>検証済みの台本</returns>
    public static DragonCinematicScript Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "dragonCinematic");
        DragonCinematicScript script = DataSerializer.Load<DragonCinematicScript>(assets, path);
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
        ValidateAll(ScreenCues, path + ".screenCues");
        ValidateAll(DragonAnimations, path + ".dragonAnimations");
        ValidateAll(PlayerAnimations, path + ".playerAnimations");
        ValidateAll(PlayerExpressions, path + ".playerExpressions");
        ValidateAll(Effects, path + ".effects");
        ValidateAll(Sounds, path + ".sounds");
        ValidateAll(Markers, path + ".markers");

    }
    /// <summary>
    /// 指定した名前の合図の時刻を取得する。無ければnull。
    /// </summary>
    /// <param name="name">合図の名前</param>
    /// <returns>合図の時刻</returns>
    internal float? MarkerTime(string name) => Markers.FirstOrDefault(marker => marker.Name == name)?.Time;

    /// <summary>
    /// 経路の点を検証し、時刻の順に並んでいることを確かめる。
    /// </summary>
    /// <param name="keys">経路の点</param>
    /// <param name="path">設定元のPath</param>
    private static void ValidateKeys(List<DragonFlightKey> keys, string path) {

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
