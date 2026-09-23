using System.Diagnostics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Configuration;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame;

/// <summary>
/// 設定読込からCore・Scene構築、Main Loop、終了処理までMain.exeの起動順を組み立てる。
/// </summary>
internal static class Program
{
    /// <summary>
    /// Build設定とCore / Sceneを構築し、Windowが閉じるまでMain Loopを実行する。
    /// </summary>
    /// <returns>現在状態を表す文字列を返す。</returns>
    private static int Main()
    {
        try
        {
            /// <summary>
            /// settingsを保持する。
            /// </summary>
            BuildSettings settings = BuildSettings.Load();
            /// <summary>
            /// packPathを保持する。
            /// </summary>
            string packPath = Path.Combine(AppContext.BaseDirectory, settings.AssetPack);
            if (!File.Exists(packPath))
            {
                throw new FileNotFoundException(
                    "GameAssets.pack was not found. Rebuild Main so the post-build event regenerates the pack.",
                    packPath);
            }

            // CoreがPack全体をMemoryへ読み込んだ後、SceneやMaterialも同じMemoryから参照する。
            /// <summary>
            /// builderを保持する。
            /// </summary>
            using CoreBuilder builder = new();
            /// <summary>
            /// coreを保持する。
            /// </summary>
            using CoreRuntime core = builder.Apply(settings, packPath).Build();
            /// <summary>
            /// assetReaderを保持する。
            /// </summary>
            CoreAssetReader assetReader = new(core);
            /// <summary>
            /// assetsを保持する。
            /// </summary>
            using AssetManager assets = new(core, assetReader);
            // SceneManagerを先にDisposeするusing順にして、Native ResourceをCoreより先に破棄する。
            /// <summary>
            /// sceneManagerを保持する。
            /// </summary>
            using SceneManager sceneManager = new();
            /// <summary>
            /// contextを保持する。
            /// </summary>
            GameContext context = new(
                core,
                assets,
                sceneManager,
                settings.ReferenceWidth,
                settings.ReferenceHeight);
            /// <summary>
            /// componentsを保持する。
            /// </summary>
            ComponentRegistry components = CreateComponentRegistry();
            /// <summary>
            /// sceneを保持する。
            /// </summary>
            Scene scene = assets.LoadScene(settings.Scene, components);
            sceneManager.Initialize(context, scene, components);

            /// <summary>
            /// firstGameFrameを保持する。
            /// </summary>
            bool firstGameFrame = true;
            /// <summary>
            /// stopwatchを保持する。
            /// </summary>
            Stopwatch stopwatch = Stopwatch.StartNew();
            /// <summary>
            /// previousSecondsを保持する。
            /// </summary>
            double previousSeconds = stopwatch.Elapsed.TotalSeconds;
            while (core.PumpEvents())
            {
                /// <summary>
                /// currentSecondsを保持する。
                /// </summary>
                double currentSeconds = stopwatch.Elapsed.TotalSeconds;
                /// <summary>
                /// deltaSecondsを保持する。
                /// </summary>
                float deltaSeconds = (float)Math.Clamp(
                    currentSeconds - previousSeconds,
                    0.0,
                    0.1);
                previousSeconds = currentSeconds;

                if (context.Input.IsKeyPressed(KeyCode.Escape))
                {
                    break;
                }

                // Start()で非同期Loadを開始した直後の1Frame目は、まずWindowをClear/Presentする。
                // AudioSource等のNative Resource確定は次Frame以降のUpdateで行うため、
                // 背景が一度も表示されていない状態でPlayOnStartだけが先行しない。
                if (!firstGameFrame)
                {
                    sceneManager.Update(deltaSeconds);
                }
                // Managed側からKinematic / Particle / Audio等の入力を渡した後に、
                // Native Animation / PhysX / Particle / Audioを同じFrame分だけ進める。
                core.Update(deltaSeconds);
                if (!firstGameFrame)
                {
                    // Dynamic Rigidbody等、Native simulationの結果をManaged Transformへ戻す。
                    sceneManager.LateUpdate(deltaSeconds);
                }
                // Render ComponentはDraw命令を直接発行せず、Camera / Transform / Light / Spriteなど
                // このFrameで使うNative状態をCoreへ同期する。ConstantBufferやSprite Uploadを行う
                // Core.BeginFrameより先に同期し、変更を同じFrameへ反映する。
                sceneManager.Render();
                core.BeginFrame();
                core.EndFrame();
                firstGameFrame = false;
            }
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }
    /// <summary>
    /// Component Registryを生成する。
    /// </summary>
    private static ComponentRegistry CreateComponentRegistry()
    {
        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        /// <summary>
        /// componentsを保持する。
        /// </summary>
        ComponentRegistry components = ComponentRegistry.CreateDefault();

        // Game固有Componentを作ったら、ここへ components.Register<YourComponent>(); を追加する。
        return components;
    }
}
