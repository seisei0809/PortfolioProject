using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 正式ボスの調整値をまとめたJSON Asset。共通値、モデル、行動の選び方、攻撃、怯みとBreak、せめぎあい、カメラ、登場、ステージを持つ。
/// 攻撃そのものの時間設計（予兆・判定・演出）は各攻撃のTimeline JSONに書く。
/// </summary>
public sealed class BossProfile {

    /// <summary>
    /// HUDに表示するボス名を取得または設定する。
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
    /// <summary>
    /// 共通の調整値（陣営、HP、重力、Colliderの高さなど）を取得または設定する。
    /// </summary>
    public CharacterSettings Character { get; set; } = new();
    /// <summary>
    /// Modelの接地とClip名の設定を取得または設定する。
    /// </summary>
    public BossModelSettings Model { get; set; } = new();
    /// <summary>
    /// 移動と旋回の設定を取得または設定する。
    /// </summary>
    public BossMovementSettings Movement { get; set; } = new();
    /// <summary>
    /// 攻撃を選ぶ時の共通ルールを取得または設定する。
    /// </summary>
    public BossSelectionRules Selection { get; set; } = new();
    /// <summary>
    /// HPゲージ3分割の段階ごとの設定を取得または設定する。先頭が第1段階。
    /// </summary>
    public List<BossPhaseSettings> Phases { get; set; } = [];
    /// <summary>
    /// 使える攻撃の一覧を取得または設定する。
    /// </summary>
    public List<BossAttackSettings> Attacks { get; set; } = [];
    /// <summary>
    /// 怯みとBreakの設定を取得または設定する。
    /// </summary>
    public BossDefenseSettings Defense { get; set; } = new();
    /// <summary>
    /// 離れて削るだけにしないための距離・空中・隙の補正を取得または設定する。
    /// </summary>
    public BossPressureSettings Pressure { get; set; } = new();
    /// <summary>
    /// 攻撃Damageの参照表（名前から基準Damage）を取得または設定する。TimelineのstrikeイベントがdamageKeyで参照する。
    /// </summary>
    public Dictionary<string, float> Damage { get; set; } = [];
    /// <summary>
    /// せめぎあいの設定を取得または設定する。
    /// </summary>
    public BossQteSettings Qte { get; set; } = new();
    /// <summary>
    /// HPの区切りで入る膝つき・決めの一撃・のけぞりの演出の設定を取得または設定する。
    /// </summary>
    public BossPhaseBreakSettings PhaseBreak { get; set; } = new();
    /// <summary>
    /// 登場演出の設定を取得または設定する。
    /// </summary>
    public BossIntroSettings Intro { get; set; } = new();
    /// <summary>
    /// 撃破の演出を取得または設定する。
    /// </summary>
    public BossFinishSettings Finish { get; set; } = new();
    /// <summary>
    /// 怒り状態へ入る時の強化カットインの設定を取得または設定する。
    /// </summary>
    public BossEmpowerSettings Empower { get; set; } = new();
    /// <summary>
    /// 演出カメラの設定を取得または設定する。
    /// </summary>
    public BossCameraSettings Camera { get; set; } = new();
    /// <summary>
    /// 闘技場の設定を取得または設定する。
    /// </summary>
    public BossStageSettings Stage { get; set; } = new();
    /// <summary>
    /// コードから再生するEffekseer Effectを取得または設定する。
    /// </summary>
    public BossEffectSettings Effects { get; set; } = new();
    /// <summary>
    /// 判定の形から範囲表示を作る設定を取得または設定する。
    /// </summary>
    public BossAreaSettings Areas { get; set; } = new();
    /// <summary>
    /// 攻撃以外の動作のTimelineを取得または設定する。
    /// </summary>
    public BossTimelineSettings Timelines { get; set; } = new();
    /// <summary>
    /// Pack内PathのProfileを読み込み、各設定とTimelineの参照を検証する。
    /// </summary>
    /// <param name="assets">Pack内のAssetと描画Resourceの取得口</param>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    /// <returns>検証済みのProfile</returns>
    public static BossProfile Load(AssetManager assets, string logicalPath) {

        // ボスのTimelineを読む前に、ボス専用のイベント種類を登録する。
        BossTimelineEvents.EnsureRegistered();
        BossProfile profile = DataSerializer.Load<BossProfile>(assets, logicalPath);
        profile.Validate(assets, logicalPath);
        return profile;

    }
    /// <summary>
    /// 攻撃IDから攻撃の設定を取得する。
    /// </summary>
    /// <param name="id">攻撃ID</param>
    /// <returns>攻撃の設定</returns>
    public BossAttackSettings GetAttack(string id) => DataValidation.Required(Attacks.FirstOrDefault(attack => attack.Id == id), $"Boss attack id not found: {id}");

    /// <summary>
    /// 設定の範囲と参照を検証し、読み込んだTimelineのDamage参照も確認する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    private void Validate(AssetManager assets, string logicalPath) {

