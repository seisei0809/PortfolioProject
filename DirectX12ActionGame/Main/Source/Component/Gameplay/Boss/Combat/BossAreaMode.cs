namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 地面の予兆の表示範囲を切り替える種類。
/// </summary>
internal enum BossAreaMode {

    /// <summary>
    /// Profileで指定した攻撃の予兆だけを表示する。
    /// </summary>
    Default,
    /// <summary>
    /// すべての予兆を非表示にする。
    /// </summary>
    Hidden,
    /// <summary>
    /// すべての攻撃の予兆を表示する。
    /// </summary>
    All

}
