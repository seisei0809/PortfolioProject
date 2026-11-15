using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ジャンプの速度、空中移動、重力とAnimationの同期時刻をProfileで調整する。
/// </summary>
public sealed class PlayerJumpSettings : IValidatable {

    /// <summary>
    /// 一段目の上向き初速（m/s）を取得または設定する。
    /// </summary>
    public float JumpVelocity { get; set; }
    /// <summary>
    /// 二段目の上向き初速（m/s）を取得または設定する。
    /// </summary>
    public float DoubleJumpVelocity { get; set; }
    /// <summary>
    /// 空中で移動入力した時の最低の水平速度（m/s）を取得または設定する。走って跳んだ時は踏み切りの速さを保つ。
    /// </summary>
    public float AirMoveSpeed { get; set; }
    /// <summary>
    /// 空中の旋回速度（度/秒）を取得または設定する。
    /// </summary>
    public float AirRotationSpeed { get; set; }
    /// <summary>
    /// 下降中の重力倍率を取得または設定する。
    /// </summary>
    public float FallGravityScale { get; set; }
    /// <summary>
    /// 地面を離れてから地上ジャンプを許す猶予秒数を取得または設定する。
    /// </summary>
    public float CoyoteSeconds { get; set; }
    /// <summary>
    /// 一段目の予備動作から初速を与えるまでの秒数を取得または設定する。
    /// </summary>
    public float TakeoffTime { get; set; }
    /// <summary>
    /// JumpStartの長さを秒で取得または設定する。
    /// </summary>
    public float StartSeconds { get; set; }
    /// <summary>
    /// DoubleJumpの長さを秒で取得または設定する。
    /// </summary>
    public float DoubleSeconds { get; set; }
    /// <summary>
    /// JumpLandの長さを秒で取得または設定する。
    /// </summary>
    public float LandSeconds { get; set; }
    /// <summary>
    /// 白い足場を足元から下へ離す距離（m）を取得または設定する。
    /// </summary>
    public float PlatformDepth { get; set; }
    /// <summary>
    /// 1回のジャンプ（二段ジャンプを含む）ごとに使える空中回避の回数を取得または設定する。0なら空中で回避できない。
    /// </summary>
    public int AirDodgesPerJump { get; set; }
    /// <summary>
    /// ジャンプ開始Clip名を取得または設定する。
    /// </summary>
    public string StartAnimation { get; set; } = string.Empty;
    /// <summary>
    /// 上昇中のLoop Clip名を取得または設定する。
    /// </summary>
    public string AirAnimation { get; set; } = string.Empty;
    /// <summary>
    /// 下降中のLoop Clip名を取得または設定する。
    /// </summary>
    public string FallAnimation { get; set; } = string.Empty;
    /// <summary>
    /// 二段ジャンプClip名を取得または設定する。
    /// </summary>
    public string DoubleAnimation { get; set; } = string.Empty;
    /// <summary>
    /// 着地Clip名を取得または設定する。
    /// </summary>
    public string LandAnimation { get; set; } = string.Empty;
    /// <summary>
    /// 必須項目と有限の数値範囲を検証する。
    /// </summary>
    /// <param name = "path">エラー表示用Profile Path</param>
    public void Validate(string path) {

        // 数値の単独範囲と、踏切がClip内に収まる条件を別々に検証する。
        SettingsValidation.Number(value: JumpVelocity, path: path + ".jumpVelocity", inclusiveMinimum: false);
        SettingsValidation.Number(value: DoubleJumpVelocity, path: path + ".doubleJumpVelocity", inclusiveMinimum: false);
        SettingsValidation.Number(value: AirMoveSpeed, path: path + ".airMoveSpeed", inclusiveMinimum: false);
        SettingsValidation.Number(value: AirRotationSpeed, path: path + ".airRotationSpeed", inclusiveMinimum: false);
        SettingsValidation.Number(value: FallGravityScale, path: path + ".fallGravityScale", inclusiveMinimum: false);
        SettingsValidation.Number(value: CoyoteSeconds, path: path + ".coyoteSeconds");
        SettingsValidation.Number(value: TakeoffTime, path: path + ".takeoffTime");
        SettingsValidation.Number(value: StartSeconds, path: path + ".startSeconds", inclusiveMinimum: false);
        SettingsValidation.Number(value: DoubleSeconds, path: path + ".doubleSeconds", inclusiveMinimum: false);
        SettingsValidation.Number(value: LandSeconds, path: path + ".landSeconds", inclusiveMinimum: false);
        SettingsValidation.Number(value: PlatformDepth, path: path + ".platformDepth");
        SettingsValidation.Require(AirDodgesPerJump >= 0, path + ".airDodgesPerJump", "0以上の整数を指定してください。");
        SettingsValidation.Require(TakeoffTime <= StartSeconds, path + ".takeoffTime", "startSeconds以下を指定してください。");
        SettingsValidation.Text(StartAnimation, path + ".startAnimation");
        SettingsValidation.Text(AirAnimation, path + ".airAnimation");
        SettingsValidation.Text(FallAnimation, path + ".fallAnimation");
        SettingsValidation.Text(DoubleAnimation, path + ".doubleAnimation");
        SettingsValidation.Text(LandAnimation, path + ".landAnimation");

    }

}
