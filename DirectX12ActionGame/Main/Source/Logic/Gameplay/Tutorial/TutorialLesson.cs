namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 一つの練習の開始と成否判定を担当する。
/// </summary>
internal abstract class TutorialLesson {

    /// <summary>
    /// 実際の行動まで完了したかを取得する。
    /// </summary>
    internal bool Complete { get; private protected set; }
    /// <summary>
    /// 前の段階の位置とロックオンを引き継ぐかを取得する。
    /// </summary>
    internal virtual bool PreservePlayerOnEntry => false;
    /// <summary>
    /// 始める前に大きく出す練習の名前を取得する。
    /// </summary>
    internal abstract string Title { get; }
    /// <summary>
    /// 名前の後に、止めて読ませる説明を取得する。空文字なら説明せずに始める。
    /// </summary>
    internal virtual string Explanation => string.Empty;
    /// <summary>
    /// 必要な操作と案内を設定する。
    /// </summary>
    /// <param name="session">操作と時間の接続先</param>
    internal abstract void Begin(TutorialSession session);
    /// <summary>
    /// 操作結果から練習を進める。
    /// </summary>
    /// <param name="session">操作と時間の接続先</param>
    internal abstract void Tick(TutorialSession session);

}
