using Seisei3DActionGame.Debugging;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Editor;

/// <summary>
/// 一つのFrameのImGui項目を組み立て、入力結果を対応する処理へ渡す。
/// </summary>
internal sealed class EditorPanel {

    /// <summary>
    /// 描画順に並ぶ項目を保持する。
    /// </summary>
    private readonly List<ToolUiItem> items = [];
    /// <summary>
    /// 項目に対応する入力処理を保持する。
    /// </summary>
    private readonly List<Action<double>?> handlers = [];
    /// <summary>
    /// 利用側が指定したウィンドウ名を保持する。
    /// </summary>
    private readonly string title;

    /// <summary>
    /// パネルと同じFrameへ時間軸を描画する処理を設定する。
    /// </summary>
    internal Action<CoreRuntime>? DrawTimeline { get; set; }
    /// <summary>
    /// 利用側が指定するタイトルでパネルを作る。
    /// </summary>
    /// <param name="title">ImGuiウィンドウの名前</param>
    internal EditorPanel(string title) {

        this.title = title;

    }
    /// <summary>
    /// 説明文を追加する。
    /// </summary>
    /// <param name="label">項目の日本語表示名</param>
    internal void Text(string label) => Add(new() { Label = label }, null);
    /// <summary>
    /// 一度だけ実行するボタンを追加する。
    /// </summary>
    /// <param name="label">項目の日本語表示名</param>
    /// <param name="action">押した時に呼ぶ処理</param>
    /// <param name="enabled">操作を受け付けるか</param>
    internal void Button(string label, Action action, bool enabled = true) => Add(new() { Kind = ToolUiKind.Button, Label = label, Enabled = enabled }, _ => action());
    /// <summary>
    /// 候補から一つを選ぶ項目を追加する。
    /// </summary>
    /// <param name="label">項目の日本語表示名</param>
    /// <param name="options">選択肢の一覧</param>
    /// <param name="selected">現在の選択番号</param>
    /// <param name="action">選び直した時に、選んだ番号を受け取る処理</param>
    internal void Choice(string label, string[] options, int selected, Action<int> action) => Add(new() { Kind = ToolUiKind.Choice, Label = label, Choices = options, Value = selected, Enabled = options.Length > 0 }, value => action((int)value));
    /// <summary>
    /// ONとOFFを切り替える項目を追加する。
    /// </summary>
    /// <param name="label">項目の日本語表示名</param>
    /// <param name="value">今の状態</param>
    /// <param name="action">切り替えた時に、新しい状態を受け取る処理</param>
    internal void Toggle(string label, bool value, Action<bool> action) => Add(new() { Kind = ToolUiKind.Toggle, Label = label, Value = value ? 1 : 0 }, next => action(next != 0));
    /// <summary>
    /// 数値の入力項目を追加する。
    /// </summary>
    /// <param name="label">項目の日本語表示名</param>
    /// <param name="value">今の値</param>
    /// <param name="step">数値を一度に増減する量</param>
    /// <param name="action">値を変えた時に、新しい値を受け取る処理</param>
    internal void Number(string label, double value, double step, Action<double> action) => Add(new() { Kind = ToolUiKind.Number, Label = label, Value = value, Step = step }, action);
    /// <summary>
    /// マウスの横ドラッグで連続して値を調整できる項目を追加する。
    /// </summary>
    /// <param name="label">表示名</param>
    /// <param name="value">現在値</param>
    /// <param name="step">1ピクセルで増減する値</param>
    /// <param name="action">変更後の値の通知先</param>
    internal void DragNumber(string label, double value, double step, Action<double> action)
        => Add(new() { Kind = ToolUiKind.DragNumber, Label = label, Value = value, Step = step }, action);
    /// <summary>
    /// 表示と通知先を同じ順に保持する。
    /// </summary>
    /// <param name="item">表示する項目</param>
    /// <param name="action">操作された時に新しい値を受け取る処理</param>
    private void Add(ToolUiItem item, Action<double>? action) {

        items.Add(item);
        handlers.Add(action);

    }

    /// <summary>
    /// パネルを描画してから、今回操作された項目だけを通知する。
    /// </summary>
    /// <param name="core">パネルを描画するCore</param>
    internal void Draw(CoreRuntime core) {

        core.DrawToolPanel(title, items);
        for (int index = 0; index < items.Count; ++index) {

            if (items[index].Changed) {

                handlers[index]?.Invoke(items[index].Value);

            }

        }
        DrawTimeline?.Invoke(core);

    }

}
