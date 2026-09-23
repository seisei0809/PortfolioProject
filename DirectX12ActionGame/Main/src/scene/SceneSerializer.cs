using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Scene JSONとGameObject・Component・PostProcessのManaged Object Graphを相互変換する。
/// </summary>
public static class SceneSerializer
{
    /// <summary>
    /// Optionsを保持する。
    /// </summary>
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    /// <summary>
    /// SceneのGameObject / Transform / Component / PostProcessをJSONへ変換する。
    /// </summary>
    /// <param name="scene">操作対象Scene</param>
    /// <returns>現在状態を変換したJSON表現を返す。</returns>
    public static string Serialize(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);

        /// <summary>
        /// rootを保持する。
        /// </summary>
        JsonObject root = new();
        root["name"] = scene.Name;
        /// <summary>
        /// gameObjectsを保持する。
        /// </summary>
        JsonArray gameObjects = new();
        root["gameObjects"] = gameObjects;

        for (
            /// <summary>
            /// gameObjectIndexを保持する。
            /// </summary>
            int gameObjectIndex = 0; gameObjectIndex < scene.GameObjects.Count; ++gameObjectIndex)
        {
            /// <summary>
            /// gameObjectを保持する。
            /// </summary>
            GameObject gameObject = scene.GameObjects[gameObjectIndex];
            /// <summary>
            /// gameObjectJsonを保持する。
            /// </summary>
            JsonObject gameObjectJson = new();
            gameObjectJson["id"] = gameObject.Id;
            gameObjectJson["name"] = gameObject.Name;
            gameObjectJson["active"] = gameObject.Active;
            gameObjectJson["transform"] = JsonSerializer.SerializeToNode(gameObject.Transform, Options);
            /// <summary>
            /// componentsを保持する。
            /// </summary>
            JsonArray components = new();
            gameObjectJson["components"] = components;

            for (
                /// <summary>
                /// componentIndexを保持する。
                /// </summary>
                int componentIndex = 0; componentIndex < gameObject.Components.Count; ++componentIndex)
            {
                /// <summary>
                /// componentを保持する。
                /// </summary>
                Component component = gameObject.Components[componentIndex];
                /// <summary>
                /// attributeを保持する。
                /// </summary>
                SceneComponentAttribute? attribute = component.GetType()
                    .GetCustomAttribute<SceneComponentAttribute>();
                if (attribute is null)
                {
                    throw new InvalidDataException(
                        $"Component is missing SceneComponentAttribute: {component.GetType().Name}");
                }

                /// <summary>
                /// componentJsonを保持する。
                /// </summary>
                JsonObject componentJson = new();
                componentJson["type"] = attribute.TypeName;
                /// <summary>
                /// fieldsを保持する。
                /// </summary>
                IReadOnlyList<SerializedComponentField> fields = component.GetSerializedFields();
                for (
                    /// <summary>
                    /// fieldIndexを保持する。
                    /// </summary>
                    int fieldIndex = 0; fieldIndex < fields.Count; ++fieldIndex)
                {
                    /// <summary>
                    /// fieldを保持する。
                    /// </summary>
                    SerializedComponentField field = fields[fieldIndex];
                    if (field.ValueType == typeof(GameObject))
                    {
                        /// <summary>
                        /// referencedGameObjectを保持する。
                        /// </summary>
                        GameObject? referencedGameObject = field.Value as GameObject;
                        if (referencedGameObject is not null &&
                            !ReferenceEquals(referencedGameObject.Scene, scene))
                        {
                            throw new InvalidDataException(
                                $"GameObject reference must point to the same Scene: {field.Name}");
                        }
                        componentJson[field.Name] = referencedGameObject?.Id;
                        continue;
                    }
                    componentJson[field.Name] = JsonSerializer.SerializeToNode(
                        field.Value,
                        field.ValueType,
                        Options);
                }
                components.Add(componentJson);
            }
            gameObjects.Add(gameObjectJson);
        }

