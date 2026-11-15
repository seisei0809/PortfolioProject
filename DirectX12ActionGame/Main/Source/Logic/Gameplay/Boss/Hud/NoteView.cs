using System.Globalization;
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
    private const float DiscAlpha = 1.0f;
    /// <summary>
    /// ボタン名の基準線を、文字の大きさの何割下へ置くかの割合。
    /// </summary>
    private const float TextBaselineRatio = 0.62f;
    /// <summary>
    /// 円内の一行へ並べる文字要素の上限を保持する。
    /// </summary>
    private const int MaximumLineCharacters = 6;
    /// <summary>
    /// ボタン名の色（黒）。
    /// </summary>
    private static readonly Vector4 LabelColor = new(0.0f, 0.0f, 0.0f, 1.0f);
    /// <summary>
    /// 改行前の操作名を保持し、同じ案内を毎Frame組み直さない。
    /// </summary>
    private string? lastLabel;
    /// <summary>
    /// 中央へ揃える操作名の行数を保持する。
    /// </summary>
    private int labelLineCount = 1;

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
    /// Scene配置の円盤・輪郭・文字を参照し、初期状態では隠す。
    /// </summary>
    /// <param name="owner">3部品を参照するグループObject</param>
    /// <returns>配置済みの表示枠</returns>
    internal static NoteView Bind(GameObject owner) {

        GameObjectGroup group = owner.RequireComponent<GameObjectGroup>("NoteViewにはGameObjectGroupが必要です。");
        SpriteRenderer ring = group.GetMember(owner.Id + "/Ring").RequireComponent<SpriteRenderer>("操作案内ボタンの外周がありません。");
        SpriteRenderer disc = group.GetMember(owner.Id + "/Disc").RequireComponent<SpriteRenderer>("操作案内ボタンの円盤がありません。");
        TextRenderer label = group.GetMember(owner.Id + "/Label").RequireComponent<TextRenderer>("操作案内ボタンの文字表示がありません。");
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
    /// <param name="color">A/B/X/Y以外のボタンの色（RGBA）。円盤は不透明で表示する</param>
    /// <param name="fontSize">ボタン名の大きさ</param>
    internal void Show(string text, Vector2 center, float size, Vector4 color, float fontSize) {

        RectTransform frame = Disc.Layout.Parent
            ?? throw new InvalidDataException("NoteViewには親のRectTransformが必要です。");
        color = ResolveButtonColor(text, color);
        frame.Position = center;
        frame.SetSize(new Vector2(size), Disc.GameObject.Scene!.LayoutBoard);
        Disc.Color = new Vector4(color.X, color.Y, color.Z, DiscAlpha);
        Disc.Visible = true;
        Ring.Color = color;
        Ring.Visible = true;
        if (text != lastLabel) {

            lastLabel = text;
            Label.Text = WrapLabel(text);
            labelLineCount = Label.Text.Count(character => character == '\n') + 1;

        }
        // 複数行を一つの矩形として中央へ置き、行数が多い場合も円の高さへ収める。
        float fittedFontSize = Math.Min(fontSize, size * 0.75f / labelLineCount);
        Label.FontSize = fittedFontSize;
        Label.Layout.SetSize(new Vector2(0, fittedFontSize * labelLineCount), Label.GameObject.Scene!.LayoutBoard);
        Label.Position = Vector2.UnitY * fittedFontSize * (0.5f - TextBaselineRatio);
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

    /// <summary>
    /// 操作が割り当てられたパッドの面ボタンの色を返す。キーボードの表記で表示する時も、同じ操作は同じ色にそろえる。
    /// </summary>
    /// <param name="action">案内する操作</param>
    /// <param name="fallback">面ボタン以外へ割り当てられた操作の色</param>
    /// <returns>円盤と輪郭へ適用する色</returns>
    internal static Vector4 FaceColor(InputAction action, Vector4 fallback) => ResolveButtonColor(InputLabels.For(action, GamepadLayout.Xbox), fallback);
    /// <summary>
    /// 表示する刻印に合わせ、四つのフェイスボタンの色を揃える。
    /// </summary>
    /// <param name="text">接続機器の表記へ変換したボタン名</param>
    /// <param name="fallback">該当する刻印がない場合の色</param>
    /// <returns>円盤と輪郭へ適用する色</returns>
    private static Vector4 ResolveButtonColor(string text, Vector4 fallback) => text switch {

        "A" => new Vector4(0.0f, 1.0f, 0.0f, 1.0f),
        "B" => new Vector4(1.0f, 0.0f, 0.0f, 1.0f),
        "X" => new Vector4(0.0f, 0.5f, 1.0f, 1.0f),
        "Y" => new Vector4(1.0f, 1.0f, 0.0f, 1.0f),
        _ => fallback

    };
    /// <summary>
    /// 操作名の意味の区切りで改行し、さらに長い行は文字要素を壊さず分割する。
    /// </summary>
    /// <param name="text">機器に応じた操作名</param>
    /// <returns>円内で表示する複数行の文字列</returns>
    private static string WrapLabel(string text) {

        string formatted = text.Replace("スティック押込", "スティック\n押込", StringComparison.Ordinal)
            .Replace("ホイール押込", "ホイール\n押込", StringComparison.Ordinal)
            .Replace(" / ", " /\n", StringComparison.Ordinal);
        List<string> lines = [];
        foreach (string line in formatted.Split('\n')) {

            int[] elements = StringInfo.ParseCombiningCharacters(line);
            if (elements.Length == 0) {

                lines.Add(string.Empty);
                continue;

            }
            for (int index = 0; index < elements.Length; index += MaximumLineCharacters) {

                int end = index + MaximumLineCharacters < elements.Length ? elements[index + MaximumLineCharacters] : line.Length;
                lines.Add(line[elements[index]..end]);

            }

        }
        return string.Join('\n', lines);

    }

}
