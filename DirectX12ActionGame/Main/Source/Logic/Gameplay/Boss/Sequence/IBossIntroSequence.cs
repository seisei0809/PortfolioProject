namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 開始と再戦で登場演出を再生する条件を提供する。
/// </summary>
internal interface IBossIntroSequence : IBossSequence {

    /// <summary>
    /// 初回の登場演出を再生するかを取得する。
    /// </summary>
    bool PlaysOnStart { get; }
    /// <summary>
    /// 再戦の登場演出を再生するかを取得する。
    /// </summary>
    bool PlaysOnRestart { get; }

}
