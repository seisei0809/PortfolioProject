using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 着地や敵の種類に依存せず、腕を広げてピースする演出のClip・時刻・構図を保持する。
/// </summary>
public sealed class PlayerVictoryTimeline : IValidatable {

    /// <summary>
    /// 上半身の横位置を合わせるボーン名を取得または設定する。高さは各構図の設定を使う。
    /// </summary>
    public string FocusBone { get; set; } = string.Empty;
    /// <summary>
    /// 腕を広げてピースへ入るClipを取得または設定する。
    /// </summary>
    public string RevealClip { get; set; } = string.Empty;
    /// <summary>
    /// 決めた姿勢を保持する繰り返しClipを取得または設定する。
    /// </summary>
    public string LoopClip { get; set; } = string.Empty;
    /// <summary>
    /// 正面への回り込み中に使う待機Clipを取得または設定する。
    /// </summary>
    public string WaitingClip { get; set; } = string.Empty;
    /// <summary>
    /// ピースで切り替える表情を取得または設定する。
    /// </summary>
    public string Expression { get; set; } = string.Empty;
    /// <summary>
    /// ピースのClip内時刻を取得または設定する。
    /// </summary>
    public float PeaceAt { get; set; }
    /// <summary>
    /// 繰り返しPoseへ移るClip内時刻を取得または設定する。
    /// </summary>
    public float RevealSeconds { get; set; }
    /// <summary>
    /// 見せるClipの再生倍率を取得または設定する。
    /// </summary>
    public float RevealSpeed { get; set; }
    /// <summary>
    /// 決めの短いカメラの揺れの秒数を取得または設定する。
    /// </summary>
    public float PunchShakeSeconds { get; set; }
    /// <summary>
    /// 決めのカメラの揺れの振幅を取得または設定する。
    /// </summary>
    public float PunchShakeAmplitude { get; set; }
    /// <summary>
    /// 任意の視点から正面へ回り込む構図を取得または設定する。
    /// </summary>
    public CinematicShotSettings ApproachShot { get; set; } = new();
    /// <summary>
    /// 腕を広げる間の構図を取得または設定する。
    /// </summary>
    public CinematicShotSettings RevealShot { get; set; } = new();
    /// <summary>
    /// ピースの瞬間に寄る構図を取得または設定する。
    /// </summary>
    public CinematicShotSettings PeaceShot { get; set; } = new();
    /// <summary>
    /// Pack内の共通Timelineを読み、時刻と構図を検証する。
    /// </summary>
    /// <param name="assets">Assetの取得先</param>
    /// <param name="path">TimelineのPath</param>
    /// <returns>検証済みの演出設定</returns>
    internal static PlayerVictoryTimeline Load(AssetManager assets, string path) {

        PlayerVictoryTimeline timeline = DataSerializer.Load<PlayerVictoryTimeline>(assets, path);
        timeline.Validate(path);
        return timeline;

    }
    /// <summary>
    /// Clip名、時間順序、撮影設定を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Text(FocusBone, path + ".focusBone");
        SettingsValidation.Text(RevealClip, path + ".revealClip");
        SettingsValidation.Text(LoopClip, path + ".loopClip");
        SettingsValidation.Text(WaitingClip, path + ".waitingClip");
        SettingsValidation.Text(Expression, path + ".expression");
        SettingsValidation.Number(PeaceAt, path + ".peaceAt", 0);
        SettingsValidation.Number(RevealSeconds, path + ".revealSeconds", PeaceAt, inclusiveMinimum: false);
        SettingsValidation.Number(RevealSpeed, path + ".revealSpeed", 0, inclusiveMinimum: false);
        SettingsValidation.Number(PunchShakeSeconds, path + ".punchShakeSeconds", 0, inclusiveMinimum: false);
        SettingsValidation.Number(PunchShakeAmplitude, path + ".punchShakeAmplitude", 0);
        SettingsValidation.Part(ApproachShot, path + ".approachShot");
        SettingsValidation.Part(RevealShot, path + ".revealShot");
        SettingsValidation.Part(PeaceShot, path + ".peaceShot");

    }

}
