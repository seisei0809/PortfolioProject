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
    /// <param name = "value">検証・実行するTimelineイベント</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    protected override void ValidateData(FairyTimelineEvent value, string path) {

        RequireFinite(path, ("duration", value.Duration), ("arrive", value.Arrive), ("shake", value.Shake),
            ("interval", value.Interval), ("reach", value.Reach), ("damage", value.Damage), ("hitStop", value.HitStop),
            ("stagger", value.Stagger), ("fan", value.Fan), ("distance", value.Distance), ("height", value.Height),
            ("side", value.Side), ("fov", value.Fov));

        SettingsValidation.Number(value: value.Duration, path: path + ".duration", inclusiveMinimum: false);
        SettingsValidation.Number(value: value.Arrive, path: path + ".arrive", inclusiveMinimum: false);
        foreach ((string name, float number) in new[] {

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

        foreach ((string name, IReadOnlyList<float> vector) in new[] {

            ("offset", value.Offset),
            ("rotation", value.Rotation),
            ("launch", value.Launch),
            ("approach", value.Approach)

        }

        ) {

            SettingsValidation.Require(vector is { Count: 3 } && vector.All(float.IsFinite), path + "." + name, "float3の各要素には有限値を指定してください。");

        }

        SettingsValidation.Require(value.Fairies is not null && value.Fairies.All(slot => slot >= 0) && value.Fairies.Distinct().Count() == value.Fairies.Count,
            path + ".fairies", "0以上のスロット番号を重複させずに指定してください。");
        SettingsValidation.Require(value.Count >= 0, path + ".count", "0以上の個数を指定してください。");
        SettingsValidation.Require(value.DamageKey is not null && (value.DamageKey.Length == 0 || (!string.IsNullOrWhiteSpace(value.DamageKey) && value.Damage == 0)),
            path + ".damageKey", "ダメージを直接指定せず、名前付きのキーを指定してください。");
        SettingsValidation.Require(value.Effect is not null, path + ".effect", "テキストを指定してください。");
        FairyActionRegistry.Get(value.Action).Validate(value, path);

    }
    /// <summary>
    /// 狭い攻撃サービスへ発射を委譲する。
    /// </summary>
    /// <param name = "context">Timelineイベントの実行文脈（所有者・演出サービス・発火情報）</param>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    protected override void ExecuteData(TimelineEventContext context, FairyTimelineEvent value) {

        FairyAttackService service = context.Services.Fairies ?? throw new InvalidOperationException("FairyAttackServiceが登録されていません。");
        FairyActionRegistry.Get(value.Action).Execute(service, value, context);

    }

}
