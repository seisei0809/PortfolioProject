namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// StateMachineへ登録する状態の開始・更新・終了契約を定義する。 遷移引数を持つ状態は毎回新しいInstanceへ固定する。
/// </summary>
/// <typeparam name = "TOwner">状態を所有するCharacterの型</typeparam>
internal interface IState<in TOwner> {

    /// <summary>
    /// HUDに表示する行動名を取得する。
    /// </summary>
    string DisplayName => GetType().Name;
    /// <summary>
    /// 属性の切替を止めるスキル行動かを取得する。
    /// </summary>
    bool IsSkill => false;
    /// <summary>
    /// 被弾時に行動を継続するかを取得する。
    /// </summary>
    bool PreventsFlinch => false;
    /// <summary>
    /// 表情のデータ参照キーを取得する。
    /// </summary>
    string ExpressionKey => "neutral";
    /// <summary>
    /// 表情の優先度を取得する。
    /// </summary>
    int ExpressionPriority => 0;

    /// <summary>
    /// 状態へ入った時の初期化を行う。
    /// </summary>
    /// <param name = "owner">状態機械が行動を実行する所有者</param>
    void Enter(TOwner owner);
    /// <summary>
    /// 状態中の1Frame分の更新と遷移判定を行う。
    /// </summary>
    /// <param name = "owner">状態機械が行動を実行する所有者</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    void Tick(TOwner owner, float deltaSeconds);
    /// <summary>
    /// 状態から抜ける時の後始末を行う。
    /// </summary>
    /// <param name = "owner">状態機械が行動を実行する所有者</param>
    void Exit(TOwner owner);

}
