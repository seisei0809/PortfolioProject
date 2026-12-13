using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Seisei3DActionGame.Editor;

/// <summary>
/// JSONの値の位置を読み、選んだ値の文字列だけを置換する。コメントと参照は展開しない。
/// </summary>
internal static class EditorJsonDocument {

    /// <summary>
    /// コメントと末尾カンマを許可してJSONを読む。
    /// </summary>
    /// <param name="text">元のJSON</param>
    /// <returns>呼出し側が破棄する解析結果</returns>
    internal static JsonDocument Parse(string text) => JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
    /// <summary>
    /// 明示的に許可した項目だけを、元ファイル内の位置とともに返す。
    /// </summary>
    /// <param name="text">参照を展開する前のJSON</param>
    /// <param name="labels">編集可能なキーと表示名</param>
    /// <param name="include">ラベル表以外から編集対象に含めるかを判断する処理</param>
    /// <param name="allowsNegative">負数の入力を許可するキーを指定する</param>
    /// <returns>編集可能な項目</returns>
    internal static List<EditorField> Fields(string text, IReadOnlyDictionary<string, string> labels,
        Func<string, bool>? include = null, Func<string, bool>? allowsNegative = null) {

        List<EditorField> result = [];
        using JsonDocument document = Parse(text);
        Visit(document.RootElement, "", "", labels, include, allowsNegative, result);
        return result;

    }

    /// <summary>
    /// オブジェクトと配列をたどり、編集対象の数値と真偽値を列挙する。
    /// </summary>
    /// <param name="node">調べるJSONの要素</param>
    /// <param name="pointer">現在のJSON Pointer</param>
    /// <param name="key">現在の設定キー</param>
    /// <param name="labels">編集を許可したキーと日本語の表示名</param>
    /// <param name="include">ラベル表以外の対象を選ぶ処理</param>
    /// <param name="allowsNegative">負数を許可するキーを指定する</param>
    /// <param name="result">見つかった編集項目の追加先</param>
    private static void Visit(JsonElement node, string pointer, string key, IReadOnlyDictionary<string, string> labels,
        Func<string, bool>? include, Func<string, bool>? allowsNegative, List<EditorField> result) {

        if (node.ValueKind == JsonValueKind.Object) {

            foreach (JsonProperty property in node.EnumerateObject()) {

                Visit(property.Value, pointer + "/" + Escape(property.Name), property.Name, labels, include, allowsNegative, result);

            }

        }
        else if (node.ValueKind == JsonValueKind.Array) {

            int index = 0;
            foreach (JsonElement item in node.EnumerateArray()) {

                Visit(item, pointer + "/" + index++, key, labels, include, allowsNegative, result);

            }

        }
        else if (node.ValueKind is JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False) {

            if (!labels.TryGetValue(key, out string? label) && include?.Invoke(pointer) != true) {

                return;

            }

            bool toggle = node.ValueKind != JsonValueKind.Number;
            double value = toggle ? (node.GetBoolean() ? 1 : 0) : node.GetDouble();
            result.Add(new EditorField(pointer, (label ?? key) + "  " + pointer, value, toggle, allowsNegative?.Invoke(key) == true));

        }

    }

