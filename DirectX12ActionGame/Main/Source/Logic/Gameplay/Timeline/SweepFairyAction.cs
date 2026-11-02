using Seisei3DActionGame.Data;
namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// sweepの検証と飛行コマンドを担当する。
/// </summary>
internal sealed class SweepFairyAction : IFairyAction {

    /// <summary>
    /// 種類IDを取得する。
    /// </summary>
    public string Id => "sweep";
    /// <summary>
    /// 行動固有の設定を検証する。
    /// </summary>
    /// <param name = "value">イベント</param>
    /// <param name = "path">設定Path</param>
    public void Validate(FairyTimelineEvent value, string path) {

        FairySweepSettings s = DataValidation.Required(value.Sweep, path + ".sweep: 設定がありません。");
        SettingsValidation.Number(value: s.Radius, path: path + ".sweep.radius", inclusiveMinimum: false);
        SettingsValidation.Require(s.HitboxSize is { Length: 3 } && s.HitboxSize.All(number => float.IsFinite(number) && number > 0.0f),
            path + ".sweep.hitboxSize", "全体の三辺の大きさには正の有限値を指定してください。");
        SettingsValidation.Number(value: MathF.Abs(s.Degrees), path: path + ".sweep.degrees", minimum: 1, maximum: 180);
        SettingsValidation.Number(value: s.EntrySeconds, path: path + ".sweep.entrySeconds", inclusiveMinimum: false);
        SettingsValidation.Number(value: s.Seconds, path: path + ".sweep.seconds", inclusiveMinimum: false);
        SettingsValidation.Number(value: s.Spacing, path: path + ".sweep.spacing", inclusiveMinimum: false);
        SettingsValidation.Number(value: value.Arrive, path: path + ".arrive", minimum: s.EntrySeconds,
            maximum: s.EntrySeconds + s.Seconds);

    }
    /// <summary>
    /// 共通の発射処理へsweepの軌跡を渡す。
    /// </summary>
    /// <param name = "service">攻撃サービス</param>
    /// <param name = "value">イベント</param>
    /// <param name = "context">実行情報</param>
    public void Execute(FairyAttackService service, FairyTimelineEvent value,
        TimelineEventContext context) => service.Send(value, context,
        new SweepFairyTrajectory(DataValidation.Required(value.Sweep, "sweepの設定を指定してください。")));

}
