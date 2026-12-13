using Seisei3DActionGame.Data;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Scene JSONのtype名からComponent Factoryを解決し、重複登録を拒否する。
/// </summary>
public sealed partial class ComponentRegistry {

    /// <summary>
    /// Component Typesを保持する。
    /// </summary>
    private readonly Dictionary<string, Type> _componentTypes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// SceneComponent属性からビルド時に生成した登録一覧を作る。
    /// </summary>
    /// <returns>このAssembly内の属性付きComponentを登録した新しいRegistry</returns>
    public static ComponentRegistry CreateDefault() {

        ComponentRegistry registry = new();
        registry.RegisterAttributedComponents();
        return registry;

    }
    /// <summary>
    /// ビルド時の属性収集結果を登録する。生成コードがない場合はコンパイルを失敗させる。
    /// </summary>
    private partial void RegisterAttributedComponents();
    /// <summary>
    /// Sceneのtype名と具象Component型を登録し、重複や抽象型を拒否する。
    /// </summary>
    /// <param name="typeName">Scene JSONへ保存するComponent Type名</param>
    /// <param name="componentType">生成または登録するComponentのType</param>
    public void Register(string typeName, Type componentType) {

        if (!typeof(Component).IsAssignableFrom(componentType) || componentType.IsAbstract) {

            throw new ArgumentException("登録する型は具象のComponentである必要があります。", nameof(componentType));

        }

        if (!_componentTypes.TryAdd(typeName, componentType)) {

            throw new InvalidOperationException($"Componentの型はすでに登録されています: {typeName}");

        }

    }
    /// <summary>
    /// SceneComponent属性のtype名でComponent型を登録する。
    /// </summary>
    /// <typeparam name="T">SceneComponent属性を持つ具象Component</typeparam>
    public void Register<T>()
        where T : Component {

        Type componentType = typeof(T);
        SceneComponentAttribute attribute = DataValidation.Required(componentType.GetCustomAttributes(typeof(SceneComponentAttribute),
            false).OfType<SceneComponentAttribute>().SingleOrDefault(), $"{componentType.Name}にはSceneComponentAttributeが必要です。");
        Register(attribute.TypeName, componentType);

    }
    /// <summary>
    /// JSONのtypeから登録済みComponentを生成し、Scene参照を解決する。
    /// </summary>
    /// <param name="json">生成設定を記述したJSON</param>
    /// <param name="gameObjectsById">Scene ObjectのIDから参照を解決する一覧</param>
    /// <returns>SerializeFieldとScene参照を復元した未開始のComponent</returns>
    public Component Create(DataNode json, IReadOnlyDictionary<string, GameObject>? gameObjectsById = null) {

        if (!json.TryGet("type", out DataNode typeElement)) {

            throw new InvalidDataException("シーンのComponentにはtypeプロパティが必要です。");

        }

        string typeName = typeElement.Kind == DataKind.String ? typeElement.AsString() : string.Empty;
        if (!_componentTypes.TryGetValue(typeName, out Type? componentType)) {

            throw new InvalidDataException($"未登録のScene Componentの型です: {typeName}");

        }

        Component component = DataValidation.Required((Component?)Activator.CreateInstance(componentType),
            $"Componentを作成できませんでした: {typeName}");
        IReadOnlyList<SerializedComponentField> fields = component.GetSerializedFields();
        for (int fieldIndex = 0; fieldIndex < fields.Count; ++fieldIndex) {

            SerializedComponentField field = fields[fieldIndex];
            if (!json.TryGet(field.Name, out DataNode fieldJson)) {

                continue;

            }

            if (field.ValueType == typeof(GameObject)) {

                field.Value = ResolveReference(fieldJson, field.Name, gameObjectsById);
                continue;

            }
            if (field.ValueType == typeof(GameObject[])) {

                if (fieldJson.Kind == DataKind.Null) {

                    field.Value = null;
                    continue;

                }
                SettingsValidation.Require(fieldJson.Kind == DataKind.Array, field.Name, "GameObjectの参照にはIDの配列を指定してください。");
                field.Value = fieldJson.Items.Select(item => ResolveReference(item, field.Name, gameObjectsById)).ToArray();
                continue;

            }
            field.Value = DataSerializer.Deserialize(fieldJson, field.ValueType);

        }

        return component;

    }

    /// <summary>
    /// Sceneを組み立てる時に、保存されたIDを配置済みObjectの実参照へ解決する。
    /// </summary>
    /// <param name="value">IDの文字列、またはnull</param>
    /// <param name="field">接続するフィールドの名前</param>
    /// <param name="objects">同じSceneに配置したObjectの参照表</param>
    /// <returns>参照先の実体。明示的なnullならnull</returns>
    private static GameObject? ResolveReference(DataNode value, string field, IReadOnlyDictionary<string, GameObject>? objects) {

        if (value.Kind == DataKind.Null) {

            return null;

        }
        SettingsValidation.Require(value.Kind == DataKind.String, field, "GameObjectの参照にはIDの文字列を指定してください。");
        string id = value.AsString();
        SettingsValidation.NotNull(objects, field, "GameObjectの参照テーブルを指定してください。");
        SettingsValidation.Require(objects.TryGetValue(id, out GameObject? result), field, $"参照先のGameObjectのIDが見つかりません: {id}");
        return result;

    }

}
