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
    /// 有効状態を継承する親を保持する。空間配置は各Transformの責務とする。
    /// </summary>
    private GameObject? _parent;
    /// <summary>
    /// 有効状態の変化を通知する子を保持する。
    /// </summary>
    private readonly List<GameObject> _children = [];

    /// <summary>
    /// Scene内参照へ使用するIDを取得する。
    /// </summary>
    public string Id { get; }
    /// <summary>
    /// Nameを取得または設定する。
    /// </summary>
    public string Name { get; set; }
    /// <summary>
    /// 自身の有効状態を取得または設定する。親の状態を含める場合はActiveInHierarchyを読む。
    /// </summary>
    public bool Active {

        get => _active;
        set {

            if (_active == value) {

                return;

            }

            _active = value;
            RefreshHierarchyActiveState();

        }

    }
    /// <summary>
    /// 自身とすべての親が有効かを取得する。自身のActiveは変更しない。
    /// </summary>
    public bool ActiveInHierarchy => _active && (_parent?.ActiveInHierarchy ?? true);
    /// <summary>
    /// 有効状態を継承する親を取得する。
    /// </summary>
    public GameObject? Parent => _parent;
    /// <summary>
    /// Sceneがまとめて破棄する子Objectを取得する。
    /// </summary>
    public IReadOnlyList<GameObject> Children => _children;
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
    /// 検証済みBuilderの値を、このGameObjectへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private GameObject(string name, Builder builder) {

        Transform? transform = builder.Transform;
        string? id = builder.Id;
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("GameObjectの名前は空にできません。", nameof(name)) : name;
        Id = string.IsNullOrWhiteSpace(id) ? Guid.NewGuid().ToString("N") : id;
        Transform = transform ?? new Transform();
        Transform.Validate();

    }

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

        ArgumentValidation.NotNull(configure);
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

        ArgumentValidation.NotNull(component);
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

        ArgumentValidation.NotNull(component);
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
    /// 同じSceneの親へ接続し、循環を拒否して実効Activeを子孫まで更新する。
    /// </summary>
    /// <param name="parent">新しい親。nullなら階層の最上位</param>
    internal void SetHierarchyParent(GameObject? parent) {

        if (parent == _parent) {

            return;

        }
        if (parent is not null && (Scene is null || parent.Scene != Scene)) {

            throw new InvalidDataException("階層の親には同じSceneのオブジェクトを指定してください。");

        }
        for (GameObject? ancestor = parent; ancestor is not null; ancestor = ancestor._parent) {

            if (ancestor == this) {

                throw new InvalidDataException("GameObjectの親子関係を循環させることはできません。");

            }

        }
        _parent?._children.Remove(this);
        _parent = parent;
        _parent?._children.Add(this);
        RefreshHierarchyActiveState();

    }
    /// <summary>
    /// 有効状態の変化を、開始済みの部品と子孫へ即時に通知する。
    /// </summary>
    private void RefreshHierarchyActiveState() {

        foreach (Component component in _components.ToArray()) {

            component.RefreshEffectiveActiveState();

        }
        foreach (GameObject child in _children.ToArray()) {

            child.RefreshHierarchyActiveState();

        }

    }
    /// <summary>
    /// GameObjectを指定Sceneへ所属させ、開始済みComponentの実効Active状態を同期する。
    /// </summary>
    /// <param name = "scene">操作対象Scene</param>
    internal void AttachToScene(Scene scene) {

        if (Scene is not null && !ReferenceEquals(Scene, scene)) {

            throw new InvalidOperationException("一つのGameObjectを複数のSceneへ追加できません。");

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

        SetHierarchyParent(null);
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
    /// GameObjectの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// Scene ObjectまたはMaterial Parameterの識別名を保持する。
        /// </summary>
        private string? _name;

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

            // 識別名が揃っている場合だけ、非nullの名前としてGameObjectへ渡す。
            if (_name is not { } name) {

                throw new InvalidOperationException("GameObject.Builderの必須設定が不足しています: " + nameof(Name));

            }

            return new GameObject(name, this);

        }

    }

}
