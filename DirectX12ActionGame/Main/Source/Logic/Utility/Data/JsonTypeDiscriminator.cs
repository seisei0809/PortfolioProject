using Seisei3DActionGame.Data;
using System.Text.Json;

namespace Seisei3DActionGame.Data;

/// <summary>
/// 多態JSONの種類名を通常のDataSerializerと同じ大文字小文字の扱いで読む。
/// </summary>
internal static class JsonTypeDiscriminator {

    /// <summary>
    /// Objectのtypeを大文字小文字を区別せずに取得する。
    /// </summary>
    /// <param name = "root">設定Object</param>
    /// <param name = "kind">エラーに表示する設定の種類</param>
    /// <returns>空でない種類ID</returns>
    internal static string Read(JsonElement root, string kind) {

        if (root.ValueKind == JsonValueKind.Object) {

            foreach (JsonProperty property in root.EnumerateObject()) {

                if (string.Equals(property.Name, "type",
                    StringComparison.OrdinalIgnoreCase) && property.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(property.Value.GetString())) {

                    return DataValidation.Required(property.Value.GetString(), "type値が文字列ではない。");

                }

            }

        }

        throw new JsonException(kind + " の型を指定してください。");

    }

}
