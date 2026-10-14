namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 属性スキルの独立したStrategy。
/// </summary>
internal sealed class BurnSkill : PlayerSkill {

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
    internal override bool CanUse => Stacks.FindBurnTarget(Context.LockOnTarget?.Character)is not null;
    /// <summary>
    /// HUD用の状態を取得する。
    /// </summary>
    internal override string StatusText => Context.LockOnTarget?.Character is Character target ? $"{Settings.MarkLabel} {Stacks.BurnStacks(target)}" : Settings.MarkLabel;

    /// <summary>
    /// 設定と独立部品を作る。
    /// </summary>
    /// <param name = "context">Core・Asset・Input・Sceneの共有サービス</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    internal BurnSkill(PlayerSkillContext context, BurnSkillSettings settings) : base(settings.Id, context) {

        Settings = settings;
        Stacks = new BurnStackTracker(context, settings, context.Visuals.Get(settings.VisualGroups[settings.MarkVisualRole]));

    }
    /// <summary>
    /// 地上では合図、空中では即時発動を選ぶ。
    /// </summary>
    /// <returns>地上の状態。空中ならnull</returns>
    internal override IState<PlayerStateLifetime>? CreateActionState() {

        if (Context.Air.Active) {

            return null;

        }

        return Context.States.Create<PlayerBurnState, BurnArguments>(new(this, Stacks.FindBurnTarget(Context.LockOnTarget?.Character)));

    }
    /// <summary>
    /// 空中では状態を変えず即時に炎を爆発させる。
    /// </summary>
    internal override void Activate() => Stacks.ExplodeBurn(Stacks.FindBurnTarget(Context.LockOnTarget?.Character));
    /// <summary>
    /// 炎の見た目を進める。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal override void Tick(float deltaSeconds) => Stacks.Tick(deltaSeconds);
    /// <summary>
    /// 炎を初期化する。
    /// </summary>
    internal override void Reset() => Stacks.Reset();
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
    /// ジャスト回避で攻撃者へ炎を宿す。
    /// </summary>
    /// <param name = "attacker">攻撃を発生させたCharacter</param>
    /// <param name = "isCurrentElement">このスキルの属性が現在選択中か</param>
    internal override void OnJustDodge(Character attacker, bool isCurrentElement) {

        if (isCurrentElement) {

            Stacks.AddBurn(attacker, Settings.JustDodgeStacks);

        }

    }
    /// <summary>
    /// 指定対象の炎を数える。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <returns>炎の数</returns>
    internal override int CountStacks(Character target) => Stacks.BurnStacks(target);

}
