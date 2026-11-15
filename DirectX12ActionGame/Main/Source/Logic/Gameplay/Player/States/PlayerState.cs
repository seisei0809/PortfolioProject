namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの全Stateの共通基底。表示・表情の参照と、他の行動との接続に関する答えを既定値付きで持つ。
/// </summary>
internal abstract class PlayerState : IState<PlayerStateLifetime> {

    /// <summary>
    /// HUDに表示する行動名を取得する。Variantで変わる派生Stateだけ上書きする。
    /// </summary>
    public virtual string DisplayName => Presentation.DisplayName;
    /// <summary>
    /// 表情の参照キーを取得する。
    /// </summary>
    public virtual string ExpressionKey => Presentation.Expression;
    /// <summary>
    /// 表情の優先度を取得する。
    /// </summary>
    public virtual int ExpressionPriority => Presentation.Priority;
    /// <summary>
    /// 属性の切替を止めるスキル行動かを取得する。
    /// </summary>
    public virtual bool IsSkill => false;
    /// <summary>
    /// 被弾で行動を中断させないかを取得する。
    /// </summary>
    public virtual bool PreventsFlinch => false;

    /// <summary>
    /// Profileで定義した表示名・表情・優先度を取得する。
    /// </summary>
    protected PlayerStatePresentation Presentation { get; }

    /// <summary>
    /// 回避中の実命中からジャスト回避の成立を許すかを取得する。
    /// </summary>
    internal virtual bool AllowsJustDodge => false;
    /// <summary>
    /// 攻撃中に、取消窓でスキルへ移れるかを取得する。
    /// </summary>
    internal virtual bool AllowsSkillCancel => false;
    /// <summary>
    /// 移動窓の距離を、開始時の固定方向ではなく現在の向きに沿って進めるかを取得する。
    /// </summary>
    internal virtual bool MovesAlongFacing => false;
    /// <summary>
    /// コンボの最終段の後でも、攻撃の先行入力で続きを出せるかを取得する。
    /// </summary>
    internal virtual bool AllowsFinalComboContinuation => false;
    /// <summary>
    /// 次の通常攻撃や回避へ、コンボと空中足場を引き継ぐ行動かを取得する。
    /// </summary>
    internal virtual bool CarriesComboState => false;
    /// <summary>
    /// チュートリアルへ伝える、現在の行動の分類を返す。
    /// </summary>
    internal virtual PlayerTrainingTraits TrainingTraits => default;
    /// <summary>
    /// 踏み切り前など、接地を着地として処理してはいけない間か。
    /// </summary>
    internal virtual bool DefersGroundContact => false;
    /// <summary>
    /// 接地した時に着地のClipへ切り替える行動か。
    /// </summary>
    internal virtual bool UsesLandingAnimation => false;

    /// <summary>
    /// Profileの表示設定を保持する。
    /// </summary>
    /// <param name = "presentation">この状態の表示・表情の設定</param>
    protected PlayerState(PlayerStatePresentation presentation) {

        Presentation = presentation;

    }

    /// <summary>
    /// 状態へ入った時の初期化を行う。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public abstract void Enter(PlayerStateLifetime owner);
    /// <summary>
    /// 状態中の1Frame分の更新と遷移判定を行う。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    public abstract void Tick(PlayerStateLifetime owner, float deltaSeconds);
    /// <summary>
    /// 状態から抜ける時の後始末を行う。
    /// </summary>
    /// <param name = "owner">状態が行動を実行するPlayerの共通Lifetime</param>
    public abstract void Exit(PlayerStateLifetime owner);

}
