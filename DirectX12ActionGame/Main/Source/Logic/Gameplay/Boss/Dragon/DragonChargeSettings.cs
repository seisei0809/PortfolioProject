using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴンの突進の設定（地上）。頭を下げて前足で床をかく予兆の後、決めた向きへ走り、走り抜けた先で前足がもつれて転び、滑って倒れてから起き上がる。
/// 転んで倒れている間が大きな反撃の機会。中央の床の縁を越えそうになったら、そこで転ぶ（床の外へは出ない）。
/// </summary>
public sealed class DragonChargeSettings {

    /// <summary>
    /// 予兆のClip名を取得または設定する。
    /// </summary>
    public string StartClip { get; set; } = string.Empty;
    /// <summary>
    /// 溜めのClipに掛ける再生倍率を取得または設定する。
    /// </summary>
    public float StartAnimationSpeed { get; set; } = 1.0f;
    /// <summary>
    /// 予兆の長さ（秒）を取得または設定する。進路の予告を終えたら走り始める。
    /// </summary>
    public float StartSeconds { get; set; }
    /// <summary>
    /// 溜め開始から進路を固定するまでの秒数を取得または設定する。
    /// </summary>
    public float DirectionLockAt { get; set; }
    /// <summary>
    /// 発進直前に固定進路を予告する秒数を取得または設定する。
    /// </summary>
    public float TelegraphSeconds { get; set; }
    /// <summary>
    /// 走りのClip名（繰り返し）を取得または設定する。
    /// </summary>
    public string RunClip { get; set; } = string.Empty;
    /// <summary>
    /// 走りのClipに掛ける再生倍率を取得または設定する。
    /// </summary>
    public float RunAnimationSpeed { get; set; } = 1.0f;
    /// <summary>
    /// 走る速さ（m/秒）を取得または設定する。走りのClipの足の動きと合わせる。
    /// </summary>
    public float Speed { get; set; }
    /// <summary>
    /// 走り出してから最高速に達するまでの秒数を取得または設定する。0なら最初から最高速で走る。
    /// </summary>
    public float AccelerationSeconds { get; set; }
    /// <summary>
    /// 向きを決めた時のプレイヤーの位置を越えて、さらに走る距離（m）を取得または設定する。
    /// </summary>
    public float Overshoot { get; set; }
    /// <summary>
    /// 走る秒数の上限を取得または設定する。
    /// </summary>
    public float MaximumRunSeconds { get; set; }
    /// <summary>
    /// 転ぶClip名を取得または設定する。
    /// </summary>
    public string TripClip { get; set; } = string.Empty;
    /// <summary>
    /// 転倒のClipに掛ける再生倍率を取得または設定する。
    /// </summary>
    public float TripAnimationSpeed { get; set; } = 1.0f;
    /// <summary>
    /// 転んで倒れている長さ（秒）を取得または設定する。転ぶClipの長さ以上にすると最後の姿勢のまま待つ。
    /// </summary>
    public float TripSeconds { get; set; }
    /// <summary>
    /// 転んだ後に滑る距離（m）を取得または設定する。
    /// </summary>
    public float SlideDistance { get; set; }
    /// <summary>
    /// 滑る秒数を取得または設定する。
    /// </summary>
    public float SlideSeconds { get; set; }
    /// <summary>
    /// 起き上がりのClip名を取得または設定する。
    /// </summary>
    public string RecoverClip { get; set; } = string.Empty;
    /// <summary>
    /// 起き上がりのClipに掛ける再生倍率を取得または設定する。
    /// </summary>
    public float RecoverAnimationSpeed { get; set; } = 1.0f;
    /// <summary>
    /// 起き上がりの長さ（秒）を取得または設定する。
    /// </summary>
    public float RecoverSeconds { get; set; }
    /// <summary>
    /// 走っている間の当たりの半径（m、頭と胸の点から）を取得または設定する。
    /// </summary>
    public float HitRadius { get; set; }
    /// <summary>
    /// 当たりの点の、ボスの足元から前への距離（m）を取得または設定する。
    /// </summary>
    public float HitForward { get; set; }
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
    /// 予兆の始めに鳴らす音の識別子を取得または設定する。空なら鳴らさない。
    /// </summary>
    public string StartSound { get; set; } = string.Empty;
    /// <summary>
    /// 転んだ時のEffekseerのPathを取得または設定する。空なら出さない。
    /// </summary>
    public string TripEffect { get; set; } = string.Empty;
    /// <summary>
    /// 転んだ時の音の識別子を取得または設定する。空なら鳴らさない。
    /// </summary>
    public string TripSound { get; set; } = string.Empty;
    /// <summary>
    /// 転んだ時のカメラの揺れの強さを取得または設定する。
    /// </summary>
    public float TripShake { get; set; }
    /// <summary>
    /// 転倒の揺れの長さ（秒）を取得または設定する。
    /// </summary>
    public float TripShakeSeconds { get; set; }
    /// <summary>
    /// 転倒の土煙を足元から前へずらす距離（m）。倒れ込んだ胸の下に出すを取得または設定する。
    /// </summary>
    public float TripEffectForward { get; set; }

