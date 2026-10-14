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
    /// <param name = "value">この項目に指定する値</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    protected override void ValidateData(CameraTimelineEvent value, string path) {

        if (value.Duration <= 0.0f || value.Shake < 0.0f) {

            throw new InvalidDataException($"Invalid camera event: {path}");

        }

    }
    /// <summary>
    /// 登録されたサービスへ実行を委譲する。
    /// </summary>
    /// <param name = "context">Core・Asset・Input・Sceneの共有サービス</param>
    /// <param name = "value">この項目に指定する値</param>
    protected override void ExecuteData(TimelineEventContext context, CameraTimelineEvent value) {

        context.Services.Get<PlayerCameraRig>()?.Play(value);

    }

}
