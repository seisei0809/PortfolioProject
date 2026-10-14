using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ScreenEffectイベントの型付き検証と実行。
/// </summary>
internal sealed class ScreenEffectEventHandler : TimelineEventHandler<ScreenEffectTimelineEvent> {

    /// <summary>
    /// 登録する種類IDを取得する。
    /// </summary>
    public override string Type => "screen";

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name = "value">この項目に指定する値</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    protected override void ValidateData(ScreenEffectTimelineEvent value, string path) {

        if (string.IsNullOrWhiteSpace(value.Effect) || (value.Duration is float duration && (!float.IsFinite(duration) || duration <= 0.0f))) {

            throw new InvalidDataException($"Invalid screen event: {path}");

        }

    }
    /// <summary>
    /// 登録されたサービスへ実行を委譲する。
    /// </summary>
    /// <param name = "context">Core・Asset・Input・Sceneの共有サービス</param>
    /// <param name = "value">この項目に指定する値</param>
    protected override void ExecuteData(TimelineEventContext context, ScreenEffectTimelineEvent value) {

        context.Services.Get<ScreenEffectController>()?.Play(path: value.Effect, subject: context.Owner.GameObject, durationSeconds: value.Duration);

    }

}
