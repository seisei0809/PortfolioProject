using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 中央の床へ隕石を落とし、回廊への退避を促す攻撃の設定。
/// </summary>
public sealed class DragonCalderaSettings {

    /// <summary>
    /// 予告から着弾までの秒数を取得または設定する。
    /// </summary>
    public float WarningSeconds { get; set; } = 7;
    /// <summary>
    /// 隕石が落下して見える秒数を取得または設定する。
    /// </summary>
    public float MeteorSeconds { get; set; }
    /// <summary>
    /// 隕石が現れる床からの高さを取得または設定する。
    /// </summary>
    public float MeteorHeight { get; set; } = 45;
    /// <summary>
    /// 危険地帯の半径を取得または設定する。
    /// </summary>
    public float Radius { get; set; } = 15;
    /// <summary>
    /// 床からダメージを受ける高さを取得または設定する。
    /// </summary>
    public float Height { get; set; }
    /// <summary>
    /// マグマが残る秒数を取得または設定する。0なら明示的に解除するまで残す。
    /// </summary>
    public float LavaSeconds { get; set; } = 20;
    /// <summary>
    /// マグマの命中を調べる間隔を取得または設定する。
    /// </summary>
    public float TickSeconds { get; set; }
    /// <summary>
    /// 着弾で押し出す距離を取得または設定する。0なら通常怯みも発生させない。
    /// </summary>
    public float ImpactKnockback { get; set; }
    /// <summary>
    /// マグマで押し出す距離を取得または設定する。0なら通常怯みも発生させない。
    /// </summary>
    public float LavaKnockback { get; set; }
    /// <summary>
    /// 到着前のカメラの揺れの強さを取得または設定する。
    /// </summary>
    public float WarningShake { get; set; }
    /// <summary>
    /// 着弾時のカメラの揺れの強さを取得または設定する。
    /// </summary>
    public float ImpactShake { get; set; }
    /// <summary>
    /// 予告の間に繰り返す揺れの1回の長さ（秒）を取得または設定する。
    /// </summary>
    public float WarningShakeSeconds { get; set; }
    /// <summary>
    /// 予告の間の揺れを重ねる間隔（秒）を取得または設定する。
    /// </summary>
    public float WarningShakeInterval { get; set; }
    /// <summary>
    /// 着弾の揺れの長さ（秒）を取得または設定する。
    /// </summary>
    public float ImpactShakeSeconds { get; set; }
    /// <summary>
    /// 残留マグマの効果を床から浮かせる高さ（m）。床と同じ高さで面がちらつかないようにするを取得または設定する。
    /// </summary>
    public float LavaSurfaceOffset { get; set; }
    /// <summary>
    /// 飛び去る・溜める・戻るClipへ切り替える補間の秒数を取得または設定する。
    /// </summary>
    public float ClipCrossfade { get; set; }
    /// <summary>
    /// 咆哮で発動した瞬間の揺れの長さ（秒）を取得または設定する。
    /// </summary>
    public float ReleaseShakeSeconds { get; set; }
    /// <summary>
    /// 咆哮で発動した瞬間の揺れの強さを取得または設定する。
    /// </summary>
    public float ReleaseShake { get; set; }
    /// <summary>
    /// 隕石の着弾ダメージの参照キーを取得または設定する。
    /// </summary>
    public string ImpactDamageKey { get; set; } = "calderaImpact";
    /// <summary>
    /// マグマのダメージの参照キーを取得または設定する。
    /// </summary>
    public string LavaDamageKey { get; set; } = "calderaLava";
    /// <summary>
    /// 落下する隕石の効果Pathを取得または設定する。
    /// </summary>
    public string MeteorEffect { get; set; } = "";
    /// <summary>
    /// 着弾の効果Pathを取得または設定する。
    /// </summary>
    public string ImpactEffect { get; set; } = "";
    /// <summary>
    /// 残留するマグマの効果Pathを取得または設定する。
    /// </summary>
    public string LavaEffect { get; set; } = "";
    /// <summary>
    /// 着弾時の音の登録名を取得または設定する。
    /// </summary>
    public string ImpactSound { get; set; } = "dragon_meteor_hit";
    /// <summary>
    /// 隕石の接近中だけ維持する音を取得または設定する。
    /// </summary>
    public string MeteorSound { get; set; } = string.Empty;
    /// <summary>
    /// マグマの寿命中だけ維持する音を取得または設定する。
    /// </summary>
    public string LavaSound { get; set; } = string.Empty;
    /// <summary>
    /// 遠方で溜め始めた時に鳴らす音を取得または設定する。遠くの相手にも届く距離の音を使う。
    /// </summary>
    public string ChargeSound { get; set; } = string.Empty;
    /// <summary>
    /// 離陸してから遠方へ飛び去る秒数を取得または設定する。
    /// </summary>
    public float RetreatSeconds { get; set; }
    /// <summary>
    /// 空中で真上へ浮き上がる秒数を取得または設定する。地上からは離陸Clipの秒数を使う。
    /// </summary>
    public float LiftSeconds { get; set; }
    /// <summary>
    /// 空中で飛び去る前に上げる高さを取得または設定する。地上の上昇は離陸Clipへ任せる。
    /// </summary>
    public float LiftHeight { get; set; }
    /// <summary>
    /// 遠方で力を集める秒数を取得または設定する。
    /// </summary>
    public float ChargeSeconds { get; set; }
    /// <summary>
    /// 咆哮を始めてから隕石を呼ぶまでの秒数を取得または設定する。
    /// </summary>
    public float RoarLeadSeconds { get; set; }
    /// <summary>
    /// 発動後に戦闘範囲へ戻る秒数を取得または設定する。
    /// </summary>
    public float ReturnSeconds { get; set; }
    /// <summary>
    /// 縦に浮かんで溜めるClipを取得または設定する。
    /// </summary>
    public string ChargeClip { get; set; } = "Hover";
    /// <summary>
    /// 発動の咆哮Clipを取得または設定する。
    /// </summary>
    public string AirCastClip { get; set; } = "IntroRoar";
    /// <summary>
    /// 遠方からも見える吸い込みの効果Pathを取得または設定する。
    /// </summary>
    public string ChargeEffect { get; set; } = "";
    /// <summary>
    /// 発動時に広がる衝撃の効果Pathを取得または設定する。
    /// </summary>
    public string ReleaseEffect { get; set; } = "";
    /// <summary>
    /// 設定を読み、時間・範囲・効果とダメージの参照を検証する。
    /// </summary>
    /// <param name="owner">設定を使うドラゴン</param>
    /// <param name="path">設定のPack内Path</param>
    /// <returns>検証済みの設定</returns>
    internal static DragonCalderaSettings Load(DragonBossController owner, string path) {

        DragonCalderaSettings s = DataSerializer.Load<DragonCalderaSettings>(owner.AssetManager, path);
        foreach ((string key, float value) in new[] { ("warningSeconds", s.WarningSeconds), ("meteorSeconds", s.MeteorSeconds),
            ("retreatSeconds", s.RetreatSeconds), ("liftSeconds", s.LiftSeconds),
            ("liftHeight", s.LiftHeight), ("chargeSeconds", s.ChargeSeconds),
            ("roarLeadSeconds", s.RoarLeadSeconds), ("returnSeconds", s.ReturnSeconds), ("meteorHeight", s.MeteorHeight), ("radius", s.Radius), ("height", s.Height), ("tickSeconds", s.TickSeconds) }) {

            SettingsValidation.Number(value, path + "." + key, 0.0f, inclusiveMinimum: false);

        }
        SettingsValidation.Number(s.LavaSeconds, path + ".lavaSeconds", 0.0f);
        SettingsValidation.Number(s.ImpactKnockback, path + ".impactKnockback", 0.0f);
        SettingsValidation.Number(s.LavaKnockback, path + ".lavaKnockback", 0.0f);
        SettingsValidation.Number(s.WarningShake, path + ".warningShake", 0.0f);
        SettingsValidation.Number(s.ImpactShake, path + ".impactShake", 0.0f);
        SettingsValidation.Number(s.WarningShakeSeconds, path + ".warningShakeSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(s.WarningShakeInterval, path + ".warningShakeInterval", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(s.ImpactShakeSeconds, path + ".impactShakeSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(s.LavaSurfaceOffset, path + ".lavaSurfaceOffset", 0.0f);
        SettingsValidation.Number(s.ClipCrossfade, path + ".clipCrossfade", 0.0f);
        SettingsValidation.Number(s.ReleaseShakeSeconds, path + ".releaseShakeSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(s.ReleaseShake, path + ".releaseShake", 0.0f);
        SettingsValidation.Require(s.MeteorSeconds < s.WarningSeconds, path, "落下の秒数は予告の秒数より短くしてください。");
        SettingsValidation.Require(s.Radius <= owner.Lanes.CenterRadius, path + ".radius", "中央の床の半径以下にしてください。");
        SettingsValidation.Require(s.Height < owner.Lanes.Lanes.Min(lane => lane.Top) - owner.Flight.Landing.FloorHeight,
            path + ".height", "一番低い回廊の上面より低くしてください。");
        foreach (string effect in new[] { s.MeteorEffect, s.ImpactEffect, s.LavaEffect, s.ChargeEffect, s.ReleaseEffect }) {

            SettingsValidation.Text(effect, path + ".effects");
            SettingsValidation.Require(effect.EndsWith(".efkefc", StringComparison.Ordinal) && owner.AssetManager.Exists(effect),
                path + ".effects", "存在するEffekseerのPathを指定してください。");

        }
        SettingsValidation.Text(s.ImpactSound, path + ".impactSound");
        SettingsValidation.Text(s.MeteorSound, path + ".meteorSound");
        SettingsValidation.Text(s.LavaSound, path + ".lavaSound");
        SettingsValidation.Text(s.ChargeSound, path + ".chargeSound");
        foreach (string clip in new[] { s.ChargeClip, s.AirCastClip }) {

            SettingsValidation.Text(clip, path + ".presentation");

        }
        _ = owner.ResolveStrikeDamage(s.ImpactDamageKey);
        _ = owner.ResolveStrikeDamage(s.LavaDamageKey);
        return s;

    }

}
