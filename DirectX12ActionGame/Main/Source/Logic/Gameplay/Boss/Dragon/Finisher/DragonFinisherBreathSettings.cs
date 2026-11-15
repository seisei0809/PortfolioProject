namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 最後の妖精の連射に押し戻される、演出専用のブレスの設定。
/// </summary>
public sealed class DragonFinisherBreathSettings {

    /// <summary>
    /// 炎の小片の素材を取得または設定する。
    /// </summary>
    public string Effect { get; set; } = string.Empty;
    /// <summary>
    /// 口の骨名を取得または設定する。
    /// </summary>
    public string MouthBone { get; set; } = string.Empty;
    /// <summary>
    /// 炎を出す間隔を取得または設定する。
    /// </summary>
    public float Interval { get; set; }
    /// <summary>
    /// 炎の進行速度を取得または設定する。
    /// </summary>
    public float Speed { get; set; }
    /// <summary>
    /// 炎の倍率を取得または設定する。
    /// </summary>
    public float Scale { get; set; }
    /// <summary>
    /// 最初のブレスが両者の間のどこまで届くかを取得または設定する。
    /// </summary>
    public float ReachRatio { get; set; }

    /// <summary>
    /// 素材・接点・時間と範囲の設定を検証する。
    /// </summary>
    /// <param name="path">設定元の位置</param>
    public void Validate(string path) {

        SettingsValidation.Text(Effect, path + ".effect");
        SettingsValidation.Text(MouthBone, path + ".mouthBone");
        SettingsValidation.Number(Interval, path + ".interval", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(Speed, path + ".speed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(Scale, path + ".scale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(ReachRatio, path + ".reachRatio", 0.0f, 1.0f);

    }

}
