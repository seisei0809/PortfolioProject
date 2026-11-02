namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Cameraイベントの型付き検証と実行。
/// </summary>
internal sealed class CameraEventHandler : TimelineEventHandler<CameraTimelineEvent> {

    /// <summary>
    /// 登録する種類IDを取得する。
    /// </summary>
    public override string Type => "camera";

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    protected override void ValidateData(CameraTimelineEvent value, string path) {

        RequireFinite(path, ("duration", value.Duration), ("distance", value.Distance), ("height", value.Height),
            ("side", value.Side), ("fov", value.Fov), ("shake", value.Shake));

        SettingsValidation.Number(value.Duration, $"{path}.duration", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(value.Shake, $"{path}.shake", 0.0f);
        SettingsValidation.Number(value.Rumble, $"{path}.rumble", 0.0f, 1.0f);

    }
    /// <summary>
    /// 登録されたサービスへ実行を委譲する。
    /// </summary>
    /// <param name = "context">Timelineイベントの実行文脈（所有者・演出サービス・発火情報）</param>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    protected override void ExecuteData(TimelineEventContext context, CameraTimelineEvent value) {

        context.Services.Camera?.Play(value);

    }

}
