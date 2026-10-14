using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;
using static Seisei3DActionGame.Gameplay.SettingsValidation;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避を成功させた時の演出と時間の流れ。
/// </summary>
public sealed class PlayerJustDodgeSettings : IValidatable {

    /// <summary>
    /// ウィッチタイムと画面演出の両方が有効な間だけ作る固定残像の設定を取得または設定する。
    /// </summary>
    public PlayerAfterimageSettings Afterimage { get; set; } = new();
    /// <summary>
    /// 色を残すActorの選別設定を取得または設定する。
    /// </summary>
    public FocusSettings Focus { get; set; } = new();
    /// <summary>
    /// 時間停止の床の波紋の設定を取得または設定する。
    /// </summary>
    public TimeStopStageSettings Stage { get; set; } = new();
    /// <summary>
    /// ジャスト回避の動き（攻撃者へ向いて後ろへ跳ぶ）のTimelineのPack内Pathを取得または設定する。
    /// </summary>
    public string Timeline { get; set; } = string.Empty;
    /// <summary>
    /// 再生する画面演出のPack内Pathを取得または設定する。空なら出さない。
    /// </summary>
    public string ScreenEffect { get; set; } = string.Empty;
    /// <summary>
    /// 「JUST DODGE」の表示を続ける秒数を取得または設定する。
    /// </summary>
    public float DisplaySeconds { get; set; } = 0.8f;
    /// <summary>
    /// 周りの時間を遅くする設定を取得または設定する。
    /// </summary>
    public PlayerWitchTimeSettings WitchTime { get; set; } = new();

    /// <summary>
    /// この設定の必須値と範囲を検証する。
    /// </summary>
    /// <param name = "path">設定のPath</param>
    public void Validate(string path) {

        Text(Timeline, path + ".timeline");
        Require(ScreenEffect is not null, path + ".screenEffect", "text required");
        Number(value: DisplaySeconds, path: path + ".displaySeconds");
        Part(WitchTime, path + ".witchTime");
        Part(Afterimage, path + ".afterimage");
        Part(Focus, path + ".focus");
        Part(Stage, path + ".stage");

    }

}
