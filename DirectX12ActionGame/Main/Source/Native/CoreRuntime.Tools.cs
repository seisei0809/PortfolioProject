using System.Runtime.InteropServices;
using System.Text;
using Seisei3DActionGame.Debugging;

namespace Seisei3DActionGame.Native;
public unsafe sealed partial class CoreRuntime {

    /// <summary>
    /// 今のImGui Frameに汎用の時間軸を描画する。
    /// </summary>
    /// <param name="id">文書のUTF-8識別子</param>
    /// <param name="rows">トラック名の配列</param>
    /// <param name="rowCount">トラック数</param>
    /// <param name="keys">表示するキーの配列</param>
    /// <param name="keyCount">キー数</param>
    /// <param name="view">表示範囲と戻り値を保持する構造体</param>
    internal void DrawTimeline(sbyte* id, sbyte** rows, uint rowCount, CoreToolTimelineKey* keys, uint keyCount, CoreToolTimelineView* view)
        => CoreException.ThrowIfFailed(NativeMethods.Core_DrawToolTimeline(Handle, id, rows, rowCount, keys, keyCount, view));

    /// <summary>
    /// 既存のImGui描画Frameへパネルを追加し、入力結果を同じ項目へ返す。
    /// </summary>
    /// <param name="title">パネルの表示名</param>
    /// <param name="items">表示する項目。上限512</param>
    /// <returns>UIがマウスまたはキー入力を使用しているか</returns>
    public bool DrawToolPanel(string title, IReadOnlyList<ToolUiItem> items) {

        ArgumentNullException.ThrowIfNull(items);
        if (items.Count > 512) {

            throw new ArgumentOutOfRangeException(nameof(items), "調整パネルの項目は512個以下にしてください。");

        }

        // Nativeが参照する文字列は、この呼出しが終わるまで固定する。
        List<GCHandle> pins = [];
        CoreToolUiItem[] native = new CoreToolUiItem[Math.Max(1, items.Count)];
        try {

            /// <summary>
            /// UTF-8文字列をNative呼出しの間だけ固定する。
            /// </summary>
            /// <param name="value">UTF-8へ変える文字列</param>
            /// <returns>この呼出しの間だけ有効なUTF-8へのポインター</returns>
            sbyte* Pin(string value) {

                GCHandle pin = GCHandle.Alloc(Encoding.UTF8.GetBytes(value + "\0"), GCHandleType.Pinned);
                pins.Add(pin);
                return (sbyte*)pin.AddrOfPinnedObject();

            }

            sbyte* caption = Pin(title);
            for (int index = 0; index < items.Count; ++index) {

                ToolUiItem item = items[index];
                native[index] = new CoreToolUiItem {
                    kind = (uint)item.Kind,
                    enabled = item.Enabled ? 1u : 0u,
                    labelUtf8 = Pin(item.Label),
                    choicesUtf8 = Pin(string.Join('\0', item.Choices) + "\0"),
                    value = item.Value,
                    step = item.Step
                };

            }

            int capture = 0;
            fixed (CoreToolUiItem* pointer = native) {

                CoreException.ThrowIfFailed(NativeMethods.Core_DrawToolPanel(Handle, (sbyte*)caption, pointer, (uint)items.Count, &capture));

            }

            for (int index = 0; index < items.Count; ++index) {

                items[index].Value = native[index].value;
                items[index].Changed = native[index].changed != 0;

            }

            return capture != 0;

        }
        finally {

            foreach (GCHandle pin in pins) {

                pin.Free();

            }

        }

    }

}
