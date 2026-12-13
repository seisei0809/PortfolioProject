using System.Reflection;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Scene JSONから読み込むComponent type名をClassへ関連付けるMetadata。
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class SceneComponentAttribute : Attribute {

    /// <summary>
    /// Type Nameを取得する。
    /// </summary>
    public string TypeName { get; }

    /// <summary>
    /// SceneComponentAttributeを初期化する。
    /// </summary>
    /// <param name="typeName">Scene JSONから読み込むComponent Type名</param>
    public SceneComponentAttribute(string typeName) {

        TypeName = typeName;

    }

}

/// <summary>
/// Scene JSONの汎用Serialization対象Fieldを示すMarker。
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class SerializeFieldAttribute : Attribute {

}

/// <summary>
/// Serialize対象FieldのComponent、Field情報、現在値をまとめる。
/// </summary>
internal sealed class SerializedComponentField {

    /// <summary>
    /// Scene JSONで使うFieldの名前を取得する。
    /// </summary>
    internal string Name => Field.Name;
    /// <summary>
    /// Value Typeを取得する。
    /// </summary>
    internal Type ValueType => Field.FieldType;
    /// <summary>
    /// Valueを取得または設定する。
    /// </summary>
    internal object? Value { get => Field.GetValue(TargetComponent); set => Field.SetValue(TargetComponent, value); }

    /// <summary>
    /// 対象Componentを取得する。
    /// </summary>
    private Component TargetComponent { get; }
    /// <summary>
    /// Reflectionで取得したFieldの情報を取得する。
    /// </summary>
    private FieldInfo Field { get; }

    /// <summary>
    /// SerializedComponentFieldを初期化する。
    /// </summary>
    /// <param name="component">Serialized Fieldを所有するComponent</param>
    /// <param name="field">Reflectionで取得したSerialized Field情報</param>
    internal SerializedComponentField(Component component, FieldInfo field) {

        TargetComponent = component;
        Field = field;

    }

}

/// <summary>
/// GameObjectに属するLifecycle、Enabled状態、Scene保存対象Fieldの共通基盤を提供する。
/// </summary>
public abstract class Component {

    /// <summary>
    /// Serialized Enabled値。実効Active状態とは区別して保持する。
    /// </summary>
    [SerializeField]
    private bool enabled = true;

    /// <summary>
    /// 型ごとのSerialize対象FieldInfoを保持するキャッシュ。
    /// </summary>
    private static readonly Dictionary<Type, FieldInfo[]> s_serializedFieldCache = new();

    /// <summary>
    /// Sceneへ登録された時に受け取った共有の機能を保持する。
    /// </summary>
    private GameContext? _context;
    /// <summary>
    /// game Objectを保持する。
    /// </summary>
    private GameObject? _gameObject;
    /// <summary>
    /// OnStartを呼んだかを保持する。
    /// </summary>
    private bool _started;
    /// <summary>
    /// Awake / Startの実行中かを保持し、Lifecycleの再入を防ぐ。
    /// </summary>
    private bool _starting;
    /// <summary>
    /// Start中に削除要求を受けたことを保持し、Start終了後にCleanupする。
    /// </summary>
    private bool _destroyRequested;
    /// <summary>
    /// 最後にNative Resourceへ通知した実効Active状態。
    /// </summary>
    private bool _effectiveActive;

    /// <summary>
    /// Game Objectを取得する。
    /// </summary>
    public GameObject GameObject => _gameObject ?? throw new InvalidOperationException("ComponentはGameObjectへ追加されていません。");
    /// <summary>
    /// 所属するSceneを取得する。Sceneへ登録される前なら例外にする。
    /// </summary>
    public Scene Scene => GameObject.Scene ?? throw new InvalidOperationException("ComponentはSceneへ追加されていません。");
    /// <summary>
    /// Enabledを取得または設定する。
    /// </summary>
    public bool Enabled {

        get => enabled;
        set {

            if (enabled == value) {

                return;

            }

            enabled = value;
            RefreshEffectiveActiveState();

        }

    }