        SettingsValidation.Text(DisplayName, $"{logicalPath}.displayName");
        SettingsValidation.NotNull(Character, $"{logicalPath}.character", "character required");
        SettingsValidation.NotNull(Selection, $"{logicalPath}.selection", "selection required");
        SettingsValidation.NotNull(Phases, $"{logicalPath}.phases", "phases required");
        SettingsValidation.NotNull(Attacks, $"{logicalPath}.attacks", "attacks required");
        SettingsValidation.NotNull(Damage, $"{logicalPath}.damage", "damage required");

        Character.Validate(logicalPath);
        SettingsValidation.Part(Model, $"{logicalPath}.model");
        SettingsValidation.Part(Movement, $"{logicalPath}.movement");
        SettingsValidation.Require(Phases.Count == 3, $"{logicalPath}.phases", "exactly three phases required (one per health third)");
        SettingsValidation.Require(Attacks.Count > 0 && Attacks.All(attack => attack is not null) && Attacks.Select(attack => attack.Id).Distinct().Count() == Attacks.Count, $"{logicalPath}.attacks", "unique attack ids required");
        foreach (BossAttackSettings attack in Attacks) {

            attack.Validate($"{logicalPath}.attacks[{attack.Id}]");
            // 発射するwaveの数はTimelineを読んで一度だけ確かめる。攻撃の開始ごとには調べない。
            if (attack.FlyingSlash is not null) {

                FlyingSlashBossAttack.ValidateTimeline(attack, assets, $"{logicalPath}.attacks[{attack.Id}]");

            }

        }

        Selection.Validate($"{logicalPath}.selection", Attacks);
        for (int index = 0; index < Phases.Count; ++index) {

            BossPhaseSettings phase = DataValidation.Required(Phases[index], $"{logicalPath}.phases[{index}]: phase required");
            phase.Validate($"{logicalPath}.phases[{index}]", Attacks);

        }

        SettingsValidation.Part(Defense, $"{logicalPath}.defense");
        SettingsValidation.Part(Pressure, $"{logicalPath}.pressure");
        foreach ((string key, float value) in Damage) {

            SettingsValidation.Require(!string.IsNullOrWhiteSpace(key), $"{logicalPath}.damage", "damage key required");
            SettingsValidation.Number(value, $"{logicalPath}.damage.{key}", 0.0f);

        }

        SettingsValidation.Part(Qte, $"{logicalPath}.qte");
        SettingsValidation.Part(PhaseBreak, $"{logicalPath}.phaseBreak");
        SettingsValidation.Part(Intro, $"{logicalPath}.intro");
        SettingsValidation.Part(Finish, $"{logicalPath}.finish");
        SettingsValidation.Require(Attacks.Any(attack => attack.Id == Finish.Aerial.Opening.SlashAttack && attack.FlyingSlash is not null), $"{logicalPath}.finish.aerial.opening.slashAttack", "attack with flyingSlash settings required");
        SettingsValidation.Part(Empower, $"{logicalPath}.empower");
        SettingsValidation.Part(Camera, $"{logicalPath}.camera");
        SettingsValidation.Part(Stage, $"{logicalPath}.stage");
        SettingsValidation.Part(Effects, $"{logicalPath}.effects");
        SettingsValidation.Part(Areas, $"{logicalPath}.areas");
        Areas.ValidateDefaultAttacks($"{logicalPath}.areas", Attacks);
        SettingsValidation.Part(Timelines, $"{logicalPath}.timelines");
        ValidateTimelines(assets, logicalPath);

    }
    /// <summary>
    /// 参照するすべてのTimelineを読み込み、strikeイベントのdamageKeyがDamage表に存在することを確認する。
    /// </summary>
    /// <param name="assets">Pack内のAssetの取得口</param>
    /// <param name="logicalPath">Packから読むAssetの相対Path</param>
    private void ValidateTimelines(AssetManager assets, string logicalPath) {

        List<string> paths = [..Timelines.All(), Intro.LandingTimeline, Empower.Timeline, ..Attacks.SelectMany(attack => attack.TimelinePaths())];
        SettingsValidation.Require(Empower.ReleaseSeconds < ActionTimeline.Load(assets, Empower.Timeline).Duration, $"{logicalPath}.empower.releaseSeconds", "must be inside empower timeline");
        foreach (string path in paths) {

            ActionTimeline timeline = ActionTimeline.Load(assets, path);
            foreach (TimelineEvent timelineEvent in timeline.Events.Concat(timeline.Events.SelectMany(e => e.FinalEvents))) {

                if (timelineEvent is StrikeTimelineEvent strike && !Damage.ContainsKey(strike.DamageKey)) {

                    throw new InvalidDataException($"{path}: strike damageKey '{strike.DamageKey}' is not defined in {logicalPath}.damage");

                }
                if (timelineEvent is StrikeTimelineEvent area && !Areas.Styles.Any(style => style.Id.Equals(area.Shape, StringComparison.OrdinalIgnoreCase))) {

                    throw new InvalidDataException($"{path}: strike shape '{area.Shape}' has no area style in {logicalPath}.areas");

                }

            }

        }

    }

}
