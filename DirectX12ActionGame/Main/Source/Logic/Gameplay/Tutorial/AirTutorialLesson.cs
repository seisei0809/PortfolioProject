namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 一度跳んでから空中で時間を止め、二段目または空中回避を練習する。
/// </summary>
internal sealed class AirTutorialLesson : TutorialLesson {

    /// <summary>
    /// 空中で出す案内を保持する。
    /// </summary>
    private readonly string message;
    /// <summary>
    /// 空中で待つActionを保持する。
    /// </summary>
    private readonly string action;
    /// <summary>
    /// 空中の指示を出したかを保持する。
    /// </summary>
    private bool prompted;
    /// <summary>
    /// 空中で必要な行動を実際に行えたかを保持する。
    /// </summary>
    private bool observed;

    /// <summary>
    /// 空中で練習する操作を受け取る。
    /// </summary>
    /// <param name="message">案内</param>
    /// <param name="action">Action名</param>
    internal AirTutorialLesson(string message, string action) {

        this.message = message;
        this.action = action;

    }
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
            session.Prompt(message, action, action == "Dodge" ? ["Move"] : []);
            return;

        }
        if (prompted && !observed && (action == "Jump" ? state.JumpCount >= 2 : state.Dodge)) {

            observed = true;
            session.Allow();

        }
        Complete = observed && state.Grounded && state.Idle;

    }

}
