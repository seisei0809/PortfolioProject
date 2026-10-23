namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Effectイベントの型付き検証と実行。
/// </summary>
internal sealed class EffectEventHandler : TimelineEventHandler<EffectTimelineEvent> {

    /// <summary>
    /// 登録する種類IDを取得する。
    /// </summary>
    public override string Type => "effect";

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    protected override void ValidateData(EffectTimelineEvent value, string path) {

        SettingsValidation.Require(value.Offset is { Length: 3 } && value.Offset.All(v => float.IsFinite(v)), $"{path}.offset", "three finite values required");
        SettingsValidation.Require(value.Rotation is { Length: 3 } && value.Rotation.All(v => float.IsFinite(v)), $"{path}.rotation", "three finite values required");
        SettingsValidation.Text(value.Effect, $"{path}.effect");

    }
    /// <summary>
    /// 登録されたサービスへ実行を委譲する。
    /// </summary>
    /// <param name = "context">Timelineイベントの実行文脈（所有者・演出サービス・発火情報）</param>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    protected override void ExecuteData(TimelineEventContext context, EffectTimelineEvent value) {

        context.Services.Effects?.Spawn(effect: value.Effect, position: TimelineEffectPlacement.Position(context.Owner, value, context.Target), scale: context.EffectScale, timeScale: 1.0f, owner: context.Owner, rotation: TimelineEffectPlacement.Rotation(value, context.AttackDirection ?? context.Owner.Forward));

    }

}
