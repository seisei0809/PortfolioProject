namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 属性スキルの独立したStrategy。
/// </summary>
internal sealed class OrbSkill : PlayerSkill {

    /// <summary>
    /// 溜まり具合を保持する。
    /// </summary>
    private float _gauge;

    /// <summary>
    /// 型付き設定を取得する。
    /// </summary>
    internal OrbSkillSettings Settings { get; }
    /// <summary>
    /// 独立した投射部品を取得する。
    /// </summary>
    internal OrbProjectile Projectile { get; }
    /// <summary>
    /// 溜まり具合を取得する。
    /// </summary>
    internal float Gauge => _gauge;
    /// <summary>
    /// 空中で使用できるかを取得する。
    /// </summary>
    internal override bool AllowInAir => Settings.AllowInAir;
    /// <summary>
    /// 使用可能かを取得する。
    /// </summary>
    internal override bool CanUse => _gauge >= Settings.GaugeMaximum && !Projectile.IsFlying;
    /// <summary>
    /// HUD用の状態を取得する。
    /// </summary>
    internal override string StatusText => CanUse ? "準備OK" : $"{_gauge / Settings.GaugeMaximum * 100.0f:0}%";

    /// <summary>
    /// 設定と独立部品を作る。
    /// </summary>
    /// <param name = "context">Core・Asset・Input・Sceneの共有サービス</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    internal OrbSkill(PlayerSkillContext context, OrbSkillSettings settings) : base(settings.Id, context) {

        Settings = settings;
        Projectile = new OrbProjectile(context, settings, context.Visuals.Get(settings.VisualGroups["main"]));

    }
    /// <summary>
    /// 玉を溜める状態を返す。
    /// </summary>
    /// <returns>玉を溜める状態</returns>
    internal override IState<PlayerStateLifetime>? CreateActionState() => Context.States.Create<PlayerOrbState, OrbSkill>(this);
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
    internal override void OnAttackHit(Character target, bool heavy, bool isAttackElement) => _gauge = MathF.Min(Settings.GaugeMaximum, _gauge + (heavy ? Settings.GaugePerHeavyHit : Settings.GaugePerHit));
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
