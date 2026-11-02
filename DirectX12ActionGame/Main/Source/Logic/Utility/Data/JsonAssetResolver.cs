using System.Text.Json;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Data;

/// <summary>
/// JSONの参照NodeをPack内の別JSONへ展開する。設定値の上書きや暗黙の合成は行わない。
/// </summary>
internal sealed class JsonAssetResolver : IDisposable {

    /// <summary>
    /// 循環以外の過度に深い参照連鎖を拒否する上限を保持する。
    /// </summary>
    private const int MaximumReferenceDepth = 64;
    /// <summary>
    /// Pack内の文字列を読む処理を保持する。
    /// </summary>
    private readonly Func<string, string> readText;
    /// <summary>
    /// 今回の展開で読んだJSONのRootを保持する。
    /// </summary>
    private readonly Dictionary<string, JsonDocument> documents = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// 現在たどっている参照の順序を保持する。
    /// </summary>
    private readonly List<string> chain = [];
    /// <summary>
    /// 参照を展開した場合だけ作るDocumentを保持する。
    /// </summary>
    private JsonDocument? expanded;

    /// <summary>
    /// 共通のAsset読込処理を受け取る。
    /// </summary>
    /// <param name="readText">Pack内Pathから文字列を読む処理</param>
    internal JsonAssetResolver(Func<string, string> readText) {

        this.readText = readText ?? throw new ArgumentNullException(nameof(readText), "参照にはnullを指定できません。");

    }
    /// <summary>
    /// Assetを一度解析し、参照がある場合だけ展開する。返すNodeはこのResolverの寿命中だけ有効。
    /// </summary>
    /// <param name="path">読込元のPack内Path</param>
    /// <returns>型変換へ直接渡せるRoot Node</returns>
    internal JsonElement Read(string path) {

        string normalized = Normalize(path);
        JsonElement root = Document(normalized).RootElement;
        if (!ContainsReference(root)) {

            return root;

        }

        using MemoryStream stream = new();
        using (Utf8JsonWriter writer = new(stream)) {

            WriteAsset(normalized, writer);

        }
        stream.Position = 0;
        expanded = JsonDocument.Parse(stream, DataSerializer.DocumentOptions);
        return expanded.RootElement;

    }
    /// <summary>
    /// この読込が所有する解析Documentを解放する。DataNodeへ残す場合は呼出し元でRootを複製する。
    /// </summary>
    public void Dispose() {

        expanded?.Dispose();
        expanded = null;
        foreach (JsonDocument document in documents.Values) {

            document.Dispose();

        }
        documents.Clear();

    }
    /// <summary>
    /// 参照先の有効性と循環を検査し、Rootを出力する。
    /// </summary>
    /// <param name="path">展開するJSONのPack内Path</param>
    /// <param name="writer">展開結果の書込先</param>
    private void WriteAsset(string path, Utf8JsonWriter writer) {

        string normalized = Normalize(path);
        if (chain.Contains(normalized, StringComparer.OrdinalIgnoreCase) || chain.Count >= MaximumReferenceDepth) {

            throw new InvalidDataException($"JSONの参照が循環しているか、階層が深すぎます: {string.Join(" -> ", chain)} -> {normalized}");

        }
        chain.Add(normalized);
        try {

            WriteNode(Document(normalized).RootElement, writer);

        }
        catch (IOException exception) {

            throw new InvalidDataException($"JSONの参照先を読み込めません: {string.Join(" -> ", chain)}", exception);

        }
        finally {

            chain.RemoveAt(chain.Count - 1);

        }

    }
    /// <summary>
    /// Objectと配列をたどり、単独の参照Nodeだけを置き換える。
    /// </summary>
    /// <param name="node">展開するNode</param>
    /// <param name="writer">展開結果の書込先</param>
    private void WriteNode(JsonElement node, Utf8JsonWriter writer) {

        if (node.ValueKind == JsonValueKind.Object) {

            if (node.TryGetProperty("$ref", out JsonElement reference)) {

                if (node.EnumerateObject().Count() != 1 || reference.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(reference.GetString())) {

                    throw new InvalidDataException($"JSONの参照指定には空でない$refだけを記述してください: {chain[^1]}");

                }
                WriteAsset(reference.GetString()!, writer);
                return;

            }
            writer.WriteStartObject();
            foreach (JsonProperty property in node.EnumerateObject()) {

                writer.WritePropertyName(property.Name);
                WriteNode(property.Value, writer);

            }
            writer.WriteEndObject();
            return;

        }
        if (node.ValueKind == JsonValueKind.Array) {

            writer.WriteStartArray();
            foreach (JsonElement item in node.EnumerateArray()) {

                WriteNode(item, writer);

            }
            writer.WriteEndArray();
            return;

        }
        node.WriteTo(writer);

    }
    /// <summary>
    /// 共通設定で一度だけ解析し、この読込の所有物として保持する。
    /// </summary>
    /// <param name="path">エラーへ示すAsset Path</param>
    /// <returns>共有する解析Document</returns>
    private JsonDocument Document(string path) {

        try {

            if (!documents.TryGetValue(path, out JsonDocument? document)) {

                document = JsonDocument.Parse(readText(path), DataSerializer.DocumentOptions);
                documents.Add(path, document);

            }
            return document;

        }
        catch (JsonException exception) {

            throw new InvalidDataException($"JSONアセットが不正です: {path}（{exception.Message}）", exception);

        }

    }
    /// <summary>
    /// Node内に参照Propertyがあるかを調べ、通常のJSONを書き直す必要があるかを決める。
    /// </summary>
    /// <param name="node">調べるNode</param>
    /// <returns>参照Propertyがあればtrue</returns>
    private static bool ContainsReference(JsonElement node) {

        if (node.ValueKind == JsonValueKind.Object) {

            foreach (JsonProperty property in node.EnumerateObject()) {

                if (property.NameEquals("$ref") || ContainsReference(property.Value)) {

                    return true;

                }

            }

        }
        else if (node.ValueKind == JsonValueKind.Array) {

            foreach (JsonElement item in node.EnumerateArray()) {

                if (ContainsReference(item)) {

                    return true;

                }

            }

        }
        return false;

    }
    /// <summary>
    /// Pack内のJSON参照Pathを正規化する。
    /// </summary>
    /// <param name="path">読込元または参照先のPath</param>
    /// <returns>検証済みの正規化Path</returns>
    private static string Normalize(string path) {

        string normalized = AssetPath.Normalize(path);
        if (!normalized.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) {

            throw new InvalidDataException($"JSONの参照先には.jsonアセットを指定してください: {path}");

        }
        return normalized;

    }

}
