using System.Runtime.ExceptionServices;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// GameObject一覧とPostProcessを所有し、Component Lifecycleを安全に進行する。
/// </summary>
public sealed class Scene {

    /// <summary>
    /// game Objectsを保持する。
    /// </summary>
    private readonly List<GameObject> _gameObjects = new();
    /// <summary>
    /// contextを保持する。
    /// </summary>
    private GameContext? _context;

    /// <summary>
    /// Nameを取得または設定する。
    /// </summary>
    public string Name { get; set; }
    /// <summary>
    /// 表示を保ったままComponentの時間更新を停止するかを取得または設定する。
    /// </summary>
    public bool IsPaused => Pause.IsPaused;
    /// <summary>
    /// Componentの更新自体を止める要求を取得する。
    /// </summary>
    public PauseRequests Pause { get; } = new();
    /// <summary>
    /// 準備や入力確認の更新を続けながら、経過時間だけを止める要求を取得する。
    /// </summary>
    public PauseRequests TimePause { get; } = new();
    /// <summary>
    /// 読込中のResource準備を続けながら進行時間へ掛ける倍率を取得または設定する。
    /// </summary>
    public float TimeScale { get; set; } = 1.0f;
    /// <summary>
    /// Game Objectsを取得する。
    /// </summary>
    public IReadOnlyList<GameObject> GameObjects => _gameObjects;
    /// <summary>
    /// Post Processを取得する。
    /// </summary>
    public List<PostProcessEffect> PostProcess { get; } = new();
    /// <summary>
    /// Startedかどうかを取得する。
    /// </summary>
    public bool IsStarted => _context is not null;
    /// <summary>
    /// 有効な部品が要求した表示準備がすべて完了したかを取得する。
    /// </summary>
    internal bool IsPrepared => _gameObjects.Where(item => item.ActiveInHierarchy).SelectMany(item => item.Components)
        .Where(component => component.Enabled).OfType<IScenePreparation>().All(preparation => preparation.IsPrepared);
    /// <summary>
    /// 未開始のUI部品も、所属Sceneの基準解像度で配置を解決できるようにする。
    /// </summary>
    internal UIBoard LayoutBoard => RequireContext().UIBoard;
    /// <summary>
    /// Sceneを初期化する。
    /// </summary>
    /// <param name = "name">GameObjectまたはSceneを識別する名前</param>
    public Scene(string name) {

        Name = string.IsNullOrWhiteSpace(name) ? "Scene" : name;

    }
    /// <summary>
    /// SceneへGameObjectを追加し、任意のTransformとIDを割り当てる。
    /// </summary>
    /// <param name = "name">Scene ObjectまたはMaterial Parameterの識別名</param>
    /// <param name = "transform">位置・回転・Scaleを持つScene Transform</param>
    /// <param name = "id">登録対象を識別するID</param>
    /// <returns>CreateGameObjectの処理結果</returns>
    public GameObject CreateGameObject(string name, Transform? transform = null, string? id = null) {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        GameObject gameObject = new GameObject.Builder().WithName(name).WithTransform(transform).WithId(id).Build();
        AddGameObject(gameObject);
        return gameObject;

    }
    /// <summary>
    /// Game Objectを追加する。
    /// </summary>
    /// <param name = "gameObject">操作対象GameObject</param>
    public void AddGameObject(GameObject gameObject) {

        ArgumentValidation.NotNull(gameObject);
        if (_gameObjects.Contains(gameObject)) {

            throw new InvalidOperationException("GameObjectはすでにこのSceneへ追加されています。");

        }

        for (int index = 0; index < _gameObjects.Count; ++index) {

            if (string.Equals(_gameObjects[index].Id, gameObject.Id, StringComparison.Ordinal)) {

                throw new InvalidOperationException($"このSceneではGameObjectのIDがすでに使われています: {gameObject.Id}");

            }

        }

        gameObject.AttachToScene(this);
        _gameObjects.Add(gameObject);
        try {

            if (_context is not null && gameObject.ActiveInHierarchy) {

                StartGameObject(gameObject, _context);

            }

        }
        catch (Exception startException) {

            _gameObjects.Remove(gameObject);
            Exception? cleanupException = null;
            try {

                gameObject.DestroyComponents();

            }
            catch (Exception exception) {

                cleanupException = exception;

            }
            finally {

                gameObject.DetachFromScene();

            }

            if (cleanupException is not null) {

                throw new AggregateException("GameObjectの開始処理に失敗し、後処理にも失敗しました。", startException, cleanupException);

            }

            ExceptionDispatchInfo.Capture(startException).Throw();
            throw;

        }

    }
    /// <summary>
    /// Game Objectを削除する。
    /// </summary>
    /// <param name = "gameObject">操作対象GameObject</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool RemoveGameObject(GameObject gameObject) {

