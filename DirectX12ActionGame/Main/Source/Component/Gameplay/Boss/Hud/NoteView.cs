using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボタン1つ分の表示部品（固定輪郭、円盤、ボタン名）。現在のボタン・予告・案内の表示で同じ部品を使い回す。
/// </summary>
/// <param name="ring">固定輪郭のSpriteRenderer</param>
/// <param name="disc">円盤のSpriteRenderer</param>
/// <param name="label">ボタン名のTextRenderer</param>
internal sealed class NoteView(SpriteRenderer ring, SpriteRenderer disc, TextRenderer label) {

    /// <summary>
    /// 円盤の不透明度。
    /// </summary>
    private const float DiscAlpha = 0.85f;
    /// <summary>
    /// ボタン名の基準線を、文字の大きさの何割下へ置くかの割合。
    /// </summary>
    private const float TextBaselineRatio = 0.62f;
    /// <summary>
    /// 生成直後のボタン名の大きさ（Pixel）。
    /// </summary>
    private const float InitialFontSize = 44.0f;
    /// <summary>
    /// ボタン名の色（黒）。
    /// </summary>
    private static readonly Vector4 LabelColor = new(0.0f, 0.0f, 0.0f, 1.0f);

    /// <summary>
    /// 固定輪郭を取得する。
    /// </summary>
    internal SpriteRenderer Ring { get; } = ring;
    /// <summary>
    /// 円盤を取得する。
    /// </summary>
    internal SpriteRenderer Disc { get; } = disc;
    /// <summary>
    /// ボタン名を取得する。
    /// </summary>
    internal TextRenderer Label { get; } = label;
    /// <summary>
    /// 円盤、固定の輪郭とボタン名を持つ表示枠を作り、初期状態では隠す。
    /// </summary>
    /// <param name="scene">表示先のScene</param>
    /// <param name="name">表示枠の識別名</param>
    /// <param name="ringTexture">固定輪郭のTexture Asset Path</param>
    /// <param name="discTexture">円盤のTexture Asset Path</param>
    /// <returns>初期状態では隠した表示枠</returns>
    internal static NoteView Create(Scene scene, string name, string ringTexture, string discTexture) {

        GameObject holder = scene.CreateGameObject(name);
        SpriteRenderer ring = holder.AddComponent<SpriteRenderer>(sprite => sprite.Configure(ringTexture, UIAnchor.Center, 32));
        SpriteRenderer disc = holder.AddComponent<SpriteRenderer>(sprite => sprite.Configure(discTexture, UIAnchor.Center, 30));
        TextRenderer label = holder.AddComponent<TextRenderer>(text => text.Configure(UIAnchor.Center, TextHorizontalAlignment.Center, 31));
        label.FontSize = InitialFontSize;
        NoteView view = new(ring, disc, label);
        view.Hide();
        return view;

    }
    /// <summary>
    /// 円盤と固定輪郭を同じ位置と大きさで出し、中央にボタン名を描く。
    /// </summary>
    /// <param name="text">ボタン名</param>
    /// <param name="center">画面中央を基準とする中心（UIの基準座標）</param>
    /// <param name="size">円盤の直径</param>
    /// <param name="color">ボタンの色（RGBA）。円盤だけ不透明度を下げる</param>
    /// <param name="fontSize">ボタン名の大きさ</param>
    internal void Show(string text, Vector2 center, float size, Vector4 color, float fontSize) {

        Disc.Size = new Vector2(size);
        Disc.Position = center - new Vector2(size * 0.5f);
        Disc.Color = new Vector4(color.X, color.Y, color.Z, DiscAlpha);
        Disc.Visible = true;
        Ring.Size = new Vector2(size);
        Ring.Position = Disc.Position;
        Ring.Color = color;
        Ring.Visible = true;
        Label.Text = text;
        Label.FontSize = fontSize;
        Label.Position = center - Vector2.UnitY * fontSize * TextBaselineRatio;
        Label.Color = LabelColor;
        Label.Visible = true;

    }
    /// <summary>
    /// 部品を全て隠す。
    /// </summary>
    internal void Hide() {

        Ring.Visible = false;
        Disc.Visible = false;
        Label.Visible = false;

    }

}
