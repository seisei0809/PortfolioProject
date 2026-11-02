using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの通常・強攻撃の基準Damageを名前で管理する。属性倍率や溜め倍率は含めない。
/// </summary>
public sealed class PlayerDamageSettings : IValidatable {

    /// <summary>
    /// 行動名ごとの通常・強攻撃Damageを取得または設定する。
    /// </summary>
    public Dictionary<string, PlayerAttackDamageSettings> Attacks { get; set; } = [];
    /// <summary>
    /// 通常・強攻撃の基準値の範囲を検証する。
    /// </summary>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    public void Validate(string logicalPath) {

        SettingsValidation.Require(Attacks is { Count: > 0 }, $"{logicalPath}.attacks", "空でない攻撃ダメージの一覧を指定してください。");

        // 攻撃の合計に負数や不正な浮動小数点が入ることを、実行前に拒否する。
        foreach ((string key, PlayerAttackDamageSettings attack) in Attacks) {

            SettingsValidation.Text(key, $"{logicalPath}.attacks");
            SettingsValidation.NotNull(attack, $"{logicalPath}.attacks.{key}", "攻撃のダメージ設定を指定してください。");
            SettingsValidation.Number(attack.Total, $"{logicalPath}.attacks.{key}.total", 0.0f);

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
        SettingsValidation.NotNull(settings, $"attacks.{key}", "未登録のプレイヤー攻撃のdamageKeyです。");

        return settings;

    }
    /// <summary>
    /// Player用Timelineが、数値の直書きではなくProfileの登録済みキーを参照しているか検証する。
    /// </summary>
    /// <param name = "timeline">開始する行動のTimeline定義</param>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    internal void ValidateTimeline(ActionTimeline timeline, string logicalPath) {

        // PlayerのDamageは妖精だけが与える。敵用の近接窓をPlayerへ戻さない。
        SettingsValidation.Require(timeline.Windows.All(window => window.Type != TimelineWindowType.Hit), logicalPath,
            "プレイヤーのタイムラインには近接攻撃の判定区間を指定できません。");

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

                SettingsValidation.Require(fairyEvent.Damage == 0.0f, logicalPath, "プレイヤーの妖精のダメージはプロファイルで定義してください。");

                _ = Attack(fairyEvent.DamageKey);

            }

            ValidateEvents(timelineEvent.FinalEvents, logicalPath);

        }

    }

}
