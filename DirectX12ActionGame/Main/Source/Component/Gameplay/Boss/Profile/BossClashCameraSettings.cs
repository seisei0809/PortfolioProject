using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいのカメラ。ボスの顔・Playerの顔・接点・全景の構図を時間で切り替え、画面は常に細かく揺れる。入力では動かず、壁の外へは回り込まない。
/// </summary>
public sealed class BossClashCameraSettings : IValidatable {

    /// <summary>
    /// 接点からの基準距離（m）を取得または設定する。
    /// </summary>
    public float Distance { get; set; }
    /// <summary>
    /// Cameraの高さ（接点からの差、m）を取得または設定する。
    /// </summary>
    public float Height { get; set; }
    /// <summary>
    /// 真横から左右へ回り込む角度の振れ幅（度）を取得または設定する。
    /// </summary>
    public float OrbitDegrees { get; set; }
    /// <summary>
    /// 回り込む速さ（ラジアン/秒、振動の角速度）を取得または設定する。
    /// </summary>
    public float OrbitSpeed { get; set; }
    /// <summary>
    /// 基準の縦画角（度）を取得または設定する。
    /// </summary>
    public float FieldOfView { get; set; }
    /// <summary>
    /// Cameraが、Playerの動ける闘技場の端から外へ出てよい距離（m）を取得または設定する。壁より内側の値にして、壁の外や壁の向こうへ回り込まない。
    /// </summary>
    public float WallMargin { get; set; }
    /// <summary>
    /// 常に加える細かい揺れの振幅（m）を取得または設定する。
    /// </summary>
    public float Shake { get; set; }
    /// <summary>
    /// 視点の追従の速さを取得または設定する。大きいほど素早く追う。
    /// </summary>
    public float Sharpness { get; set; }
    /// <summary>
    /// 1つの構図を続ける秒数を取得または設定する。経過すると次の構図へ切り替わる。
    /// </summary>
    public float ShotSeconds { get; set; }
    /// <summary>
    /// 切り替えていく構図の順番を取得または設定する。ClashShotRegistryに登録された名前。
    /// </summary>
    public List<string> Sequence { get; set; } = [];
    /// <summary>
    /// 結果が出た後に使う構図を取得または設定する。
    /// </summary>
    public string ResultShot { get; set; } = string.Empty;
    /// <summary>
    /// 構図ごとの距離・横ずれ・高さ・画角を取得または設定する。orbit以外の構図はここに載せる。
    /// </summary>
    public Dictionary<string, BossClashShotSettings> Shots { get; set; } = [];
    /// <summary>
    /// 実時間の揺れの基準周波数（Hz）を取得または設定する。
    /// </summary>
    public float ShakeFrequency { get; set; }
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(ShakeFrequency, path + ".shakeFrequency", 0, float.PositiveInfinity, inclusiveMinimum: false);

        SettingsValidation.Number(Distance, $"{path}.distance", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(Height, $"{path}.height", float.NegativeInfinity);
        SettingsValidation.Number(OrbitDegrees, $"{path}.orbitDegrees", 0.0f, 90.0f);
        SettingsValidation.Number(OrbitSpeed, $"{path}.orbitSpeed", 0.0f);
        SettingsValidation.Number(FieldOfView, $"{path}.fieldOfView", 20.0f, 100.0f);
        SettingsValidation.Number(WallMargin, $"{path}.wallMargin", 0.0f);
        SettingsValidation.Number(Shake, $"{path}.shake", 0.0f);
        SettingsValidation.Number(Sharpness, $"{path}.sharpness", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(ShotSeconds, $"{path}.shotSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.NotNull(Shots, $"{path}.shots", "shots required");
        foreach ((string name, BossClashShotSettings shot) in Shots) {

            SettingsValidation.Part(shot, $"{path}.shots.{name}");

        }

        SettingsValidation.Require(Sequence is { Count: > 0 }, $"{path}.sequence", "at least one shot required");
        foreach (string name in Sequence.Concat([ResultShot])) {

            ClashShotRegistry.Require(name, Shots, $"{path}.sequence");

        }

    }

}
