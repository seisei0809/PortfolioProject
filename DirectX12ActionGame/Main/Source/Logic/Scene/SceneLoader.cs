using Seisei3DActionGame.Data;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Scene JSONからGameObject・Component・PostProcessの構成を読み込む。
/// </summary>
public static class SceneLoader {

    /// <summary>
    /// 対象を読み込む。
    /// </summary>
    /// <param name = "json">解析対象JSON</param>
    /// <param name = "registry">Scene JSONのComponent型を解決するComponentRegistry</param>
    public static Scene Load(string json, ComponentRegistry? registry = null) {

        // 入力を検証して、必要なAsset準備処理を開始する。
        registry ??= ComponentRegistry.CreateDefault();
        DataNode root = DataSerializer.Parse(json);
        string name = root.TryGet("name",
            out DataNode nameElement) && nameElement.Kind == DataKind.String ? nameElement.AsString() : "Scene";
        Scene scene = new(name);
        Dictionary<string, GameObject> gameObjectsById = new(StringComparer.Ordinal);
        List<(GameObject GameObject, DataNode Json)> gameObjectEntries = new();
        SettingsValidation.Require(root.TryGet("gameObjects",
            out DataNode gameObjects) && gameObjects.Kind == DataKind.Array, "scene.gameObjects", "配列を指定してください。");

        foreach (DataNode gameObjectJson in gameObjects.Items) {

            string gameObjectName = gameObjectJson.Get("name").AsString();
            string? gameObjectId = gameObjectJson.TryGet("id", out DataNode idElement) ? idElement.AsString() : null;
            Transform transform = gameObjectJson.TryGet("transform",
                out DataNode transformJson) ? transformJson.As<Transform>() ?? new Transform() : new Transform();
            GameObject gameObject = new GameObject.Builder().WithName(gameObjectName).WithTransform(transform).WithId(gameObjectId).Build();
            if (gameObjectJson.TryGet("active", out DataNode activeElement)) {

                gameObject.Active = activeElement.AsBool();

            }

            if (!gameObjectsById.TryAdd(gameObject.Id, gameObject)) {

                throw new InvalidDataException($"GameObjectのIDが重複しています: {gameObject.Id}");

            }

            scene.AddGameObject(gameObject);
            gameObjectEntries.Add((gameObject, gameObjectJson));

        }

        foreach ((GameObject GameObject, DataNode Json) entry in gameObjectEntries) {

            if (!entry.Json.TryGet("components", out DataNode components)) {

                continue;

            }

            if (components.Kind != DataKind.Array) {

                throw new InvalidDataException("GameObject.componentsには配列を指定してください。");

            }

            foreach (DataNode componentJson in components.Items) {

                entry.GameObject.AddComponent(registry.Create(json: componentJson, gameObjectsById: gameObjectsById));

            }

        }

        // すべての部品を作ってから、非表示UIも含めて親子を検証する。
        foreach (Seisei3DActionGame.UI.RectTransform rect in scene.GetComponents<Seisei3DActionGame.UI.RectTransform>()) {

            rect.InitializeHierarchy();

        }

        foreach (SpriteRenderer sprite in scene.GetComponents<SpriteRenderer>()) {

            _ = sprite.Layout;

        }
        foreach (TextRenderer text in scene.GetComponents<TextRenderer>()) {

            _ = text.Layout;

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