    /// <summary>
    /// 共有の機能を取得する。Sceneへ登録される前なら例外にする。
    /// </summary>
    protected GameContext Context => _context ?? throw new InvalidOperationException("Componentは開始されていません。");
    /// <summary>
    /// Native機能を呼ぶCoreRuntimeを取得する。
    /// </summary>
    protected CoreRuntime Core => Context.Core;
    /// <summary>
    /// 入力のAction Mapを持つInputを取得する。
    /// </summary>
    protected Input Input => Context.Input;
    /// <summary>
    /// Pack内のAssetを読むAssetManagerを取得する。
    /// </summary>
    protected AssetManager Assets => Context.Assets;
    /// <summary>
    /// Scene Managerを取得する。
    /// </summary>
    protected SceneManager SceneManager => Context.SceneManager;
    /// <summary>
    /// 画面のUIの基準の大きさと配置を持つUIBoardを取得する。
    /// </summary>
    protected UIBoard UIBoard => Context.UIBoard;
    /// <summary>
    /// Scene所属・GameObject.Active・Enabledを合わせた現在の実効Active状態を取得する。
    /// </summary>
    protected bool IsEffectivelyActive => _started && _gameObject?.Scene is not null && _gameObject.ActiveInHierarchy && enabled;
    /// <summary>
    /// Awake / Startが正常完了し、このComponentがRuntime Resourceを保持できる状態ならtrue。
    /// </summary>
    protected bool IsRuntimeStarted => _started;

    /// <summary>
    /// Component開始前に必要なAsset Requestと初期状態を準備する。
    /// </summary>
    public virtual void Awake() {

    }
    /// <summary>
    /// Component開始時の初期化処理を行う。
    /// </summary>
    public virtual void Start() {

    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public virtual void Update(float deltaSeconds) {

    }
    /// <summary>
    /// Core.Update内のPhysics Stepより前にNative側へ必要な状態を同期する。
    /// </summary>
    public virtual void PrePhysicsUpdate() {

    }
    /// <summary>
    /// 通常Update後に必要な同期処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public virtual void LateUpdate(float deltaSeconds) {

    }
    /// <summary>
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    public virtual void Render() {

    }
    /// <summary>
    /// Component破棄時に所有Resourceを解放する。
    /// </summary>
    public virtual void OnDestroy() {

    }

    /// <summary>
    /// GameObject.ActiveとComponent.Enabledから決まる実効Active状態が変わった時に呼ばれる。
    /// Native Resourceを所有するComponentは、falseで描画・衝突・再生などRuntime参加を停止する。
    /// </summary>
    /// <param name="active">Scene所属中かつGameObject.ActiveとEnabledが両方trueならtrue</param>
    protected virtual void OnActiveStateChanged(bool active) {

    }

    /// <summary>
    /// Serialized Fieldsを取得する。Reflectionの結果は型ごとに一度だけ求める。
    /// </summary>
    /// <returns>取得したSerialized Fieldsを返す。</returns>
    internal IReadOnlyList<SerializedComponentField> GetSerializedFields() {

        FieldInfo[] fieldInfos = GetSerializedFieldInfos(GetType());
        List<SerializedComponentField> fields = new(fieldInfos.Length);
        foreach (FieldInfo field in fieldInfos) {

            fields.Add(new SerializedComponentField(this, field));

        }

        return fields;

    }
    /// <summary>
    /// 指定型から基底Componentまでの[SerializeField]付きFieldを、派生側から順に取得し型ごとにキャッシュする。
    /// </summary>
    /// <param name="type">調べるComponent型</param>
    /// <returns>Serialize対象のFieldInfo一覧を返す。</returns>
    private static FieldInfo[] GetSerializedFieldInfos(Type type) {

        if (s_serializedFieldCache.TryGetValue(type, out FieldInfo[]? cached)) {

            return cached;

        }

        List<FieldInfo> fields = new();
        Type? componentType = type;
        while (componentType is not null && typeof(Component).IsAssignableFrom(componentType)) {

            FieldInfo[] componentFields = componentType.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            for (int index = 0; index < componentFields.Length; ++index) {

                FieldInfo field = componentFields[index];
                if (field.GetCustomAttribute<SerializeFieldAttribute>() is not null) {

                    fields.Add(field);

                }

            }

            componentType = componentType.BaseType;

        }

        FieldInfo[] result = fields.ToArray();
        s_serializedFieldCache[type] = result;
        return result;

    }
    /// <summary>
    /// GameObjectへ所属させる。別GameObjectへの再所属は拒否する。
    /// </summary>
    /// <param name="gameObject">所属先GameObject</param>
    internal void Attach(GameObject gameObject) {

        ArgumentValidation.NotNull(gameObject);
        if (_gameObject is not null) {

            throw new InvalidOperationException("一つのComponentを複数のGameObjectへ追加できません。");

        }

        _gameObject = gameObject;

    }
    /// <summary>
    /// 指定GameObjectからの所属を外す。
    /// </summary>
    /// <param name="gameObject">所属を外すGameObject</param>
    internal void Detach(GameObject gameObject) {

        if (!ReferenceEquals(_gameObject, gameObject)) {

            throw new InvalidOperationException("Componentは指定されたGameObjectに属していません。");

        }

        _gameObject = null;

    }
    /// <summary>
    /// 未開始ComponentのAwake / Startを一度だけ実行し、開始中の再入を防ぐ。
    /// </summary>
    /// <param name="context">ComponentがNative Resourceへ接続する現在のGameContext</param>
    internal void EnsureStarted(GameContext context) {

        // Start中に自身が削除された場合、Destroyをその場で再入させず、
        // Start呼出しが戻った直後にOnDestroyを1回だけ実行する。
        if (_started || _starting || !Enabled) {

            return;

        }

        _context = context;
        _starting = true;
        try {

            Awake();
            if (!_destroyRequested) {

                Start();

            }

            if (_destroyRequested) {

                OnDestroy();
                _context = null;
                return;

            }

            _started = true;
            RefreshEffectiveActiveState();

        }
        catch {

            // Start途中でNative Resourceを生成したComponentでも、失敗時にリークさせない。
            try {

                OnDestroy();

            }
            finally {

                _context = null;

            }

            throw;

        }
        finally {

            _starting = false;
            _destroyRequested = false;

        }

    }
    /// <summary>
    /// Componentを現在Frameの状態へ更新する。
    /// </summary>
    /// <param name="context">Core、Asset、UI等を共有するGameContext</param>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    internal void UpdateComponent(GameContext context, float deltaSeconds) {

