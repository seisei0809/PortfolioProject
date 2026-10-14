namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 表情を要求する行動部品の通知契約。
/// </summary>
internal interface IExpressionSource {

    /// <summary>
    /// 表情の要求が変わった時に通知する。
    /// </summary>
    event Action<ExpressionRequest>? ExpressionRequested;

}
