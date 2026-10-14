namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 属性スキルの独立したStrategy。
/// </summary>
internal sealed class BlackHoleSkill : PlayerSkill {

    /// <summary>
    /// 通常スキルから独立した回避特典の重力領域を保持する。
    /// </summary>
    private readonly GravityBindingField _gravity;

    /// <summary>
    /// 型付き設定を取得する。
    /// </summary>
    internal BlackHoleSkillSettings Settings { get; }
    /// <summary>
    /// 独立したFieldを取得する。
    /// </summary>
    internal BlackHoleField Field { get; }
    /// <summary>
    /// 空中で使用できるかを取得する。
    /// </summary>
    internal override bool AllowInAir => Settings.AllowInAir;
    /// <summary>
    /// Fieldを作れるかを取得する。
    /// </summary>
    internal override bool CanUse => Field.BlackHoleReady;
    /// <summary>
    /// HUD用の状態を取得する。
    /// </summary>
    internal override string StatusText => Field.BlackHoleActive ? $"展開中 {Field.BlackHoleRemaining:0.0}秒" : CanUse ? "準備OK" : $"{Field.BlackHoleCooldownRemaining:0.0}秒";

    /// <summary>
    /// 設定と独立部品を作る。
    /// </summary>
    /// <param name = "context">Core・Asset・Input・Sceneの共有サービス</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    internal BlackHoleSkill(PlayerSkillContext context, BlackHoleSkillSettings settings) : base(settings.Id, context) {

        Settings = settings;
        Field = new BlackHoleField(context, settings, context.Visuals.Get(settings.VisualGroups["main"]));
        _gravity = new GravityBindingField(context, settings);

    }
    /// <summary>
    /// 詠唱状態を返す。
    /// </summary>
    /// <returns>詠唱状態</returns>
    internal override IState<PlayerStateLifetime>? CreateActionState() => Context.States.Create<PlayerBlackHoleState, BlackHoleSkill>(this);
    /// <summary>
    /// Fieldと待ちを進める。
    /// </summary>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal override void Tick(float deltaSeconds) {

        Field.Tick(deltaSeconds);
        _gravity.Tick(deltaSeconds);

    }
    /// <summary>
    /// Fieldと待ちを初期化する。
    /// </summary>
    internal override void Reset() {

        Field.Reset();
        _gravity.Reset();

    }
    /// <summary>
    /// 行動の所有者が終了した時に回避特典だけを解除する。
    /// </summary>
    internal override void CancelJustDodgeBonus() => _gravity.Reset();
    /// <summary>
    /// Field内の射撃倍率を取得する。
    /// </summary>
    /// <param name = "target">今回の攻撃またはスキルの相手</param>
    /// <returns>追加倍率</returns>
    internal override float DamageMultiplier(Character target) => Field.BlackHoleDamageMultiplier(target);
    /// <summary>
    /// ジャスト回避で通常スキルと独立した重力領域を展開する。
    /// </summary>
    /// <param name = "attacker">攻撃を発生させたCharacter</param>
    /// <param name = "isCurrentElement">このスキルの属性が現在選択中か</param>
    internal override void OnJustDodge(Character attacker, bool isCurrentElement) {

        if (isCurrentElement) {

            _gravity.Activate();

        }

    }

}
