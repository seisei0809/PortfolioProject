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
    /// <param name = "value">この項目に指定する値</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    protected override void ValidateData(EffectTimelineEvent value, string path) {

        if (value.Offset is not { Length: 3 } || value.Offset.Any(v => !float.IsFinite(v)) || value.Rotation is not { Length: 3 } || value.Rotation.Any(v => !float.IsFinite(v)) || string.IsNullOrWhiteSpace(value.Effect)) {

            throw new InvalidDataException($"Invalid effect event: {path}");

        }

    }
    /// <summary>
    /// 登録されたサービスへ実行を委譲する。
    /// </summary>
    /// <param name = "context">Core・Asset・Input・Sceneの共有サービス</param>
    /// <param name = "value">この項目に指定する値</param>
    protected override void ExecuteData(TimelineEventContext context, EffectTimelineEvent value) {

        context.Services.Get<EffectSpawner>()?.Spawn(effect: value.Effect, position: TimelineEffectPlacement.Position(context.Owner, value, context.Target), scale: context.EffectScale, timeScale: 1.0f, owner: context.Owner, rotation: TimelineEffectPlacement.Rotation(value, context.AttackDirection ?? context.Owner.Forward));

    }

}
