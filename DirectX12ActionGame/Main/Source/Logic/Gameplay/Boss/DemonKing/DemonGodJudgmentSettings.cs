using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 第2形態のピンチの場面の設定。戦闘のまま光を取り込んで溜め、この段階のHPを回復しきった後に、プレイヤーの覚醒の演出へ入る。
/// </summary>
public sealed class DemonGodJudgmentSettings : IValidatable {

    /// <summary>
    /// 溜め始めに一度だけ再生するClipを取得または設定する（胸を押さえて光を取り込み始める）。
    /// </summary>
    public string ChargeClip { get; set; } = string.Empty;
    /// <summary>
    /// 溜め続ける間に繰り返すClipを取得または設定する。
    /// </summary>
    public string ChargeLoopClip { get; set; } = string.Empty;
    /// <summary>
    /// 溜め始めのClipから繰り返しのClipへ切り替える秒数を取得または設定する。
    /// </summary>
    public float ChargeClipSeconds { get; set; }
    /// <summary>
    /// 溜め続ける秒数を取得または設定する。この間にHPをこの段階の上限まで戻し、終わったら覚醒の演出へ入る。
    /// </summary>
    public float ChargeSeconds { get; set; }
    /// <summary>
    /// 溜めの間に浮き上がる高さ（m）を取得または設定する。
    /// </summary>
    public float ChargeRise { get; set; }
    /// <summary>
    /// 光球を出す位置の、ボスの足元からの高さを取得または設定する。
    /// </summary>
    public float OrbHeight { get; set; } = 15.0f;
    /// <summary>
    /// 溜めの間、体を包む光の取り込みのエフェクトのPathを取得または設定する。
    /// </summary>
    public string ChargeEffect { get; set; } = string.Empty;
    /// <summary>
    /// 溜めの間、頭上に掲げる光球のエフェクトのPathを取得または設定する。
    /// </summary>
    public string OrbEffect { get; set; } = string.Empty;
    /// <summary>
    /// 覚醒操作を待つ間の持続音を取得または設定する。
    /// </summary>
    public string ChargeSound { get; set; } = string.Empty;
    /// <summary>
    /// 体力を回復している間の音を取得または設定する。
    /// </summary>
    public string HealSound { get; set; } = string.Empty;
    /// <summary>
    /// プレイヤーが覚醒して、溜めが弾かれる台本のPathを取得または設定する。
    /// </summary>
    public string Awaken { get; set; } = string.Empty;
    /// <summary>
    /// 覚醒の台本で、プレイヤーの覚醒（ダメージ増加とオーラ）を始める合図の名前を取得または設定する。
    /// </summary>
    public string AwakenMarker { get; set; } = "awaken";
    /// <summary>
    /// 覚醒の台本を止めて光の刃の案内を出す合図の名前を取得または設定する。
    /// </summary>
    public string BladePromptMarker { get; set; } = "bladePrompt";
    /// <summary>
    /// 溜めが斬り裂かれて光を消す合図の名前を取得または設定する。
    /// </summary>
    public string CancelMarker { get; set; } = "cancel";
    /// <summary>
    /// 溜め始めてから覚醒の操作を待つ秒数を取得または設定する。過ぎると光球を投げ下ろす。
    /// </summary>
    public float LimitSeconds { get; set; } = 8.0f;
    /// <summary>
    /// 光球を投げ下ろす台本のPathを取得または設定する。
    /// </summary>
    public string Release { get; set; } = string.Empty;
    /// <summary>
    /// 投げ下ろした光球が地面へ着弾する合図の名前を取得または設定する。この瞬間にプレイヤーが倒れる。
    /// </summary>
    public string ImpactMarker { get; set; } = "impact";
    /// <summary>
    /// 光球で倒れた時のDiedまでの画面の移り変わり（白くなってから暗くなる、戦闘は止める）を取得または設定する。
    /// </summary>
    public DeathPresentation Death { get; set; } = new();

    /// <summary>
    /// JSONを読み、値を検証して返す。
    /// </summary>
    /// <param name="assets">Assetの取得口</param>
    /// <param name="path">設定のPath</param>
    /// <returns>読み込んだ設定</returns>
    public static DemonGodJudgmentSettings Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "DemonGodJudgment.settings");
        DemonGodJudgmentSettings settings = DataSerializer.Load<DemonGodJudgmentSettings>(assets, path);
        settings.Validate(path);
        return settings;

    }
    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="path">エラーに出す設定の場所</param>
    public void Validate(string path) {

        SettingsValidation.Text(ChargeClip, path + ".chargeClip");
        SettingsValidation.Text(ChargeLoopClip, path + ".chargeLoopClip");
        SettingsValidation.Number(ChargeClipSeconds, path + ".chargeClipSeconds", 0.0f);
        SettingsValidation.Number(ChargeSeconds, path + ".chargeSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(ChargeRise, path + ".chargeRise", 0.0f);
        SettingsValidation.Number(OrbHeight, path + ".orbHeight", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(ChargeEffect, path + ".chargeEffect");
        SettingsValidation.Text(OrbEffect, path + ".orbEffect");
        SettingsValidation.Require(ChargeSound is not null && (ChargeSound.Length == 0 || !string.IsNullOrWhiteSpace(ChargeSound)),
            path + ".chargeSound", "空にするか、音の識別子を指定してください。");
        SettingsValidation.NotNull(HealSound, path + ".healSound", "効果音の識別子を指定してください。");
        SettingsValidation.Text(Awaken, path + ".awaken");
        SettingsValidation.Text(AwakenMarker, path + ".awakenMarker");
        SettingsValidation.Text(BladePromptMarker, path + ".bladePromptMarker");
        SettingsValidation.Text(CancelMarker, path + ".cancelMarker");
        SettingsValidation.Number(LimitSeconds, path + ".limitSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Text(Release, path + ".release");
        SettingsValidation.Text(ImpactMarker, path + ".impactMarker");
        Death.Validate(path + ".death");

    }

}
