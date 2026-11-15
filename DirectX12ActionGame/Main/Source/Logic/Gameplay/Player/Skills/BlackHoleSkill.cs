namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 紫影属性のブラックホールを置くスキル。置く地点の目印とブラックホールの生成を管理する。
/// </summary>
internal sealed class BlackHoleSkill : PlayerSkill {

    /// <summary>
    /// 通常スキルから独立した回避特典の重力領域を保持する。
    /// </summary>
    private readonly GravityBindingField _gravity;

    /// <summary>
    /// 再使用待ちが明けるまでの進み具合を取得する。
    /// </summary>
    protected override float ChargeRatio => Settings.Cooldown > 0.0f ? 1.0f - Field.BlackHoleCooldownRemaining / Settings.Cooldown : 1.0f;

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
    /// 設定と独立部品を作る。
    /// </summary>
    /// <param name = "context">スキルが使う実行文脈</param>
    /// <param name = "settings">読み込み時に検証した行動または描画の設定</param>
    internal BlackHoleSkill(PlayerSkillContext context, BlackHoleSkillSettings settings) : base(settings.Id, context) {

        Settings = settings;
        Field = new BlackHoleField(context, settings, context.Presentation.Visuals.Get(settings.VisualGroups[PlayerKeys.VisualGroup.Main]));
        _gravity = new GravityBindingField(context, settings);

    }
    /// <summary>
    /// 詠唱状態を返す。
    /// </summary>
    /// <returns>詠唱状態</returns>
    internal override IState<PlayerStateLifetime>? CreateActionState() => Context.Actions.Create<PlayerBlackHoleState, BlackHoleSkill>(this);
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
    /// 戦闘区間の終了で継続攻撃と拘束を消し、再使用待ちは維持する。
    /// </summary>
    internal override void EndEncounter() => ReleaseRestraints();
    /// <summary>
    /// ブラックホールとジャスト回避の重力領域を消し、敵の拘束を解く。再使用待ちは維持する。
    /// </summary>
    internal override void ReleaseRestraints() {

        Field.Cancel();
        _gravity.Reset();

    }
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
