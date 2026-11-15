using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンのBreakの設定。空中では同じ床の安全な位置へ墜落し、地上では直接もがく姿勢へ入り、起き上がる。
/// Clip単体とClip間の補間の支持面を分け、中央と回廊の床高へ合わせる。
/// </summary>
public sealed class DragonDownSettings {

    /// <summary>
    /// 空中で被弾した瞬間のClip名を取得または設定する。
    /// </summary>
    public string HitClip { get; set; } = string.Empty;
    /// <summary>
    /// 被弾のClipを見せる秒数を取得または設定する。この後に墜ち始める。
    /// </summary>
    public float HitSeconds { get; set; }
    /// <summary>
    /// 墜ちている間に繰り返すClip名を取得または設定する。
    /// </summary>
    public string FallClip { get; set; } = string.Empty;
    /// <summary>
    /// 墜ちる時の重力（m/秒の2乗）を取得または設定する。高さからかかる秒数を決める。
    /// </summary>
    public float Gravity { get; set; }
    /// <summary>
    /// 墜ちるのにかける秒数の下限を取得または設定する。低い所で撃たれても墜ちる動きが見えるようにする。
    /// </summary>
    public float MinimumFallSeconds { get; set; }
    /// <summary>
    /// 床へ叩きつけられた時のClip名を取得または設定する。
    /// </summary>
    public string CrashClip { get; set; } = string.Empty;
    /// <summary>
    /// 叩きつけのClipを見せる秒数を取得または設定する。この後にもがく。
    /// </summary>
    public float CrashSeconds { get; set; }
    /// <summary>
    /// 倒れてもがいている間に繰り返すClip名を取得または設定する。秒数はProfileのdefense.breakSeconds。
    /// </summary>
    public string DownClip { get; set; } = string.Empty;
    /// <summary>
    /// 起き上がりのClip名を取得または設定する。終わりは地上の立ち姿。
    /// </summary>
    public string RecoverClip { get; set; } = string.Empty;
    /// <summary>
    /// 起き上がりのClipの長さ（秒）を取得または設定する。
    /// </summary>
    public float RecoverSeconds { get; set; }
    /// <summary>
    /// 叩きつけの時のEffekseerのPathを取得または設定する。空なら出さない。
    /// </summary>
    public string CrashEffect { get; set; } = string.Empty;
    /// <summary>
    /// 叩きつけの時の音の識別子を取得または設定する。空なら鳴らさない。
    /// </summary>
    public string CrashSound { get; set; } = string.Empty;
    /// <summary>
    /// 叩きつけの時のカメラの揺れの強さを取得または設定する。
    /// </summary>
    public float CrashShake { get; set; }
    /// <summary>
    /// 中央の床へ寄せる時の、中心からの半径の上限（m）を取得または設定する。
    /// </summary>
    public float CenterRadius { get; set; }

    /// <summary>
    /// 姿勢を切り替える時の高さ補間の秒数を取得または設定する。
    /// </summary>
    public float ContactBlendSeconds { get; set; }
    /// <summary>
    /// Clipごとの変形メッシュの支持面の実測値を取得または設定する。
    /// </summary>
    public Dictionary<string, DragonContactCurve> ContactCurves { get; set; } = [];
    /// <summary>
    /// 前のClipとの補間中に測った支持面を、移行先のClipごとに取得または設定する。
    /// </summary>
    public Dictionary<string, DragonContactCurve> BlendContactCurves { get; set; } = [];

    /// <summary>
    /// Pack内PathのJSONを読み、値を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">Packから読むAssetの相対Path</param>
    /// <returns>検証済みの設定</returns>
    public static DragonDownSettings Load(AssetManager assets, string path) {

        SettingsValidation.Text(path, "DragonBossController.down");
        DragonDownSettings settings = DataSerializer.Load<DragonDownSettings>(assets, path);
        SettingsValidation.Text(settings.HitClip, path + ".hitClip");
        SettingsValidation.Number(settings.HitSeconds, path + ".hitSeconds", 0.0f);
        SettingsValidation.Text(settings.FallClip, path + ".fallClip");
        SettingsValidation.Number(settings.Gravity, path + ".gravity", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.MinimumFallSeconds, path + ".minimumFallSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(settings.CrashClip, path + ".crashClip");
        SettingsValidation.Number(settings.CrashSeconds, path + ".crashSeconds", 0.0f);
        SettingsValidation.Text(settings.DownClip, path + ".downClip");
        SettingsValidation.Text(settings.RecoverClip, path + ".recoverClip");
        SettingsValidation.Number(settings.RecoverSeconds, path + ".recoverSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.NotNull(settings.CrashEffect, path + ".crashEffect", "使わない場合は空文字にしてください。");
        SettingsValidation.NotNull(settings.CrashSound, path + ".crashSound", "使わない場合は空文字にしてください。");
        SettingsValidation.Number(settings.CrashShake, path + ".crashShake", 0.0f);
        SettingsValidation.Number(settings.CenterRadius, path + ".centerRadius", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.ContactBlendSeconds, path + ".contactBlendSeconds", 0.0f);
        SettingsValidation.NotNull(settings.ContactCurves, path + ".contactCurves", "姿勢ごとの接地曲線を指定してください。");
        SettingsValidation.NotNull(settings.BlendContactCurves, path + ".blendContactCurves", "姿勢の補間中の接地曲線を指定してください。");
        foreach (string clip in new[] { settings.DownClip, settings.RecoverClip }) {

            SettingsValidation.Require(settings.ContactCurves.ContainsKey(clip), path + ".contactCurves", $"{clip}の接地曲線を指定してください。");

        }
        foreach ((string clip, DragonContactCurve curve) in settings.ContactCurves) {

            SettingsValidation.NotNull(curve, path + ".contactCurves." + clip, "接地曲線を指定してください。");
            curve.Validate(path + ".contactCurves." + clip);

        }
        foreach (string clip in new[] { settings.DownClip, settings.RecoverClip }) {

            SettingsValidation.Require(settings.BlendContactCurves.TryGetValue(clip, out DragonContactCurve? curve),
                path + ".blendContactCurves", $"{clip}への補間中の接地曲線を指定してください。");
            if (curve is not null) {

                curve.Validate(path + ".blendContactCurves." + clip);
                SettingsValidation.Require((curve.Heights.Count - 1) / curve.SampleRate >= settings.ContactBlendSeconds,
                    path + ".blendContactCurves." + clip, "補間終了までの支持面を指定してください。");

            }

        }
        return settings;

    }

}
