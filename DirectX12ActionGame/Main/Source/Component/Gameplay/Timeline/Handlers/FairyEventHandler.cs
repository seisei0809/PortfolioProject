namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 妖精の型付きイベントを検証し、攻撃サービスへ渡す。
/// </summary>
internal sealed class FairyEventHandler : TimelineEventHandler<FairyTimelineEvent> {

    /// <summary>
    /// 種類IDを取得する。
    /// </summary>
    public override string Type => "fairy";

    /// <summary>
    /// 発射とSweepの設定を検証する。
    /// </summary>
    /// <param name = "value">この項目に指定する値</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    protected override void ValidateData(FairyTimelineEvent value, string path) {

        SettingsValidation.Number(value: value.Duration, path: path + ".duration", inclusiveMinimum: false);
        SettingsValidation.Number(value: value.Arrive, path: path + ".arrive", inclusiveMinimum: false);
        foreach ((string name, float number)in new[] {

            ("shake", value.Shake),
            ("interval", value.Interval),
            ("reach", value.Reach),
            ("damage", value.Damage),
            ("hitStop", value.HitStop),
            ("stagger", value.Stagger)

        }

        ) {

            SettingsValidation.Number(value: number, path: path + "." + name);

        }

        foreach ((string name, float[] vector)in new[] {

            ("offset", value.Offset),
            ("rotation", value.Rotation),
            ("launch", value.Launch),
            ("approach", value.Approach)

        }

        ) {

            SettingsValidation.Require(vector is { Length: 3 } && vector.All(float.IsFinite), path + "." + name, "finite float3 required");

        }

        SettingsValidation.Require(value.Fairies is not null && value.Fairies.All(slot => slot >= 0) && value.Fairies.Distinct().Count() == value.Fairies.Length, path + ".fairies", "unique non-negative slots required");
        SettingsValidation.Require(value.Count >= 0, path + ".count", "non-negative count required");
        SettingsValidation.Require(value.DamageKey is not null && (value.DamageKey.Length == 0 || (!string.IsNullOrWhiteSpace(value.DamageKey) && value.Damage == 0)), path + ".damageKey", "named key without inline damage required");
        SettingsValidation.Require(value.Effect is not null, path + ".effect", "text required");
        FairyActionRegistry.Get(value.Action).Validate(value, path);

    }
    /// <summary>
    /// 狭い攻撃サービスへ発射を委譲する。
    /// </summary>
    /// <param name = "context">Core・Asset・Input・Sceneの共有サービス</param>
    /// <param name = "value">この項目に指定する値</param>
    protected override void ExecuteData(TimelineEventContext context, FairyTimelineEvent value) {

        FairyAttackService service = context.Services.Get<FairyAttackService>() ?? throw new InvalidOperationException("FairyAttackService is not registered.");
        FairyActionRegistry.Get(value.Action).Execute(service, value, context);

    }

}
