using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャスト回避の同時反撃で使う飛行と配置を検証する。
/// </summary>
public sealed class FunnelCounterSettings : IValidatable {

    /// <summary>
    /// 同時に発射する数を取得または設定する。
    /// </summary>
    public int Count { get; set; }
    /// <summary>
    /// 到着までの秒数を取得または設定する。
    /// </summary>
    public float FlightSeconds { get; set; }
    /// <summary>
    /// 最初の制御点を発射位置から後ろへ離す距離を取得または設定する。
    /// </summary>
    public float RearArcDistance { get; set; }
    /// <summary>
    /// 最初の制御点の上昇量をArcUpに対する割合で取得または設定する。
    /// </summary>
    public float RearArcHeightRatio { get; set; }
    /// <summary>
    /// 全弾の到着時に一度だけ出す命中演出を取得または設定する。
    /// </summary>
    public string HitEffect { get; set; } = string.Empty;
    /// <summary>
    /// プレイヤー後方への配置距離を取得または設定する。
    /// </summary>
    public float BackDistance { get; set; }
    /// <summary>
    /// 前方の制御点を始点と終点の間へ置く割合を取得または設定する。
    /// </summary>
    public float ForwardControlRatio { get; set; }
    /// <summary>
    /// 足元からの発射高さを取得または設定する。
    /// </summary>
    public float StartHeight { get; set; }
    /// <summary>
    /// 制御点を左右へ広げる距離を取得または設定する。
    /// </summary>
    public float ArcSide { get; set; }
    /// <summary>
    /// 制御点を上へ持ち上げる距離を取得または設定する。
    /// </summary>
    public float ArcUp { get; set; }
    /// <summary>
    /// 攻撃対象に届く最大水平距離を取得または設定する。
    /// </summary>
    public float Range { get; set; }

    /// <summary>
    /// 必須の有限値と同時発射数を検証する。
    /// </summary>
    /// <param name="path">設定のJSON Path</param>
    public void Validate(string path) {

        SettingsValidation.Require(Count >= 2, path + ".count", "at least two projectiles required");
        SettingsValidation.Number(FlightSeconds, path + ".flightSeconds", inclusiveMinimum: false);
        SettingsValidation.Number(RearArcDistance, path + ".rearArcDistance", inclusiveMinimum: false);
        SettingsValidation.Number(RearArcHeightRatio, path + ".rearArcHeightRatio", maximum: 1, inclusiveMinimum: false);
        SettingsValidation.Text(HitEffect, path + ".hitEffect");
        SettingsValidation.Number(BackDistance, path + ".backDistance", inclusiveMinimum: false);
        SettingsValidation.Number(ForwardControlRatio, path + ".forwardControlRatio", maximum: 1, inclusiveMinimum: false, inclusiveMaximum: false);
        SettingsValidation.Number(StartHeight, path + ".startHeight");
        SettingsValidation.Number(ArcSide, path + ".arcSide", inclusiveMinimum: false);
        SettingsValidation.Number(ArcUp, path + ".arcUp", inclusiveMinimum: false);
        SettingsValidation.Number(Range, path + ".range", inclusiveMinimum: false);

    }

}
