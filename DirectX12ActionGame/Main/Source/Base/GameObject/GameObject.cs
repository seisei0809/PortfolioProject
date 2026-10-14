using System.Runtime.ExceptionServices;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// TransformとComponent一覧を所有し、Sceneへの所属とActive状態を管理する。
/// </summary>
public sealed class GameObject {

    /// <summary>
    /// Componentsを保持する。
    /// </summary>
    private readonly List<Component> _components = new();
    /// <summary>
    /// GameObject自身のActive状態を保持する。
    /// </summary>
    private bool _active = true;

    /// <summary>
    /// Scene内参照へ使用するIDを取得する。
    /// </summary>
    public string Id { get; }
    /// <summary>
    /// Nameを取得または設定する。
    /// </summary>
    public string Name { get; set; }
    /// <summary>
    /// Activeを取得または設定する。
    /// </summary>
    public bool Active {

        get => _active;
        set {

            if (_active == value) {

                return;

            }

            _active = value;
            for (int index = 0; index < _components.Count; ++index) {

                _components[index].RefreshEffectiveActiveState();

            }

        }

    }
    /// <summary>
    /// Transformを取得する。
    /// </summary>
    public Transform Transform { get; }
    /// <summary>
    /// Componentsを取得する。
    /// </summary>
    public IReadOnlyList<Component> Components => _components;
    /// <summary>
    /// Sceneを取得または設定する。
    /// </summary>
    public Scene? Scene { get; private set; }

    /// <summary>
    /// Componentを追加する。
    /// </summary>
    public T AddComponent<T>()
        where T : Component, new() {

        T component = new();
        AddComponent(component);
        return component;

    }
    /// <summary>
    /// Componentを生成して設定Callbackを完了してからGameObjectへ追加する。
    /// 開始済みSceneでもStartより先に必須Propertyを設定できる。
    /// </summary>
    /// <param name = "configure">Attach / Awake / Startより前に一度だけ実行する設定処理</param>
    /// <returns>追加されたComponent</returns>
    public T AddComponent<T>(Action<T> configure)
        where T : Component, new() {

        ArgumentNullException.ThrowIfNull(configure);
        T component = new();
        configure(component);
        AddComponent(component);
        return component;

    }
    /// <summary>
    /// あらかじめProperty設定済みのComponent Instanceを追加する。
    /// </summary>
    /// <param name = "component">まだ他のGameObjectへAttachされていないComponent</param>
    /// <returns>追加された同じComponent Instance</returns>
    public T AddComponent<T>(T component)
        where T : Component {

        AddComponent((Component)component);
        return component;

    }
    /// <summary>
    /// Componentを追加する。
    /// </summary>
    /// <param name = "component">操作対象Component</param>
    public void AddComponent(Component component) {

        ArgumentNullException.ThrowIfNull(component);
        component.Attach(this);
        try {

            _components.Add(component);
            Scene?.OnComponentAdded(component);

        }
        catch {

            _components.Remove(component);
            component.Detach(this);
            throw;

        }

    }
    /// <summary>
    /// Componentを削除する。
    /// </summary>
    /// <param name = "component">操作対象Component</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool RemoveComponent(Component component) {

        ArgumentNullException.ThrowIfNull(component);
        int index = _components.IndexOf(component);
        if (index < 0) {

            return false;

        }

        _components.RemoveAt(index);
        try {

            component.DestroyComponent();
            return true;

        }
        finally {

            component.Detach(this);

        }

    }
    /// <summary>
    /// Componentを取得する。
    /// </summary>
    public T? GetComponent<T>()
        where T : Component {

        for (int index = 0; index < _components.Count; ++index) {

            if (_components[index] is T component) {

                return component;

            }

        }

        return null;

    }
    /// <summary>
    /// Componentsを取得する。
    /// </summary>
    public IEnumerable<T> GetComponents<T>()
        where T : Component {

        for (int index = 0; index < _components.Count; ++index) {

            if (_components[index] is T component) {

                yield return component;

            }

        }

    }

    /// <summary>
    /// GameObjectを指定Sceneへ所属させ、開始済みComponentの実効Active状態を同期する。
    /// </summary>
    /// <param name = "scene">操作対象Scene</param>
    internal void AttachToScene(Scene scene) {

        if (Scene is not null && !ReferenceEquals(Scene, scene)) {

            throw new InvalidOperationException("A GameObject can only belong to one Scene.");

        }

        Scene = scene;
        for (int index = 0; index < _components.Count; ++index) {

            _components[index].RefreshEffectiveActiveState();

        }

    }
    /// <summary>
    /// GameObjectのScene所属を解除し、Componentの実効Active状態を無効化する。
    /// </summary>
    internal void DetachFromScene() {

        Scene = null;
        for (int index = 0; index < _components.Count; ++index) {

            _components[index].RefreshEffectiveActiveState();

        }

    }
    /// <summary>
    /// 所有Componentを逆順に破棄し、Cleanup中の最初の例外を最後に再送出する。
    /// </summary>
    internal void DestroyComponents() {

        Exception? firstError = null;
        for (int index = _components.Count - 1; index >= 0; --index) {

            try {

                _components[index].DestroyComponent();

            }
            catch (Exception exception) {

                firstError ??= exception;

            }

        }

        if (firstError is not null) {

            ExceptionDispatchInfo.Capture(firstError).Throw();

        }

    }

    /// <summary>
    /// 検証済みBuilderの値を、このGameObjectへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private GameObject(Builder builder) {

        string name = builder.Name;
        Transform? transform = builder.Transform;
        string? id = builder.Id;
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("GameObject name must not be empty.", nameof(name)) : name;
        Id = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id;
        Transform = transform ?? new Transform();
        Transform.Validate();

    }

    /// <summary>
    /// GameObjectの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// Scene ObjectまたはMaterial Parameterの識別名を保持する。
        /// </summary>
        private string? _name;

        /// <summary>
        /// Scene ObjectまたはMaterial Parameterの識別名を保持する。
        /// </summary>
        internal string Name => _name!;
        /// <summary>
        /// 位置・回転・Scaleを持つScene Transformを保持する。
        /// </summary>
        internal Transform? Transform { get; private set; } = null;
        /// <summary>
        /// 登録対象を識別するIDを保持する。
        /// </summary>
        internal string? Id { get; private set; } = null;

        /// <summary>
        /// Scene ObjectまたはMaterial Parameterの識別名を指定する。
        /// </summary>
        /// <param name = "value">Scene ObjectまたはMaterial Parameterの識別名</param>
        /// <returns>このBuilder</returns>
        public Builder WithName(string value) {

            _name = value;
            return this;

        }
        /// <summary>
        /// 位置・回転・Scaleを持つScene Transformを指定する。
        /// </summary>
        /// <param name = "value">位置・回転・Scaleを持つScene Transform</param>
        /// <returns>このBuilder</returns>
        public Builder WithTransform(Transform? value) {

            Transform = value;
            return this;

        }
        /// <summary>
        /// 登録対象を識別するIDを指定する。
        /// </summary>
        /// <param name = "value">登録対象を識別するID</param>
        /// <returns>このBuilder</returns>
        public Builder WithId(string? value) {

            Id = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのGameObject</returns>
        public GameObject Build() {

            List<string> missing = [];
            if (_name is null) {

                missing.Add(nameof(Name));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("GameObject.Builder missing: " + string.Join(", ", missing));

            }

            return new GameObject(this);

        }

    }

}
