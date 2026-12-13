using System.Text.Json;

using Seisei3DActionGame.Editor;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Profileと参照先をたどり、編集できるファイルと使用中のClipを集める。
/// </summary>
internal sealed class EditorFieldCatalog {

    /// <summary>
    /// 編集可能な元JSONの一覧を保持する。
    /// </summary>
    internal List<string> Files { get; } = [];
    /// <summary>
    /// 設定から見つかったアニメーション名を保持する。
    /// </summary>
    internal List<string> Clips { get; } = [];

    /// <summary>
    /// ボスの構成から参照をたどり、許可された項目があるファイルだけを並べる。
    /// </summary>
    /// <param name="workspace">開発側JSONの読込と編集内容</param>
    /// <param name="boss">調整するボスの接続定義</param>
    /// <param name="labels">編集を許可したキーと日本語の表示名</param>
    internal EditorFieldCatalog(EditorAssetWorkspace workspace, EditorBossDefinition boss, IReadOnlyDictionary<string, string> labels) {

        HashSet<string> visited = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> clips = new(StringComparer.Ordinal);
        Queue<string> pending = new();
        pending.Enqueue(boss.Profile);
        using (JsonDocument scene = EditorJsonDocument.Parse(workspace.ReadSource(boss.Scene))) {

            foreach (JsonElement item in scene.RootElement.GetProperty("gameObjects").EnumerateArray()) {

                if (item.TryGetProperty("id", out JsonElement id) && id.GetString() == boss.Actor) {

                    Discover(item, pending, clips);

                }

            }

        }

        while (pending.TryDequeue(out string? path)) {

            if (!visited.Add(path)) {

                continue;

            }

            string text = workspace.ReadSource(path);
            using JsonDocument document = EditorJsonDocument.Parse(text);
            if (EditorSettingFields.Read(text, labels, IsDamageFile(path)).Count > 0) {

                Files.Add(path);

            }

            Discover(document.RootElement, pending, clips);

        }

        Files.Sort(StringComparer.Ordinal);
        Clips.AddRange(clips.Order(StringComparer.Ordinal));

    }

    /// <summary>
    /// 攻撃ごとの名前がキーになるダメージ表かを判定する。
    /// </summary>
    /// <param name="path">Assetsからの相対JSONパス</param>
    /// <returns>攻撃ごとのダメージ表ならtrue</returns>
    internal static bool IsDamageFile(string path) => Path.GetFileName(path).Equals("Damage.json", StringComparison.OrdinalIgnoreCase);
    /// <summary>
    /// JSONへの参照とClip名を、ファイルの配置に依存せず集める。
    /// </summary>
    /// <param name="node">調べるJSONの要素</param>
    /// <param name="pending">参照先を追加する待機列</param>
    /// <param name="clips">見つかったClip名の追加先</param>
    /// <param name="key">現在の設定キー</param>
    private static void Discover(JsonElement node, Queue<string> pending, HashSet<string> clips, string key = "") {

        if (node.ValueKind == JsonValueKind.Object) {

            foreach (JsonProperty property in node.EnumerateObject()) {

                Discover(property.Value, pending, clips, property.Name);

            }

        }
        else if (node.ValueKind == JsonValueKind.Array) {

            foreach (JsonElement item in node.EnumerateArray()) {

                Discover(item, pending, clips, key);

            }

        }
        else if (node.ValueKind == JsonValueKind.String) {

            string value = node.GetString()!;
            if (value.EndsWith(".json", StringComparison.OrdinalIgnoreCase) && (value.StartsWith("Characters/", StringComparison.OrdinalIgnoreCase) || value.StartsWith("Timelines/", StringComparison.OrdinalIgnoreCase))) {

                pending.Enqueue(value);

            }
            else if (value.Length > 0 && (key == "animation" || key.EndsWith("Clip", StringComparison.Ordinal))) {

                clips.Add(value);

            }

        }

    }

}
