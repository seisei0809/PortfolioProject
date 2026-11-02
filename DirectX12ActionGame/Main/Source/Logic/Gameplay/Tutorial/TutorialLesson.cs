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
