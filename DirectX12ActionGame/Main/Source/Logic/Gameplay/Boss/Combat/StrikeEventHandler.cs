namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// strikeイベントの型付き検証と実行。
/// </summary>
internal sealed class StrikeEventHandler : TimelineEventHandler<StrikeTimelineEvent> {

    /// <summary>
    /// 登録する種類IDを取得する。
    /// </summary>
    public override string Type => "strike";

    /// <summary>
    /// 値を検証する。形ごとの必須項目はHitShapeRegistryが確かめる。
    /// </summary>
    /// <param name="value">検証・実行するTimelineイベント</param>
    /// <param name="path">検証結果に添えるJSONの設定Path</param>
    protected override void ValidateData(StrikeTimelineEvent value, string path) {

        RequireFinite(path, ("radius", value.Radius), ("angle", value.Angle), ("length", value.Length),
            ("width", value.Width), ("startRadius", value.StartRadius), ("thickness", value.Thickness),
            ("duration", value.Duration), ("knockback", value.Knockback), ("hitStop", value.HitStop),
            ("stagger", value.Stagger), ("maxHeight", value.MaxHeight), ("depthBelow", value.DepthBelow), ("startEffectScale", value.StartEffectScale),
            ("telegraphSeconds", value.TelegraphSeconds));

        SettingsValidation.Require(value.Offset is { Count: 3 } && value.Offset.All(v => float.IsFinite(v)),
            path + ".offset", "三つの有限値を指定してください。");
        SettingsValidation.Text(value.DamageKey, path + ".damageKey");
        SettingsValidation.Number(value.Duration, path + ".duration", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(value.Knockback, path + ".knockback", 0.0f);
        SettingsValidation.Number(value.HitStop, path + ".hitStop", 0.0f);
        SettingsValidation.Number(value.Stagger, path + ".stagger", 0.0f);
        SettingsValidation.Number(value.MaxHeight, path + ".maxHeight", 0.0f);
        SettingsValidation.Number(value.DepthBelow, path + ".depthBelow", 0.0f);

        SettingsValidation.Require(value.StartSound is not null && (value.StartSound.Length == 0 || !string.IsNullOrWhiteSpace(value.StartSound)),
            path + ".startSound", "空にするか、音の識別子を指定してください。");
        HitShapeRegistry.Create(value);
        SettingsValidation.Number(value.TelegraphSeconds, path + ".telegraphSeconds", 0.0f, value.Time);
        SettingsValidation.Require(!value.AtTarget || (!value.Follow && !value.Preview), path + ".atTarget",
            "atTargetはfollowやpreviewと併用できません。");
        SettingsValidation.Require(!value.OnFloor || value.AtTarget, path + ".onFloor", "onFloorはatTargetと一緒に指定してください。");
        SettingsValidation.Require(value.StartEffect is not null && (value.StartEffect.Length == 0 || value.StartEffect.EndsWith(".efkefc",
            StringComparison.OrdinalIgnoreCase)), path + ".startEffect", "startEffectは空にするか、.efkefcのパスを指定してください。");
        SettingsValidation.Number(value.StartEffectScale, path + ".startEffectScale", 0.0f, inclusiveMinimum: false);
        if (value.LockDirectionAt is float lockAt) {

            SettingsValidation.Number(lockAt, path + ".lockDirectionAt", 0.0f, value.Time);

        }

    }
    /// <summary>
    /// ボスの攻撃判定の管理へ判定の開始を依頼する。
    /// </summary>
    /// <param name="context">Timelineイベントの実行文脈（所有者・演出サービス・発火情報）</param>
    /// <param name="value">検証・実行するTimelineイベント</param>
    protected override void ExecuteData(TimelineEventContext context, StrikeTimelineEvent value) {

        context.Services.Strikes?.Begin(value);

    }

}
