using System.Runtime.ExceptionServices;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// SceneManagerが担当するResource一覧とLifecycleを一元管理する。
/// </summary>
public sealed class SceneManager : IDisposable
{
    /// <summary>
    /// Scenesを取得する。
    /// </summary>
    public IReadOnlyList<Scene> Scenes => _scenes;

    /// <summary>
    /// 読み込み済みSceneから名前が一致するSceneを検索する。
    /// </summary>
    /// <param name="name">検索するScene名</param>
    /// <returns>一致するScene。見つからない場合はnull。</returns>
    public Scene? FindScene(string name)
    {
        EnsureInitialized();
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        /// <summary>
        /// resultを保持する。
        /// </summary>
        Scene? result = null;
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < _scenes.Count; ++index)
        {
            /// <summary>
            /// sceneを保持する。
            /// </summary>
            Scene scene = _scenes[index];
            if (!string.Equals(scene.Name, name, StringComparison.Ordinal))
            {
                continue;
            }
            if (result is not null)
            {
                throw new InvalidOperationException(
                    $"Multiple loaded Scenes have the same name: {name}");
            }
            result = scene;
        }
        return result;
    }

    /// <summary>
    /// GameContextを保持し、指定Sceneを最初のSceneとしてSceneManagerを初期化する。
    /// </summary>
    /// <param name="context">Core、Asset、UI等を共有するGameContext</param>
    /// <param name="scene">操作対象Scene</param>
    /// <param name="registry">Scene JSONのComponent型を解決するComponentRegistry</param>
    public void Initialize(GameContext context, Scene scene, ComponentRegistry registry)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        _registry = registry ?? throw new ArgumentNullException(nameof(registry));
        Load(scene);
    }
    /// <summary>
    /// 現在読み込まれているSceneをすべてUnloadし、対象Sceneだけを読み込む。
    /// </summary>
    /// <param name="scene">操作対象Scene</param>
    public void Switch(Scene scene)
    {
        EnsureInitialized();
        ArgumentNullException.ThrowIfNull(scene);
        if (_scenes.Contains(scene))
        {
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = _scenes.Count - 1; index >= 0; --index)
            {
                if (!ReferenceEquals(_scenes[index], scene))
                {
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
    /// <param name="sceneAssetPath">Pack内のScene Asset Path</param>
    public void Switch(string sceneAssetPath)
    {
        EnsureInitialized();
        /// <summary>
        /// sceneを保持する。
        /// </summary>
        Scene scene = _context!.Assets.LoadScene(sceneAssetPath, _registry);
        Switch(scene);
    }
    /// <summary>
    /// 対象Sceneを追加で読み込む。
    /// </summary>
    /// <param name="scene">操作対象Scene</param>
    /// <returns>読み込んだSceneを返す。</returns>
    public Scene Load(Scene scene)
    {
        EnsureInitialized();
        ArgumentNullException.ThrowIfNull(scene);
        if (_scenes.Contains(scene))
        {
            throw new InvalidOperationException("The Scene is already loaded.");
        }

        _scenes.Add(scene);
        _appliedPostProcessSignature = null;
        try
        {
            scene.Start(_context!);
            return scene;
        }
        catch
        {
            _scenes.Remove(scene);
            _appliedPostProcessSignature = null;
            try
            {
                scene.Destroy();
            }
            catch
            {
                // Start側の例外を優先する。Scene.Destroyは全ComponentのCleanupを試行済み。
            }
            throw;
        }
    }
    /// <summary>
    /// 指定AssetのSceneを追加で読み込む。
    /// </summary>
    /// <param name="sceneAssetPath">Pack内のScene Asset Path</param>
    /// <returns>読み込んだSceneを返す。</returns>
    public Scene Load(string sceneAssetPath)
    {
        EnsureInitialized();
        /// <summary>
        /// sceneを保持する。
        /// </summary>
        Scene scene = _context!.Assets.LoadScene(sceneAssetPath, _registry);
        return Load(scene);
    }
    /// <summary>
    /// 指定SceneだけをUnloadする。
    /// </summary>
    /// <param name="scene">UnloadするScene</param>
    /// <returns>SceneをUnloadした場合はtrue</returns>
    public bool Unload(Scene scene)
    {
        EnsureInitialized();
        ArgumentNullException.ThrowIfNull(scene);
        /// <summary>
        /// indexを保持する。
        /// </summary>
        int index = _scenes.IndexOf(scene);
        if (index < 0)
        {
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
    public void UnloadAll()
    {
        EnsureInitialized();
        /// <summary>
        /// firstErrorを保持する。
        /// </summary>
        Exception? firstError = null;
        while (_scenes.Count > 0)
        {
            try
            {
                Unload(_scenes[^1]);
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
    /// 毎Frameの状態更新処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public void Update(float deltaSeconds)
    {
        // Scene Callback中のLoad / Unload / Switchを許可し、同じIndexに
        // 同一Sceneが残った場合だけ次のSceneへ進む。
        EnsureInitialized();
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < _scenes.Count;)
        {
            /// <summary>
            /// sceneを保持する。
            /// </summary>
            Scene scene = _scenes[index];
            scene.Update(deltaSeconds);
            if (index < _scenes.Count && ReferenceEquals(_scenes[index], scene))
            {
                ++index;
            }
        }
    }
    /// <summary>
    /// 通常Update後に必要な同期処理を行う。
    /// </summary>
    /// <param name="deltaSeconds">前Frameからの経過秒数</param>
    public void LateUpdate(float deltaSeconds)
    {
        // Updateと同じScene Mutation規則を使い、Unload済みSceneへ
        // LateUpdateを継続しない。
        EnsureInitialized();
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < _scenes.Count;)
        {
            /// <summary>
            /// sceneを保持する。
            /// </summary>
            Scene scene = _scenes[index];
            scene.LateUpdate(deltaSeconds);
            if (index < _scenes.Count && ReferenceEquals(_scenes[index], scene))
            {
                ++index;
            }
        }
    }
    /// <summary>
    /// 描画に必要な最新状態をNative側へ同期する。
    /// </summary>
    public void Render()
    {
        // PostProcessを読み込み済みSceneへ合わせた後、Render Callback中の
        // Scene変更でも破棄済みSceneを再描画しないようIdentityを追跡する。
        EnsureInitialized();
        ApplyPostProcessIfNeeded();
        for (
            /// <summary>
            /// indexを保持する。
            /// </summary>
            int index = 0; index < _scenes.Count;)
        {
            /// <summary>
            /// sceneを保持する。
            /// </summary>
            Scene scene = _scenes[index];
            scene.Render();
            if (index < _scenes.Count && ReferenceEquals(_scenes[index], scene))
            {
                ++index;
            }
        }
    }
    /// <summary>
    /// 所有しているResourceを解放する。
    /// </summary>
    public void Dispose()
    {
        // 二重解放を避けながら、所有しているResourceを安全に破棄する。
        /// <summary>
        /// firstErrorを保持する。
        /// </summary>
        Exception? firstError = null;
        while (_scenes.Count > 0)
        {
            try
            {
                Unload(_scenes[^1]);
            }
            catch (Exception exception)
            {
                firstError ??= exception;
            }
        }
        if (_context is not null)
        {
            try
            {
                _context.Core.ClearPostProcess();
            }
            catch (Exception exception)
            {
                firstError ??= exception;
            }
        }
        _context = null;
        _registry = null;
        _appliedPostProcessSignature = null;
        GC.SuppressFinalize(this);
        if (firstError is not null)
        {
            ExceptionDispatchInfo.Capture(firstError).Throw();
        }
    }

    /// <summary>
    /// scenesを保持する。
    /// </summary>
    private readonly List<Scene> _scenes = [];
    /// <summary>
    /// contextを保持する。
    /// </summary>
    private GameContext? _context;
    /// <summary>
    /// registryを保持する。
    /// </summary>
    private ComponentRegistry? _registry;
    /// <summary>
    /// applied Post Process Signatureを保持する。
    /// </summary>
    private string? _appliedPostProcessSignature;

    /// <summary>
    /// Post Process If Neededを適用する。
    /// </summary>
    private void ApplyPostProcessIfNeeded()
    {
        /// <summary>
        /// signatureを保持する。
        /// </summary>
        string signature = string.Join(
            '\n',
            _scenes.SelectMany(scene =>
                scene.PostProcess
                    .Where(effect => effect.Enabled)
                    .Select(effect => effect.Material)));
        if (string.Equals(signature, _appliedPostProcessSignature, StringComparison.Ordinal))
        {
            return;
        }

        _context!.Core.ClearPostProcess();
        for (
            /// <summary>
            /// sceneIndexを保持する。
            /// </summary>
            int sceneIndex = 0; sceneIndex < _scenes.Count; ++sceneIndex)
        {
            /// <summary>
            /// sceneを保持する。
            /// </summary>
            Scene scene = _scenes[sceneIndex];
            for (
                /// <summary>
                /// indexを保持する。
                /// </summary>
                int index = 0; index < scene.PostProcess.Count; ++index)
            {
                /// <summary>
                /// effectを保持する。
                /// </summary>
                PostProcessEffect effect = scene.PostProcess[index];
                if (!effect.Enabled)
                {
                    continue;
                }
                /// <summary>
                /// materialを保持する。
                /// </summary>
                Material material = _context.Assets.LoadMaterial(effect.Material);
                _context.Core.AddPostProcess(material.Bind(_context.Core));
            }
        }
        _appliedPostProcessSignature = signature;
    }
    /// <summary>
    /// Initializedが利用可能な状態になっていることを保証する。
    /// </summary>
    private void EnsureInitialized()
    {
        if (_context is null)
        {
            throw new InvalidOperationException("SceneManager is not initialized.");
        }
    }
}
