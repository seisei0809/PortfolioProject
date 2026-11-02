namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキルから必要な行動Stateの生成と空中状態の読取りだけを受け付ける。
/// </summary>
internal sealed class SkillActions {

    /// <summary>
    /// 登録済みStateの生成元を保持する。StateMachineの直接変更は公開しない。
    /// </summary>
    private readonly PlayerStateFactory _states;
    /// <summary>
    /// 空中状態を読む対象を保持する。
    /// </summary>
    private readonly PlayerAirborne _air;

    /// <summary>
    /// 空中行動が続いているかを取得する。
    /// </summary>
    internal bool IsAirborne => _air.Active;

    /// <summary>
    /// 行動生成と空中状態の読取先を接続する。
    /// </summary>
    /// <param name="states">構築後に登録が固定されるState生成元</param>
    /// <param name="air">空中状態の所有者</param>
    internal SkillActions(PlayerStateFactory states, PlayerAirborne air) {

        _states = states;
        _air = air;

    }
    /// <summary>
    /// 型付き引数を対応するStateの生成元へ渡す。
    /// </summary>
    /// <typeparam name="TState">生成する行動State</typeparam>
    /// <typeparam name="TArguments">開始時の引数型</typeparam>
    /// <param name="arguments">開始時に確定した値</param>
    /// <returns>遷移先として使用するState</returns>
    internal TState Create<TState, TArguments>(TArguments arguments) where TState : class, IState<PlayerStateLifetime> => _states.Create<TState, TArguments>(arguments);

}
