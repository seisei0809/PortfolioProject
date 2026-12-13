using Seisei3DActionGame.Debugging;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Editor;

/// <summary>
/// 台本と攻撃で共通のキー選択、移動、編集履歴を扱う。
/// </summary>
internal sealed class EditorTimelineEditor {

    /// <summary>
    /// 拡大率を保持する時間軸の表示部品。
    /// </summary>
    private readonly ToolTimelineView view = new();
    /// <summary>
    /// 現在の文書で確定した変更を保持する。
    /// </summary>
    private readonly List<(string Before, string After)> undo = [];
    /// <summary>
    /// 元に戻した後でやり直せる変更を保持する。
    /// </summary>
    private readonly List<(string Before, string After)> redo = [];
    /// <summary>
    /// 数値の連続ドラッグを一つの履歴にまとめるため、直前の項目を保持する。
    /// </summary>
    private string? previousField;
    /// <summary>
    /// 直前の連続入力が採用された時刻を保持する。
    /// </summary>
    private long previousEdit;
    /// <summary>
    /// 編集する文書のパスを保持する。
    /// </summary>
    private string path = "";
    /// <summary>
    /// 前のFrameに時間軸へ反映したJSONを保持する。
    /// </summary>
    private string text = "";
    /// <summary>
    /// 元JSONのキーと表示トラックの対応を保持する。
    /// </summary>
    private EditorTimelineDocument? document;
    /// <summary>
    /// 選んだキーが元JSONで占める位置を保持する。
    /// </summary>
    private string? selected;
    /// <summary>
    /// ドラッグ時に30fpsへ吸着するかを保持する。
    /// </summary>
    private bool snap = true;

    /// <summary>
    /// 今のキーを取得する。未選択の場合はnull。
    /// </summary>
    internal EditorTimelineKey? Selected => document?.Keys.Find(key => key.Pointer == selected);
    /// <summary>
    /// 時間軸の全体の長さを取得する。
    /// </summary>
    internal float Duration => document?.Duration ?? 0.0f;
    /// <summary>
    /// 文書に時間軸へ表示できるキーがあるかを取得する。
    /// </summary>
    internal bool HasKeys => document?.Keys.Count > 0;

    /// <summary>
    /// 編集履歴と表示範囲を保ってキーの選択を外す。
    /// </summary>
    internal void ClearSelection() => selected = null;

