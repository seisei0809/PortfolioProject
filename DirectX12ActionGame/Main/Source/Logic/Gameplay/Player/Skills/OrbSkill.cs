namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 蒼球属性の溜めて投げるスキル。玉の溜めの表示と投射を管理する。
/// </summary>
internal sealed class OrbSkill : PlayerSkill {

    /// <summary>
    /// 溜まり具合を保持する。
    /// </summary>
    private float _gauge;

    /// <summary>
    /// 命中で溜まった割合を取得する。長押しの溜めは含めない。
    /// </summary>
    protected override float ChargeRatio => _gauge / Settings.GaugeMaximum;

    /// <summary>
    /// 型付き設定を取得する。
    /// </summary>
    internal OrbSkillSettings Settings { get; }
    /// <summary>
    /// 独立した投射部品を取得する。
    /// </summary>
    internal OrbProjectile Projectile { get; }
    /// <summary>
    /// 空中で使用できるかを取得する。
    /// </summary>
    internal override bool AllowInAir => Settings.AllowInAir;
    /// <summary>
    /// 使用可能かを取得する。
    /// </summary>
    internal override bool CanUse => _gauge >= Settings.GaugeMaximum && !Projectile.IsFlying;
    /// <summary>
    /// 設定と独立部品を作る。
    /// </summary>
    /// <param name = "context">スキルが使う実行文脈</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    internal OrbSkill(PlayerSkillContext context, OrbSkillSettings settings) : base(settings.Id, context) {

        Settings = settings;
        Projectile = new OrbProjectile(context, settings, context.Presentation.Visuals.Get(settings.VisualGroups[PlayerKeys.VisualGroup.Main]));

    }
    /// <summary>
    /// ゲージを最大値に対する割合で設定する。
    /// </summary>
    /// <param name="ratio">0から1の充填割合</param>
    internal void SetGaugeRatio(float ratio) {

        SettingsValidation.Number(ratio, nameof(ratio), 0, 1);
        _gauge = Settings.GaugeMaximum * ratio;

    }
    /// <summary>
    /// 玉を溜める状態を返す。
    /// </summary>
    /// <returns>玉を溜める状態</returns>
    internal override IState<PlayerStateLifetime>? CreateActionState() => Context.Actions.Create<PlayerOrbState, OrbSkill>(this);
    /// <summary>
    /// 投射部品を進める。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal override void Tick(float deltaSeconds) => Projectile.Tick(deltaSeconds);
    /// <summary>
    /// Gaugeと玉を初期化する。
    /// </summary>
    internal override void Reset() {

        _gauge = 0.0f;
        Projectile.Reset();

    }
    /// <summary>
    /// Gaugeを消費して玉を出す。
    /// </summary>
    internal void BeginCharge() {

        _gauge = 0.0f;
        Projectile.BeginOrbCharge();

    }
    /// <summary>
    /// 属性に関係なく命中した段からGaugeを得る。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <param name = "heavy">強攻撃として扱うか</param>
    /// <param name = "isAttackElement">命中した段がこのスキルの属性か</param>
    internal override void OnAttackHit(Character target, bool heavy, bool isAttackElement) {

        _gauge = MathF.Min(Settings.GaugeMaximum, _gauge + (heavy ? Settings.GaugePerHeavyHit : Settings.GaugePerHit));

    }
    /// <summary>
    /// ジャスト回避からGaugeを得る。
    /// </summary>
    /// <param name = "attacker">攻撃を発生させたCharacter</param>
    /// <param name = "isCurrentElement">このスキルの属性が現在選択中か</param>
    internal override void OnJustDodge(Character attacker, bool isCurrentElement) {

        if (isCurrentElement) {

            _gauge = MathF.Min(Settings.GaugeMaximum, _gauge + Settings.JustDodgeGauge);

        }

    }

}
