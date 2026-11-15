using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 攻撃以外の動作（咆哮、怯み、Break、せめぎあい、死亡）のTimelineの Pack内Path。
/// </summary>
public sealed class BossTimelineSettings : IValidatable {

    /// <summary>
    /// 咆哮のTimelineを取得または設定する。登場とせめぎあいの開始で使う。
    /// </summary>
    public string Roar { get; set; } = string.Empty;
    /// <summary>
    /// 小さな怯みのTimelineを取得または設定する。
    /// </summary>
    public string HitReact { get; set; } = string.Empty;
    /// <summary>
    /// Breakで崩れるTimelineを取得または設定する。
    /// </summary>
    public string BreakDown { get; set; } = string.Empty;
    /// <summary>
    /// 立ち上がるTimelineを取得または設定する。
    /// </summary>
    public string GetUp { get; set; } = string.Empty;
    /// <summary>
    /// せめぎあいを始めるTimelineを取得または設定する。
    /// </summary>
    public string ClashStart { get; set; } = string.Empty;
    /// <summary>
    /// せめぎあいにボスが勝つTimelineを取得または設定する。
    /// </summary>
    public string ClashWin { get; set; } = string.Empty;
    /// <summary>
    /// せめぎあいにボスが負けるTimelineを取得または設定する。
    /// </summary>
    public string ClashLose { get; set; } = string.Empty;
    /// <summary>
    /// 死亡のTimelineを取得または設定する。
    /// </summary>
    public string Death { get; set; } = string.Empty;
    /// <summary>
    /// 値の範囲を検証する。
    /// </summary>
    /// <param name="path">設定元のPath</param>
    public void Validate(string path) {

        // 被弾・Break・撃破は共通の状態が使うので必須にする。咆哮とせめぎあいは使うボスの部品が検証する。
        foreach ((string name, string value) in new[] { ("hitReact", HitReact), ("breakDown", BreakDown), ("getUp", GetUp),
            ("death", Death) }) {

            SettingsValidation.Text(value, $"{path}.{name}");

        }
        foreach ((string name, string value) in new[] { ("roar", Roar), ("clashStart", ClashStart), ("clashWin", ClashWin),
            ("clashLose", ClashLose) }) {

            SettingsValidation.Require(value is not null, $"{path}.{name}", "使わない場合は空文字を指定してください。");

        }

    }
    /// <summary>
    /// 指定のある全TimelineのPathを返す。使わない空のPathは含めない。
    /// </summary>
    /// <returns>Timelineの Pack内Path</returns>
    public IEnumerable<string> All() => new[] { Roar, HitReact, BreakDown, GetUp, ClashStart, ClashWin, ClashLose, Death }
        .Where(path => !string.IsNullOrEmpty(path));

}
