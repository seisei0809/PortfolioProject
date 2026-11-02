namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// strikeの検証と飛行コマンドを担当する。
/// </summary>
internal sealed class StrikeFairyAction : IFairyAction {

    /// <summary>
    /// 種類IDを取得する。
    /// </summary>
    public string Id => "strike";
    /// <summary>
    /// 行動固有の設定を検証する。
    /// </summary>
    /// <param name = "value">イベント</param>
    /// <param name = "path">設定Path</param>
    public void Validate(FairyTimelineEvent value, string path) {

        SettingsValidation.Require(value.Sweep is null, path + ".sweep", "strikeにはsweepの設定を含めることはできません。");

    }
    /// <summary>
    /// 共通の発射処理へstrikeの軌跡を渡す。
    /// </summary>
    /// <param name = "service">攻撃サービス</param>
    /// <param name = "value">イベント</param>
    /// <param name = "context">実行情報</param>
    public void Execute(FairyAttackService service, FairyTimelineEvent value,
        TimelineEventContext context) => service.Send(value, context, StrikeFairyTrajectory.Instance);

}
