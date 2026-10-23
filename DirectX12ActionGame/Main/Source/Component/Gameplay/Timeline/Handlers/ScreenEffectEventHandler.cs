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
    /// <param name = "value">検証・実行するTimelineイベント</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    protected override void ValidateData(ScreenEffectTimelineEvent value, string path) {

        SettingsValidation.Text(value.Effect, $"{path}.effect");
        SettingsValidation.Require(value.Duration is not float duration || (float.IsFinite(duration) && duration > 0.0f), $"{path}.duration", "finite positive duration required when present");

    }
    /// <summary>
    /// 登録されたサービスへ実行を委譲する。
    /// </summary>
    /// <param name = "context">Timelineイベントの実行文脈（所有者・演出サービス・発火情報）</param>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    protected override void ExecuteData(TimelineEventContext context, ScreenEffectTimelineEvent value) {

        context.Services.Screens?.Play(path: value.Effect, subject: context.Owner.GameObject, durationSeconds: value.Duration);

    }

}
