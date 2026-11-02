namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 紅炎のスキル。妖精の攻撃の段の命中で敵に炎を宿し、スキルでまとめて爆発させる。
/// </summary>
public sealed class BurnSkillSettings : SkillSettings {

    /// <summary>
    /// 敵に付与する蓄積デバフの表示定義を取得または設定する。
    /// </summary>
    public required DebuffDefinition Debuff { get; set; }
    /// <summary>
    /// 印の表示に使用するVisualGroupsの役割名を取得または設定する。
    /// </summary>
    public required string MarkVisualRole { get; set; }
    /// <summary>
    /// ジャスト回避で有効になる速度上昇とオーラの設定を取得または設定する。
    /// </summary>
    public required SpeedBoostSettings JustDodgeBoost { get; set; }
    /// <summary>
    /// 炎の爆発を指示する非Loop Clip名を取得または設定する。
    /// </summary>
    public required string Animation { get; set; }
    /// <summary>
    /// 合図の動作を再生する秒数を取得または設定する。
    /// </summary>
    public required float Duration { get; set; }
    /// <summary>
    /// 合図の開始から炎を爆発させるまでの秒数を取得または設定する。
    /// </summary>
    public required float ReleaseTime { get; set; }
    /// <summary>
    /// 1体の敵に宿せる炎の最大数を取得または設定する。
    /// </summary>
    public required int MaxStacks { get; set; }
    /// <summary>
    /// 通常攻撃の段の妖精命中で宿る数を取得または設定する。
    /// </summary>
    public required int StacksPerHit { get; set; }
    /// <summary>
    /// 強攻撃の段が命中した時に宿る数を取得または設定する。
    /// </summary>
    public required int StacksPerHeavyHit { get; set; }
    /// <summary>
    /// 最大数で爆発させた時にSuper Armorを無視して怯ませる秒数を取得または設定する。
    /// </summary>
    public required float FullStagger { get; set; }
    /// <summary>
    /// 敵に宿った炎が回る半径（m）を取得または設定する。
    /// </summary>
    public required float OrbitRadius { get; set; }
    /// <summary>
    /// 敵に宿った炎が回る角速度（ラジアン/秒）を取得または設定する。
    /// </summary>
    public required float OrbitSpeed { get; set; }
    /// <summary>
    /// 敵に宿った炎が回りながら上下する振れ幅（m）を取得または設定する。
    /// </summary>
    public required float OrbitVerticalAmplitude { get; set; }
    /// <summary>
    /// 爆発で相手と自分を止めるHit Stop秒数を取得または設定する。
    /// </summary>
    public required float HitStop { get; set; }
    /// <summary>
    /// 炎の個数によらないBreak基準量として参照する攻撃のキーを取得または設定する。
    /// </summary>
    public required string BreakDamageKey { get; set; }
    /// <summary>
    /// 爆発の瞬間に実行するイベントを取得または設定する。
    /// </summary>
    public required List<TimelineEvent> ExplodeEvents { get; set; }
    /// <summary>
    /// 蓄積デバフの定義を返す。
    /// </summary>
    /// <returns>付与するデバフ</returns>
    public override IEnumerable<DebuffDefinition> DebuffDefinitions() => [Debuff];
    /// <summary>
    /// 型付きの数値・参照・イベントと必要なDamageを検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "damage">Playerの攻撃Damage設定</param>
    public override void Validate(string path, PlayerDamageSettings damage) {

        base.Validate(path, damage);
        SettingsValidation.Finite(Duration, path + ".duration");
        SettingsValidation.Finite(ReleaseTime, path + ".releaseTime");
        SettingsValidation.Finite(FullStagger, path + ".fullStagger");
        SettingsValidation.Finite(OrbitRadius, path + ".orbitRadius");
        SettingsValidation.Finite(OrbitSpeed, path + ".orbitSpeed");
        SettingsValidation.Finite(OrbitVerticalAmplitude, path + ".orbitVerticalAmplitude");
        SettingsValidation.Finite(HitStop, path + ".hitStop");
        SettingsValidation.Part(Debuff, path + ".debuff");
        SettingsValidation.Part(JustDodgeBoost, path + ".justDodgeBoost");

        SettingsValidation.Text(MarkVisualRole, $"{path}.markVisualRole");
        SettingsValidation.Require(VisualGroups.ContainsKey(MarkVisualRole), $"{path}.markVisualRole", "存在する表示グループを指定してください。");

        SettingsValidation.Require(MaxStacks > 0, path + ".maxStacks", "正の整数を指定してください。");
        SettingsValidation.Require(StacksPerHit > 0, path + ".stacksPerHit", "正の整数を指定してください。");
        SettingsValidation.Require(StacksPerHeavyHit > 0, path + ".stacksPerHeavyHit", "正の整数を指定してください。");
        SettingsValidation.Require(FullStagger >= 0.0f, path + ".fullStagger", "0以上の数値を指定してください。");
        SettingsValidation.Require(OrbitRadius >= 0.0f, path + ".orbitRadius", "0以上の数値を指定してください。");
        SettingsValidation.Require(OrbitVerticalAmplitude >= 0.0f, path + ".orbitVerticalAmplitude", "0以上の数値を指定してください。");
        SettingsValidation.Require(HitStop >= 0.0f, path + ".hitStop", "0以上の数値を指定してください。");
        SettingsValidation.NotNull(ExplodeEvents, path + ".explodeEvents", "一覧を指定してください。");
        SettingsValidation.Require(!string.IsNullOrWhiteSpace(Animation), path + ".animation", "空でない文字列を指定してください。");
        SettingsValidation.Require(Duration > 0.0f, path + ".duration", "正の数値を指定してください。");
        SettingsValidation.Require(ReleaseTime >= 0.0f, path + ".releaseTime", "0以上の数値を指定してください。");
        SettingsValidation.Require(ReleaseTime <= Duration, path + ".releaseTime", "継続時間以下を指定してください。");

        ActionTimeline.ValidateEvents(ExplodeEvents, null, path);
        damage.ValidateEvents(ExplodeEvents, path);
        float perStack = DamageFor(BurnDamageKeys.PerStack);
        float breakDamage = damage.Attack(BreakDamageKey).Total;
        // 最大蓄積のHP Damageと、1個でも使えるBreak倍率が有限に収まる設定だけを受け付ける。
        SettingsValidation.Require(float.IsFinite(perStack * MaxStacks) && (perStack == 0.0f || float.IsFinite(breakDamage / perStack)),
            path + ".breakDamageKey", "炎上ダメージと基礎の崩し値から求める倍率が有限値になるようにしてください。");

    }
    /// <summary>
    /// このスキルが持つイベントの表情参照を検証する。
    /// </summary>
    /// <param name = "face">Morphを合成して表情とまばたきを適用する部品</param>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    public override void ValidateExpressions(FaceSettings face, string path) {

        base.ValidateExpressions(face, path);
        face.ValidateEvents(ExplodeEvents, path + ".ExplodeEvents");
    }

}
