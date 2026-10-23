using Seisei3DActionGame.Gameplay;
using System.Reflection;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Scene JSONとGameObject・Component・PostProcessのManaged Object Graphを相互変換する。
/// </summary>
public static class SceneSerializer {

    /// <summary>
    /// SceneのGameObject / Transform / Component / PostProcessをJSONへ変換する。
    /// </summary>
    /// <param name = "scene">操作対象Scene</param>
    /// <returns>現在状態を変換したJSON表現を返す。</returns>
    public static string Serialize(Scene scene) {

        ArgumentNullException.ThrowIfNull(scene);
        // 名前つきの値は辞書、配列はListで木を組み立て、DataSerializerで一度に書き出す。
        List<object?> gameObjects = [];
        Dictionary<string, object?> root = new() {

            ["name"] = scene.Name,
            ["gameObjects"] = gameObjects

        };
        for (int gameObjectIndex = 0; gameObjectIndex < scene.GameObjects.Count; ++gameObjectIndex) {

            GameObject gameObject = scene.GameObjects[gameObjectIndex];
            List<object?> components = [];
            Dictionary<string, object?> gameObjectJson = new() {

                ["id"] = gameObject.Id,
                ["name"] = gameObject.Name,
                ["active"] = gameObject.Active,
                ["transform"] = gameObject.Transform,
                ["components"] = components

            };
            for (int componentIndex = 0; componentIndex < gameObject.Components.Count; ++componentIndex) {

                Component component = gameObject.Components[componentIndex];
                SceneComponentAttribute? attribute = component.GetType().GetCustomAttribute<SceneComponentAttribute>();
                if (attribute is null) {

                    throw new InvalidDataException($"Component is missing SceneComponentAttribute: {component.GetType().Name}");

                }

                Dictionary<string, object?> componentJson = new() {

                    ["type"] = attribute.TypeName

                };
                IReadOnlyList<SerializedComponentField> fields = component.GetSerializedFields();
                for (int fieldIndex = 0; fieldIndex < fields.Count; ++fieldIndex) {

                    SerializedComponentField field = fields[fieldIndex];
                    if (field.ValueType == typeof(GameObject)) {

                        GameObject? referencedGameObject = field.Value as GameObject;
                        if (referencedGameObject is not null && !ReferenceEquals(referencedGameObject.Scene, scene)) {

                            throw new InvalidDataException($"GameObject reference must point to the same Scene: {field.Name}");

                        }

                        componentJson[field.Name] = referencedGameObject?.Id;
                        continue;

                    }

                    componentJson[field.Name] = field.Value;

                }

                components.Add(componentJson);

            }

            gameObjects.Add(gameObjectJson);

        }

        root["postProcess"] = scene.PostProcess;
        return DataSerializer.Serialize(root, typeof(Dictionary<string, object?>));

    }
    /// <summary>
    /// SerializeしたScene JSONを指定Fileへ保存する。
    /// </summary>
    /// <param name = "scene">操作対象Scene</param>
    /// <param name = "filePath">対象AssetのPath</param>
    public static void Save(Scene scene, string filePath) {

        ArgumentNullException.ThrowIfNull(scene);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        string fullPath = Path.GetFullPath(filePath);
        string? directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory)) {

            Directory.CreateDirectory(directory);

        }

        File.WriteAllText(fullPath, Serialize(scene));

    }
    /// <summary>
    /// 対象を読み込む。
    /// </summary>
    /// <param name = "json">解析対象JSON</param>
    /// <param name = "registry">Scene JSONのComponent型を解決するComponentRegistry</param>
    public static Scene Load(string json, ComponentRegistry? registry = null) {

        // 入力を検証して、必要なAsset準備処理を開始する。
        registry ??= ComponentRegistry.CreateDefault();
        DataNode root = DataSerializer.Parse(json);
        string name = root.TryGet("name", out DataNode nameElement) && nameElement.Kind == DataKind.String ? nameElement.AsString() : "Scene";
        Scene scene = new(name);
        Dictionary<string, GameObject> gameObjectsById = new(StringComparer.Ordinal);
        List<(GameObject GameObject, DataNode Json)> gameObjectEntries = new();
        SettingsValidation.Require(root.TryGet("gameObjects", out DataNode gameObjects) && gameObjects.Kind == DataKind.Array, "scene.gameObjects", "array required");

        foreach (DataNode gameObjectJson in gameObjects.Items) {

            string gameObjectName = gameObjectJson.Get("name").AsString();
            string? gameObjectId = gameObjectJson.TryGet("id", out DataNode idElement) ? idElement.AsString() : null;
            Transform transform = gameObjectJson.TryGet("transform", out DataNode transformJson) ? transformJson.As<Transform>() ?? new Transform() : new Transform();
            GameObject gameObject = new GameObject.Builder().WithName(gameObjectName).WithTransform(transform).WithId(gameObjectId).Build();
            if (gameObjectJson.TryGet("active", out DataNode activeElement)) {

                gameObject.Active = activeElement.AsBool();

            }

            if (!gameObjectsById.TryAdd(gameObject.Id, gameObject)) {

                throw new InvalidDataException($"Duplicate GameObject ID: {gameObject.Id}");

            }

            scene.AddGameObject(gameObject);
            gameObjectEntries.Add((gameObject, gameObjectJson));

        }

        foreach ((GameObject GameObject, DataNode Json) entry in gameObjectEntries) {

            if (!entry.Json.TryGet("components", out DataNode components)) {

                continue;

            }

            if (components.Kind != DataKind.Array) {

                throw new InvalidDataException("GameObject.components must be an array.");

            }

            foreach (DataNode componentJson in components.Items) {

                entry.GameObject.AddComponent(registry.Create(json: componentJson, gameObjectsById: gameObjectsById));

            }

        }

        if (root.TryGet("postProcess", out DataNode postProcess) && postProcess.Kind == DataKind.Array) {

            foreach (DataNode effectJson in postProcess.Items) {

                PostProcessEffect? effect = effectJson.As<PostProcessEffect>();
                if (effect is not null) {

                    scene.PostProcess.Add(effect);

                }

            }

        }

        return scene;

    }

}
