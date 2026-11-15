using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンの急降下の溜め・降下・着地と、地上戦へ戻る条件を定義する。
/// </summary>
public sealed class DragonDiveSettings {

    /// <summary>
    /// 上がる間のClip名を取得または設定する。
    /// </summary>
    public string RiseClip { get; set; } = string.Empty;
    /// <summary>
    /// 上がる秒数を取得または設定する。
    /// </summary>
    public float RiseSeconds { get; set; }
    /// <summary>
    /// 上がる高さ（m）を取得または設定する。
    /// </summary>
    public float RiseHeight { get; set; }
    /// <summary>
    /// 止まって構える間のClip名（繰り返し）を取得または設定する。
    /// </summary>
    public string HangClip { get; set; } = string.Empty;
    /// <summary>
    /// 止まって構える秒数を取得または設定する。終わりに降りる先を決める。
    /// </summary>
    public float HangSeconds { get; set; }
    /// <summary>
    /// 構えの間にプレイヤーへ向き直る速さ（度/秒）を取得または設定する。
    /// </summary>
    public float TurnSpeed { get; set; }
    /// <summary>
    /// 構えの始めに鳴らす音の識別子を取得または設定する。空なら鳴らさない。
    /// </summary>
    public string HangSound { get; set; } = string.Empty;
    /// <summary>
    /// 降りている間のClip名（繰り返し）を取得または設定する。
    /// </summary>
    public string DiveClip { get; set; } = string.Empty;
    /// <summary>
    /// 降りる速さ（m/秒）を取得または設定する。
    /// </summary>
    public float DiveSpeed { get; set; }
    /// <summary>
    /// 降りる先を収める、中央の床の中心からの半径（m）を取得または設定する。
    /// </summary>
    public float FloorRadius { get; set; }
    /// <summary>
    /// 降りている間の体の当たりの半径（m）を取得または設定する。
    /// </summary>
    public float HitRadius { get; set; }
    /// <summary>
    /// 床へ叩きつけた時の円の判定の半径（m）を取得または設定する。予告の円も同じ大きさ。
    /// </summary>
    public float ImpactRadius { get; set; }
    /// <summary>
    /// Damage表のキーを取得または設定する。
    /// </summary>
    public string DamageKey { get; set; } = string.Empty;
    /// <summary>
    /// 当たった相手を押す強さを取得または設定する。
    /// </summary>
    public float Knockback { get; set; }
    /// <summary>
    /// 当たった時のヒットストップ（秒）を取得または設定する。
    /// </summary>
    public float HitStop { get; set; }
    /// <summary>
    /// 叩きつけのEffekseerのPathを取得または設定する。空なら出さない。
    /// </summary>
    public string ImpactEffect { get; set; } = string.Empty;
    /// <summary>
    /// 叩きつけの時の音の識別子を取得または設定する。空なら鳴らさない。
    /// </summary>
    public string ImpactSound { get; set; } = string.Empty;
    /// <summary>
    /// 叩きつけの時のカメラの揺れの強さを取得または設定する。
    /// </summary>
    public float ImpactShake { get; set; }
    /// <summary>
    /// 着地の衝撃の判定の高さ（m）を取得または設定する。
    /// </summary>
    public float ImpactHeight { get; set; }
    /// <summary>
    /// 着地の衝撃の判定を残す秒数を取得または設定する。
    /// </summary>
    public float ImpactDuration { get; set; }
    /// <summary>
    /// 降りる距離が短い時も、降下を見せるために使う最短の秒数を取得または設定する。
    /// </summary>
    public float MinimumDropSeconds { get; set; }
    /// <summary>
    /// 床へ着いてからのClip名を取得または設定する。終わりは地上の立ち姿。
    /// </summary>
    public string LandClip { get; set; } = string.Empty;
    /// <summary>
    /// 着地のClipの長さ（秒）を取得または設定する。
    /// </summary>
    public float LandSeconds { get; set; }
    /// <summary>
    /// 降りている間に体へ付けるEffekseerのPathを取得または設定する。空なら出さない。
    /// </summary>
    public string Aura { get; set; } = string.Empty;
    /// <summary>
    /// 体へ付けるEffekseerの拡大率を取得または設定する。
    /// </summary>
    public float AuraScale { get; set; } = 1.0f;

    /// <summary>
    /// Pack内PathのJSONを読み、値を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">Packから読むAssetの相対Path</param>
    /// <returns>検証済みの設定</returns>
    public static DragonDiveSettings Load(AssetManager assets, string path) {

        DragonDiveSettings settings = DataSerializer.Load<DragonDiveSettings>(assets, path);
        SettingsValidation.Text(settings.RiseClip, path + ".riseClip");
        SettingsValidation.Number(settings.RiseSeconds, path + ".riseSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.RiseHeight, path + ".riseHeight", 0.0f);
        SettingsValidation.Text(settings.HangClip, path + ".hangClip");
        SettingsValidation.Number(settings.HangSeconds, path + ".hangSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.TurnSpeed, path + ".turnSpeed", 0.0f);
        SettingsValidation.NotNull(settings.HangSound, path + ".hangSound", "使わない場合は空文字にしてください。");
        SettingsValidation.Text(settings.DiveClip, path + ".diveClip");
        SettingsValidation.Number(settings.DiveSpeed, path + ".diveSpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.FloorRadius, path + ".floorRadius", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.HitRadius, path + ".hitRadius", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.ImpactRadius, path + ".impactRadius", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(settings.DamageKey, path + ".damageKey");
        SettingsValidation.Number(settings.Knockback, path + ".knockback", 0.0f);
        SettingsValidation.Number(settings.HitStop, path + ".hitStop", 0.0f);
        SettingsValidation.NotNull(settings.ImpactEffect, path + ".impactEffect", "使わない場合は空文字にしてください。");
        SettingsValidation.NotNull(settings.ImpactSound, path + ".impactSound", "使わない場合は空文字にしてください。");
        SettingsValidation.Number(settings.ImpactShake, path + ".impactShake", 0.0f);
        SettingsValidation.Number(settings.ImpactHeight, path + ".impactHeight", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.ImpactDuration, path + ".impactDuration", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.MinimumDropSeconds, path + ".minimumDropSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(settings.LandClip, path + ".landClip");
        SettingsValidation.Number(settings.LandSeconds, path + ".landSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.NotNull(settings.Aura, path + ".aura", "使わない場合は空文字にしてください。");
        SettingsValidation.Number(settings.AuraScale, path + ".auraScale", 0.0f, inclusiveMinimum: false);
        return settings;

    }

}