        ArgumentValidation.NotNull(gameObject);
        int index = _gameObjects.IndexOf(gameObject);
        if (index < 0) {

            return false;

        }

        Exception? firstError = null;
        foreach (GameObject child in gameObject.Children.ToArray()) {

            try {

                RemoveGameObject(child);

            }
            catch (Exception exception) {

                firstError ??= exception;

            }

        }
        _gameObjects.Remove(gameObject);
        try {

            gameObject.DestroyComponents();

        }
        catch (Exception exception) {

            firstError ??= exception;

        }
        finally {

            gameObject.DetachFromScene();

        }
        if (firstError is not null) {

            ExceptionDispatchInfo.Capture(firstError).Throw();

        }
        return true;
    }
    /// <summary>
    /// Game Objectを検索する。
    /// </summary>
    /// <param name = "name">GameObjectまたはSceneを識別する名前</param>
    public GameObject? FindGameObject(string name) => _gameObjects.FirstOrDefault(gameObject => gameObject.Name.Equals(name,
        StringComparison.Ordinal));
    /// <summary>
    /// Componentsを取得する。
    /// </summary>
    public IEnumerable<T> GetComponents<T>()
        where T : Component {

        for (int gameObjectIndex = 0; gameObjectIndex < _gameObjects.Count; ++gameObjectIndex) {

            foreach (T component in _gameObjects[gameObjectIndex].GetComponents<T>()) {

                yield return component;

            }

        }

    }

    /// <summary>
    /// SceneをContextへ接続し、配置済みの有効ObjectからComponentのAwakeとStartを一度だけ呼ぶ。
    /// </summary>
    /// <param name = "context">Core、Asset、UI等を共有するGameContext</param>
    internal void Start(GameContext context) {

        if (_context is not null) {

            return;

        }

        _context = context;
        for (int index = 0; index < _gameObjects.Count; ++index) {

            GameObject gameObject = _gameObjects[index];
            gameObject.AttachToScene(this);
            if (gameObject.ActiveInHierarchy) {

                StartGameObject(gameObject, context);

            }

        }

    }
    /// <summary>
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    internal void Update(float deltaSeconds) {

        // Callback中のGameObject / Component削除やScene切替を許可するため、
        // 各Component呼出し後に現在の所属関係を再確認する。
        GameContext context = RequireContext();
        if (!IsPaused) {

            RunComponentLifecycle(context, component => component.UpdateComponent(context,
                deltaSeconds * (TimePause.IsPaused ? 0.0f : TimeScale)));

        }

    }
    /// <summary>
    /// Core.Update内のPhysics Stepより前にNative入力を同期する。
    /// </summary>
    internal void PrePhysicsUpdate() {

        GameContext context = RequireContext();
        if (!IsPaused) {

            RunComponentLifecycle(context, component => component.PrePhysicsUpdateComponent(context));

        }

    }
    /// <summary>
    /// 通常Update後に必要な同期処理を行う。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    internal void LateUpdate(float deltaSeconds) {

        // Updateと同じMutation規則で走査し、破棄済みObjectへ
        // Physics結果やTransform同期を再適用しない。
        GameContext context = RequireContext();
        if (!IsPaused) {

            RunComponentLifecycle(context, component => component.LateUpdateComponent(context,
                deltaSeconds * (TimePause.IsPaused ? 0.0f : TimeScale)));

        }

    }
    /// <summary>
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    internal void Render() {

        // Render中に所属関係が変わった場合は残りComponentを止め、
        // OnDestroy済みNative Handleを同じFrameで再生成・再同期しない。
        GameContext context = RequireContext();
        RunComponentLifecycle(context, component => component.RenderComponent(context));

    }
    /// <summary>
    /// SceneManagerが所有するSceneを破棄し、ComponentのNative Resourceを先に解放する。
    /// </summary>
    internal void Destroy() {

        Exception? firstError = null;
        for (int gameObjectIndex = _gameObjects.Count - 1; gameObjectIndex >= 0; --gameObjectIndex) {

            try {

                _gameObjects[gameObjectIndex].DestroyComponents();

            }
            catch (Exception exception) {

                firstError ??= exception;

            }

        }

        _context = null;
        if (firstError is not null) {

            ExceptionDispatchInfo.Capture(firstError).Throw();

        }

    }
    /// <summary>
    /// Component Added通知を受け、必要な内部状態を同期する。
    /// </summary>
    /// <param name = "component">操作対象Component</param>
    internal void OnComponentAdded(Component component) {

        if (_context is not null && component.GameObject.ActiveInHierarchy) {

            component.EnsureStarted(_context);

        }

    }

    /// <summary>
    /// ActiveなGameObjectへ未開始ComponentのAwake / Startを順番に実行する。
    /// </summary>
    /// <param name = "gameObject">このSceneへ所属している開始対象のGameObject</param>
    /// <param name = "context">Componentへ渡す現在のGameContext</param>
    private void StartGameObject(GameObject gameObject, GameContext context) {

        // Awake / Start自身が所属元を削除できるため、呼出し後に
        // GameObjectとComponentがLifecycle対象のままかを確認する。
        IReadOnlyList<Component> components = gameObject.Components;
        for (int componentIndex = 0; componentIndex < components.Count;) {

            Component component = components[componentIndex];
            component.EnsureStarted(context);
            if (!IsLifecycleTarget(context, gameObject)) {

                break;

            }

            if (componentIndex < components.Count && ReferenceEquals(components[componentIndex], component)) {

                ++componentIndex;

            }

        }

    }
    /// <summary>
    /// Scene内ComponentをCallback中の追加・削除に耐える形で走査する。
    /// </summary>
    /// <param name = "context">走査開始時のGameContext。Scene切替検出にも使用する。</param>
    /// <param name = "callback">現在も有効なComponentへ実行するLifecycle処理</param>
    private void RunComponentLifecycle(GameContext context, Action<Component> callback) {

        // GameObject削除時は同じIndexへ次Objectが詰まるため、
        // 同じObjectがその位置に残った場合だけ外側Indexを進める。
        for (int gameObjectIndex = 0; gameObjectIndex < _gameObjects.Count;) {

            if (!ReferenceEquals(_context, context)) {

                return;

            }

            GameObject gameObject = _gameObjects[gameObjectIndex];
            if (!gameObject.ActiveInHierarchy) {

                ++gameObjectIndex;
                continue;

            }

            IReadOnlyList<Component> components = gameObject.Components;
            for (int componentIndex = 0; componentIndex < components.Count;) {

                Component component = components[componentIndex];
                callback(component);
                // Object削除、Scene切替、Active=falseのいずれかが発生したら、
                // そのObjectの残りComponentは同じLifecycle段階で実行しない。
                if (!IsLifecycleTarget(context,
                    gameObject) || gameObjectIndex >= _gameObjects.Count || !ReferenceEquals(_gameObjects[gameObjectIndex], gameObject)) {

                    break;

                }

                if (componentIndex < components.Count && ReferenceEquals(components[componentIndex], component)) {

                    ++componentIndex;

                }

            }

            if (!ReferenceEquals(_context, context)) {

                return;

            }

            if (gameObjectIndex < _gameObjects.Count && ReferenceEquals(_gameObjects[gameObjectIndex], gameObject)) {

                ++gameObjectIndex;

            }

        }

    }
    /// <summary>
    /// Callback後もGameObjectがこのSceneのLifecycle対象かを判定する。
    /// </summary>
    /// <param name = "context">走査開始時に保持したGameContext</param>
    /// <param name = "gameObject">所属とActive状態を確認するGameObject</param>
    /// <returns>同じSceneが継続中で、GameObjectが所属したままActiveならtrue</returns>
    private bool IsLifecycleTarget(GameContext context, GameObject gameObject) => ReferenceEquals(_context,
        context) && ReferenceEquals(gameObject.Scene, this) && gameObject.ActiveInHierarchy;
    /// <summary>
    /// 利用可能なContextを取得し、未生成または無効な状態なら例外にする。
    /// </summary>
    /// <returns>取得したContextを返す。</returns>
    private GameContext RequireContext() => _context ?? throw new InvalidOperationException("Sceneは開始されていません。");

}