    /// <summary>
    /// 文書が変わったときだけ、描画するトラックとキーを作り直す。
    /// </summary>
    /// <param name="source">編集中のJSONパス</param>
    /// <param name="contents">現在のJSON</param>
    /// <param name="tracks">利用側が指定した表示対象</param>
    internal void Bind(string source, string contents, IReadOnlyList<EditorTimelineTrack> tracks) {

        if (path != source) {

            Clear();
            path = source;

        }
        if (document is null || !ReferenceEquals(contents, text)) {

            text = contents;
            document = new EditorTimelineDocument(contents, tracks);

        }

    }
    /// <summary>
    /// 読み直しや画面遷移で選択と履歴を解放する。
    /// </summary>
    internal void Clear() {

        document = null;
        selected = null;
        previousField = null;
        undo.Clear();
        redo.Clear();

    }
    /// <summary>
    /// 時間軸を描画し、操作を次のUpdateに渡す。
    /// </summary>
    /// <param name="core">ImGuiの描画先</param>
    /// <param name="time">現在の再生位置</param>
    /// <param name="seek">選択時刻への移動</param>
    /// <param name="edit">変更を採用・反映する処理</param>
    /// <param name="enqueue">次のUpdateで行う操作の登録先</param>
    /// <param name="select">キー選択時の処理。省略するとキーの時刻に移動する</param>
    internal void Draw(CoreRuntime core, float time, Action<float> seek, Action<string, float?> edit, Action<Action> enqueue,
        Action<EditorTimelineKey>? select = null) {

        if (document is not { Duration: > 0.0f } current) {

            return;

        }
        int index = current.Keys.FindIndex(key => key.Pointer == selected);
        CoreToolTimelineView result = view.Draw(core, path, current.Rows.Count > 0 ? current.Rows : ["再生位置"],
            current.Keys.Select(key => new ToolTimelineKey(key.Row, key.Start, key.End, key.Label)).ToArray(),
            Duration, time, index, snap);
        EditorTimelineAction action = (EditorTimelineAction)result.action;
        if (action == EditorTimelineAction.Seek) {

            enqueue(() => seek(result.value));

        }
        else if (action != EditorTimelineAction.None && result.key >= 0 && result.key < current.Keys.Count) {

            EditorTimelineKey key = current.Keys[result.key];
            selected = key.Pointer;
            if (action == EditorTimelineAction.Select) {

                enqueue(select is null ? () => seek(key.Start) : () => select(key));

            }
            else {

                enqueue(() => Move(key, action, result.value, edit));

            }

        }

    }
    /// <summary>
    /// 選択中のキーの編集と履歴操作をパネルへ追加する。
    /// </summary>
    /// <param name="panel">表示するパネル</param>
    /// <param name="time">現在の再生位置</param>
    /// <param name="edit">変更を採用・反映する処理</param>
    /// <param name="enqueue">次のUpdateで行う操作の登録先</param>
    internal void BuildControls(EditorPanel panel, float time, Action<string, float?> edit, Action<Action> enqueue) {

        panel.Toggle("30fpsの目盛に吸着", snap, enabled => snap = enabled);
        panel.Button("元に戻す", () => enqueue(() => Restore(undo, redo, edit, forward: false)), undo.Count > 0 && undo[^1].After == text);
        panel.Button("やり直す", () => enqueue(() => Restore(redo, undo, edit, forward: true)), redo.Count > 0 && redo[^1].Before == text);
        panel.Text("下の時間軸でキーを選択。横ドラッグで移動、帯の端で長さを調整。");
        if (Selected is not { } key) {

            return;

        }
        panel.Text($"{key.Label}   {key.Start:0.000} 秒");
        if (!key.Track.CanChangeCount) {

            return;

        }
        panel.Button("次のフレームに複製", () => enqueue(() => Duplicate(key, null, edit)));
        panel.Button("再生位置へ複製", () => enqueue(() => Duplicate(key, time, edit)), MathF.Abs(time - key.Start) > 0.0001f);
        panel.Button("選択キーを削除", () => enqueue(() => {

            Commit(EditorTimelineDocument.Delete(text, key), key.Start, edit);
            selected = null;

        }));

    }
    /// <summary>
    /// 一つのキーフレーム編集を採用し、成功した場合だけ履歴に積む。
    /// </summary>
    /// <param name="updated">編集後のJSON</param>
    /// <param name="time">反映後に表示する時刻</param>
    /// <param name="edit">変更の採用とプレビュー更新</param>
    /// <param name="field">数値ドラッグをまとめるときのJSON Pointer</param>
    internal void Commit(string updated, float? time, Action<string, float?> edit, string? field = null) {

        if (string.Equals(updated, text, StringComparison.Ordinal)) {

            return;

        }
        string before = text;
        edit(updated, time);
        long now = Environment.TickCount64;
        if (field is not null && field == previousField && now - previousEdit < 300 && undo.Count > 0 && undo[^1].After == before) {

            undo[^1] = (undo[^1].Before, updated);

        }
        else {

            undo.Add((before, updated));
            if (undo.Count > 64) {

                undo.RemoveAt(0);

            }

        }
        previousField = field;
        previousEdit = now;
        redo.Clear();

    }

    /// <summary>
    /// 選択キーをコピーし、新しいキーへ選択を移す。
    /// </summary>
    /// <param name="key">コピーするキー</param>
    /// <param name="time">コピー先。未指定なら隣のフレーム</param>
    /// <param name="edit">変更の採用とプレビュー更新</param>
    private void Duplicate(EditorTimelineKey key, float? time, Action<string, float?> edit) {

        var updated = EditorTimelineDocument.Duplicate(text, key, Duration, time);
        Commit(updated.Text, updated.Key.Start, edit);
        selected = updated.Key.Pointer;

    }
    /// <summary>
    /// 時刻を変更し、並べ替え後も同じキーを選ぶ。
    /// </summary>
    /// <param name="key">移動するキー</param>
    /// <param name="action">ドラッグした部位</param>
    /// <param name="time">指定した秒数</param>
    /// <param name="edit">変更の採用とプレビュー更新</param>
    private void Move(EditorTimelineKey key, EditorTimelineAction action, float time, Action<string, float?> edit) {

        var updated = EditorTimelineDocument.Move(text, key, action, time, Duration);
        Commit(updated.Text, action == EditorTimelineAction.TrimEnd ? updated.Key.End : updated.Key.Start, edit);
        selected = updated.Key.Pointer;

    }
    /// <summary>
    /// 文書が履歴の直後の状態なら、対応する変更を戻すか再適用する。
    /// </summary>
    /// <param name="from">操作対象の履歴</param>
    /// <param name="to">操作後に積む履歴</param>
    /// <param name="edit">変更を採用する処理</param>
    /// <param name="forward">変更を再適用するならtrue</param>
    private void Restore(List<(string Before, string After)> from, List<(string Before, string After)> to,
        Action<string, float?> edit, bool forward) {

        if (from.Count > 0 && (forward ? from[^1].Before : from[^1].After) == text) {

            var change = from[^1];
            edit(forward ? change.After : change.Before, null);
            from.RemoveAt(from.Count - 1);
            to.Add(change);
            selected = null;
            previousField = null;

        }

    }

}
