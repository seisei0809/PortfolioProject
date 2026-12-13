namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// projectileイベントの型付き検証と実行。
/// </summary>
internal sealed class ProjectileEventHandler : TimelineEventHandler<ProjectileTimelineEvent> {

    /// <summary>
    /// 登録する種類IDを取得する。
    /// </summary>
    public override string Type => "projectile";

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name="value">検証・実行するTimelineイベント</param>
    /// <param name="path">検証結果に添えるJSONの設定Path</param>
    protected override void ValidateData(ProjectileTimelineEvent value, string path) => Validate(value, path);
    /// <summary>
    /// ボスの飛び道具の管理へ発射を依頼する。
    /// </summary>
    /// <param name="context">Timelineイベントの実行文脈（所有者・演出サービス・発火情報）</param>
    /// <param name="value">検証・実行するTimelineイベント</param>
    protected override void ExecuteData(TimelineEventContext context, ProjectileTimelineEvent value) => context.Services.Projectiles?.Fire(value);

    /// <summary>
    /// 飛び道具の設定を検証する。Timeline以外（隕石の設定など）からも使う。
    /// </summary>
    /// <param name="value">検証する設定</param>
    /// <param name="path">検証結果に添えるJSONの設定Path</param>
    internal static void Validate(ProjectileTimelineEvent value, string path) {

        RequireFinite(path, ("effectScale", value.EffectScale), ("interval", value.Interval), ("sweepDegrees", value.SweepDegrees),
            ("leadSeconds", value.LeadSeconds), ("aimForward", value.AimForward), ("speed", value.Speed), ("gravity", value.Gravity),
            ("homingDelay", value.HomingDelay), ("homingSeconds", value.HomingSeconds), ("homingTurnDegrees", value.HomingTurnDegrees),
            ("homingSpeed", value.HomingSpeed), ("lifetime", value.Lifetime), ("radius", value.Radius), ("splashRadius", value.SplashRadius),
            ("splashHeight", value.SplashHeight), ("knockback", value.Knockback), ("hitStop", value.HitStop), ("impactScale", value.ImpactScale), ("shadowRadius", value.ShadowRadius), ("splashDuration", value.SplashDuration));
        SettingsValidation.Require(value.Effect.EndsWith(".efkefc", StringComparison.OrdinalIgnoreCase), path + ".effect", ".efkefcのパスを指定してください。");
        SettingsValidation.Require(value.ImpactEffect.Length == 0 || value.ImpactEffect.EndsWith(".efkefc", StringComparison.OrdinalIgnoreCase),
            path + ".impactEffect", "空にするか、.efkefcのパスを指定してください。");
        SettingsValidation.Require(value.LaunchEffect.Length == 0 || value.LaunchEffect.EndsWith(".efkefc", StringComparison.OrdinalIgnoreCase),
            path + ".launchEffect", "空にするか、.efkefcのパスを指定してください。");
        SettingsValidation.Require(value.Offset is { Count: 3 } && value.Offset.All(float.IsFinite), path + ".offset", "三つの有限値を指定してください。");
        SettingsValidation.Require(value.LaunchDirection is { Count: 3 } && value.LaunchDirection.All(float.IsFinite) && value.LaunchDirection.Any(v => v != 0.0f),
            path + ".launchDirection", "長さが0でない三つの有限値を指定してください。");
        ProjectileAim aim;
        try {

            aim = value.AimMethod;

        }
        catch (InvalidDataException exception) {

            throw new InvalidDataException($"{path}.aim: {exception.Message}", exception);

        }
        aim.Validate(value, path);
        SettingsValidation.Require(value.Count >= 1, path + ".count", "1以上を指定してください。");
        SettingsValidation.Number(value.Interval, path + ".interval", 0.0f);
        SettingsValidation.Number(value.EffectScale, path + ".effectScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(value.ImpactScale, path + ".impactScale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(value.Speed, path + ".speed", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(value.Gravity, path + ".gravity", 0.0f);
        SettingsValidation.Number(value.HomingDelay, path + ".homingDelay", 0.0f);
        SettingsValidation.Number(value.HomingSeconds, path + ".homingSeconds", 0.0f);
        SettingsValidation.Number(value.HomingTurnDegrees, path + ".homingTurnDegrees", 0.0f);
        SettingsValidation.Number(value.MaxAimDegrees, path + ".maxAimDegrees", 0.0f, 180.0f);
        SettingsValidation.Number(value.HomingSpeed, path + ".homingSpeed", 0.0f);
        SettingsValidation.Number(value.Lifetime, path + ".lifetime", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(value.Radius, path + ".radius", 0.0f);
        SettingsValidation.Number(value.HitHeight, path + ".hitHeight", 0.0f);
        SettingsValidation.Number(value.SplashRadius, path + ".splashRadius", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(value.SplashHeight, path + ".splashHeight", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(value.SplashDuration, path + ".splashDuration", 0.0f);
        SettingsValidation.Number(value.Knockback, path + ".knockback", 0.0f);
        SettingsValidation.Number(value.HitStop, path + ".hitStop", 0.0f);
        SettingsValidation.Number(value.ShadowRadius, path + ".shadowRadius", 0.0f);
        SettingsValidation.Require(value.ShadowRadius <= 0.0f || value.ShadowMaterial.EndsWith(".material.json", StringComparison.OrdinalIgnoreCase),
            path + ".shadowMaterial", "影の半径を指定した時は、.material.jsonのパスを指定してください。");
        SettingsValidation.Text(value.DamageKey, path + ".damageKey");
        SettingsValidation.NotNull(value.ImpactEvents, path + ".impactEvents", "爆発時のイベントを指定してください。");

    }

}
