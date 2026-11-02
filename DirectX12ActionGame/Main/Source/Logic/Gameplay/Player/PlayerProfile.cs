using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの調整値をまとめたJSON Asset。キャラクター共通値、移動、入力、Animation、Lock-on、妖精、属性、スキル、 ジャスト回避、行動Timelineを持つ。Sceneには参照するProfileのPathだけを置き、調整値はこのファイルで変更する。
/// </summary>
public sealed class PlayerProfile {

    /// <summary>
    /// 表情とまばたきの定義を取得または設定する。
    /// </summary>
    public FaceSettings Face { get; set; } = new();
    /// <summary>
    /// 共通行動のScene Visual Group設定を取得または設定する。
    /// </summary>
    public PlayerVisualSettings Visuals { get; set; } = new();
    /// <summary>
    /// State型名に対応する表示名と表情を取得または設定する。
    /// </summary>
    public Dictionary<string, PlayerStatePresentation> States { get; set; } = [];
    /// <summary>
    /// 共通Characterの設定を取得または設定する。
    /// </summary>
    public CharacterSettings Character { get; set; } = new();
    /// <summary>
    /// 開始時の属性を取得または設定する。
    /// </summary>
    public string StartElement { get; set; } = string.Empty;
    /// <summary>
    /// 移動設定を取得または設定する。
    /// </summary>
    public PlayerMovementSettings Movement { get; set; } = new();
    /// <summary>
    /// ジャンプと空中行動の設定を取得または設定する。
    /// </summary>
    public PlayerJumpSettings Jump { get; set; } = new();
    /// <summary>
    /// 入力設定を取得または設定する。
    /// </summary>
    public PlayerInputSettings Input { get; set; } = new();
    /// <summary>
    /// 状態ごとのAnimation名を取得または設定する。
    /// </summary>
    public PlayerAnimationSettings Animations { get; set; } = new();
    /// <summary>
    /// Lock-on設定を取得または設定する。
    /// </summary>
    public PlayerLockOnSettings LockOn { get; set; } = new();
    /// <summary>
    /// 妖精の調整値を取得または設定する。
    /// </summary>
    public PlayerFairySettings Fairy { get; set; } = new();
    /// <summary>
    /// 足の高さ合わせの設定を取得または設定する。
    /// </summary>
    public PlayerGroundingSettings Grounding { get; set; } = new();
    /// <summary>
    /// 属性ごとの補正を取得または設定する。
    /// </summary>
    public ElementRegistry Elements { get; set; } = new();
    /// <summary>
    /// 通常・強攻撃とスキルの基準Damageを取得または設定する。
    /// </summary>
    public PlayerDamageSettings Damage { get; set; } = new();
    /// <summary>
    /// スタミナの設定を取得または設定する。
    /// </summary>
    public PlayerStaminaSettings Stamina { get; set; } = new();
    /// <summary>
    /// 属性ごとのスキル設定を取得または設定する。
    /// </summary>
    public SkillRegistry Skills { get; set; } = [];
    /// <summary>
    /// ジャスト回避の演出と動きの設定を取得または設定する。
    /// </summary>
    public PlayerJustDodgeSettings JustDodge { get; set; } = new();
    /// <summary>
    /// 被弾したときの動きの設定を取得または設定する。
    /// </summary>
    public PlayerHitReactionSettings HitReaction { get; set; } = new();
    /// <summary>
    /// 通常攻撃Comboの各段TimelineのPack内Pathを取得または設定する。属性が個別のComboを持たない時に使う。
    /// </summary>
    public List<string> Combo { get; set; } = [];
    /// <summary>
    /// 強攻撃Comboの共通Timeline Pathを取得または設定する。
    /// </summary>
    public List<string> HeavyCombo { get; set; } = [];
    /// <summary>
    /// 強攻撃の溜めの設定を取得または設定する。
    /// </summary>
    public PlayerHeavyChargeSettings HeavyCharge { get; set; } = new();
    /// <summary>
    /// 最終段後の攻撃再開待ちを秒で取得または設定する。
    /// </summary>
    public float ComboCooldownSeconds { get; set; }
    /// <summary>
    /// 強攻撃を含むコンボの終了後、次の強攻撃だけを待つ秒数を取得または設定する。移動と通常攻撃は制限しない。
    /// </summary>
    public float HeavyComboCooldownSeconds { get; set; }
    /// <summary>
    /// 回避TimelineのPack内Pathを取得または設定する。
    /// </summary>
    public string Dodge { get; set; } = string.Empty;
    /// <summary>
    /// 被弾TimelineのPack内Pathを取得または設定する。
    /// </summary>
    public string Hit { get; set; } = string.Empty;
    /// <summary>
    /// Pack内PathのProfileを読み込んで検証する。
    /// </summary>
    /// <param name = "assets">Pack内のAssetと描画Resourceの取得口</param>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    /// <returns>検証済みのProfile</returns>
    public static PlayerProfile Load(AssetManager assets, string logicalPath) {

        PlayerProfile profile = DataSerializer.Load<PlayerProfile>(assets, logicalPath);
        profile.Validate(logicalPath);
        return profile;

    }
    /// <summary>
    /// 指定した属性の通常攻撃Comboに使うTimelineのPathを返す。属性が個別に持たなければ共通のComboを返す。
    /// </summary>
    /// <param name = "element">開始時点の属性設定の取得口</param>
    /// <returns>各段TimelineのPack内Path</returns>
    public IReadOnlyList<string> ComboFor(string element) {

        List<string> own = Elements.Get(element).Combo;
        return own.Count > 0 ? own : Combo;

    }
    /// <summary>
    /// 属性専用の強攻撃Pathがあれば優先し、なければ共通の強攻撃を返す。
    /// </summary>
    /// <param name = "element">開始時点の属性設定の取得口</param>
    /// <returns>強攻撃Timeline Pathの一覧</returns>
    public IReadOnlyList<string> HeavyComboFor(string element) {

        List<string> own = Elements.Get(element).HeavyCombo;
        return own.Count > 0 ? own : HeavyCombo;

    }

