using System.Runtime.InteropServices;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Debugging;

/// <summary>
/// 画面の拡大率と表示範囲を保持し、時間軸の描画と操作結果をNativeへつなぐ。
/// </summary>
internal sealed unsafe class ToolTimelineView {

    /// <summary>
    /// 表示する範囲とNativeからの入力結果を保持する。
    /// </summary>
    private CoreToolTimelineView view;
    /// <summary>
    /// 前のFrameで開いていた台本のパスを保持する。
    /// </summary>
    private string path = "";

    /// <summary>
    /// 一覧を描画し、選択・スクラブ・ドラッグの結果を返す。
    /// </summary>
    /// <param name="core">ImGuiの描画先</param>
    /// <param name="source">編集中のJSONパス</param>
    /// <param name="rows">行の表示名</param>
    /// <param name="keys">時間軸の区間とキー</param>
    /// <param name="duration">全体の長さ</param>
    /// <param name="time">現在の再生位置</param>
    /// <param name="selected">現在選択しているキーの番号</param>
    /// <param name="snap">30fpsの目盛に吸着させるか</param>
    /// <returns>今回の操作とその対象・秒数</returns>
    internal CoreToolTimelineView Draw(CoreRuntime core, string source, IReadOnlyList<string> rows, IReadOnlyList<ToolTimelineKey> keys,
        float duration, float time, int selected, bool snap) {

        if (path != source) {

            path = source;
            view.viewStart = 0.0f;
            view.viewLength = duration;

        }
        view.duration = duration;
        view.time = time;
        view.snapSeconds = snap ? 1.0f / 30.0f : 0.0f;
        view.selected = selected;
        view.action = 0;
        view.key = -1;
        view.value = 0.0f;
        List<nint> strings = [];
        nint[] nativeRows = new nint[rows.Count];
        CoreToolTimelineKey[] nativeKeys = new CoreToolTimelineKey[Math.Max(1, keys.Count)];
        try {

            nint id = Encode(source, strings);
            for (int index = 0; index < rows.Count; ++index) {

                nativeRows[index] = Encode(rows[index], strings);

            }
            for (int index = 0; index < keys.Count; ++index) {

                ToolTimelineKey key = keys[index];
                nativeKeys[index] = new CoreToolTimelineKey {
                    row = (uint)key.Row,
                    start = key.Start,
                    end = key.End,
                    labelUtf8 = (sbyte*)Encode(key.Label, strings)
                };

            }
            fixed (nint* headings = nativeRows)
            fixed (CoreToolTimelineKey* items = nativeKeys)
            fixed (CoreToolTimelineView* state = &view) {

                core.DrawTimeline((sbyte*)id, (sbyte**)headings, (uint)rows.Count, items, (uint)keys.Count, state);

            }
            return view;

        }
        finally {

            foreach (nint buffer in strings) {

                Marshal.FreeCoTaskMem(buffer);

            }

        }

    }

    /// <summary>
    /// そのFrameだけNativeへ渡す文字列を用意する。
    /// </summary>
    /// <param name="value">表示する文字列</param>
    /// <param name="strings">解放する文字列の一覧</param>
    /// <returns>UTF-8文字列の先頭</returns>
    private static nint Encode(string value, List<nint> strings) {

        nint address = Marshal.StringToCoTaskMemUTF8(value);
        strings.Add(address);
        return address;

    }

}