    /// <summary>
    /// Pack内PathのJSONを読み、値を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="path">Packから読むAssetの相対Path</param>
    /// <returns>検証済みの設定</returns>
    public static DragonChargeSettings Load(AssetManager assets, string path) {

        DragonChargeSettings settings = DataSerializer.Load<DragonChargeSettings>(assets, path);
        SettingsValidation.Text(settings.StartClip, path + ".startClip");
        SettingsValidation.Number(settings.StartAnimationSpeed, path + ".startAnimationSpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.StartSeconds, path + ".startSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.DirectionLockAt, path + ".directionLockAt", 0.0f, settings.StartSeconds, inclusiveMaximum: false);
        SettingsValidation.Number(settings.TelegraphSeconds, path + ".telegraphSeconds", 0.0f,
            settings.StartSeconds - settings.DirectionLockAt, inclusiveMinimum: false);
        SettingsValidation.Text(settings.RunClip, path + ".runClip");
        SettingsValidation.Number(settings.RunAnimationSpeed, path + ".runAnimationSpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.Speed, path + ".speed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.AccelerationSeconds, path + ".accelerationSeconds", 0.0f, settings.MaximumRunSeconds);
        SettingsValidation.Number(settings.Overshoot, path + ".overshoot", 0.0f);
        SettingsValidation.Number(settings.MaximumRunSeconds, path + ".maximumRunSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Text(settings.TripClip, path + ".tripClip");
        SettingsValidation.Number(settings.TripAnimationSpeed, path + ".tripAnimationSpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.TripSeconds, path + ".tripSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.SlideDistance, path + ".slideDistance", 0.0f);
        SettingsValidation.Number(settings.SlideSeconds, path + ".slideSeconds", 0.0f, settings.TripSeconds, inclusiveMinimum: false);
        SettingsValidation.Text(settings.RecoverClip, path + ".recoverClip");
        SettingsValidation.Number(settings.RecoverAnimationSpeed, path + ".recoverAnimationSpeed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.RecoverSeconds, path + ".recoverSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(settings.HitRadius, path + ".hitRadius", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Finite(settings.HitForward, path + ".hitForward");
        SettingsValidation.Text(settings.DamageKey, path + ".damageKey");
        SettingsValidation.Number(settings.Knockback, path + ".knockback", 0.0f);
        SettingsValidation.Number(settings.HitStop, path + ".hitStop", 0.0f);
        SettingsValidation.NotNull(settings.StartSound, path + ".startSound", "使わない場合は空文字にしてください。");
        SettingsValidation.NotNull(settings.TripEffect, path + ".tripEffect", "使わない場合は空文字にしてください。");
        SettingsValidation.NotNull(settings.TripSound, path + ".tripSound", "使わない場合は空文字にしてください。");
        SettingsValidation.Number(settings.TripShake, path + ".tripShake", 0.0f);
        SettingsValidation.Number(settings.TripShakeSeconds, path + ".tripShakeSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Finite(settings.TripEffectForward, path + ".tripEffectForward");
        return settings;

    }

}
