using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 説明の板の右下に、次へ進むボタンを小さく出す。文字数に合わせて円を横へ伸ばす。
/// </summary>
internal sealed class AdvanceHintView {

    /// <summary>
    /// ボタンの面の高さ（基準解像度）を保持する。
    /// </summary>
    private const float KeyHeight = 28.0f;
    /// <summary>
    /// 2文字を超えた時に、1文字ごとに横へ伸ばす量を保持する。
    /// </summary>
    private const float ExtraWidth = 11.0f;
    /// <summary>
    /// ボタンの面を保持する。
    /// </summary>
    private readonly SpriteRenderer key;
    /// <summary>
    /// ボタンの刻印を保持する。
    /// </summary>
    private readonly TextRenderer label;
    /// <summary>
    /// 「次へ」の文字を保持する。
    /// </summary>
    private readonly TextRenderer caption;

    /// <summary>
    /// Sceneに配置した部品を受け取る。
    /// </summary>
    /// <param name="key">ボタンの面</param>
    /// <param name="label">ボタンの刻印</param>
    /// <param name="caption">「次へ」の文字</param>
    internal AdvanceHintView(SpriteRenderer key, TextRenderer label, TextRenderer caption) {

        this.key = key;
        this.label = label;
        this.caption = caption;

    }
    /// <summary>
    /// 決定のボタンを、つないでいる機器の刻印で出す。
    /// </summary>
    /// <param name="action">決定の操作</param>
    /// <param name="layout">つないでいるゲームパッドの配置。キーボードならnull</param>
    /// <param name="time">点滅に使う秒数</param>
    internal void Show(InputAction action, GamepadLayout? layout, float time) {

        string text = InputLabels.For(action, layout);
        float alpha = 0.75f + 0.25f * MathF.Cos(time * 5.0f);
        Vector4 color = NoteView.FaceColor(action, Vector4.One);
        key.Color = color with { W = alpha };
        key.Layout.SetSize(new Vector2(KeyHeight + Math.Max(text.Length - 2, 0) * ExtraWidth, KeyHeight), key.GameObject.Scene!.LayoutBoard);
        label.Text = text;
        label.Color = new Vector4(0.0f, 0.0f, 0.0f, alpha);
        caption.Color = new Vector4(1.0f, 1.0f, 1.0f, alpha);
        SetVisible(true);

    }
    /// <summary>
    /// 全て隠す。
    /// </summary>
    internal void Hide() => SetVisible(false);
    /// <summary>
    /// 全ての部品の表示を切り替える。
    /// </summary>
    /// <param name="visible">出すか</param>
    private void SetVisible(bool visible) {

        key.Visible = visible;
        label.Visible = visible;
        caption.Visible = visible;

    }

}
