namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボタン一つの練習で、押下と実際の行動開始・終了を別々に確認する。
/// </summary>
internal sealed class ActionTutorialLesson : TutorialLesson {

    /// <summary>
    /// 短い案内を保持する。
    /// </summary>
    private readonly string message;
    /// <summary>
    /// 許可するActionを保持する。
    /// </summary>
    private readonly string action;
    /// <summary>
    /// 実際に開始できたかを調べる条件を保持する。
    /// </summary>
    private readonly Func<PlayerTrainingSnapshot, bool> started;
    /// <summary>
    /// 行動を実際に開始したことを保持する。
    /// </summary>
    private bool observed;

    /// <summary>
    /// 始める前に大きく出す練習の名前を取得する。
    /// </summary>
    internal override string Title { get; }
    /// <summary>
    /// 名前の後に、止めて読ませる説明を取得する。
    /// </summary>
    internal override string Explanation { get; }

    /// <summary>
    /// 共通の開始待ちと、行動に合った開始判定を受け取る。
    /// </summary>
    /// <param name="title">練習の名前</param>
    /// <param name="explanation">最初に読ませる説明</param>
    /// <param name="message">操作の案内</param>
    /// <param name="action">Action名</param>
    /// <param name="started">実際の行動開始の条件</param>
    internal ActionTutorialLesson(string title, string explanation, string message, string action, Func<PlayerTrainingSnapshot, bool> started) {

        Title = title;
        Explanation = explanation;
        this.message = message;
        this.action = action;
        this.started = started;

    }
    /// <summary>
    /// 時間を止めて、必要なボタンを見せる。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Begin(TutorialSession session) => session.Prompt(message, action);
    /// <summary>
    /// 行動開始後は追加入力を止め、着地して移動状態へ戻るまで待つ。
    /// </summary>
    /// <param name="session">進行先</param>
    internal override void Tick(TutorialSession session) {

        if (!observed && started(session.Snapshot)) {

            observed = true;
            session.Allow();

        }
        Complete = observed && session.Snapshot.Idle && session.Snapshot.Grounded;

    }

}
