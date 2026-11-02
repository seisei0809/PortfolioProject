using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 時間制限のないボタン（演出の決めの一撃の合図と、最後の放出）の表示。円盤とボタン名だけを、与えられた位置へ描く。
/// </summary>
internal sealed class ActionPromptView {

    /// <summary>
    /// ボタンの名前の大きさ（Pixel）。
    /// </summary>
    private const float PromptLabelFontSize = 44.0f;
    /// <summary>
    /// ボタンの表示枠を保持する。
    /// </summary>
    private readonly NoteView _view;
    /// <summary>
    /// ボタンの寸法・画像・色を保持する。
    /// </summary>
    private readonly ClashHudLayout _layout;
    /// <summary>
    /// 選択機器に合う刻印を読む入力窓口を保持する。
    /// </summary>
    private readonly Input _input;

    /// <summary>
    /// ボタンの表示枠と寸法を受け取る。
    /// </summary>
    /// <param name="view">ボタンの表示枠</param>
    /// <param name="input">使用機器の読取先</param>
    /// <param name="layout">ボタンの寸法・画像・色</param>
    internal ActionPromptView(NoteView view, ClashHudLayout layout, Input input) {

        _view = view;
        _layout = layout;
        _input = input;

    }
    /// <summary>
    /// 入力機器に合わせたボタン名を、指定の位置に描く。
    /// </summary>
    /// <param name="prompt">位置と入力機器の表示情報</param>
    internal void Draw(BossActionPrompt prompt) {

        string label = InputLabels.For(_input, "Attack");
        _view.Show(label, prompt.Offset, _layout.NoteSize, _layout.ButtonColor,
            label.Length > 2 ? PromptLabelFontSize * 0.5f : PromptLabelFontSize);

    }

}
