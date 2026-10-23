using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Audio;
using Seisei3DActionGame.Debugging;
using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Scene JSONのtype名からComponent Factoryを解決し、重複登録を拒否する。
/// </summary>
public sealed class ComponentRegistry {

    /// <summary>
    /// Component Typesを保持する。
    /// </summary>
    private readonly Dictionary<string, Type> _componentTypes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Defaultを生成する。
    /// </summary>
    public static ComponentRegistry CreateDefault() {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        ComponentRegistry registry = new();
        // JSONで使用可能なComponentを明示し、起動時のAssembly全走査を避ける。
        registry.Register("StaticModelRenderer", typeof(StaticModelRenderer));
        registry.Register("SceneEnvironment", typeof(SceneEnvironment));
        registry.Register("StaticModelInstances", typeof(StaticModelInstances));
        registry.Register("RiggedModelRenderer", typeof(RiggedModelRenderer));
        registry.Register("SpriteRenderer", typeof(SpriteRenderer));
        registry.Register("TextRenderer", typeof(TextRenderer));
        registry.Register("AudioSource", typeof(AudioSource));
        registry.Register("AssetPreloader", typeof(AssetPreloader));
        registry.Register("FpsLogger", typeof(FpsLogger));
        registry.Register("FpsHud", typeof(FpsHud));
        registry.Register("Camera", typeof(Camera));
        registry.Register("DirectionalLight", typeof(DirectionalLight));
        registry.Register("PointLight", typeof(PointLight));
        registry.Register("SpotLight", typeof(SpotLight));
        registry.Register("BoxCollider", typeof(BoxCollider));
        registry.Register("CapsuleCollider", typeof(CapsuleCollider));
        registry.Register("SphereCollider", typeof(SphereCollider));
        registry.Register("CylinderCollider", typeof(CylinderCollider));
        registry.Register("Rigidbody", typeof(Rigidbody));
        registry.Register("Raycast", typeof(Raycast));
        registry.Register("ParticleEmitter", typeof(ParticleEmitter));
        registry.Register("ScreenEffectController", typeof(ScreenEffectController));
        registry.Register("EffekseerSpawner", typeof(EffekseerSpawner));
        return registry;

    }
    /// <summary>
    /// ComponentまたはShaderの名前とFactory / Compile情報をRegistryへ登録する。
    /// </summary>
    /// <param name = "typeName">Scene JSONへ保存するComponent Type名</param>
    /// <param name = "componentType">生成または登録するComponentのType</param>
    public void Register(string typeName, Type componentType) {

        if (!typeof(Component).IsAssignableFrom(componentType) || componentType.IsAbstract) {

            throw new ArgumentException("Registered type must be a concrete Component.", nameof(componentType));

        }

        if (!_componentTypes.TryAdd(typeName, componentType)) {

            throw new InvalidOperationException($"Component type is already registered: {typeName}");

        }

    }
    /// <summary>
    /// ComponentまたはShaderの名前とFactory / Compile情報をRegistryへ登録する。
    /// </summary>
    public void Register<T>()
        where T : Component {

        Type componentType = typeof(T);
        SceneComponentAttribute attribute = DataValidation.Required(componentType.GetCustomAttributes(typeof(SceneComponentAttribute), false).OfType<SceneComponentAttribute>().SingleOrDefault(), $"{componentType.Name} needs SceneComponentAttribute.");
        Register(attribute.TypeName, componentType);

    }
    /// <summary>
    /// JSONのtypeから登録済みComponentを生成し、Scene参照を解決する。
    /// </summary>
    /// <param name = "json">生成設定を記述したJSON</param>
    /// <param name = "gameObjectsById">Scene ObjectのIDから参照を解決する一覧</param>
    /// <returns>Createの処理結果</returns>
    public Component Create(DataNode json, IReadOnlyDictionary<string, GameObject>? gameObjectsById = null) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        if (!json.TryGet("type", out DataNode typeElement)) {

            throw new InvalidDataException("Scene Component needs a type property.");

        }

        string typeName = typeElement.Kind == DataKind.String ? typeElement.AsString() : string.Empty;
        if (!_componentTypes.TryGetValue(typeName, out Type? componentType)) {

            throw new InvalidDataException($"Unknown Scene Component type: {typeName}");

        }

        Component component = DataValidation.Required((Component?)Activator.CreateInstance(componentType), $"Component could not be created: {typeName}");
        IReadOnlyList<SerializedComponentField> fields = component.GetSerializedFields();
        for (int fieldIndex = 0; fieldIndex < fields.Count; ++fieldIndex) {

            SerializedComponentField field = fields[fieldIndex];
            if (!json.TryGet(field.Name, out DataNode fieldJson)) {

                continue;

            }

            if (field.ValueType == typeof(GameObject)) {

                if (fieldJson.Kind == DataKind.Null) {

                    field.Value = null;
                    continue;

                }

                if (fieldJson.Kind != DataKind.String) {

                    throw new InvalidDataException($"GameObject reference field must contain an ID string: {field.Name}");

                }

                string gameObjectId = fieldJson.AsString();
                SettingsValidation.NotNull(gameObjectsById, field.Name, "GameObject reference table required");
                SettingsValidation.Require(gameObjectsById.TryGetValue(gameObjectId, out GameObject? referencedGameObject), field.Name, $"GameObject reference ID was not found: {gameObjectId}");

                field.Value = referencedGameObject;
                continue;

            }

            field.Value = DataSerializer.Deserialize(fieldJson, field.ValueType);

        }

        return component;

    }

}
