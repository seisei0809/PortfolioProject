namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 戦闘開始時（と再戦時）の登場演出を担う部品の基底。付いていないボスは登場演出なしで待機から始める。
/// </summary>
public abstract class BossIntroSequence : BossSequence {

    /// <summary>
    /// 最初の開始で登場演出を再生するかを取得する。trueの場合、読み込み中のボスは着地点を記録して場外で待つ。
    /// </summary>
    internal abstract bool PlaysOnStart { get; }
    /// <summary>
    /// 再戦の開始で登場演出を再生するかを取得する。
    /// </summary>
    internal abstract bool PlaysOnRestart { get; }

}
