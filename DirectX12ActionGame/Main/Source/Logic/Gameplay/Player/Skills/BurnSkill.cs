namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 紅炎属性の炎を溜めて爆発させるスキル。対象ごとの炎の蓄積と爆発を管理する。
/// </summary>
internal sealed class BurnSkill : PlayerSkill {

    /// <summary>
    /// ジャスト回避の速度上昇と赤いオーラの寿命を管理する。
    /// </summary>
    private readonly TimedSpeedBoost _boost;

    /// <summary>
    /// 炎は合図の使用可否で即座に切り替わるため、充填の割合は持たない。
    /// </summary>
    protected override float ChargeRatio => 0.0f;

    /// <summary>
    /// 型付き設定を取得する。
    /// </summary>
    internal BurnSkillSettings Settings { get; }
    /// <summary>
    /// 独立した炎の管理部品を取得する。
    /// </summary>
    internal BurnStackTracker Stacks { get; }
    /// <summary>
    /// 空中で使用できるかを取得する。
    /// </summary>
    internal override bool AllowInAir => Settings.AllowInAir;
    /// <summary>
    /// 対象に炎があるかを取得する。
    /// </summary>
    internal override bool CanUse => Stacks.FindBurnTarget(Context.Combat.Target?.Character) is not null;
    /// <summary>
    /// 設定と独立部品を作る。
    /// </summary>
    /// <param name = "context">スキルが使う実行文脈</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    internal BurnSkill(PlayerSkillContext context, BurnSkillSettings settings) : base(settings.Id, context) {

        Settings = settings;
        Stacks = new BurnStackTracker(context, settings, context.Presentation.Visuals.Get(settings.VisualGroups[settings.MarkVisualRole]));
        _boost = new TimedSpeedBoost(context, settings.JustDodgeBoost);

    }
    /// <summary>
    /// 地上では合図、空中では即時発動を選ぶ。
    /// </summary>
    /// <returns>地上の状態。空中ならnull</returns>
    internal override IState<PlayerStateLifetime>? CreateActionState() {

        if (Context.Actions.IsAirborne) {

            return null;

        }

        return Context.Actions.Create<PlayerBurnState, BurnArguments>(new(this, Stacks.FindBurnTarget(Context.Combat.Target?.Character)));

    }
    /// <summary>
    /// 空中では状態を変えず即時に炎を爆発させる。
    /// </summary>
    internal override void Activate() => Stacks.ExplodeBurn(Stacks.FindBurnTarget(Context.Combat.Target?.Character));
    /// <summary>
    /// 炎の見た目と速度上昇の有効時間を進める。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal override void Tick(float deltaSeconds) {

        Stacks.Tick(deltaSeconds);
        _boost.Update(deltaSeconds);

    }
    /// <summary>
    /// 炎を初期化する。
    /// </summary>
    internal override void Reset() {

        Stacks.Reset();
        _boost.Cancel();

    }
    /// <summary>
    /// 死亡・無効化時に速度上昇とオーラを解除する。
    /// </summary>
    internal override void CancelJustDodgeBonus() => _boost.Cancel();
    /// <summary>
    /// 戦闘区間の終了で敵の炎の蓄積と表示を消す。
    /// </summary>
    internal override void EndEncounter() => Stacks.Reset();
    /// <summary>
    /// 命中した段が紅炎なら炎を宿す。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <param name = "heavy">強攻撃として扱うか</param>
    /// <param name = "isAttackElement">命中した段がこのスキルの属性か</param>
    internal override void OnAttackHit(Character target, bool heavy, bool isAttackElement) {

        if (isAttackElement) {

            Stacks.AddBurn(target, heavy ? Settings.StacksPerHeavyHit : Settings.StacksPerHit);

        }

    }
    /// <summary>
    /// 紅炎のジャスト回避で、追加の炎を与えずに速度上昇を開始する。
    /// </summary>
    /// <param name = "attacker">攻撃を発生させたCharacter</param>
    /// <param name = "isCurrentElement">このスキルの属性が現在選択中か</param>
    internal override void OnJustDodge(Character attacker, bool isCurrentElement) {

        if (isCurrentElement) {

            _boost.Activate();

        }

    }
    /// <summary>
    /// 指定対象の炎を数える。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <returns>炎の数</returns>
    internal override int CountStacks(Character target) => Stacks.BurnStacks(target);

}
