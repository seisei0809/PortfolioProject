namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 一度跳んでから空中で時間を止め、空中の行動を練習する。何を押させ、何をできたとみなすかは派生が決める。
/// </summary>
internal abstract class AirTutorialLesson : TutorialLesson {

    /// <summary>
    /// 空中の指示を出したかを保持する。
    /// </summary>
    private bool prompted;
    /// <summary>
    /// 空中で必要な行動を実際に行えたかを保持する。
    /// </summary>
    private bool observed;

    /// <summary>
    /// 空中で出す案内を取得する。
    /// </summary>
    protected abstract string Message { get; }
    /// <summary>
    /// 空中で待つAction名を取得する。
    /// </summary>
    protected abstract string Action { get; }
    /// <summary>
    /// 空中の操作と同時に許可するAction名を取得する。
    /// </summary>
    protected virtual string[] AllowedWith => [];

    /// <summary>
    /// 最初のジャンプを時間停止で待つ。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Begin(TutorialSession session) => session.Prompt("まずジャンプしよう", "Jump");
    /// <summary>
    /// 十分に上昇した位置で止め、必要な空中行動が終わってから着地を待つ。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Tick(TutorialSession session) {

        PlayerTrainingSnapshot state = session.Snapshot;
        if (!prompted && state.JumpCount == 1) {

            session.Allow();

        }
        if (!prompted && state.JumpCount == 1 && session.Actor.Position.Y > 0.8f) {

            prompted = true;
            session.Prompt(Message, Action, AllowedWith);
            return;

        }
        if (prompted && !observed && Performed(state)) {

            observed = true;
            session.Allow();

        }
        Complete = observed && state.Grounded && state.Idle;

    }
    /// <summary>
    /// 練習する空中の行動を実際に行えたかを返す。
    /// </summary>
    /// <param name="state">練習相手から見たプレイヤーの状態</param>
    /// <returns>行えた場合はtrue</returns>
    protected abstract bool Performed(PlayerTrainingSnapshot state);

}
