namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 紫影のスキル。ブラックホールを前方に置き、範囲内の敵を引き寄せて継続Damageを与える。 置く位置はLock-on中ならその敵の水平位置、Lock-onしていなければ正面へ distanceWithoutLockOn だけ離した地点（高さは足元から height）で、Arenaの内側へ収める。
/// </summary>
public sealed class BlackHoleSkillSettings : SkillSettings {

    /// <summary>
    /// 引き寄せ中のデバフの表示定義を取得または設定する。
    /// </summary>
    public required DebuffDefinition Debuff { get; set; }
    /// <summary>
    /// 範囲を出た後に移動制限を残す対象行動秒数を取得または設定する。
    /// </summary>
    public float RestrainSeconds { get; set; }
    /// <summary>
    /// ジャスト回避で展開する重力拘束を取得または設定する。
    /// </summary>
    public required GravityBindingSettings JustDodgeGravity { get; set; }
    /// <summary>
    /// 詠唱の動作に使う非Loop Clip名を取得または設定する。
    /// </summary>
    public required string Animation { get; set; }
    /// <summary>
    /// 詠唱の動作全体の秒数を取得または設定する。この間は他の行動に移れない（回避を除く）。
    /// </summary>
    public required float CastSeconds { get; set; }
    /// <summary>
    /// 詠唱の開始からブラックホールが現れるまでの秒数を取得または設定する。
    /// </summary>
    public required float GenerateTime { get; set; }
    /// <summary>
    /// Lock-onしていない時に、Playerの正面から置く地点までの水平距離（m）を取得または設定する。
    /// </summary>
    public required float DistanceWithoutLockOn { get; set; }
    /// <summary>
    /// 置く地点の地面からの高さ（m）を取得または設定する。
    /// </summary>
    public required float Height { get; set; }
    /// <summary>
    /// 置く地点をArenaの縁から内側へ離す距離（m）を取得または設定する。
    /// </summary>
    public required float ArenaMargin { get; set; }
    /// <summary>
    /// 現れてから崩れるまでの秒数を取得または設定する。
    /// </summary>
    public required float Duration { get; set; }
    /// <summary>
    /// 現れてから次に詠唱できるまでの秒数を取得または設定する。
    /// </summary>
    public required float Cooldown { get; set; }
    /// <summary>
    /// 引き寄せと継続Damageが及ぶ3次元の半径（m）を取得または設定する。
    /// </summary>
    public required float Radius { get; set; }
    /// <summary>
    /// 本体と出現・崩壊の演出へ掛ける表示倍率を取得または設定する。
    /// </summary>
    public required float VisualScale { get; set; }
    /// <summary>
    /// 範囲の縁での引き寄せ速度（m/s）を取得または設定する。
    /// </summary>
    public required float PullSpeedEdge { get; set; }
    /// <summary>
    /// 中心のそばでの引き寄せ速度（m/s）を取得または設定する。縁から中心へ線形に速くなる。
    /// </summary>
    public required float PullSpeedCenter { get; set; }
    /// <summary>
    /// 中心からこの距離（m）まで近づいたら引き寄せを止める。細かい往復で震えないための距離。
    /// </summary>
    public required float HoldDistance { get; set; }
    /// <summary>
    /// 継続Damageを与える間隔（秒）を取得または設定する。
    /// </summary>
    public required float TickSeconds { get; set; }
    /// <summary>
    /// 範囲内の敵に紫影の射撃が当たった時のDamage倍率を取得または設定する。
    /// </summary>
    public required float VoidDamageMultiplier { get; set; }
    /// <summary>
    /// 現れる地点の地面に、詠唱の開始から現れるまで出す目印のEffect JSONのPack内Pathを取得または設定する。
    /// </summary>
    public required string MarkerEffect { get; set; }
    /// <summary>
    /// 現れた瞬間に一度だけ出すEffect JSONのPack内Pathを取得または設定する。
    /// </summary>
    public required string SpawnEffect { get; set; }
    /// <summary>
    /// 崩れる時に一度だけ出すEffect JSONのPack内Pathを取得または設定する。
    /// </summary>
    public required string CollapseEffect { get; set; }
    /// <summary>
    /// 現れた瞬間に実行するイベント（Cameraなど）を取得または設定する。
    /// </summary>
    public required List<TimelineEvent> GenerateEvents { get; set; }
    /// <summary>
    /// 崩れる瞬間に実行するイベント（Cameraなど）を取得または設定する。
    /// </summary>
    public required List<TimelineEvent> CollapseEvents { get; set; }
    /// <summary>
    /// 引き寄せと重力拘束の定義を返す。
    /// </summary>
    /// <returns>付与するデバフ</returns>
    public override IEnumerable<DebuffDefinition> DebuffDefinitions() => [Debuff, JustDodgeGravity.Debuff];
    /// <summary>
    /// 中心からの水平距離に応じた引き寄せ速度を求める。縁で PullSpeedEdge、中心で PullSpeedCenter になる。
    /// </summary>
    /// <param name = "distance">配置または距離判定に使う長さ</param>
    /// <returns>引き寄せ速度（m/s）</returns>
    public float PullSpeedAt(float distance) {

        float closeness = 1.0f - Math.Clamp(distance / Radius, 0.0f, 1.0f);
        return PullSpeedEdge + (PullSpeedCenter - PullSpeedEdge) * closeness;

    }
    /// <summary>
    /// 型付きの数値・参照・イベントと必要なDamageを検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "damage">Playerの攻撃Damage設定</param>
    public override void Validate(string path, PlayerDamageSettings damage) {

        base.Validate(path, damage);
        SettingsValidation.Finite(CastSeconds, path + ".castSeconds");
        SettingsValidation.Finite(GenerateTime, path + ".generateTime");
        SettingsValidation.Finite(DistanceWithoutLockOn, path + ".distanceWithoutLockOn");
        SettingsValidation.Finite(Height, path + ".height");
        SettingsValidation.Finite(ArenaMargin, path + ".arenaMargin");
        SettingsValidation.Finite(Duration, path + ".duration");
        SettingsValidation.Finite(Cooldown, path + ".cooldown");
        SettingsValidation.Finite(Radius, path + ".radius");
        SettingsValidation.Finite(VisualScale, path + ".visualScale");
        SettingsValidation.Finite(PullSpeedEdge, path + ".pullSpeedEdge");
        SettingsValidation.Finite(PullSpeedCenter, path + ".pullSpeedCenter");
        SettingsValidation.Finite(HoldDistance, path + ".holdDistance");
        SettingsValidation.Finite(TickSeconds, path + ".tickSeconds");
        SettingsValidation.Finite(VoidDamageMultiplier, path + ".voidDamageMultiplier");
        SettingsValidation.Part(Debuff, path + ".debuff");
        SettingsValidation.Number(RestrainSeconds, path + ".restrainSeconds", inclusiveMinimum: false);
        SettingsValidation.Number(VisualScale, path + ".visualScale", inclusiveMinimum: false);
        SettingsValidation.Require(VisualGroups.ContainsKey(PlayerKeys.VisualGroup.Main) && VisualGroups.ContainsKey(PlayerKeys.VisualGroup.Gravity) && VisualGroups.ContainsKey(PlayerKeys.VisualGroup.GravityPressure) && VisualGroups.ContainsKey(PlayerKeys.VisualGroup.GravityCeiling), path + ".visualGroups", "main, gravity, gravityPressure and gravityCeiling visual groups required");

        SettingsValidation.NotNull(Animation, path + ".animation", "text required");
        SettingsValidation.Require(CastSeconds > 0.0f, path + ".castSeconds", "positive number required");
        SettingsValidation.Require(GenerateTime >= 0.0f, path + ".generateTime", "non-negative number required");
        SettingsValidation.Require(GenerateTime <= CastSeconds, path + ".generateTime", "must not exceed castSeconds");
        SettingsValidation.Require(DistanceWithoutLockOn >= 0.0f, path + ".distanceWithoutLockOn", "non-negative number required");
        SettingsValidation.Require(ArenaMargin >= 0.0f, path + ".arenaMargin", "non-negative number required");
        SettingsValidation.Require(Duration > 0.0f, path + ".duration", "positive number required");
        SettingsValidation.Require(Cooldown >= 0.0f, path + ".cooldown", "non-negative number required");
        SettingsValidation.Require(Radius > 0.0f, path + ".radius", "positive number required");
        SettingsValidation.Require(PullSpeedEdge >= 0.0f, path + ".pullSpeedEdge", "non-negative number required");
        SettingsValidation.Require(PullSpeedCenter >= PullSpeedEdge, path + ".pullSpeedCenter", "must not be below pullSpeedEdge");
        SettingsValidation.Require(HoldDistance >= 0.0f, path + ".holdDistance", "non-negative number required");
        SettingsValidation.Require(TickSeconds > 0.0f, path + ".tickSeconds", "positive number required");
        SettingsValidation.Require(VoidDamageMultiplier >= 0.0f, path + ".voidDamageMultiplier", "non-negative number required");
        SettingsValidation.NotNull(MarkerEffect, path + ".markerEffect", "text required");
        SettingsValidation.NotNull(SpawnEffect, path + ".spawnEffect", "text required");
        SettingsValidation.NotNull(CollapseEffect, path + ".collapseEffect", "text required");
        SettingsValidation.NotNull(GenerateEvents, path + ".generateEvents", "list required");
        SettingsValidation.NotNull(CollapseEvents, path + ".collapseEvents", "list required");

        ActionTimeline.ValidateEvents(GenerateEvents, null, path);
        damage.ValidateEvents(GenerateEvents, path);
        ActionTimeline.ValidateEvents(CollapseEvents, null, path);
        damage.ValidateEvents(CollapseEvents, path);
        _ = damage.Skill(Id, BlackHoleDamageKeys.Tick);
        _ = damage.Skill(Id, BlackHoleDamageKeys.GravityTick);
        SettingsValidation.Part(JustDodgeGravity, path + ".justDodgeGravity");
        damage.ValidateEvents(JustDodgeGravity.PressEvents, path + ".justDodgeGravity.pressEvents");

    }
    /// <summary>
    /// 通常スキルと重力の押し込みに使う表情参照を検証する。
    /// </summary>
    /// <param name="face">表情の定義</param>
    /// <param name="path">スキルのJSON Path</param>
    public override void ValidateExpressions(FaceSettings face, string path) {

        face.ValidateEvents(GenerateEvents, path + ".GenerateEvents");
        face.ValidateEvents(CollapseEvents, path + ".CollapseEvents");
        face.ValidateEvents(JustDodgeGravity.PressEvents, path + ".justDodgeGravity.pressEvents");

    }

}
