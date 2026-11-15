using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスの旋回と歩きの共通設定。
/// </summary>
public sealed class BossMovementSettings : IValidatable {

    /// <summary>
    /// 歩きながらPlayerへ向き直る速さ（度/秒）を取得または設定する。
    /// </summary>
    public float TurnSpeed { get; set; }
    /// <summary>
    /// 攻撃を始める前にPlayerへ素早く向き直る速さ（度/秒）を取得または設定する。
    /// </summary>
    public float AttackTurnSpeed { get; set; }
    /// <summary>
    /// 体の向きが変わる時に、回り始めと止まり際をなめらかにする秒数を取得または設定する。0なら向きを即座に反映する。
    /// </summary>
    public float FacingSmoothSeconds { get; set; }
    /// <summary>
    /// 攻撃の前にPlayerへ近づくのをやめる距離（m）を取得または設定する。
    /// </summary>
    public float StopDistance { get; set; }
    /// <summary>
    /// 歩きの再生速度を移動速度に合わせる基準の移動速度（m/s）を取得または設定する。
    /// </summary>
    public float WalkClipSpeed { get; set; }
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(TurnSpeed, $"{path}.turnSpeed", 0.0f);
        SettingsValidation.Number(AttackTurnSpeed, $"{path}.attackTurnSpeed", 0.0f);
        SettingsValidation.Number(FacingSmoothSeconds, $"{path}.facingSmoothSeconds", 0.0f);
        SettingsValidation.Number(StopDistance, $"{path}.stopDistance", 0.0f);
        SettingsValidation.Number(WalkClipSpeed, $"{path}.walkClipSpeed", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);

    }

}