        if (!TryPrepareForLifecycle(context)) {

            return;

        }

        Update(deltaSeconds);

    }
    /// <summary>
    /// Core.Update内のPhysics Stepより前にComponentのNative入力同期を呼ぶ。
    /// </summary>
    /// <param name="context">Core、Asset、UI等を共有するGameContext</param>
    internal void PrePhysicsUpdateComponent(GameContext context) {

        if (!TryPrepareForLifecycle(context)) {

            return;

        }

        PrePhysicsUpdate();

    }
    /// <summary>
    /// Core.Update後にComponentのLateUpdateを呼び、途中削除時はLifecycleを継続しない。
    /// </summary>
    /// <param name="context">Core、Asset、UI等を共有するGameContext</param>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    internal void LateUpdateComponent(GameContext context, float deltaSeconds) {

        if (!TryPrepareForLifecycle(context)) {

            return;

        }

        LateUpdate(deltaSeconds);

    }
    /// <summary>
    /// Componentの現在状態を描画処理へ反映する。
    /// </summary>
    /// <param name="context">Core、Asset、UI等を共有するGameContext</param>
    internal void RenderComponent(GameContext context) {

        if (!TryPrepareForLifecycle(context)) {

            return;

        }

        Render();

    }
    /// <summary>
    /// Enabledを確認し、未開始なら開始したうえで、フレーム処理を呼べる状態かを返す。
    /// </summary>
    /// <param name="context">Core、Asset、UI等を共有するGameContext</param>
    /// <returns>フレーム処理を呼べる場合はtrueを返す。</returns>
    private bool TryPrepareForLifecycle(GameContext context) {

        if (!Enabled || _gameObject?.ActiveInHierarchy != true) {

            return false;

        }

        EnsureStarted(context);
        return _started && _gameObject?.ActiveInHierarchy == true && Enabled;

    }
    /// <summary>
    /// 開始済みComponentを停止し、OnDestroyで所有Resourceを解放する。
    /// </summary>
    internal void DestroyComponent() {

        // Awake / Start Callback内から削除された場合は再入を避け、
        // EnsureStartedが戻る直前のCleanupへ処理を委譲する。
        if (_starting) {

            _destroyRequested = true;
            return;

        }

        if (!_started) {

            _context = null;
            return;

        }

        try {

            // 破棄中はActive状態変更Callbackへ戻さず、OnDestroyへ直接Cleanupを委ねる。
            // OnActiveStateChangedはResourceを保持したまま一時停止・再開するための通知であり、
            // Window破棄後のShutdownでNative状態を再同期しない。
            _effectiveActive = false;
            OnDestroy();

        }
        finally {

            _started = false;
            _context = null;

        }

    }
    /// <summary>
    /// GameObject.ActiveまたはEnabled変更後に、開始済みComponentのRuntime参加状態を同期する。
    /// </summary>
    internal void RefreshEffectiveActiveState() {

        if (!_started) {

            return;

        }

        SetEffectiveActiveState(_gameObject?.Scene is not null && _gameObject.ActiveInHierarchy && enabled);

    }

    /// <summary>
    /// 実効Active状態が変化した場合だけ状態を更新し、派生Componentへ通知する。
    /// </summary>
    /// <param name="active">新しい実効Active状態</param>
    private void SetEffectiveActiveState(bool active) {

        if (_effectiveActive == active) {

            return;

        }

        _effectiveActive = active;
        OnActiveStateChanged(active);

    }

}
