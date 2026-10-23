using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// フィニッシュの再生Clipを保持する。
/// </summary>
public sealed class BossFinishClips : IValidatable {

    /// <summary>
    /// 背後への到着時に構える既存Clipを取得または設定する。
    /// </summary>
    public string Arrival { get; set; } = string.Empty;
    /// <summary>
    /// 到着の構えとして取り出すClip内の秒数を取得または設定する。
    /// </summary>
    public float ArrivalTime { get; set; }
    /// <summary>
    /// 跳躍を取得または設定する。
    /// </summary>
    public string Jump { get; set; } = string.Empty;
    /// <summary>
    /// 接地した踏み切りに使う既存Clipを取得または設定する。
    /// </summary>
    public string Takeoff { get; set; } = string.Empty;
    /// <summary>
    /// 空中の構えを取得または設定する。
    /// </summary>
    public string Charge { get; set; } = string.Empty;
    /// <summary>
    /// 掌打を取得または設定する。
    /// </summary>
    public string Release { get; set; } = string.Empty;
    /// <summary>
    /// 着地を取得または設定する。
    /// </summary>
    public string Land { get; set; } = string.Empty;
    /// <summary>
    /// 最後の一撃の後に片膝をついて着地する、繰り返さないClipを取得または設定する。
    /// </summary>
    public string HeroLand { get; set; } = string.Empty;
    /// <summary>
    /// 着地の後に真剣な顔で一度だけ見せる、繰り返さないClipを取得または設定する。
    /// </summary>
    public string Reveal { get; set; } = string.Empty;
    /// <summary>
    /// 立ち上がった後に保持する勝利の決めPoseの繰り返しClipを取得または設定する。
    /// </summary>
    public string Victory { get; set; } = string.Empty;
    /// <summary>
    /// 立ち上がりの後、カメラの正面への移動が終わるまで繰り返す待機Clipを取得または設定する。
    /// </summary>
    public string Settle { get; set; } = string.Empty;
    /// <summary>
    /// 必須値を検証する。
    /// </summary>
    /// <param name="path">設定元</param>
    public void Validate(string path) {

        SettingsValidation.Text(Arrival, path + ".arrival");
        SettingsValidation.Number(ArrivalTime, path + ".arrivalTime", 0);
        SettingsValidation.Text(Jump, path + ".jump");
        SettingsValidation.Text(Takeoff, path + ".takeoff");
        SettingsValidation.Text(Charge, path + ".charge");
        SettingsValidation.Text(Release, path + ".release");
        SettingsValidation.Text(Land, path + ".land");
        SettingsValidation.Text(HeroLand, path + ".heroLand");
        SettingsValidation.Text(Reveal, path + ".reveal");
        SettingsValidation.Text(Victory, path + ".victory");
        SettingsValidation.Text(Settle, path + ".settle");

    }

}

