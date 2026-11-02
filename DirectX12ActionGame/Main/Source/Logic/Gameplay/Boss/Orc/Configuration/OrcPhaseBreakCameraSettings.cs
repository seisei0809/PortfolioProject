using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 膝つき後の決めの一撃の構図（溜め・打ち上げ・命中の揺れと画角の戻し・引き）の位置と画角を持つ。
/// </summary>
public sealed class OrcPhaseBreakCameraSettings : IValidatable {

    /// <summary>
    /// 溜めの構図で、Playerの正面へ置く距離（m）を取得または設定する。
    /// </summary>
    public float CrouchFrontDistance { get; set; }
    /// <summary>
    /// 溜めの構図で、Playerの左横へ置く距離（m）を取得または設定する。負の値は右横。
    /// </summary>
    public float CrouchSideOffset { get; set; }
    /// <summary>
    /// 溜めの構図の高さ（m、Playerの足元から）を取得または設定する。胸より下の低い位置に置く。
    /// </summary>
    public float CrouchEyeHeight { get; set; }
    /// <summary>
    /// 溜めの構図の注視点の高さ（m、Playerの足元から）を取得または設定する。首元を見上げる位置。
    /// </summary>
    public float CrouchLookHeight { get; set; }
    /// <summary>
    /// 溜めの開始時の縦画角（度）を取得または設定する。
    /// </summary>
    public float CrouchFieldOfViewStart { get; set; }
    /// <summary>
    /// 踏み切り直前の縦画角（度）を取得または設定する。
    /// </summary>
    public float CrouchFieldOfViewEnd { get; set; }
    /// <summary>
    /// 溜めの構図の間だけボスの描画と周囲のオーラを消すかを取得または設定する。消すとボスの体の中へ入る構図も映る。
    /// </summary>
    public bool? CrouchHideBoss { get; set; }
    /// <summary>
    /// 打ち上げの構図で、右拳からPlayerの左側へ置く距離（m）を取得または設定する。
    /// </summary>
    public float LaunchDistance { get; set; }
    /// <summary>
    /// 打ち上げの構図で、ボスから離れる側へ下げる距離（m）を取得または設定する。ボスの体を手前に入りにくくする。
    /// </summary>
    public float LaunchBackOffset { get; set; }
    /// <summary>
    /// 打ち上げの構図の高さ（m、右拳の高さから）を取得または設定する。負の値は下から見上げる。
    /// </summary>
    public float LaunchHeightOffset { get; set; }
    /// <summary>
    /// 打ち上げの構図の注視点を、右拳からあごへ寄せる割合（0〜1）を取得または設定する。0は右拳、1はあご。
    /// </summary>
    public float LaunchLookBlend { get; set; }
    /// <summary>
    /// 打ち上げの構図の位置と注視点を目標へ追従させる鋭さを取得または設定する。
    /// </summary>
    public float LaunchFollowSharpness { get; set; }
    /// <summary>
    /// 打ち上げの構図の縦画角（度）を取得または設定する。
    /// </summary>
    public float LaunchFieldOfView { get; set; }
    /// <summary>
    /// 命中の瞬間に一瞬狭める画角（度）を取得または設定する。
    /// </summary>
    public float ImpactFovPunch { get; set; }
    /// <summary>
    /// 画角を狭めて元へ戻すまでの秒数を取得または設定する。
    /// </summary>
    public float ImpactFovPunchSeconds { get; set; }
    /// <summary>
    /// 引きの方向を、Playerからボスへの水平方向を0度として左へ回す角度（度）を取得または設定する。負の値は右へ回す。
    /// </summary>
    public float ReleaseYawDegrees { get; set; }
    /// <summary>
    /// 命中の後、打ち上げの構図を保つ秒数（s）を取得または設定する。
    /// </summary>
    public float ReleaseHoldSeconds { get; set; }
    /// <summary>
    /// 保持の後、打ち上げから引きへ移す秒数（s）を取得または設定する。
    /// </summary>
    public float ReleasePullSeconds { get; set; }
    /// <summary>
    /// 引きの構図で、ボスとPlayerの中間点から水平に離す距離（m）を取得または設定する。
    /// </summary>
    public float PullDistance { get; set; }
    /// <summary>
    /// 引きの構図の高さの差（m、中間点から）を取得または設定する。
    /// </summary>
    public float PullHeightOffset { get; set; }
    /// <summary>
    /// 引きの構図の縦画角（度）を取得または設定する。
    /// </summary>
    public float PullFieldOfView { get; set; }
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(CrouchFrontDistance, $"{path}.crouchFrontDistance", 0.0f, float.PositiveInfinity,
            inclusiveMinimum: false);
        SettingsValidation.Number(CrouchSideOffset, $"{path}.crouchSideOffset", float.NegativeInfinity);
        SettingsValidation.Number(CrouchEyeHeight, $"{path}.crouchEyeHeight", float.NegativeInfinity);
        SettingsValidation.Number(CrouchLookHeight, $"{path}.crouchLookHeight", float.NegativeInfinity);
        SettingsValidation.Number(CrouchFieldOfViewStart, $"{path}.crouchFieldOfViewStart", 0.0f, 180.0f,
            inclusiveMinimum: false, inclusiveMaximum: false);
        SettingsValidation.Number(CrouchFieldOfViewEnd, $"{path}.crouchFieldOfViewEnd", 0.0f, 180.0f,
            inclusiveMinimum: false, inclusiveMaximum: false);
        SettingsValidation.Require(CrouchHideBoss.HasValue, $"{path}.crouchHideBoss", "trueまたはfalseを指定してください。");
        SettingsValidation.Number(LaunchDistance, $"{path}.launchDistance", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(LaunchBackOffset, $"{path}.launchBackOffset", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(LaunchHeightOffset, $"{path}.launchHeightOffset", float.NegativeInfinity);
        SettingsValidation.Number(LaunchLookBlend, $"{path}.launchLookBlend", 0.0f, 1.0f);
        SettingsValidation.Number(LaunchFollowSharpness, $"{path}.launchFollowSharpness", 0.0f, float.PositiveInfinity,
            inclusiveMinimum: false);
        SettingsValidation.Number(LaunchFieldOfView, $"{path}.launchFieldOfView", 0.0f, 180.0f, inclusiveMinimum: false,
            inclusiveMaximum: false);
        SettingsValidation.Number(ImpactFovPunch, $"{path}.impactFovPunch", 0.0f, 180.0f);
        SettingsValidation.Number(ImpactFovPunchSeconds, $"{path}.impactFovPunchSeconds", 0.0f, float.PositiveInfinity,
            inclusiveMinimum: false);
        SettingsValidation.Number(ReleaseYawDegrees, $"{path}.releaseYawDegrees", -180.0f, 180.0f);
        SettingsValidation.Number(ReleaseHoldSeconds, $"{path}.releaseHoldSeconds", 0.0f);
        SettingsValidation.Number(ReleasePullSeconds, $"{path}.releasePullSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(PullDistance, $"{path}.pullDistance", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(PullHeightOffset, $"{path}.pullHeightOffset", float.NegativeInfinity);
        SettingsValidation.Number(PullFieldOfView, $"{path}.pullFieldOfView", 0.0f, 180.0f, inclusiveMinimum: false,
            inclusiveMaximum: false);

    }

}
