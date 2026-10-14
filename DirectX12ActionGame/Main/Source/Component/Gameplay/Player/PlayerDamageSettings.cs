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

        if (Attacks is null || Attacks.Count == 0 || Skills is null) {

            throw new InvalidDataException($"Player damage tables are required: {logicalPath}");

        }

        // 攻撃の合計に負数や不正な浮動小数点が入ることを、実行前に拒否する。
        foreach ((string key, PlayerAttackDamageSettings attack)in Attacks) {

            if (string.IsNullOrWhiteSpace(key) || attack is null || !float.IsFinite(attack.Total) || attack.Total < 0.0f) {

                throw new InvalidDataException($"Player attack damage is invalid: {logicalPath}, {key}");

            }

        }

        foreach ((string skill, Dictionary<string, float> entries)in Skills) {

            if (string.IsNullOrWhiteSpace(skill) || entries is null || entries.Count == 0 || entries.Any(entry => string.IsNullOrWhiteSpace(entry.Key) || !float.IsFinite(entry.Value) || entry.Value < 0.0f)) {

                throw new InvalidDataException($"Player skill damage is invalid: {logicalPath}, {skill}");

            }

        }

    }

    /// <summary>
    /// 名前に対応する攻撃の基準値を返す。未登録の名前は設定エラーにする。
    /// </summary>
    /// <param name = "key">設定辞書を参照する識別キー</param>
    /// <returns>1段の基準Damage</returns>
    internal PlayerAttackDamageSettings Attack(string key) {

        if (string.IsNullOrWhiteSpace(key) || !Attacks.TryGetValue(key, out PlayerAttackDamageSettings? settings) || settings is null) {

            throw new InvalidDataException($"Unknown player attack damageKey: {key}");

        }

        return settings;

    }
    /// <summary>
    /// 指定したスキルのDamage種別の基準値を返す。未登録の名前は設定エラーにする。
    /// </summary>
    /// <param name = "skill">属性に対応するスキル実行部品</param>
    /// <param name = "kind">スキルDamage辞書の種別キー</param>
    /// <returns>基準Damage</returns>
    internal float Skill(string skill, string kind) {

        if (string.IsNullOrWhiteSpace(skill) || string.IsNullOrWhiteSpace(kind) || !Skills.TryGetValue(skill, out Dictionary<string, float>? entries) || entries is null || !entries.TryGetValue(kind, out float damage)) {

            throw new InvalidDataException($"Unknown player skill damage: {skill}.{kind}");

        }

        return damage;

    }
    /// <summary>
    /// 全属性の攻撃の合計Damageを妖精の予定発射数で等分する。
    /// </summary>
    /// <param name = "key">設定辞書を参照する識別キー</param>
    /// <param name = "plannedCount">今回発射する予定の妖精数</param>
    /// <returns>妖精1体の基準Damage。予定数0なら0</returns>
    internal float Fairy(string key, int plannedCount) {

        PlayerAttackDamageSettings attack = Attack(key);
        return plannedCount > 0 ? attack.Total / plannedCount : 0.0f;

    }
    /// <summary>
    /// Player用Timelineが、数値の直書きではなくProfileの登録済みキーを参照しているか検証する。
    /// </summary>
    /// <param name = "timeline">開始する行動のTimeline定義</param>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    internal void ValidateTimeline(ActionTimeline timeline, string logicalPath) {

        // PlayerのDamageは妖精だけが与える。敵用の近接窓をPlayerへ戻さない。
        if (timeline.Windows.Any(window => window.Type == TimelineWindowType.Hit)) {

            throw new InvalidDataException($"Player timelines must not contain melee hit windows: {logicalPath}");

        }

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

                if (fairyEvent.Damage != 0.0f) {

                    throw new InvalidDataException($"Player fairy damage must be defined in the profile: {logicalPath}");

                }

                _ = Attack(fairyEvent.DamageKey);

            }

            ValidateEvents(timelineEvent.FinalEvents, logicalPath);

        }

    }

}
