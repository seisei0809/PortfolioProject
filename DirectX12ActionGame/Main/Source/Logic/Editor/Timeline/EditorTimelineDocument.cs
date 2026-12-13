using System.Text;
using System.Text.Json;

namespace Seisei3DActionGame.Editor;

/// <summary>
/// 指定した配列から時間軸のキーを抽出し、元のJSON内の値に変更を戻す。
/// </summary>
internal sealed class EditorTimelineDocument {

    /// <summary>
    /// 文書全体の長さを取得する。
    /// </summary>
    internal float Duration { get; }
    /// <summary>
    /// プレビューに表示するトラック名を取得する。
    /// </summary>
    internal List<string> Rows { get; } = [];
    /// <summary>
    /// プレビューに表示するキーを取得する。
    /// </summary>
    internal List<EditorTimelineKey> Keys { get; } = [];

    /// <summary>
    /// 利用側が指定した配列と項目を時間軸へ並べる。
    /// </summary>
    /// <param name="source">元のJSON</param>
    /// <param name="tracks">編集対象の配列・時刻・表示名</param>
    internal EditorTimelineDocument(string source, IReadOnlyList<EditorTimelineTrack> tracks) {

        using JsonDocument document = EditorJsonDocument.Parse(source);
        Duration = ReadNumber(document.RootElement, "duration") ?? 0.0f;
        Dictionary<string, int> rows = new(StringComparer.Ordinal);
        foreach (EditorTimelineTrack track in tracks) {

            if (!document.RootElement.TryGetProperty(track.ArrayName, out JsonElement array) || array.ValueKind != JsonValueKind.Array) {

                continue;

            }
            int index = 0;
            foreach (JsonElement value in array.EnumerateArray()) {

                int keyIndex = index++;
                if (value.ValueKind != JsonValueKind.Object) {

                    continue;

                }
                if (ReadNumber(value, track.StartField) is not { } start) {

                    continue;

                }
                float? endValue = track.EndField is { } field ? ReadNumber(value, field) : null;
                float end = endValue is > 0.0f ? endValue.Value + (track.EndIsDuration ? start : 0.0f) : start;
                (string rowName, string label) = track.Describe(value);
                if (!rows.TryGetValue(rowName, out int row)) {

                    rows.Add(rowName, row = Rows.Count);
                    Rows.Add(rowName);

                }
                Keys.Add(new(track, keyIndex, label, row, start, end > start ? Math.Max(start, end) : start));

            }

        }

    }