    /// <summary>
    /// 数値の範囲と必須項目を検証する。
    /// </summary>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    private void Validate(string logicalPath) {

        SettingsValidation.Part(Character, logicalPath + ".character");
        SettingsValidation.Part(Movement, logicalPath + ".movement");
        SettingsValidation.Part(Jump, logicalPath + ".jump");
        SettingsValidation.Part(Input, logicalPath + ".input");
        SettingsValidation.Part(Animations, logicalPath + ".animations");
        SettingsValidation.Part(LockOn, logicalPath + ".lockOn");
        SettingsValidation.Part(Fairy, logicalPath + ".fairy");
        SettingsValidation.Part(Grounding, logicalPath + ".grounding");
        SettingsValidation.Part(Stamina, logicalPath + ".stamina");
        SettingsValidation.Part(HitReaction, logicalPath + ".hitReaction");
        SettingsValidation.Part(JustDodge, logicalPath + ".justDodge");
        SettingsValidation.Part(Face, logicalPath + ".face");
        SettingsValidation.Part(Visuals, logicalPath + ".visuals");
        SettingsValidation.Part(HeavyCharge, logicalPath + ".heavyCharge");
        SettingsValidation.Part(Damage, logicalPath + ".damage");
        SettingsValidation.Text(StartElement, logicalPath + ".startElement");
        SettingsValidation.Text(Dodge, logicalPath + ".dodge");
        SettingsValidation.Text(Hit, logicalPath + ".hit");
        SettingsValidation.Number(value: ComboCooldownSeconds, path: logicalPath + ".comboCooldownSeconds");
        SettingsValidation.Number(value: HeavyComboCooldownSeconds, path: logicalPath + ".heavyComboCooldownSeconds");
        SettingsValidation.Require(Combo is { Count: > 0 } && !Combo.Any(string.IsNullOrWhiteSpace),
            logicalPath + ".combo", "タイムラインのパスを指定してください。");
        SettingsValidation.Require(HeavyCombo is { Count: ElementDefinition.HeavyComboSegmentCount } && !HeavyCombo.Any(string.IsNullOrWhiteSpace),
            logicalPath + ".heavyCombo", "タイムラインのパスを二つ指定してください。");
        SettingsValidation.NotNull(States, logicalPath + ".states", "状態ごとの演出一覧を指定してください。");
        foreach (Type stateType in PlayerStateRegistry.StateTypes) {

            SettingsValidation.Require(States.TryGetValue(stateType.Name,
                out PlayerStatePresentation? presentation) && presentation is not null,
                logicalPath + ".states." + stateType.Name, "演出を指定してください。");
            States[stateType.Name].Validate(Face, logicalPath + ".states." + stateType.Name);

        }

        Face.ValidateEvents(Fairy.JustDodge.Concat(HeavyCharge.FullEvents).Concat(HeavyCharge.ReleaseEvents), logicalPath);
        ActionTimeline.ValidateEvents(Fairy.JustDodge, null, logicalPath);
        Damage.ValidateEvents(Fairy.JustDodge, logicalPath);
        Damage.ValidateEvents(HeavyCharge.FullEvents, logicalPath);
        Damage.ValidateEvents(HeavyCharge.ReleaseEvents, logicalPath);
        ValidateElementsAndSkills(logicalPath);

    }
    /// <summary>
    /// 登録された属性とスキルを順に検証する。
    /// </summary>
    /// <param name = "logicalPath">Packから読むAssetの相対Path</param>
    private void ValidateElementsAndSkills(string logicalPath) {

        SettingsValidation.NotNull(Elements, logicalPath + ".elements", "属性の設定を指定してください。");
        SettingsValidation.NotNull(Skills, logicalPath + ".skills", "スキルの設定を指定してください。");
        Elements.Validate(StartElement, logicalPath + ".elements");
        Skills.Validate(logicalPath + ".skills");
        foreach (SkillSettings skill in Skills) {

            skill.Validate(logicalPath, Damage);
            skill.ValidateExpressions(Face, logicalPath + ".skills." + skill.Id);
            foreach (string group in skill.VisualGroups.Values) {

                SettingsValidation.Require(Visuals.Pools.Any(pool => string.Equals(pool.Group, group, StringComparison.OrdinalIgnoreCase)),
                    logicalPath + ".skills." + skill.Id + ".visualGroups", $"未登録のプレイヤー表示グループです: {group}");

            }

        }

        foreach (ElementDefinition element in Elements) {

            element.Validate(logicalPath, Damage);
            Face.ValidateEvents(element.HitEvents.Concat(element.HeavyHitEvents), logicalPath);
            if (!Skills.Any(s => string.Equals(s.Id, element.SkillId, StringComparison.OrdinalIgnoreCase))) {

                throw new InvalidDataException($"属性{element.Id}のスキル{element.SkillId}は未登録です: {logicalPath}");

            }

        }

    }

}