    /// <summary>
    /// JSON Pointerの区切り文字をエスケープする。
    /// </summary>
    /// <param name="value">JSON Pointerのキーにする文字列</param>
    /// <returns>JSON Pointer内で安全に使えるキー</returns>
    internal static string Escape(string value) => value.Replace("~", "~0", StringComparison.Ordinal).Replace("/", "~1", StringComparison.Ordinal);
    /// <summary>
    /// 指定された一つの値だけを置換する。
    /// </summary>
    /// <param name="text">元のJSON</param>
    /// <param name="field">書き換える値の位置と型</param>
    /// <param name="value">新しい値</param>
    /// <returns>コメントと周囲の書式を維持したJSON</returns>
    internal static string Patch(string text, EditorField field, double value) {

        if (!double.IsFinite(value) || Math.Abs(value) > 1000000 || (!field.AllowsNegative && value < 0)) {

            throw new InvalidDataException("数値は許可された範囲の有限値にしてください。");

        }

        if (field.InitialProperty is { } initial) {

            text = EnsureProperty(text, initial);

        }
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        Utf8JsonReader reader = new(bytes, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        reader.Read();
        (int Start, int Length)? span = Locate(ref reader, "", field.Pointer);
        if (span is not { } found) {

            throw new InvalidDataException("編集中の項目が見つかりません。JSONを読み直してください。");

        }

        string replacement = field.IsToggle ? (value != 0 ? "true" : "false") : ((float)value).ToString("R", CultureInfo.InvariantCulture);
        return Encoding.UTF8.GetString(bytes.AsSpan(0, found.Start)) + replacement + Encoding.UTF8.GetString(bytes.AsSpan(found.Start + found.Length));

    }

    /// <summary>
    /// 必要なキーが省略された場合だけ初期値を挿入する。既存のキーやコメントの並びを保つ。
    /// </summary>
    /// <param name="text">元のJSON</param>
    /// <param name="initial">挿入するプロパティの場所と値</param>
    /// <returns>対象のプロパティを持つJSON</returns>
    private static string EnsureProperty(string text, EditorJsonPropertyDefault initial) {

        byte[] bytes = Encoding.UTF8.GetBytes(text);
        Utf8JsonReader reader = new(bytes, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        reader.Read();
        if (Locate(ref reader, "", initial.ObjectPointer, JsonTokenType.StartObject) is not { } scope) {

            throw new InvalidDataException("設定を追加できるオブジェクトが見つかりません。");

        }
        int insertAt = scope.Start + 1;
        bool hasProperties = reader.Read() && reader.TokenType == JsonTokenType.PropertyName;
        while (reader.TokenType == JsonTokenType.PropertyName) {

            if (reader.ValueTextEquals(initial.Name)) {

                return text;

            }
            reader.Read();
            reader.Skip();
            reader.Read();

        }
        int whitespaceEnd = insertAt;
        while (whitespaceEnd < bytes.Length && bytes[whitespaceEnd] is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n') {

            ++whitespaceEnd;

        }
        string whitespace = Encoding.UTF8.GetString(bytes.AsSpan(insertAt, whitespaceEnd - insertAt));
        string property = JsonSerializer.Serialize(initial.Name) + ": " + initial.JsonValue;
        return Encoding.UTF8.GetString(bytes.AsSpan(0, insertAt)) + whitespace + property + (hasProperties ? "," : "")
            + Encoding.UTF8.GetString(bytes.AsSpan(insertAt));

    }

    /// <summary>
    /// トークンを読み、JSON Pointerに一致する値のUTF-8内の位置を返す。
    /// </summary>
    /// <param name="reader">現在のJSONトークンを読むReader</param>
    /// <param name="pointer">現在のJSON Pointer</param>
    /// <param name="target">探す値のJSON Pointer</param>
    /// <param name="token">探すトークンの種類。未指定なら編集可能な数値か真偽値</param>
    /// <returns>値の開始位置とバイト数。見つからなければnull</returns>
    private static (int Start, int Length)? Locate(ref Utf8JsonReader reader, string pointer, string target, JsonTokenType? token = null) {

        if (pointer == target && (token is { } required ? reader.TokenType == required
            : reader.TokenType is JsonTokenType.Number or JsonTokenType.True or JsonTokenType.False)) {

            return ((int)reader.TokenStartIndex, (int)(reader.BytesConsumed - reader.TokenStartIndex));

        }

        if (reader.TokenType == JsonTokenType.StartObject) {

            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject) {

                string name = reader.GetString()!;
                reader.Read();
                var result = Locate(ref reader, pointer + "/" + Escape(name), target, token);
                if (result is not null) {

                    return result;

                }

            }

        }
        else if (reader.TokenType == JsonTokenType.StartArray) {

            int index = 0;
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray) {

                var result = Locate(ref reader, pointer + "/" + index++, target, token);
                if (result is not null) {

                    return result;

                }

            }

        }

        return null;

    }

    /// <summary>
    /// startとendを持つ項目の時刻関係を確認する。
    /// </summary>
    /// <param name="text">確認するJSON</param>
    internal static void ValidateTimes(string text) {

        using JsonDocument document = Parse(text);
        CheckTimes(document.RootElement);

    }

    /// <summary>
    /// 時刻の窓が逆転していないかを再帰的に調べる。
    /// </summary>
    /// <param name="node">調べるJSONの要素</param>
    private static void CheckTimes(JsonElement node) {

        if (node.ValueKind == JsonValueKind.Object) {

            if (node.TryGetProperty("start", out JsonElement start) && node.TryGetProperty("end", out JsonElement end) && start.ValueKind == JsonValueKind.Number && end.ValueKind == JsonValueKind.Number && start.GetDouble() > end.GetDouble()) {

                throw new InvalidDataException("開始時刻は終了時刻以下にしてください。");

            }

            foreach (JsonProperty property in node.EnumerateObject()) {

                CheckTimes(property.Value);

            }

        }
        else if (node.ValueKind == JsonValueKind.Array) {

            foreach (JsonElement item in node.EnumerateArray()) {

                CheckTimes(item);

            }

        }

    }

}
