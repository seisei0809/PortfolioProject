namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Effekseerイベントの型付き検証と実行。
/// </summary>
internal sealed class EffekseerEventHandler : TimelineEventHandler<EffekseerTimelineEvent> {

    /// <summary>
    /// 登録する種類IDを取得する。
    /// </summary>
    public override string Type => "effekseer";

    /// <summary>
    /// 値を検証する。
    /// </summary>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    protected override void ValidateData(EffekseerTimelineEvent value, string path) {

        RequireFinite(path, ("scale", value.Scale), ("speed", value.Speed), ("lifetime", value.Lifetime));

        SettingsValidation.Text(value.Effect, $"{path}.effect");
        SettingsValidation.Require(value.Effect.EndsWith(".efkefc",
            StringComparison.OrdinalIgnoreCase) || value.Effect.EndsWith(".efk", StringComparison.OrdinalIgnoreCase),
            $"{path}.effect", ".efkefcまたは.efkのパスを指定してください。");

        SettingsValidation.Require(value.Offset is { Count: 3 } && value.Offset.All(v => float.IsFinite(v)),
            $"{path}.offset", "三つの有限値を指定してください。");
        SettingsValidation.Require(value.Rotation is { Count: 3 } && value.Rotation.All(v => float.IsFinite(v)),
            $"{path}.rotation", "三つの有限値を指定してください。");

        SettingsValidation.Number(value.Scale, $"{path}.scale", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(value.Speed, $"{path}.speed", 0.0f);

        SettingsValidation.Require(value.Stretch is { Count: 3 } && value.Stretch.All(v => float.IsFinite(v) && v > 0.0f),
            $"{path}.stretch", "三つの正の有限値を指定してください。");
        SettingsValidation.Number(value.Lifetime, $"{path}.lifetime", 0.0f);
        SettingsValidation.NotNull(value.Bone, $"{path}.bone", "ボーンを指定してください。");

        SettingsValidation.Require(!value.Grounded || !value.Attach, path, "床へ投影した衝撃は発生地点に固定するため、attachとは併用できません。");

    }
    /// <summary>
    /// 登録されたサービスへ実行を委譲する。
    /// </summary>
    /// <param name = "context">Timelineイベントの実行文脈（所有者・演出サービス・発火情報）</param>
    /// <param name = "value">検証・実行するTimelineイベント</param>
    protected override void ExecuteData(TimelineEventContext context, EffekseerTimelineEvent value) {

        System.Numerics.Vector3 position = TimelineEffectPlacement.Position(context.Owner, value, context.Target);
        string bone = value.Bone;
        if (value.Grounded) {

            if (bone.Length > 0 && EffekseerSpawner.TryGetBoneWorldPosition(context.Owner, bone, out System.Numerics.Vector3 origin)) {

                position = origin + position - context.Owner.Position;

            }

            position.Y = context.Owner.Position.Y + value.Offset[1];
            bone = string.Empty;

        }

        // 速度と明示した寿命を同じTimeline時計へ合わせ、速い攻撃の後に古い軌跡を残さない。
        context.Services.Effekseer?.Spawn(new EffekseerSpawnRequest {
    Effect = value.Effect,
    Position = position,
    RotationDegrees = TimelineEffectPlacement.Rotation(value, context.AttackDirection ?? context.Owner.Forward),
    Scale = value.Scale * context.EffectScale,
    Speed = value.Speed * context.PlaybackSpeed,
    Owner = context.Owner,
    Attach = value.Attach,
    Stretch = new System.Numerics.Vector3(value.Stretch[0], value.Stretch[1], value.Stretch[2]),
    Lifetime = value.Lifetime / context.PlaybackSpeed,
    Bone = bone
});

    }

}