    /// <summary>
    /// ドラッグの種類に合わせてキーの始点・終点を一緒に更新する。
    /// </summary>
    /// <param name="source">元JSON</param>
    /// <param name="key">移動するキー</param>
    /// <param name="action">ドラッグした部位</param>
    /// <param name="value">マウスが示す時刻</param>
    /// <param name="duration">演出または行動の長さ</param>
    /// <returns>編集結果と、並べ直した後のキー</returns>
    internal static (string Text, EditorTimelineKey Key) Move(string source, EditorTimelineKey key, EditorTimelineAction action, float value, float duration) {

        float start = key.Start;
        float end = key.End;
        const float minimum = 0.0001f;
        if (action == EditorTimelineAction.TrimStart) {

            start = Math.Clamp(value, 0.0f, Math.Max(0.0f, end - minimum));

        }
        else if (action == EditorTimelineAction.TrimEnd) {

            end = Math.Clamp(value, start, Math.Max(start, duration));
            end = Math.Max(end, start + minimum);

        }
        else {

            start = Math.Clamp(value, 0.0f, Math.Max(0.0f, duration - (key.End - key.Start)));
            end = start + key.End - key.Start;

        }
        source = EditorJsonDocument.Patch(source, new(key.Pointer + "/" + key.Track.StartField, "", key.Start, false, false), start);
        if (key.End > key.Start && key.Track.EndField is { } field) {

            source = EditorJsonDocument.Patch(source, new(key.Pointer + "/" + field, "", key.End, false, false),
                key.Track.EndIsDuration ? end - start : end);

        }
        return Reorder(source, key with { Start = start, End = end });

    }
    /// <summary>
    /// キーを元の配列へ複製し、隣のフレームへずらす。
    /// </summary>
    /// <param name="source">元JSON</param>
    /// <param name="key">複製するキー</param>
    /// <param name="duration">全体の長さ</param>
    /// <param name="at">複製先の時刻。未指定なら隣のフレーム</param>
    /// <returns>編集結果と複製したキー</returns>
    internal static (string Text, EditorTimelineKey Key) Duplicate(string source, EditorTimelineKey key, float duration, float? at = null) {

        byte[] bytes = Encoding.UTF8.GetBytes(source);
        var span = FindArrayItems(bytes, key.Track.ArrayName)[key.Index];
        string copy = Encoding.UTF8.GetString(bytes.AsSpan(span.Start, span.End - span.Start));
        int lineStart = Array.LastIndexOf(bytes, (byte)'\n', span.Start) + 1;
        ReadOnlySpan<byte> prefix = bytes.AsSpan(lineStart, span.Start - lineStart);
        string separator = prefix.Trim((byte)' ').Trim((byte)'\t').IsEmpty
            ? (source.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n") + Encoding.UTF8.GetString(prefix) : " ";
        source = Encoding.UTF8.GetString(bytes.AsSpan(0, span.End)) + "," + separator + copy + Encoding.UTF8.GetString(bytes.AsSpan(span.End));
        const float frame = 1.0f / 30.0f;
        float next = key.End + frame <= duration ? key.Start + frame : Math.Max(0.0f, key.Start - frame);
        return Move(source, key with { Index = key.Index + 1 }, EditorTimelineAction.Move, at ?? next, duration);

    }
    /// <summary>
    /// 指定したキーと一つの区切りカンマだけを除く。
    /// </summary>
    /// <param name="source">元JSON</param>
    /// <param name="key">削除するキー</param>
    /// <returns>削除後の元JSON</returns>
    internal static string Delete(string source, EditorTimelineKey key) {

        byte[] bytes = Encoding.UTF8.GetBytes(source);
        var items = FindArrayItems(bytes, key.Track.ArrayName);
        var item = items[key.Index];
        // 前にカンマがあればそれを外す。先頭では、末尾カンマも含め後続のカンマだけを外す。
        int comma = key.Index > 0
            ? FindComma(bytes, items[key.Index - 1].End, item.Start)
            : FindComma(bytes, item.End, key.Index + 1 < items.Count ? items[key.Index + 1].Start : bytes.Length);
        string leading = Encoding.UTF8.GetString(bytes.AsSpan(0, item.Start));
        string trailing = Encoding.UTF8.GetString(bytes.AsSpan(item.End));
        if (comma < 0) {

            return leading + trailing;

        }
        return comma < item.Start
            ? leading.Remove(Encoding.UTF8.GetCharCount(bytes.AsSpan(0, comma)), 1) + trailing
            : leading + trailing.Remove(Encoding.UTF8.GetCharCount(bytes.AsSpan(item.End, comma - item.End)), 1);

    }

    /// <summary>
    /// 検証が要求する時刻順へ、JSONオブジェクト単位で並べ直す。区切りや外側のコメントは維持する。
    /// </summary>
    /// <param name="source">時刻の変更を適用したJSON</param>
    /// <param name="key">変更したキー</param>
    /// <returns>編集結果と移動先のキー</returns>
    private static (string Text, EditorTimelineKey Key) Reorder(string source, EditorTimelineKey key) {

        if (!key.Track.Ordered) {

            return (source, key);

        }
        using JsonDocument document = EditorJsonDocument.Parse(source);
        int[] order = document.RootElement.GetProperty(key.Track.ArrayName).EnumerateArray().Select((value, index) => (index, time: ReadNumber(value, key.Track.StartField) ?? 0.0f))
            .OrderBy(item => item.time).Select(item => item.index).ToArray();
        int indexAfter = Array.IndexOf(order, key.Index);
        if (order.Select((index, original) => index == original).All(match => match)) {

            return (source, key);

        }
        byte[] bytes = Encoding.UTF8.GetBytes(source);
        var spans = FindArrayItems(bytes, key.Track.ArrayName);
        StringBuilder result = new(source.Length);
        int previous = 0;
        for (int index = 0; index < order.Length; ++index) {

            var destination = spans[index];
            var original = spans[order[index]];
            result.Append(Encoding.UTF8.GetString(bytes.AsSpan(previous, destination.Start - previous)));
            result.Append(Encoding.UTF8.GetString(bytes.AsSpan(original.Start, original.End - original.Start)));
            previous = destination.End;

        }
        result.Append(Encoding.UTF8.GetString(bytes.AsSpan(previous)));
        return (result.ToString(), key with { Index = indexAfter });

    }
    /// <summary>
    /// ルート直下の配列について、各要素が占めるUTF-8の範囲を調べる。
    /// </summary>
    /// <param name="bytes">JSONのUTF-8</param>
    /// <param name="track">配列の名前</param>
    /// <returns>各キーの始点と終点</returns>
    private static List<(int Start, int End)> FindArrayItems(byte[] bytes, string track) {

        Utf8JsonReader reader = new(bytes, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        reader.Read();
        while (reader.Read() && reader.TokenType == JsonTokenType.PropertyName) {

            bool matches = reader.ValueTextEquals(track);
            reader.Read();
            if (!matches || reader.TokenType != JsonTokenType.StartArray) {

                reader.Skip();
                continue;

            }
            List<(int, int)> result = [];
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray) {

                int start = (int)reader.TokenStartIndex;
                reader.Skip();
                result.Add((start, (int)reader.BytesConsumed));

            }
            return result;

        }
        throw new InvalidDataException("タイムラインの配列が見つかりません。");

    }
    /// <summary>
    /// 隣り合う要素の間にあるカンマを、コメントを読み飛ばして探す。
    /// </summary>
    /// <param name="bytes">JSONのUTF-8</param>
    /// <param name="start">調べ始める位置</param>
    /// <param name="end">探索の上限</param>
    /// <returns>カンマの位置。なければ-1</returns>
    private static int FindComma(byte[] bytes, int start, int end) {

        for (int index = start; index < end; ++index) {

            switch (bytes[index]) {
                case (byte)',':
                    return index;
                case (byte)']':
                    return -1;
                case (byte)'/' when index + 1 < end && bytes[index + 1] == (byte)'/':
                    index = Array.IndexOf(bytes, (byte)'\n', index + 2);
                    if (index < 0) {

                        return -1;

                    }
                    break;
                case (byte)'/' when index + 1 < end && bytes[index + 1] == (byte)'*':
                    while (++index + 1 < end && (bytes[index] != (byte)'*' || bytes[index + 1] != (byte)'/')) {
                    }
                    ++index;
                    break;
            }

        }
        return -1;

    }
    /// <summary>
    /// JSON内の名前付きの数値を、存在する時だけ返す。
    /// </summary>
    /// <param name="node">対象のオブジェクト</param>
    /// <param name="name">プロパティ名</param>
    /// <returns>存在する数値</returns>
    private static float? ReadNumber(JsonElement node, string name)
        => node.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.Number ? value.GetSingle() : null;

}
