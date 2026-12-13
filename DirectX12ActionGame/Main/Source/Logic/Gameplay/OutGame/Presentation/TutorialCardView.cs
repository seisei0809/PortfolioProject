using System.Numerics;
using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// レッスンの名前やクリアの知らせを、画面の中央の帯に大きく出す。現れ具合に合わせて線を左右へ開く。
/// </summary>
internal sealed class TutorialCardView {

    /// <summary>
    /// 線を開き切った時の幅（基準解像度）を保持する。
    /// </summary>
    private const float RuleWidth = 620.0f;
    /// <summary>
    /// 名前を出す時の文字の色を保持する。
    /// </summary>
    private static readonly Vector4 TitleColor = Vector4.One;
    /// <summary>
    /// 見出しとクリアの文字の色を保持する。
    /// </summary>
    private static readonly Vector4 AccentColor = new(1.0f, 0.85f, 0.4f, 1.0f);
    /// <summary>
    /// 帯の下地を保持する。
    /// </summary>
    private readonly SpriteRenderer band;
    /// <summary>
    /// 上下の線を保持する。
    /// </summary>
    private readonly SpriteRenderer[] rules;
    /// <summary>
    /// 見出しの文字を保持する。
    /// </summary>
    private readonly TextRenderer caption;
    /// <summary>
    /// 大きな文字を保持する。
    /// </summary>
    private readonly TextRenderer title;

    /// <summary>
    /// Sceneに配置した部品を画面から取得する。
    /// </summary>
    /// <param name="canvas">画面</param>
    internal TutorialCardView(MenuCanvas canvas) {

        band = canvas.Rectangle("CardBand");
        rules = [canvas.Rectangle("CardRuleTop"), canvas.Rectangle("CardRuleBottom")];
        caption = canvas.Text("CardCaption");
        title = canvas.Text("CardTitle");
        Draw(null, 0.0f);

    }
    /// <summary>
    /// 今出す文字と現れ具合を反映する。
    /// </summary>
    /// <param name="card">出す文字。なければnull</param>
    /// <param name="opacity">現れ具合（0〜1）</param>
    internal void Draw(TutorialCard? card, float opacity) {

        bool visible = card is not null && opacity > 0.0f;
        foreach (SpriteRenderer sprite in rules.Append(band)) {

            sprite.Visible = visible;

        }
        caption.Visible = visible;
        title.Visible = visible;
        if (card is not { } shown || !visible) {

            return;

        }

        Vector4 accent = AccentColor with { W = opacity };
        band.Color = new Vector4(0.0f, 0.0f, 0.0f, 0.85f * opacity);
        foreach (SpriteRenderer rule in rules) {

            rule.Color = accent;
            rule.Layout.SetSize(new Vector2(Math.Max(RuleWidth * opacity, 1.0f), 3.0f), rule.GameObject.Scene!.LayoutBoard);

        }
        caption.Text = shown.Caption;
        caption.Color = accent;
        title.Text = shown.Title;
        title.Color = (shown.Clear ? AccentColor : TitleColor) with { W = opacity };

    }

}
