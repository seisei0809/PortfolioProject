using Seisei3DActionGame.Data;
using System.Text.Json;

namespace Seisei3DActionGame.Data;

/// <summary>
/// 解析済みデータの木を読み取り専用で包む。JSON Libraryの型をData層の外へ出さないための窓口で、
/// 型が決まっていないデータ（Materialのパラメータ、Effectの描画設定など）を動的に読む時に使う。
/// 内部のDocumentは複製済みなので、解放の管理は不要。
/// </summary>
public readonly struct DataNode {

    /// <summary>
    /// 包んでいるJSON要素を保持する。
    /// </summary>
    private readonly JsonElement _element;
    /// <summary>
    /// 有効な値を包んでいるかを保持する。default値は何も包まない。
    /// </summary>
    private readonly bool _valid;

    /// <summary>
    /// 値の種類を取得する。何も包んでいない場合はNull。
    /// </summary>
    public DataKind Kind => !_valid ? DataKind.Null : _element.ValueKind switch {

        JsonValueKind.Object => DataKind.Object,
        JsonValueKind.Array => DataKind.Array,
        JsonValueKind.String => DataKind.String,
        JsonValueKind.Number => DataKind.Number,
        JsonValueKind.True or JsonValueKind.False => DataKind.Boolean,
        _ => DataKind.Null

    };
    /// <summary>
    /// 値がない、またはnullかを取得する。
    /// </summary>
    public bool IsNull => Kind == DataKind.Null;
    /// <summary>
    /// 配列の要素数を取得する。配列でなければ0。
    /// </summary>
    public int Count => Kind == DataKind.Array ? _element.GetArrayLength() : 0;
    /// <summary>
    /// 配列の要素を順に取得する。配列でなければ空。
    /// </summary>
    public IEnumerable<DataNode> Items {

        get {

            if (Kind != DataKind.Array) {

                yield break;

            }

            foreach (JsonElement item in _element.EnumerateArray()) {

                yield return new DataNode(item);

            }

        }

    }
    /// <summary>
    /// Objectの名前と値の組を順に取得する。Objectでなければ空。
    /// </summary>
    public IEnumerable<KeyValuePair<string, DataNode>> Properties {

        get {

            if (Kind != DataKind.Object) {

                yield break;

            }

            foreach (JsonProperty property in _element.EnumerateObject()) {

                yield return new KeyValuePair<string, DataNode>(property.Name, new DataNode(property.Value));

            }

        }

    }

    /// <summary>
    /// 包んでいるJSON要素を取得する。Data層の内部だけが使う。
    /// </summary>
    internal JsonElement Element => _element;

    /// <summary>
    /// JSON要素からDataNodeを作る。
    /// </summary>
    /// <param name = "element">包むJSON要素</param>
    internal DataNode(JsonElement element) {

        _element = element;
        _valid = true;

    }

    /// <summary>
    /// 文字列を解析して木の根を返す。コメントと末尾のカンマを許可する。
    /// </summary>
    /// <param name = "text">解析する文字列</param>
    /// <returns>木の根</returns>
    public static DataNode Parse(string text) {

        ArgumentNullException.ThrowIfNull(text);
        using JsonDocument document = JsonDocument.Parse(text, DataSerializer.DocumentOptions);
        return new DataNode(document.RootElement.Clone());

    }
    /// <summary>
    /// Objectから名前の値を取り出す。名前の大文字小文字は区別しない。
    /// </summary>
    /// <param name = "name">取り出す名前</param>
    /// <param name = "value">見つかった値</param>
    /// <returns>見つかった場合はtrue</returns>
    public bool TryGet(string name, out DataNode value) {

        value = default;
        if (Kind != DataKind.Object) {

            return false;

        }

        if (_element.TryGetProperty(name, out JsonElement exact)) {

            value = new DataNode(exact);
            return true;

        }

        foreach (JsonProperty property in _element.EnumerateObject()) {

            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase)) {

                value = new DataNode(property.Value);
                return true;

            }

        }

        return false;

    }
    /// <summary>
    /// Objectから名前の値を取り出す。なければ例外にする。
    /// </summary>
    /// <param name = "name">取り出す名前</param>
    /// <returns>見つかった値</returns>
    public DataNode Get(string name) => TryGet(name, out DataNode value) ? value : throw new InvalidDataException($"Data needs a '{name}' property.");
    /// <summary>
    /// 指定した名前を持つかを確認する。
    /// </summary>
    /// <param name = "name">確認する名前</param>
    /// <returns>持つ場合はtrue</returns>
    public bool Has(string name) => TryGet(name, out _);
    /// <summary>
    /// 文字列として読む。文字列でなければ例外にする。
    /// </summary>
    /// <returns>文字列</returns>
    public string AsString() => Kind == DataKind.String ? DataValidation.Required(_element.GetString(), "文字列の値が無い。") : throw new InvalidDataException("Data value is not a string.");
    /// <summary>
    /// 実数として読む。数値でなければ例外にする。
    /// </summary>
    /// <returns>実数</returns>
    public float AsFloat() => Kind == DataKind.Number ? _element.GetSingle() : throw new InvalidDataException("Data value is not a number.");
    /// <summary>
    /// 符号なし整数として読む。整数でなければ例外にする。
    /// </summary>
    /// <returns>符号なし整数</returns>
    public uint AsUInt() => Kind == DataKind.Number && _element.TryGetUInt32(out uint value) ? value : throw new InvalidDataException("Data value is not an unsigned integer.");
    /// <summary>
    /// 真偽値として読む。真偽値でなければ例外にする。
    /// </summary>
    /// <returns>真偽値</returns>
    public bool AsBool() => Kind == DataKind.Boolean ? _element.GetBoolean() : throw new InvalidDataException("Data value is not a boolean.");
    /// <summary>
    /// 実数の配列として読む。要素が数値でなければ例外にする。
    /// </summary>
    /// <returns>実数の配列</returns>
    public float[] AsFloatArray() => Kind == DataKind.Array ? Items.Select(item => item.AsFloat()).ToArray() : throw new InvalidDataException("Data value is not an array.");
    /// <summary>
    /// 指定した型へ変換する。
    /// </summary>
    /// <typeparam name = "T">変換先の型</typeparam>
    /// <returns>変換した値</returns>
    public T? As<T>() => DataSerializer.Deserialize<T>(this);
    /// <summary>
    /// 名前の値を文字列として読む。なければ既定値を返す。
    /// </summary>
    /// <param name = "name">取り出す名前</param>
    /// <param name = "fallback">なければ返す値</param>
    /// <returns>文字列</returns>
    public string GetString(string name, string fallback) => TryGet(name, out DataNode value) && value.Kind == DataKind.String ? value.AsString() : fallback;
    /// <summary>
    /// 名前の値を実数として読む。なければ既定値を返す。
    /// </summary>
    /// <param name = "name">取り出す名前</param>
    /// <param name = "fallback">なければ返す値</param>
    /// <returns>実数</returns>
    public float GetFloat(string name, float fallback) => TryGet(name, out DataNode value) && value.Kind == DataKind.Number ? value.AsFloat() : fallback;
    /// <summary>
    /// 値をJSON文字列へ戻す。
    /// </summary>
    /// <returns>JSON文字列</returns>
    public override string ToString() => _valid ? _element.GetRawText() : "null";

}
