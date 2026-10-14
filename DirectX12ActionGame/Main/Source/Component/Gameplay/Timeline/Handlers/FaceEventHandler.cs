namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Faceイベントの型付き検証と実行。
/// </summary>
internal sealed class FaceEventHandler : TimelineEventHandler<FaceTimelineEvent> {

    /// <summary>
    /// 登録する種類IDを取得する。
    /// </summary>
    public override string Type => "face";

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name = "value">この項目に指定する値</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    protected override void ValidateData(FaceTimelineEvent value, string path) {

        if (string.IsNullOrWhiteSpace(value.Expression)) {

            throw new InvalidDataException($"Face expression is required: {path}");

        }

    }
    /// <summary>
    /// 登録されたサービスへ実行を委譲する。
    /// </summary>
    /// <param name = "context">Core・Asset・Input・Sceneの共有サービス</param>
    /// <param name = "value">この項目に指定する値</param>
    protected override void ExecuteData(TimelineEventContext context, FaceTimelineEvent value) {

        context.Services.Get<PlayerExpressionSource>()?.RequestTimeline(value.Expression);

    }

}
