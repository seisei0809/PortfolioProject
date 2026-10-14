namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 紫影のスキル。ブラックホールを前方に置き、範囲内の敵を引き寄せて継続Damageを与える。 置く位置はLock-on中ならその敵の水平位置、Lock-onしていなければ正面へ distanceWithoutLockOn だけ離した地点（高さは足元から height）で、Arenaの内側へ収める。
/// </summary>
public sealed class BlackHoleSkillSettings : SkillSettings {

    /// <summary>
    /// ジャスト回避で展開する重力拘束を取得または設定する。
    /// </summary>
    public GravityBindingSettings JustDodgeGravity { get; set; } = null!;
    /// <summary>
    /// 詠唱の動作に使う非Loop Clip名を取得または設定する。
    /// </summary>
    public string Animation { get; set; } = string.Empty;
    /// <summary>
    /// 詠唱の動作全体の秒数を取得または設定する。この間は他の行動に移れない（回避を除く）。
    /// </summary>
    public float CastSeconds { get; set; } = 0.9f;
    /// <summary>
    /// 詠唱の開始からブラックホールが現れるまでの秒数を取得または設定する。
    /// </summary>
    public float GenerateTime { get; set; } = 0.37f;
    /// <summary>
    /// Lock-onしていない時に、Playerの正面から置く地点までの水平距離（m）を取得または設定する。
    /// </summary>
    public float DistanceWithoutLockOn { get; set; } = 2.0f;
    /// <summary>
    /// 置く地点の地面からの高さ（m）を取得または設定する。
    /// </summary>
    public float Height { get; set; } = 1.5f;
    /// <summary>
    /// 置く地点をArenaの縁から内側へ離す距離（m）を取得または設定する。
    /// </summary>
    public float ArenaMargin { get; set; } = 1.0f;
    /// <summary>
    /// 現れてから崩れるまでの秒数を取得または設定する。
    /// </summary>
    public float Duration { get; set; } = 5.0f;
    /// <summary>
    /// 現れてから次に詠唱できるまでの秒数を取得または設定する。
    /// </summary>
    public float Cooldown { get; set; } = 12.0f;
    /// <summary>
    /// 引き寄せと継続Damageが及ぶ水平半径（m）を取得または設定する。
    /// </summary>
    public float Radius { get; set; } = 6.0f;
    /// <summary>
    /// 範囲の縁での引き寄せ速度（m/s）を取得または設定する。
    /// </summary>
    public float PullSpeedEdge { get; set; } = 2.0f;
    /// <summary>
    /// 中心のそばでの引き寄せ速度（m/s）を取得または設定する。縁から中心へ線形に速くなる。
    /// </summary>
    public float PullSpeedCenter { get; set; } = 8.0f;
    /// <summary>
    /// 中心からこの距離（m）まで近づいたら引き寄せを止める。細かい往復で震えないための距離。
    /// </summary>
    public float HoldDistance { get; set; } = 0.4f;
    /// <summary>
    /// 継続Damageを与える間隔（秒）を取得または設定する。
    /// </summary>
    public float TickSeconds { get; set; } = 0.25f;
    /// <summary>
    /// 範囲内の敵に紫影の射撃が当たった時のDamage倍率を取得または設定する。
    /// </summary>
    public float VoidDamageMultiplier { get; set; } = 1.5f;
    /// <summary>
    /// 現れる地点の地面に、詠唱の開始から現れるまで出す目印のEffect JSONのPack内Pathを取得または設定する。
    /// </summary>
    public string MarkerEffect { get; set; } = string.Empty;
    /// <summary>
    /// 現れた瞬間に一度だけ出すEffect JSONのPack内Pathを取得または設定する。
    /// </summary>
    public string SpawnEffect { get; set; } = string.Empty;
    /// <summary>
    /// 崩れる時に一度だけ出すEffect JSONのPack内Pathを取得または設定する。
    /// </summary>
    public string CollapseEffect { get; set; } = string.Empty;
    /// <summary>
    /// 現れた瞬間に実行するイベント（Cameraなど）を取得または設定する。
    /// </summary>
    public List<TimelineEvent> GenerateEvents { get; set; } = [];
    /// <summary>
    /// 崩れる瞬間に実行するイベント（Cameraなど）を取得または設定する。
    /// </summary>
    public List<TimelineEvent> CollapseEvents { get; set; } = [];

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
    /// <param name = "damage">Profileに置いた共通Damageの参照表</param>
    public override void Validate(string path, PlayerDamageSettings damage) {

        base.Validate(path, damage);
        if (!VisualGroups.ContainsKey("main") || !VisualGroups.ContainsKey("gravity") || !VisualGroups.ContainsKey("gravityPressure") || !VisualGroups.ContainsKey("gravityCeiling")) {

            throw new InvalidDataException($"Missing visual group: {path}");

        }

        if (Animation is null || !(CastSeconds > 0.0f) || !(GenerateTime >= 0.0f) || GenerateTime > CastSeconds || !(DistanceWithoutLockOn >= 0.0f) || !float.IsFinite(Height) || !(ArenaMargin >= 0.0f) || !(Duration > 0.0f) || !(Cooldown >= 0.0f) || !(Radius > 0.0f) || !(PullSpeedEdge >= 0.0f) || !(PullSpeedCenter >= PullSpeedEdge) || !(HoldDistance >= 0.0f) || !(TickSeconds > 0.0f) || !(VoidDamageMultiplier >= 0.0f) || MarkerEffect is null || SpawnEffect is null || CollapseEffect is null || GenerateEvents is null || CollapseEvents is null) {

            throw new InvalidDataException($"Invalid BlackHole skill: {path}");

        }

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

        base.ValidateExpressions(face, path);
        face.ValidateEvents(JustDodgeGravity.PressEvents, path + ".justDodgeGravity.pressEvents");

    }

}
