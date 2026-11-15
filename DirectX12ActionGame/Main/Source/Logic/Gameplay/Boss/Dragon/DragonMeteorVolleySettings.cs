using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 小さな噴火（隕石を数発落とす攻撃）の設定。溜めと噴き上げはTimeline（攻撃設定のtimeline）が受け持ち、
/// 噴き上げの時刻に噴き上げのClipへ切り替えて、少し後から隕石の雨を始める。
/// </summary>
public sealed class DragonMeteorVolleySettings : IValidatable {

    /// <summary>
    /// 噴き上げのClipへ切り替える、攻撃の開始からの秒数を取得または設定する。
    /// </summary>
    public float ReleaseTime { get; set; }
    /// <summary>
    /// 噴き上げのClip名を取得または設定する。
    /// </summary>
    public string ReleaseClip { get; set; } = string.Empty;
    /// <summary>
    /// 噴き上げのClipが終わる少し前に切り替える、繰り返しのClip名を取得または設定する。噴き上げの最後の姿勢で止まったまま隕石を待たないために使う。
    /// </summary>
    public string AfterClip { get; set; } = string.Empty;
    /// <summary>
    /// afterClipへ切り替える、攻撃の開始からの秒数を取得または設定する。噴き上げのClipが終わる前（補間の秒数より前）に置く。
    /// </summary>
    public float AfterTime { get; set; }
    /// <summary>
    /// 噴き上げから隕石が降り始めるまでの秒数を取得または設定する。
    /// </summary>
    public float MeteorDelay { get; set; }
    /// <summary>
    /// 隕石の雨の設定のPathを取得または設定する。
    /// </summary>
    public string Meteors { get; set; } = string.Empty;
    /// <summary>
    /// 隕石が全部落ちた後、攻撃を終えるまで待つ秒数を取得または設定する。
    /// </summary>
    public float TailSeconds { get; set; }

    /// <summary>
    /// Pack内PathのJSONを読み、値を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">Packから読むAssetの相対Path</param>
    /// <returns>検証済みの設定</returns>
    public static DragonMeteorVolleySettings Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "dragonMeteorVolley.settings");
        DragonMeteorVolleySettings settings = DataSerializer.Load<DragonMeteorVolleySettings>(assets, path);
        settings.Validate(path);
        return settings;

    }
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(ReleaseTime, path + ".releaseTime", 0.0f);
        SettingsValidation.Text(ReleaseClip, path + ".releaseClip");
        SettingsValidation.Text(AfterClip, path + ".afterClip");
        SettingsValidation.Number(AfterTime, path + ".afterTime", ReleaseTime, inclusiveMinimum: false);
        SettingsValidation.Number(MeteorDelay, path + ".meteorDelay", 0.0f);
        SettingsValidation.Text(Meteors, path + ".meteors");
        SettingsValidation.Number(TailSeconds, path + ".tailSeconds", 0.0f);

    }

}
