using System.Runtime.ExceptionServices;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// SceneManagerが担当するResource一覧とLifecycleを一元管理する。
/// </summary>
public sealed class SceneManager : IDisposable {

    /// <summary>
    /// scenesを保持する。
    /// </summary>
    private readonly List<Scene> _scenes = [];
    /// <summary>
    /// CoreとAssetを破棄する前に完了を待つScene準備Taskを保持する。
    /// </summary>
    private readonly List<Task<Scene>> _scenePreparations = [];
    /// <summary>
    /// 初期化済みのContextとRegistryを保持する。
    /// </summary>
    private SceneManagerBound? _bound;
    /// <summary>
    /// 初期化済みのContextとRegistryを取得する。未初期化なら例外にする。
    /// </summary>
    private SceneManagerBound Bound => _bound ?? throw new InvalidOperationException("SceneManagerが初期化されていない。");
    /// <summary>
    /// 初期化済みのContextとRegistryの組。
    /// </summary>
    private sealed record SceneManagerBound(GameContext Context, ComponentRegistry Registry);
    /// <summary>
    /// applied Post Process Signatureを保持する。
    /// </summary>
    private string? _appliedPostProcessSignature;
    /// <summary>
    /// 最後にCoreへ反映した有効な環境の所有元を保持する。
    /// </summary>
    private SceneEnvironment? _appliedEnvironment;

