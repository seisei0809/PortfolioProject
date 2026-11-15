using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンの滑空ブレスの設定（空中）。プレイヤーの手前へ回り込みながら口に火を溜め（予兆）、翼を広げたままプレイヤーの上を
/// 一直線に素早く滑空して真下へ炎を吐き、通った後に燃える帯を残す。帯の横へ避ける攻撃。
/// </summary>
public sealed class DragonStrafeBreathSettings {

    /// <summary>
    /// 溜めのClip名を取得または設定する。
    /// </summary>
    public string ChargeClip { get; set; } = string.Empty;
    /// <summary>
    /// 溜めの秒数を取得または設定する。この間に吐き始める位置へ移る。
    /// </summary>
    public float ChargeSeconds { get; set; }
    /// <summary>
    /// 溜めの間に口へ付けるEffekseerのPathを取得または設定する。空なら出さない。
    /// </summary>
    public string ChargeEffect { get; set; } = string.Empty;
    /// <summary>
    /// 口の骨の名前を取得または設定する。
    /// </summary>
    public string MouthBone { get; set; } = string.Empty;
    /// <summary>
    /// 溜めの始めに鳴らす音の識別子を取得または設定する。空なら鳴らさない。
    /// </summary>
    public string ChargeSound { get; set; } = string.Empty;
    /// <summary>
    /// 炎を吐いている区間だけ維持する音を取得または設定する。
    /// </summary>
    public string BreathSound { get; set; } = string.Empty;
    /// <summary>
    /// 吐きながら飛ぶ間のClip名（繰り返し）を取得または設定する。
    /// </summary>
    public string SweepClip { get; set; } = string.Empty;
    /// <summary>
    /// 滑空の速さ（m/秒）を取得または設定する。翼を羽ばたかずに進むので、ホバーや周回より大きく速くする。
    /// </summary>
    public float GlideSpeed { get; set; }
    /// <summary>
    /// 滑空を始める位置の、プレイヤーより手前の水平距離（m）を取得または設定する。
    /// </summary>
    public float LeadDistance { get; set; }
    /// <summary>
    /// 滑空を終える位置の、プレイヤーより先の水平距離（m）を取得または設定する。
    /// </summary>
    public float ExitDistance { get; set; }
    /// <summary>
    /// 炎を吐く区間の長さ（m）を取得または設定する。プレイヤーの真上を中心に前後半分ずつ。
    /// </summary>
    public float FlameLength { get; set; }
    /// <summary>
    /// プレイヤーの真上での、プレイヤーの足元の床からの高さ（m）を取得または設定する。滑空の一番低い所。
    /// </summary>
    public float Height { get; set; }
    /// <summary>
    /// 滑空の始めと終わりで、一番低い所より高い分（m）を取得または設定する。降りながら入って、上がりながら抜ける。
    /// </summary>
    public float Rise { get; set; }
    /// <summary>
    /// 炎の弾を出す間隔（秒）を取得または設定する。
    /// </summary>
    public float FlameInterval { get; set; }
    /// <summary>
    /// 炎の弾を取得または設定する。口から真下前へ撃ち、着いた所に燃える判定（splashDuration）を残す。
    /// </summary>
    public ProjectileTimelineEvent? Flame { get; set; }

    /// <summary>
    /// Pack内PathのJSONを読み、値を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">Packから読むAssetの相対Path</param>
    /// <returns>検証済みの設定</returns>
    public static DragonStrafeBreathSettings Load(AssetManager assets, string path) {

        DragonStrafeBreathSettings settings = DataSerializer.Load<DragonStrafeBreathSettings>(assets, path);
        SettingsValidation.Text(settings.ChargeClip, path + ".chargeClip");
        SettingsValidation.Number(settings.ChargeSeconds, path + ".chargeSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.NotNull(settings.ChargeEffect, path + ".chargeEffect", "使わない場合は空文字にしてください。");
        SettingsValidation.Text(settings.MouthBone, path + ".mouthBone");
        SettingsValidation.NotNull(settings.BreathSound, path + ".breathSound", "使わない場合は空文字にしてください。");
        SettingsValidation.NotNull(settings.ChargeSound, path + ".chargeSound", "使わない場合は空文字にしてください。");
        SettingsValidation.Text(settings.SweepClip, path + ".sweepClip");
        SettingsValidation.Number(settings.GlideSpeed, path + ".glideSpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.LeadDistance, path + ".leadDistance", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.ExitDistance, path + ".exitDistance", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.FlameLength, path + ".flameLength", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.Height, path + ".height", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.Rise, path + ".rise", 0.0f);
        SettingsValidation.Number(settings.FlameInterval, path + ".flameInterval", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Require(settings.Flame is not null, path + ".flame", "炎の弾を指定してください。");
        if (settings.Flame is { } flame) {

            ProjectileEventHandler.Validate(flame, path + ".flame");

        }

        return settings;

    }

}
