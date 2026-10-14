namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 表情の発信元・名前・優先度を持つ不変の要求。
/// </summary>
internal sealed record ExpressionRequest(object Source, string Expression, int Priority);
