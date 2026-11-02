using System.Numerics;

namespace Seisei3DActionGame.UI;

/// <summary>
/// 基準解像度上で解決したUIの左上と大きさ。
/// </summary>
/// <param name="Position">左上の座標</param>
/// <param name="Size">矩形の幅と高さ</param>
public readonly record struct UIRect(Vector2 Position, Vector2 Size);
