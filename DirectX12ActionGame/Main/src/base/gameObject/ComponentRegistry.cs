using System.Text.Json;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Audio;
using Seisei3DActionGame.Debugging;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Scene JSONのtype名からComponent Factoryを解決し、重複登録を拒否する。
/// </summary>
public sealed class ComponentRegistry
{
    /// <summary>
    /// Component Typesを保持する。
    /// </summary>
    private readonly Dictionary<string, Type> _componentTypes =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Defaultを生成する。
    /// </summary>
    public static ComponentRegistry CreateDefault()
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        /// <summary>
        /// registryを保持する。
        /// </summary>
        ComponentRegistry registry = new();
        // JSONで使用可能なComponentを明示し、起動時のAssembly全走査を避ける。
        registry.Register("StaticModelRenderer", typeof(StaticModelRenderer));
        registry.Register("RiggedModelRenderer", typeof(RiggedModelRenderer));
        registry.Register("SpriteRenderer", typeof(SpriteRenderer));
        registry.Register("TextRenderer", typeof(TextRenderer));
        registry.Register("AudioSource", typeof(AudioSource));
        registry.Register("AssetPreloader", typeof(AssetPreloader));
        registry.Register("FpsLogger", typeof(FpsLogger));
        registry.Register("Camera", typeof(Camera));
        registry.Register("FreeCameraController", typeof(FreeCameraController));
        registry.Register("DirectionalLight", typeof(DirectionalLight));
        registry.Register("PointLight", typeof(PointLight));
        registry.Register("SpotLight", typeof(SpotLight));
        registry.Register("BoxCollider", typeof(BoxCollider));
        registry.Register("CapsuleCollider", typeof(CapsuleCollider));
        registry.Register("Rigidbody", typeof(Rigidbody));
        registry.Register("ParticleEmitter", typeof(ParticleEmitter));
        return registry;
    }
    /// <summary>
    /// ComponentまたはShaderの名前とFactory / Compile情報をRegistryへ登録する。
    /// </summary>
    /// <param name="typeName">Scene JSONへ保存するComponent Type名</param>
    /// <param name="componentType">生成または登録するComponentのType</param>
    public void Register(string typeName, Type componentType)
    {
        if (!typeof(Component).IsAssignableFrom(componentType) || componentType.IsAbstract)
        {
            throw new ArgumentException("Registered type must be a concrete Component.", nameof(componentType));
        }
        if (!_componentTypes.TryAdd(typeName, componentType))
        {
            throw new InvalidOperationException($"Component type is already registered: {typeName}");
        }
    }
    /// <summary>
    /// ComponentまたはShaderの名前とFactory / Compile情報をRegistryへ登録する。
    /// </summary>
    public void Register<T>() where T : Component
    {
        /// <summary>
        /// componentTypeを保持する。
        /// </summary>
        Type componentType = typeof(T);
        /// <summary>
        /// attributeを保持する。
        /// </summary>
        SceneComponentAttribute attribute = componentType
            .GetCustomAttributes(typeof(SceneComponentAttribute), false)
            .OfType<SceneComponentAttribute>()
            .SingleOrDefault()
            ?? throw new InvalidOperationException(
                $"{componentType.Name} needs SceneComponentAttribute.");
        Register(attribute.TypeName, componentType);
    }
    /// <summary>
    /// Scene JSONのtypeから登録済みComponent型を解決し、JSON内容をDeserializeして生成する。
    /// </summary>
    /// <param name="json">解析対象JSON</param>
    /// <param name="options">Model ImportまたはAsset Prepareへ適用するOption</param>
    /// <param name="gameObjectsById">Scene内GameObject参照を解決するID Map</param>
    /// <returns>JSONから生成したComponentを返す。</returns>
    public Component Create(
        JsonElement json,
        JsonSerializerOptions options,
        IReadOnlyDictionary<string, GameObject>? gameObjectsById = null)
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        if (!json.TryGetProperty("type", out JsonElement typeElement))
        {
            throw new InvalidDataException("Scene Component needs a type property.");
        }
        /// <summary>
        /// typeNameを保持する。
        /// </summary>
        string typeName = typeElement.GetString() ?? string.Empty;
        if (!_componentTypes.TryGetValue(typeName, out Type? componentType))
        {
            throw new InvalidDataException($"Unknown Scene Component type: {typeName}");
        }

        /// <summary>
        /// componentを保持する。
        /// </summary>
        Component component = (Component?)Activator.CreateInstance(componentType)
            ?? throw new InvalidDataException($"Component could not be created: {typeName}");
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
            if (!TryGetProperty(json, field.Name, out JsonElement fieldJson))
            {
                continue;
            }
            if (field.ValueType == typeof(GameObject))
            {
                if (fieldJson.ValueKind == JsonValueKind.Null)
                {
                    field.Value = null;
                    continue;
                }
                if (fieldJson.ValueKind != JsonValueKind.String)
                {
                    throw new InvalidDataException(
                        $"GameObject reference field must contain an ID string: {field.Name}");
                }
                /// <summary>
                /// gameObjectIdを保持する。
                /// </summary>
                string gameObjectId = fieldJson.GetString() ?? string.Empty;
                if (gameObjectsById is null ||
                    !gameObjectsById.TryGetValue(gameObjectId, out GameObject? referencedGameObject))
                {
                    throw new InvalidDataException(
                        $"GameObject reference ID was not found: {gameObjectId}");
                }
                field.Value = referencedGameObject;
                continue;
            }
            field.Value = JsonSerializer.Deserialize(fieldJson.GetRawText(), field.ValueType, options);
        }
        return component;
    }

    /// <summary>
    /// Json Objectから指定名のPropertyを大文字小文字を区別せず取得する。
    /// </summary>
    /// <param name="json">検索対象JSON</param>
    /// <param name="propertyName">検索するProperty名</param>
    /// <param name="value">見つかったProperty Value</param>
    /// <returns>Propertyが見つかった場合はtrueを返す。</returns>
    private static bool TryGetProperty(JsonElement json, string propertyName, out JsonElement value)
    {
        if (json.TryGetProperty(propertyName, out value))
        {
            return true;
        }
        foreach (
            /// <summary>
            /// propertyを保持する。
            /// </summary>
            JsonProperty property in json.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }
        value = default;
        return false;
    }
}
