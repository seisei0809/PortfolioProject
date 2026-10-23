using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの攻撃とスキルの基準Damageを名前で管理する。属性倍率や溜め倍率は含めない。
/// </summary>
public sealed class PlayerDamageSettings : IValidatable {

    /// <summary>
    /// 行動名ごとの通常・強攻撃Damageを取得または設定する。
    /// </summary>
    public Dictionary<string, PlayerAttackDamageSettings> Attacks { get; set; } = [];
    /// <summary>
    /// スキル名とDamage種別名で基準値を管理する辞書を取得または設定する。
    /// </summary>
    public Dictionary<string, Dictionary<string, float>> Skills { get; set; } = [];
    /// <summary>
    /// 基準値の範囲と、現在のスキルが必要とするDamage種別を検証する。
    /// </summary>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    public void Validate(string logicalPath) {

        SettingsValidation.Require(Attacks is { Count: > 0 }, $"{logicalPath}.attacks", "non-empty attack damage table required");
        SettingsValidation.NotNull(Skills, $"{logicalPath}.skills", "skill damage table required");

        // 攻撃の合計に負数や不正な浮動小数点が入ることを、実行前に拒否する。
        foreach ((string key, PlayerAttackDamageSettings attack) in Attacks) {

            SettingsValidation.Text(key, $"{logicalPath}.attacks");
            SettingsValidation.NotNull(attack, $"{logicalPath}.attacks.{key}", "attack damage required");
            SettingsValidation.Number(attack.Total, $"{logicalPath}.attacks.{key}.total", 0.0f);

        }

        foreach ((string skill, Dictionary<string, float> entries) in Skills) {

            SettingsValidation.Text(skill, $"{logicalPath}.skills");
            SettingsValidation.NotNull(entries, $"{logicalPath}.skills.{skill}", "skill damage entries required");
            SettingsValidation.Require(entries.Count > 0, $"{logicalPath}.skills.{skill}", "non-empty skill damage entries required");

            foreach ((string kind, float damage) in entries) {

                SettingsValidation.Text(kind, $"{logicalPath}.skills.{skill}");
                SettingsValidation.Number(damage, $"{logicalPath}.skills.{skill}.{kind}", 0.0f);

            }

        }

    }

    /// <summary>
    /// 名前に対応する攻撃の基準値を返す。未登録の名前は設定エラーにする。
    /// </summary>
    /// <param name = "key">設定辞書を参照する識別キー</param>
    /// <returns>1段の基準Damage</returns>
    internal PlayerAttackDamageSettings Attack(string key) {

        SettingsValidation.Text(key, "damageKey");
        Attacks.TryGetValue(key, out PlayerAttackDamageSettings? settings);
        SettingsValidation.NotNull(settings, $"attacks.{key}", "unknown player attack damageKey");

        return settings;

    }
    /// <summary>
    /// 指定したスキルのDamage種別の基準値を返す。未登録の名前は設定エラーにする。
    /// </summary>
    /// <param name = "skill">属性に対応するスキル実行部品</param>
    /// <param name = "kind">スキルDamage辞書の種別キー</param>
    /// <returns>基準Damage</returns>
    internal float Skill(string skill, string kind) {

        SettingsValidation.Text(skill, "skill");
        SettingsValidation.Text(kind, "kind");
        Skills.TryGetValue(skill, out Dictionary<string, float>? entries);
        SettingsValidation.NotNull(entries, $"skills.{skill}", "unknown player skill damage");
        SettingsValidation.Require(entries.TryGetValue(kind, out float damage), $"skills.{skill}.{kind}", "unknown player skill damage kind");

        return damage;

    }
    /// <summary>
    /// Player用Timelineが、数値の直書きではなくProfileの登録済みキーを参照しているか検証する。
    /// </summary>
    /// <param name = "timeline">開始する行動のTimeline定義</param>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    internal void ValidateTimeline(ActionTimeline timeline, string logicalPath) {

        // PlayerのDamageは妖精だけが与える。敵用の近接窓をPlayerへ戻さない。
        SettingsValidation.Require(timeline.Windows.All(window => window.Type != TimelineWindowType.Hit), logicalPath, "player timelines must not contain melee hit windows");

        ValidateEvents(timeline.Events, logicalPath);
        ValidateEvents(timeline.HitEvents, logicalPath);

    }
    /// <summary>
    /// 妖精イベントと締めイベントのDamage参照を再帰的に検証する。
    /// </summary>
    /// <param name = "events">検証するTimelineイベントの一覧</param>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    internal void ValidateEvents(IEnumerable<TimelineEvent> events, string logicalPath) {

        foreach (TimelineEvent timelineEvent in events) {

            if (timelineEvent is IDamageReferencingEvent fairyEvent) {

                SettingsValidation.Require(fairyEvent.Damage == 0.0f, logicalPath, "player fairy damage must be defined in the profile");

                _ = Attack(fairyEvent.DamageKey);

            }

            ValidateEvents(timelineEvent.FinalEvents, logicalPath);

        }

    }

}