    /// <summary>
    /// Scenesを取得する。
    /// </summary>
    public IReadOnlyList<Scene> Scenes => _scenes;
    /// <summary>
    /// 読み込み済みSceneから名前が一致するSceneを検索する。
    /// </summary>
    /// <param name = "name">検索するScene名</param>
    /// <returns>一致するScene。見つからない場合はnull。</returns>
    public Scene? FindScene(string name) {

        EnsureInitialized();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Scene? result = null;
        for (int index = 0; index < _scenes.Count; ++index) {

            Scene scene = _scenes[index];
            if (!string.Equals(scene.Name, name, StringComparison.Ordinal)) {

                continue;

            }

            if (result is not null) {

                throw new InvalidOperationException($"読み込み済みのSceneの名前が重複しています: {name}");

            }

            result = scene;

        }

        return result;

    }
    /// <summary>
    /// GameContextを保持し、指定Sceneを最初のSceneとしてSceneManagerを初期化する。
    /// </summary>
    /// <param name = "context">Core、Asset、UI等を共有するGameContext</param>
    /// <param name = "scene">操作対象Scene</param>
    /// <param name = "registry">Scene JSONのComponent型を解決するComponentRegistry</param>
    public void Initialize(GameContext context, Scene scene, ComponentRegistry registry) {

        ArgumentValidation.NotNull(context);
        ArgumentValidation.NotNull(registry);
        _bound = new SceneManagerBound(context, registry);
        Load(scene);

    }
    /// <summary>
    /// 現在読み込まれているSceneをすべてUnloadし、対象Sceneだけを読み込む。
    /// </summary>
    /// <param name = "scene">操作対象Scene</param>
    public void Switch(Scene scene) {

        EnsureInitialized();
        ArgumentValidation.NotNull(scene);
        if (_scenes.Contains(scene)) {

            for (int index = _scenes.Count - 1; index >= 0; --index) {

                if (!ReferenceEquals(_scenes[index], scene)) {

                    Unload(_scenes[index]);

                }

            }

            return;

        }

        UnloadAll();
        Load(scene);

    }
    /// <summary>
    /// 現在読み込まれているSceneをすべてUnloadし、指定AssetのSceneだけを読み込む。
    /// </summary>
    /// <param name = "sceneAssetPath">Pack内のScene Asset Path</param>
    public void Switch(string sceneAssetPath) {

        EnsureInitialized();
        SceneManagerBound bound = Bound;
        Scene scene = bound.Context.Assets.LoadScene(sceneAssetPath, bound.Registry);
        Switch(scene);

    }
    /// <summary>
    /// 対象Sceneを追加で読み込む。
    /// </summary>
    /// <param name = "scene">操作対象Scene</param>
    /// <returns>読み込んだSceneを返す。</returns>
    public Scene Load(Scene scene) {

        EnsureInitialized();
        ArgumentValidation.NotNull(scene);
        if (_scenes.Contains(scene)) {

            throw new InvalidOperationException("Sceneはすでに読み込まれています。");

        }

        _scenes.Add(scene);
        _appliedPostProcessSignature = null;
        try {

            scene.Start(Bound.Context);
            return scene;

        }
        catch {

            _scenes.Remove(scene);
            _appliedPostProcessSignature = null;
            try {

                scene.Destroy();

            }
            catch {

            // Start側の例外を優先する。Scene.Destroyは全ComponentのCleanupを試行済み。

            }

            throw;

        }

    }
    /// <summary>
    /// JSON読込とManaged Object Graphの構築だけをWorkerで進める。StartとNative生成はLoadで行う。
    /// </summary>
    /// <param name="sceneAssetPath">Pack内のScene Asset Path</param>
    /// <returns>Main ThreadでLoadできる、未開始のScene</returns>
    public Task<Scene> PrepareAsync(string sceneAssetPath) {

        EnsureInitialized();
        ArgumentException.ThrowIfNullOrWhiteSpace(sceneAssetPath);
        SceneManagerBound bound = Bound;
        _scenePreparations.RemoveAll(preparation => preparation.IsCompleted);
        Task<Scene> preparation = Task.Run(() => bound.Context.Assets.LoadScene(sceneAssetPath, bound.Registry));
        _scenePreparations.Add(preparation);
        return preparation;

    }
    /// <summary>
    /// 指定AssetのSceneを追加で読み込む。
    /// </summary>
    /// <param name = "sceneAssetPath">Pack内のScene Asset Path</param>
    /// <returns>読み込んだSceneを返す。</returns>
    public Scene Load(string sceneAssetPath) {

        EnsureInitialized();
        SceneManagerBound bound = Bound;
        Scene scene = bound.Context.Assets.LoadScene(sceneAssetPath, bound.Registry);
        return Load(scene);

    }
    /// <summary>
    /// 指定SceneだけをUnloadする。
    /// </summary>
    /// <param name = "scene">UnloadするScene</param>
    /// <returns>SceneをUnloadした場合はtrue</returns>
    public bool Unload(Scene scene) {

        EnsureInitialized();
        ArgumentValidation.NotNull(scene);
        int index = _scenes.IndexOf(scene);
        if (index < 0) {

            return false;

        }

        _scenes.RemoveAt(index);
        _appliedPostProcessSignature = null;
        scene.Destroy();
        return true;

    }
    /// <summary>
    /// 読み込まれているSceneをすべてUnloadする。
    /// </summary>
    public void UnloadAll() {

        EnsureInitialized();
        Exception? firstError = null;
        while (_scenes.Count > 0) {

            try {

                Unload(_scenes[^1]);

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
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public void Update(float deltaSeconds) {

        // Scene Callback中のLoad / Unload / Switchを許可し、同じIndexに
        // 同一Sceneが残った場合だけ次のSceneへ進む。
        EnsureInitialized();
        Bound.Context.Input.RefreshSelectedDevice();
        for (int index = 0; index < _scenes.Count;) {

            Scene scene = _scenes[index];
            scene.Update(deltaSeconds);
            if (index < _scenes.Count && ReferenceEquals(_scenes[index], scene)) {

                ++index;

            }

        }

    }
    /// <summary>
    /// 全SceneのUpdate完了後、Core.Update内のPhysics Stepより前にNative入力を同期する。
    /// </summary>
    public void PrePhysicsUpdate() {

        EnsureInitialized();
        for (int index = 0; index < _scenes.Count;) {

            Scene scene = _scenes[index];
            scene.PrePhysicsUpdate();
            if (index < _scenes.Count && ReferenceEquals(_scenes[index], scene)) {

                ++index;

            }

        }

    }
    /// <summary>
    /// 通常Update後に必要な同期処理を行う。
    /// </summary>
    /// <param name = "deltaSeconds">前Frameからの経過秒数</param>
    public void LateUpdate(float deltaSeconds) {

        // Updateと同じScene Mutation規則を使い、Unload済みSceneへ
        // LateUpdateを継続しない。
        EnsureInitialized();
        for (int index = 0; index < _scenes.Count;) {

            Scene scene = _scenes[index];
            scene.LateUpdate(deltaSeconds);
            if (index < _scenes.Count && ReferenceEquals(_scenes[index], scene)) {

                ++index;

            }

        }

    }
    /// <summary>
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    public void Render() {

        // PostProcessを読み込み済みSceneへ合わせた後、Render Callback中の
        // Scene変更でも破棄済みSceneを再描画しないようIdentityを追跡する。
        EnsureInitialized();
        ApplyPostProcessIfNeeded();
        for (int index = 0; index < _scenes.Count;) {

            Scene scene = _scenes[index];
            scene.Render();
            if (index < _scenes.Count && ReferenceEquals(_scenes[index], scene)) {

                ++index;

            }

        }

        // 全Objectの表示切替を受け取ってから、共有される空と霧を一度だけ確定する。
        ApplyEnvironmentIfNeeded();

    }
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

        // 未開始Sceneの読込中に終了しても、Workerが破棄済みのCore / Packへ触れないようにする。
        try {

            Task.WhenAll(_scenePreparations).GetAwaiter().GetResult();

        }
        catch {

            // 読込の失敗は呼出し元のTaskで扱う。終了時は全Workerの完了を優先する。

        }
        _scenePreparations.Clear();

        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        Exception? firstError = null;
        while (_scenes.Count > 0) {

            try {

                Unload(_scenes[^1]);

            }
            catch (Exception exception) {

                firstError ??= exception;

            }

        }

        if (_bound is not null) {

            try {

                _bound.Context.Core.ClearPostProcess();
                _bound.Context.Core.SetEnvironment(new EnvironmentSettings { FogEnabled = false });

            }
            catch (Exception exception) {

                firstError ??= exception;

            }

        }

        _bound = null;
        _appliedPostProcessSignature = null;
        _appliedEnvironment = null;
        GC.SuppressFinalize(this);
        if (firstError is not null) {

            ExceptionDispatchInfo.Capture(firstError).Throw();

        }

    }

    /// <summary>
    /// Post Process If Neededを適用する。
    /// </summary>
    private void ApplyPostProcessIfNeeded() {

        string signature = string.Join('\n',
            _scenes.SelectMany(scene => scene.PostProcess.Where(effect => effect.Enabled).Select(effect => effect.Material)));
        if (string.Equals(signature, _appliedPostProcessSignature, StringComparison.Ordinal)) {

            return;

        }

        Bound.Context.Core.ClearPostProcess();
        for (int sceneIndex = 0; sceneIndex < _scenes.Count; ++sceneIndex) {

            Scene scene = _scenes[sceneIndex];
            for (int index = 0; index < scene.PostProcess.Count; ++index) {

                PostProcessEffect effect = scene.PostProcess[index];
                if (!effect.Enabled) {

                    continue;

                }

                Material material = Bound.Context.Assets.LoadMaterial(effect.Material);
                GameContext context = Bound.Context;
                context.Core.AddPostProcess(material.Bind(context.Core));

            }

        }

        _appliedPostProcessSignature = signature;

    }
    /// <summary>
    /// 最後に読み込んだ有効な環境を選び、所有元が変わった時だけ空と霧を反映する。
    /// </summary>
    private void ApplyEnvironmentIfNeeded() {

        // Componentの非表示通知から共有環境を解除せず、現在の表示状態をまとめて判断する。
        SceneEnvironment? selected = null;
        for (int sceneIndex = 0; sceneIndex < _scenes.Count; ++sceneIndex) {

            IReadOnlyList<GameObject> objects = _scenes[sceneIndex].GameObjects;
            for (int objectIndex = 0; objectIndex < objects.Count; ++objectIndex) {

                IReadOnlyList<Component> components = objects[objectIndex].Components;
                for (int componentIndex = 0; componentIndex < components.Count; ++componentIndex) {

                    if (components[componentIndex] is SceneEnvironment environment && environment.IsActive) {

                        selected = environment;

                    }

                }

            }

        }
        if (ReferenceEquals(selected, _appliedEnvironment) || selected is not null && selected.PreparedSettings is null) {

            return;

        }
        Bound.Context.Core.SetEnvironment(selected?.PreparedSettings ?? new EnvironmentSettings { FogEnabled = false });
        _appliedEnvironment = selected;

    }
    /// <summary>
    /// Initializedが利用可能な状態になっていることを保証する。
    /// </summary>
    private void EnsureInitialized() {

        if (_bound is null) {

            throw new InvalidOperationException("SceneManagerは初期化されていません。");

        }

    }

}
