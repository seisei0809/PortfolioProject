namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1つの属性の表示名、妖精の見た目、通常攻撃の型とスタミナの補正、命中時の演出。
/// </summary>
public sealed class ElementDefinition {

    /// <summary>
    /// 属性の識別子を取得または設定する。
    /// </summary>
    public string Id { get; set; } = string.Empty;
    /// <summary>
    /// 切り替えAction名を取得または設定する。
    /// </summary>
    public string InputAction { get; set; } = string.Empty;
    /// <summary>
    /// 対応するスキルの識別子を取得または設定する。
    /// </summary>
    public string SkillId { get; set; } = string.Empty;
    /// <summary>
    /// HUDに表示する名前を取得または設定する。
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
    /// <summary>
    /// 妖精のEffect JSONのPack内Pathを取得または設定する。
    /// </summary>
    public string FairyEffect { get; set; } = string.Empty;
    /// <summary>
    /// 強攻撃の爪の軌跡に使う属性色のEffect Pathを取得または設定する。
    /// </summary>
    public string HeavyTrailEffect { get; set; } = string.Empty;
    /// <summary>
    /// 強攻撃を溜めている間、足元で回し続ける属性色の渦のEffect Pathを取得または設定する。
    /// </summary>
    public string HeavyChargeEffect { get; set; } = string.Empty;
    /// <summary>
    /// 強攻撃が満タンになった瞬間にPlayerの位置で一度だけ再生する、属性色のEffect Pathを取得または設定する。
    /// </summary>
    public string HeavyChargeFullEffect { get; set; } = string.Empty;
    /// <summary>
    /// 通常攻撃のTimelineとAnimationを進める倍率を取得または設定する。
    /// </summary>
    public float AttackSpeed { get; set; } = 1.0f;
    /// <summary>
    /// 通常・強攻撃の妖精へ掛ける属性のDamage倍率を取得または設定する。
    /// </summary>
    public float DamageScale { get; set; } = 1.0f;
    /// <summary>
    /// 強攻撃の段だけに、通常の攻撃速度（AttackSpeed）へさらに掛ける倍率を取得または設定する。1なら通常攻撃と同じ速さ。
    /// </summary>
    public float HeavySpeedScale { get; set; } = 1.0f;
    /// <summary>
    /// 強攻撃の満タンまでの行動秒数を取得または設定する。省略時は共通heavyCharge.fullSecondsを使う。
    /// </summary>
    public float? HeavyChargeFullSeconds { get; set; }
    /// <summary>
    /// 通常・強攻撃の妖精の到達距離を取得または設定する。省略時はAimRange、さらに共通fairy.reachを使う。
    /// </summary>
    public float? FairyReach { get; set; }
    /// <summary>
    /// スタミナの最大値を取得または設定する。
    /// </summary>
    public float Stamina { get; set; } = 100.0f;
    /// <summary>
    /// この属性の通常攻撃Comboの各段TimelineのPack内Pathを取得または設定する。空なら Profile の combo を使う。
    /// </summary>
    public List<string> Combo { get; set; } = [];
    /// <summary>
    /// 属性専用の強攻撃Timelineを取得または設定する。空なら共通のheavyComboを使う。
    /// </summary>
    public List<string> HeavyCombo { get; set; } = [];
    /// <summary>
    /// 通常攻撃の狙いを探す距離（m）を取得または設定する。0なら近接の自動照準（lockOn.softLockRange）を使う。 0より大きい時は、Lock-on中の敵、いなければ正面の円錐内で一番近い敵を狙う。
    /// </summary>
    public float AimRange { get; set; }
    /// <summary>
    /// 正面の円錐で敵を探す時の、正面からの片側の角度（度）を取得または設定する。AimRangeが0より大きい時だけ使う。
    /// </summary>
    public float AimConeDegrees { get; set; } = 25.0f;
    /// <summary>
    /// この属性の通常攻撃が敵に当たった時に、当たった位置で実行するイベントを取得または設定する。
    /// </summary>
    public List<TimelineEvent> HitEvents { get; set; } = [];
    /// <summary>
    /// この属性の強攻撃が敵に当たった時に実行するイベントを取得または設定する。空なら属性演出なし。
    /// </summary>
    public List<TimelineEvent> HeavyHitEvents { get; set; } = [];

    /// <summary>
    /// 属性の補正・入力・イベントを検証する。
    /// </summary>
    /// <param name = "path">検証結果に添えるJSONの設定Path</param>
    /// <param name = "damage">Profileに置いた共通Damageの参照表</param>
    public void Validate(string path, PlayerDamageSettings damage) {

        if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(InputAction) || string.IsNullOrWhiteSpace(SkillId)) {

            throw new InvalidDataException($"Invalid element identity: {path}");

        }

        if (string.IsNullOrWhiteSpace(DisplayName) || string.IsNullOrWhiteSpace(FairyEffect) || string.IsNullOrWhiteSpace(HeavyTrailEffect) || string.IsNullOrWhiteSpace(HeavyChargeEffect) || string.IsNullOrWhiteSpace(HeavyChargeFullEffect) || !float.IsFinite(AttackSpeed) || AttackSpeed <= 0.0f || !float.IsFinite(DamageScale) || DamageScale < 0.0f || !float.IsFinite(HeavySpeedScale) || HeavySpeedScale <= 0.0f || !float.IsFinite(Stamina) || Stamina <= 0.0f || Combo is null || Combo.Any(string.IsNullOrWhiteSpace) || HeavyCombo is null || (HeavyCombo.Count != 0 && HeavyCombo.Count != 2) || HeavyCombo.Any(string.IsNullOrWhiteSpace) || !float.IsFinite(AimRange) || AimRange < 0.0f || !float.IsFinite(AimConeDegrees) || AimConeDegrees <= 0.0f || AimConeDegrees > 180.0f || HitEvents is null || HeavyHitEvents is null) {

            throw new InvalidDataException($"Invalid element values: {path}/{Id}");

        }

        if (HeavyChargeFullSeconds is float fullSeconds) {

            SettingsValidation.Number(value: fullSeconds, path: path + ".heavyChargeFullSeconds", inclusiveMinimum: false);

        }

        if (FairyReach is float reach) {

            SettingsValidation.Number(value: reach, path: path + ".fairyReach", inclusiveMinimum: false);

        }

        ActionTimeline.ValidateEvents(HitEvents, null, path);
        damage.ValidateEvents(HitEvents, path);
        ActionTimeline.ValidateEvents(HeavyHitEvents, null, path);
        damage.ValidateEvents(HeavyHitEvents, path);

    }

}
