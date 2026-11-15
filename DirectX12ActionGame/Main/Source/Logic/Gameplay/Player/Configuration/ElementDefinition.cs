namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1つの属性の表示名、妖精の見た目、通常攻撃の型とスタミナの補正、命中時の演出。
/// </summary>
public sealed class ElementDefinition {

    // 強攻撃のTimeline段数。通常と強攻撃の両方で、この段数の2つを指定する。
    public const int HeavyComboSegmentCount = 2;

    /// <summary>
    /// 属性の識別子を取得または設定する。
    /// </summary>
    public required string Id { get; set; }
    /// <summary>
    /// 出撃前に表示する短いスキル説明を取得または設定する。
    /// </summary>
    public string SkillDescription { get; set; } = string.Empty;
    /// <summary>
    /// 出撃前に表示する属性固有のジャスト回避ボーナスを取得または設定する。
    /// </summary>
    public string JustDodgeDescription { get; set; } = string.Empty;
    /// <summary>
    /// 操作の難易度をCからSで取得または設定する。
    /// </summary>
    public string UsageDifficulty { get; set; } = "C";
    /// <summary>
    /// 対応するスキルの識別子を取得または設定する。
    /// </summary>
    public required string SkillId { get; set; }
    /// <summary>
    /// HUDに表示する名前を取得または設定する。
    /// </summary>
    public required string DisplayName { get; set; }
    /// <summary>
    /// プレイヤー周囲のポイントライトのRGB色を取得または設定する。
    /// </summary>
    public float[] LightColor { get; set; } = [1.0f, 1.0f, 1.0f];
    /// <summary>
    /// 妖精のEffect JSONのPack内Pathを取得または設定する。
    /// </summary>
    public required string FairyEffect { get; set; }
    /// <summary>
    /// 強攻撃の爪の軌跡に使う属性色のEffect Pathを取得または設定する。
    /// </summary>
    public required string HeavyTrailEffect { get; set; }
    /// <summary>
    /// 強攻撃を溜めている間、足元で回し続ける属性色の渦のEffect Pathを取得または設定する。
    /// </summary>
    public required string HeavyChargeEffect { get; set; }
    /// <summary>
    /// 強攻撃が満タンになった瞬間にPlayerの位置で一度だけ再生する、属性色のEffect Pathを取得または設定する。
    /// </summary>
    public required string HeavyChargeFullEffect { get; set; }
    /// <summary>
    /// 通常・強攻撃のTimelineとAnimationを進める倍率を取得または設定する。
    /// </summary>
    public required float AttackSpeed { get; set; }
    /// <summary>
    /// 通常・強攻撃の妖精へ掛ける属性のDamage倍率を取得または設定する。
    /// </summary>
    public required float DamageScale { get; set; }
    /// <summary>
    /// 強攻撃の満タンまでの行動秒数を取得または設定する。省略時は共通heavyCharge.fullSecondsを使う。
    /// </summary>
    public float? HeavyChargeFullSeconds { get; set; }
    /// <summary>
    /// スタミナの最大値を取得または設定する。
    /// </summary>
    public required float Stamina { get; set; }
    /// <summary>
    /// この属性の通常攻撃Comboの各段TimelineのPack内Pathを取得または設定する。空なら Profile の combo を使う。
    /// </summary>
    public List<string> Combo { get; set; } = [];
    /// <summary>
    /// 属性専用の強攻撃Timelineを取得または設定する。空なら共通のheavyComboを使う。
    /// </summary>
    public List<string> HeavyCombo { get; set; } = [];
    /// <summary>
    /// 通常・強攻撃の狙い探しと到達に共有する属性の射程（m）を取得または設定する。0なら近接照準と共通fairy.reachを使う。
    /// </summary>
    public float AimRange { get; set; }
    /// <summary>
    /// 非Lock-on時に敵を探す左右片側の水平角（度）を取得または設定する。上下の角度は制限しない。AimRangeが0より大きい時だけ使う。
    /// </summary>
    public float AimConeDegrees { get; set; } = 60.0f;
    /// <summary>
    /// この属性の通常攻撃が敵に当たった時に、当たった位置で実行するイベントを取得または設定する。
    /// </summary>
    public required List<TimelineEvent> HitEvents { get; set; }
    /// <summary>
    /// この属性の強攻撃が敵に当たった時に実行するイベントを取得または設定する。空なら属性演出なし。
    /// </summary>
    public required List<TimelineEvent> HeavyHitEvents { get; set; }
    /// <summary>
    /// 通常攻撃とスキルが共有する射程を解決する。属性のAimRangeが0なら共通fairy.reachを使う。
    /// </summary>
    /// <param name = "commonReach">属性が指定しない時に使う共通のfairy.reach（m）</param>
    /// <returns>この属性の妖精が届く3次元距離（m）</returns>
    public float ResolveAimRange(float commonReach) {

        return AimRange > 0.0f ? AimRange : commonReach;

    }
    /// <summary>
    /// 属性の補正・入力・イベントを検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "damage">Playerの攻撃Damage設定</param>
    public void Validate(string path, PlayerDamageSettings damage) {

        SettingsValidation.Require(UsageDifficulty is "C" or "B" or "A" or "S", $"{path}/{Id}.usageDifficulty", "C、B、A、Sのいずれかを指定してください。");
        SettingsValidation.NotNull(LightColor, $"{path}/{Id}.lightColor", "三つの0以上の値を指定してください。");
        SettingsValidation.Require(LightColor.Length == 3, $"{path}/{Id}.lightColor", "三つの0以上の値を指定してください。");
        foreach (float value in LightColor) {

            SettingsValidation.Number(value, $"{path}/{Id}.lightColor", 0.0f);

        }

        SettingsValidation.Text(Id, $"{path}.id");
        SettingsValidation.Text(SkillId, $"{path}.skillId");

        SettingsValidation.Text(DisplayName, path + ".displayName");
        SettingsValidation.Text(FairyEffect, path + ".fairyEffect");
        SettingsValidation.Text(HeavyTrailEffect, path + ".heavyTrailEffect");
        SettingsValidation.Text(HeavyChargeEffect, path + ".heavyChargeEffect");
        SettingsValidation.Text(HeavyChargeFullEffect, path + ".heavyChargeFullEffect");
        SettingsValidation.Number(AttackSpeed, path + ".attackSpeed", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(DamageScale, path + ".damageScale");
        SettingsValidation.Number(Stamina, path + ".stamina", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.NotNull(Combo, path + ".combo", "一覧を指定してください。");
        SettingsValidation.Require(!Combo.Any(string.IsNullOrWhiteSpace), path + ".combo", "空でないパスを指定してください。");
        SettingsValidation.NotNull(HeavyCombo, path + ".heavyCombo", "一覧を指定してください。");
        SettingsValidation.Require(HeavyCombo.Count == 0 || HeavyCombo.Count == HeavyComboSegmentCount,
            path + ".heavyCombo", "パスは指定しないか、二つ指定してください。");
        SettingsValidation.Require(!HeavyCombo.Any(string.IsNullOrWhiteSpace), path + ".heavyCombo", "空でないパスを指定してください。");
        SettingsValidation.Number(AimRange, path + ".aimRange");
        SettingsValidation.Number(AimConeDegrees, path + ".aimConeDegrees", 0.0f, 180.0f, inclusiveMinimum: false);
        SettingsValidation.NotNull(HitEvents, path + ".hitEvents", "一覧を指定してください。");
        SettingsValidation.NotNull(HeavyHitEvents, path + ".heavyHitEvents", "一覧を指定してください。");

        if (HeavyChargeFullSeconds is float fullSeconds) {

            SettingsValidation.Number(value: fullSeconds, path: path + ".heavyChargeFullSeconds", inclusiveMinimum: false);

        }

        ActionTimeline.ValidateEvents(HitEvents, null, path);
        damage.ValidateEvents(HitEvents, path);
        ActionTimeline.ValidateEvents(HeavyHitEvents, null, path);
        damage.ValidateEvents(HeavyHitEvents, path);

    }

}
