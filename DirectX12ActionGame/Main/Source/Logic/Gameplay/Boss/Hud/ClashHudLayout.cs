using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいのボタン表示の寸法・画像・色。BossClashHudがSerializeFieldから組み立て、ボタンや円環の表示部品へ渡す。
/// </summary>
/// <param name="NoteSize">ボタンの直径（UIの基準解像度でのPixel）</param>
/// <param name="ButtonY">ボタンを置く高さ（画面中央からの下方向のPixel）</param>
/// <param name="RingGap">ボタンの縁から円環の内側までの間隔（Pixel）</param>
/// <param name="ButtonColor">A/B/X/Y以外に使うボタンの色（RGBA）</param>
internal readonly record struct ClashHudLayout(float NoteSize, float ButtonY, float RingGap, Vector4 ButtonColor);
