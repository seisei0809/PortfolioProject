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

                throw new InvalidOperationException($"Multiple loaded Scenes have the same name: {name}");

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

        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(registry);
        _bound = new SceneManagerBound(context, registry);
        Load(scene);

    }
    /// <summary>
    /// 現在読み込まれているSceneをすべてUnloadし、対象Sceneだけを読み込む。
    /// </summary>
    /// <param name = "scene">操作対象Scene</param>
    public void Switch(Scene scene) {

        EnsureInitialized();
        ArgumentNullException.ThrowIfNull(scene);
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
        ArgumentNullException.ThrowIfNull(scene);
        if (_scenes.Contains(scene)) {

            throw new InvalidOperationException("The Scene is already loaded.");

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
        ArgumentNullException.ThrowIfNull(scene);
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

    }
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose() {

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

            }
            catch (Exception exception) {

                firstError ??= exception;

            }

        }

        _bound = null;
        _appliedPostProcessSignature = null;
        GC.SuppressFinalize(this);
        if (firstError is not null) {

            ExceptionDispatchInfo.Capture(firstError).Throw();

        }

    }

    /// <summary>
    /// Post Process If Neededを適用する。
    /// </summary>
    private void ApplyPostProcessIfNeeded() {

        string signature = string.Join('\n', _scenes.SelectMany(scene => scene.PostProcess.Where(effect => effect.Enabled).Select(effect => effect.Material)));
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
    /// Initializedが利用可能な状態になっていることを保証する。
    /// </summary>
    private void EnsureInitialized() {

        if (_bound is null) {

            throw new InvalidOperationException("SceneManager is not initialized.");

        }

    }

}
