using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 背後に育てる球の大きさ・位置・成長と発射軌道を保持する。
/// </summary>
public sealed class BossFinishOrbSettings : IValidatable {

    /// <summary>
    /// 成長後の球の半径（m）を取得または設定する。
    /// </summary>
    public float Radius { get; set; }
    /// <summary>
    /// プレイヤーの後方へ離す距離（m）を取得または設定する。
    /// </summary>
    public float BackDistance { get; set; }
    /// <summary>
    /// プレイヤーの足元から球の中心までの高さ（m）を取得または設定する。
    /// </summary>
    public float Height { get; set; }
    /// <summary>
    /// 球を育て切る実秒数を取得または設定する。
    /// </summary>
    public float GrowSeconds { get; set; }
    /// <summary>
    /// 球の正の有限値と、プレイヤーから離れた配置を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        SettingsValidation.Number(Radius, path + ".radius", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(BackDistance, path + ".backDistance", Radius, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(Height, path + ".height", 0, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(GrowSeconds, path + ".growSeconds", 0, float.PositiveInfinity, inclusiveMinimum: false);

    }

}
