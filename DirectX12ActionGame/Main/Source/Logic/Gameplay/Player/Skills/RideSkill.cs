using System.Numerics;

namespace Seisei3DActionGame.Gameplay;
/// 閃光属性の群れに乗るスキル。乗っている間の群れの表示と、妖精の自動射撃を管理する。
/// <summary>
/// 属性スキルの独立したStrategy。
/// </summary>
internal sealed class RideSkill : PlayerSkill {

    /// <summary>
    /// 再使用待ちを保持する。
    /// </summary>
    private float _cooldown;
    /// <summary>
    /// 通常スキルと独立した同時反撃の飛行を保持する。
    /// </summary>
    private readonly FunnelLauncher _counter;

    /// <summary>
    /// 再使用待ちが明けるまでの進み具合を取得する。
    /// </summary>
    protected override float ChargeRatio => Settings.Cooldown > 0.0f ? 1.0f - _cooldown / Settings.Cooldown : 1.0f;

    /// <summary>
    /// 型付き設定を保持する。
    /// </summary>
    internal RideSkillSettings Settings { get; }
    /// <summary>
    /// 独立した射撃部品を取得する。
    /// </summary>
    internal FunnelLauncher Funnels { get; }
    /// <summary>
    /// 空中で使用できるかを取得する。
    /// </summary>
    internal override bool AllowInAir => Settings.AllowInAir;
    /// <summary>
    /// 自動で狙う敵の最大距離（m）を取得または設定する。属性の通常攻撃の妖精が届く距離と同じ値が入る。
    /// </summary>
    internal float ShotRange { get; }
    /// <summary>
    /// 使用可能かを取得する。
    /// </summary>
    internal override bool CanUse => _cooldown <= 0.0f;
    /// <summary>
    /// スキルの型付き設定と独立部品を保持する。
    /// </summary>
    /// <param name = "context">スキルが使う実行文脈</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    internal RideSkill(PlayerSkillContext context, RideSkillSettings settings) : base(settings.Id, context) {

        Settings = settings;
        ShotRange = context.Combat.ResolveShotRange(settings.Id);
        Funnels = new FunnelLauncher(context, settings, context.Presentation.Visuals.Get(settings.VisualGroups[PlayerKeys.VisualGroup.Projectiles]));
        IReadOnlyList<SkillVisual> counterVisuals = context.Presentation.Visuals.Get(settings.VisualGroups[PlayerKeys.VisualGroup.Counter]);
        SettingsValidation.Require(counterVisuals.Count == 0 || counterVisuals.Count >= settings.JustDodgeCounter.Count,
            settings.Id + ".counter", "表示プールの個数は反撃の個数以上にしてください。");
        _counter = new FunnelLauncher(context, settings, counterVisuals);

    }
    /// <summary>
    /// 再使用待ちの進捗を割合で設定する。
    /// </summary>
    /// <param name="ratio">0から1の使用準備の進捗</param>
    internal void SetCooldownProgress(float ratio) {

        SettingsValidation.Number(ratio, nameof(ratio), 0, 1);
        _cooldown = Settings.Cooldown * (1 - ratio);

    }
    /// <summary>
    /// 乗る動作を開始する状態を返す。
    /// </summary>
    /// <returns>乗る状態</returns>
    internal override IState<PlayerStateLifetime>? CreateActionState() => Context.Actions.Create<PlayerRideState, RideSkill>(this);
    /// <summary>
    /// 再使用待ちと飛行を進める。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal override void Tick(float deltaSeconds) {

        _cooldown = MathF.Max(0.0f, _cooldown - deltaSeconds);
        Funnels.Tick(deltaSeconds);
        _counter.Tick(deltaSeconds);

    }
    /// <summary>
    /// 状態と見た目を戻す。
    /// </summary>
    internal override void Reset() {

        _cooldown = 0.0f;
        Context.Presentation.Visuals.Get(Settings.VisualGroups[PlayerKeys.VisualGroup.Main]).FirstOrDefault()?.Hide();
        Funnels.Reset();
        _counter.Reset();

    }
    /// <summary>
    /// 所有者が終了した時に回避反撃の飛行だけを中止する。
    /// </summary>
    internal override void CancelJustDodgeBonus() => _counter.Reset();
    /// <summary>
    /// 乗る群れの表示位置を合わせる。
    /// </summary>
    /// <param name = "heldInAir">空中で行動を維持するか</param>
    internal void Show(bool heldInAir) {

        Context.Combat.Source.Sounds?.Play("skill_light_start", Context.Motion.Position);

        float offset = heldInAir ? -Settings.Height * (1.0f - Settings.SwarmHeightRatio) : Settings.Height * Settings.SwarmHeightRatio;
        Context.Presentation.Visuals.Get(Settings.VisualGroups[PlayerKeys.VisualGroup.Main]).FirstOrDefault()?.Show(Context.Motion.Position + Vector3.UnitY * offset);

    }
    /// <summary>
    /// 乗る群れの位置を更新する。
    /// </summary>
    /// <param name = "heldInAir">空中で行動を維持するか</param>
    internal void Move(bool heldInAir) {

        float offset = heldInAir ? -Settings.Height * (1.0f - Settings.SwarmHeightRatio) : Settings.Height * Settings.SwarmHeightRatio;
        Context.Presentation.Visuals.Get(Settings.VisualGroups[PlayerKeys.VisualGroup.Main]).FirstOrDefault()?.MoveTo(Context.Motion.Position + Vector3.UnitY * offset);

    }
    /// <summary>
    /// 群れを消して再使用待ちを始める。
    /// </summary>
    internal void End() {

        Context.Presentation.Visuals.Get(Settings.VisualGroups[PlayerKeys.VisualGroup.Main]).FirstOrDefault()?.Hide();
        _cooldown = Settings.Cooldown;

    }
    /// <summary>
    /// ジャスト回避で後方から全弾を同時に反撃させる。
    /// </summary>
    /// <param name = "attacker">攻撃を発生させたCharacter</param>
    /// <param name = "isCurrentElement">このスキルの属性が現在選択中か</param>
    internal override void OnJustDodge(Character attacker, bool isCurrentElement) {

        if (isCurrentElement) {

            _counter.LaunchCounter(attacker);

        }

    }

}
