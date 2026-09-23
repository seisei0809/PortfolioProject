using System.Runtime.ExceptionServices;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// TransformとComponent一覧を所有し、Sceneへの所属とActive状態を管理する。
/// </summary>
public sealed class GameObject
{
    /// <summary>
    /// GameObjectを初期化する。
    /// </summary>
    /// <param name="name">GameObjectまたはSceneを識別する名前</param>
    /// <param name="transform">対象Objectへ適用するTransform</param>
    /// <param name="id">Scene内参照へ使用するID。省略時は自動生成する。</param>
    public GameObject(string name, Transform? transform = null, string? id = null)
    {
        Name = string.IsNullOrWhiteSpace(name)
            ? throw new ArgumentException("GameObject name must not be empty.", nameof(name))
            : name;
        Id = string.IsNullOrWhiteSpace(id)
            ? Guid.NewGuid().ToString("N")
            : id;
        Transform = transform ?? new Transform();
        Transform.Validate();
    }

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
    public bool Active
    {
        get => _active;
        set
        {
            if (_active == value)
            {
                return;
            }
            _active = value;
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < _components.Count; ++index)
            {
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
    public T AddComponent<T>() where T : Component, new()
    {
        /// <summary>
        /// componentを保持する。
        /// </summary>
        T component = new();
        AddComponent(component);
        return component;
    }
    /// <summary>
    /// Componentを生成して設定Callbackを完了してからGameObjectへ追加する。
    /// 開始済みSceneでもStartより先に必須Propertyを設定できる。
    /// </summary>
    /// <param name="configure">Attach / Awake / Startより前に一度だけ実行する設定処理</param>
    /// <returns>追加されたComponent</returns>
    public T AddComponent<T>(Action<T> configure) where T : Component, new()
    {
        ArgumentNullException.ThrowIfNull(configure);
        /// <summary>
        /// componentを保持する。
        /// </summary>
        T component = new();
        configure(component);
        AddComponent(component);
        return component;
    }

    /// <summary>
    /// あらかじめProperty設定済みのComponent Instanceを追加する。
    /// </summary>
    /// <param name="component">まだ他のGameObjectへAttachされていないComponent</param>
    /// <returns>追加された同じComponent Instance</returns>
    public T AddComponent<T>(T component) where T : Component
    {
        AddComponent((Component)component);
        return component;
    }
    /// <summary>
    /// Componentを追加する。
    /// </summary>
    /// <param name="component">操作対象Component</param>
    public void AddComponent(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);
        component.Attach(this);
        try
        {
            _components.Add(component);
            Scene?.OnComponentAdded(component);
        }
        catch
        {
            _components.Remove(component);
            component.Detach(this);
            throw;
        }
    }
    /// <summary>
    /// Componentを削除する。
    /// </summary>
    /// <param name="component">操作対象Component</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool RemoveComponent(Component component)
    {
        ArgumentNullException.ThrowIfNull(component);
        /// <summary>
        /// indexを保持する。
        /// </summary>
        int index = _components.IndexOf(component);
        if (index < 0)
        {
            return false;
        }

        _components.RemoveAt(index);
        try
        {
            component.DestroyComponent();
            return true;
        }
        finally
        {
            component.Detach(this);
        }
    }
    /// <summary>
    /// Componentを取得する。
    /// </summary>
    public T? GetComponent<T>() where T : Component
    {
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < _components.Count; ++index)
        {
            if (_components[index] is T component)
            {
                return component;
            }
        }
        return null;
    }
    /// <summary>
    /// Componentsを取得する。
    /// </summary>
    public IEnumerable<T> GetComponents<T>() where T : Component
    {
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < _components.Count; ++index)
        {
            if (_components[index] is T component)
            {
                yield return component;
            }
        }
    }

    /// <summary>
    /// GameObjectを指定Sceneへ所属させ、開始済みComponentの実効Active状態を同期する。
    /// </summary>
    /// <param name="scene">操作対象Scene</param>
    internal void AttachToScene(Scene scene)
    {
        if (Scene is not null && !ReferenceEquals(Scene, scene))
        {
            throw new InvalidOperationException("A GameObject can only belong to one Scene.");
        }
        Scene = scene;
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < _components.Count; ++index)
        {
            _components[index].RefreshEffectiveActiveState();
        }
    }
    /// <summary>
    /// GameObjectのScene所属を解除し、Componentの実効Active状態を無効化する。
    /// </summary>
    internal void DetachFromScene()
    {
        Scene = null;
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < _components.Count; ++index)
        {
            _components[index].RefreshEffectiveActiveState();
        }
    }
    /// <summary>
    /// 所有Componentを逆順に破棄し、Cleanup中の最初の例外を最後に再送出する。
    /// </summary>
    internal void DestroyComponents()
    {
        /// <summary>
        /// firstErrorを保持する。
        /// </summary>
        Exception? firstError = null;
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = _components.Count - 1; index >= 0; --index)
        {
            try
            {
                _components[index].DestroyComponent();
            }
            catch (Exception exception)
            {
                firstError ??= exception;
            }
        }
        if (firstError is not null)
        {
            ExceptionDispatchInfo.Capture(firstError).Throw();
        }
    }

    /// <summary>
    /// Componentsを保持する。
    /// </summary>
    private readonly List<Component> _components = new();
    /// <summary>
    /// GameObject自身のActive状態を保持する。
    /// </summary>
    private bool _active = true;
}
