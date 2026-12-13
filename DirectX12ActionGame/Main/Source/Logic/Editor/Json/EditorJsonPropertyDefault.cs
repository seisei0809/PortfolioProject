namespace Seisei3DActionGame.Editor;

/// <summary>
/// 編集された時だけ補う、JSONのプロパティの位置と初期値を保持する。
/// </summary>
internal sealed record EditorJsonPropertyDefault(string ObjectPointer, string Name, string JsonValue);
