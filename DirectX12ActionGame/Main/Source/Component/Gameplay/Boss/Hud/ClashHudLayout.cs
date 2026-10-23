using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// せめぎあいのボタン表示の寸法・画像・色。BossClashHudがSerializeFieldから組み立て、ボタンや円環の表示部品へ渡す。
/// </summary>
/// <param name="NoteSize">ボタンの直径（UIの基準解像度でのPixel）</param>
/// <param name="ButtonY">ボタンを置く高さ（画面中央からの下方向のPixel）</param>
/// <param name="RingGap">ボタンの縁から円環の内側までの間隔（Pixel）</param>
/// <param name="RingTexture">ボタンの固定輪郭のTexture Asset Path</param>
/// <param name="DiscTexture">ボタンの円盤のTexture Asset Path</param>
/// <param name="ButtonColor">通常攻撃ボタンの色（RGBA）</param>
internal readonly record struct ClashHudLayout(float NoteSize, float ButtonY, float RingGap, string RingTexture, string DiscTexture, Vector4 ButtonColor);