        root["postProcess"] = JsonSerializer.SerializeToNode(scene.PostProcess, Options);
        return root.ToJsonString(Options);
    }
    /// <summary>
    /// SerializeしたScene JSONを指定Fileへ保存する。
    /// </summary>
    /// <param name="scene">操作対象Scene</param>
    /// <param name="filePath">対象AssetのPath</param>
    public static void Save(Scene scene, string filePath)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        /// <summary>
        /// fullPathを保持する。
        /// </summary>
        string fullPath = Path.GetFullPath(filePath);
        /// <summary>
        /// directoryを保持する。
        /// </summary>
        string? directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
        File.WriteAllText(fullPath, Serialize(scene));
    }
    /// <summary>
    /// 対象を読み込む。
    /// </summary>
    /// <param name="json">解析対象JSON</param>
    /// <param name="registry">Scene JSONのComponent型を解決するComponentRegistry</param>
    public static Scene Load(string json, ComponentRegistry? registry = null)
    {
        // 入力を検証して、必要なAsset準備処理を開始する。
        registry ??= ComponentRegistry.CreateDefault();
        /// <summary>
        /// documentを保持する。
        /// </summary>
        using JsonDocument document = JsonDocument.Parse(json);
        /// <summary>
        /// rootを保持する。
        /// </summary>
        JsonElement root = document.RootElement;
        /// <summary>
        /// nameを保持する。
        /// </summary>
        string name = root.TryGetProperty("name", out JsonElement nameElement)
            ? nameElement.GetString() ?? "Scene"
            : "Scene";
        /// <summary>
        /// sceneを保持する。
        /// </summary>
        Scene scene = new(name);
        /// <summary>
        /// gameObjectsByIdを保持する。
        /// </summary>
        Dictionary<string, GameObject> gameObjectsById = new(StringComparer.Ordinal);
        /// <summary>
        /// gameObjectEntriesを保持する。
        /// </summary>
        List<(GameObject GameObject, JsonElement Json)> gameObjectEntries = new();

        if (!root.TryGetProperty("gameObjects", out JsonElement gameObjects) ||
            gameObjects.ValueKind != JsonValueKind.Array)
        {
            throw new InvalidDataException("Scene needs a gameObjects array.");
        }

        foreach (
            /// <summary>
            /// gameObjectJsonを保持する。
            /// </summary>
            JsonElement gameObjectJson in gameObjects.EnumerateArray())
        {
            /// <summary>
            /// gameObjectNameを保持する。
            /// </summary>
            string gameObjectName = gameObjectJson.GetProperty("name").GetString() ?? "GameObject";
            /// <summary>
            /// gameObjectIdを保持する。
            /// </summary>
            string? gameObjectId = gameObjectJson.TryGetProperty("id", out JsonElement idElement)
                ? idElement.GetString()
                : null;
            /// <summary>
            /// transformを保持する。
            /// </summary>
            Transform transform = gameObjectJson.TryGetProperty("transform", out JsonElement transformJson)
                ? JsonSerializer.Deserialize<Transform>(transformJson.GetRawText(), Options) ?? new Transform()
                : new Transform();
            /// <summary>
            /// gameObjectを保持する。
            /// </summary>
            GameObject gameObject = new(gameObjectName, transform, gameObjectId);
            if (gameObjectJson.TryGetProperty("active", out JsonElement activeElement))
            {
                gameObject.Active = activeElement.GetBoolean();
            }
            if (!gameObjectsById.TryAdd(gameObject.Id, gameObject))
            {
                throw new InvalidDataException($"Duplicate GameObject ID: {gameObject.Id}");
            }
            scene.AddGameObject(gameObject);
            gameObjectEntries.Add((gameObject, gameObjectJson));
        }

        foreach (
            /// <summary>
            /// entryを保持する。
            /// </summary>
            (GameObject GameObject, JsonElement Json) entry in gameObjectEntries)
        {
            if (!entry.Json.TryGetProperty("components", out JsonElement components))
            {
                continue;
            }
            if (components.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidDataException("GameObject.components must be an array.");
            }
            foreach (
                /// <summary>
                /// componentJsonを保持する。
                /// </summary>
                JsonElement componentJson in components.EnumerateArray())
            {
                entry.GameObject.AddComponent(
                    registry.Create(componentJson, Options, gameObjectsById));
            }
        }

        if (root.TryGetProperty("postProcess", out JsonElement postProcess) &&
            postProcess.ValueKind == JsonValueKind.Array)
        {
            foreach (
                /// <summary>
                /// effectJsonを保持する。
                /// </summary>
                JsonElement effectJson in postProcess.EnumerateArray())
            {
                /// <summary>
                /// effectを保持する。
                /// </summary>
                PostProcessEffect? effect = JsonSerializer.Deserialize<PostProcessEffect>(
                    effectJson.GetRawText(),
                    Options);
                if (effect is not null)
                {
                    scene.PostProcess.Add(effect);
                }
            }
        }
        return scene;
    }
}
