using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// プレイヤーが魔法陣と光の線からワープしてくる登場演出の時間・見た目・カメラを保持する。
/// </summary>
public sealed class WarpIntroSettings : IValidatable {

    /// <summary>
    /// 魔法陣が広がり切るまでの秒数を取得する。
    /// </summary>
    public float CircleSeconds { get; set; } = 1.0f;
    /// <summary>
    /// 演出開始から体を描き出し始めるまでの秒数を取得する。
    /// </summary>
    public float FormDelay { get; set; }
    /// <summary>
    /// 足元から頭まで体を描き出す秒数を取得する。
    /// </summary>
    public float FormSeconds { get; set; }
    /// <summary>
    /// 形になった後、魔法陣と光が消えて操作へ戻るまでの秒数を取得する。
    /// </summary>
    public float SettleSeconds { get; set; }
    /// <summary>
    /// 外側の魔法陣の半径（m）を取得する。
    /// </summary>
    public float OuterCircleRadius { get; set; }
    /// <summary>
    /// 内側の魔法陣の半径（m）を取得する。
    /// </summary>
    public float InnerCircleRadius { get; set; }
    /// <summary>
    /// 魔法陣の回転の速さ（度/秒）を取得する。内側は逆に回る。
    /// </summary>
    public float CircleRotationSpeed { get; set; }
    /// <summary>
    /// 外側の魔法陣のMaterialを取得する。
    /// </summary>
    public string OuterCircleMaterial { get; set; } = string.Empty;
    /// <summary>
    /// 内側の魔法陣のMaterialを取得する。
    /// </summary>
    public string InnerCircleMaterial { get; set; } = string.Empty;
    /// <summary>
    /// 地面から立ち上る光の線のEffectを取得する。
    /// </summary>
    public string PillarEffect { get; set; } = string.Empty;
    /// <summary>
    /// 体を描き出す間に体のまわりを回る螺旋の粒のEffect一覧を取得する。
    /// </summary>
    public string[] SpiralEffects { get; set; } = [];
    /// <summary>
    /// 光の線と螺旋の粒を消す時に立てる、各Effectのフェード状態へ移るフラグ名を取得する。
    /// </summary>
    public string EffectFadeFlag { get; set; } = string.Empty;
    /// <summary>
    /// 体を足元から描き出す見た目の設定を取得する。
    /// </summary>
    public WarpFormingSettings Forming { get; set; } = new();
    /// <summary>
    /// 登場のカメラの設定を取得する。
    /// </summary>
    public WarpIntroCameraSettings Camera { get; set; } = new();

    /// <summary>
    /// 時間と大きさ、参照する素材を検証する。
    /// </summary>
    /// <param name="path">設定ファイル内の位置</param>
    public void Validate(string path) {

        foreach ((float value, string name) in new[] {
            (CircleSeconds, "circleSeconds"), (FormSeconds, "formSeconds"), (SettleSeconds, "settleSeconds"),
            (OuterCircleRadius, "outerCircleRadius"), (InnerCircleRadius, "innerCircleRadius") }) {

            SettingsValidation.Number(value, path + "." + name, 0, float.PositiveInfinity, false);

        }
        SettingsValidation.Number(FormDelay, path + ".formDelay");
        SettingsValidation.Finite(CircleRotationSpeed, path + ".circleRotationSpeed");
        SettingsValidation.Text(OuterCircleMaterial, path + ".outerCircleMaterial");
        SettingsValidation.Text(InnerCircleMaterial, path + ".innerCircleMaterial");
        SettingsValidation.Text(PillarEffect, path + ".pillarEffect");
        SettingsValidation.Require(SpiralEffects is not null && SpiralEffects.All(effect => !string.IsNullOrWhiteSpace(effect)),
            path + ".spiralEffects", "空でないEffectのPathを指定してください。");
        SettingsValidation.Text(EffectFadeFlag, path + ".effectFadeFlag");
        SettingsValidation.Part(Forming, path + ".forming");
        SettingsValidation.Part(Camera, path + ".camera");

    }

}
