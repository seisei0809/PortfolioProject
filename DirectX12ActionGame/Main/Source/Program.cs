using System.Diagnostics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Configuration;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame;

/// <summary>
/// 設定読込からCore・Scene構築、Main Loop、終了処理までMain.exeの起動順を組み立てる。
/// </summary>
internal static class Program {

    /// <summary>
    /// Build設定とCore / Sceneを構築し、Windowが閉じるまでMain Loopを実行する。
    /// </summary>
    /// <returns>現在状態を表す文字列を返す。</returns>
    private static int Main() {

        try {

            DataSerializer.ConfigureConverters(GameplayJsonConverters.Create());
            BuildSettings settings = BuildSettings.Load();
            string packPath = Path.Combine(AppContext.BaseDirectory, settings.AssetPack);
            if (!File.Exists(packPath)) {

                throw new FileNotFoundException("GameAssets.pack was not found. Rebuild Main so the post-build event regenerates the pack.", packPath);

            }

            // CoreがPack全体をMemoryへ読み込んだ後、SceneやMaterialも同じMemoryから参照する。
            using CoreBuilder builder = new();
            using CoreRuntime core = builder.Apply(settings, packPath).Build();
            CoreAssetReader assetReader = new(core);
            using AssetManager assets = new(core, assetReader);
            // SceneManagerを先にDisposeするusing順にして、Native ResourceをCoreより先に破棄する。
            using SceneManager sceneManager = new();
            Input input = new(core, assets.ReadText(settings.InputActions));
            GameContext context = new GameContext.Builder().WithCore(core).WithAssets(assets).WithSceneManager(sceneManager).WithInput(input).WithReferenceWidth(settings.ReferenceWidth).WithReferenceHeight(settings.ReferenceHeight).Build();
            ComponentRegistry components = CreateComponentRegistry();
            Scene scene = assets.LoadScene(settings.Scene, components);
            sceneManager.Initialize(context, scene, components);
            bool firstGameFrame = true;
            Stopwatch stopwatch = Stopwatch.StartNew();
            double previousSeconds = stopwatch.Elapsed.TotalSeconds;
            while (core.PumpEvents()) {

                double currentSeconds = stopwatch.Elapsed.TotalSeconds;
                float deltaSeconds = (float)Math.Clamp(currentSeconds - previousSeconds, 0.0, 0.1);
                previousSeconds = currentSeconds;
                // Start()で非同期Loadを開始した直後の1Frame目は、まずWindowをClear/Presentする。
                // AudioSource等のNative Resource確定は次Frame以降のUpdateで行うため、
                // 背景が一度も表示されていない状態でPlayOnStartだけが先行しない。
                if (!firstGameFrame) {

                    sceneManager.Update(deltaSeconds);
                    if (context.ExitRequested) {

                        break;

                    }

                    // 全Managed Update後のTransform / Kinematic入力をNativeへ確定してから
                    // Core.Update内のAnimation / Sway / PhysXを進める。
                    sceneManager.PrePhysicsUpdate();

                }

                // Managed側からKinematic / Particle / Audio等の入力を渡した後に、
                // Native Animation / PhysX / Particle / Audioを同じFrame分だけ進める。
                core.Update(deltaSeconds);
                if (!firstGameFrame) {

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
        catch (Exception exception) {

            Console.Error.WriteLine(exception);
            return 1;

        }

    }
    /// <summary>
    /// Component Registryを生成する。
    /// </summary>
    private static ComponentRegistry CreateComponentRegistry() {

        // 生成に必要な設定を確定し、Runtime Resourceを組み立てる。
        ComponentRegistry components = ComponentRegistry.CreateDefault();
        components.Register<PlayerController>();
        components.Register<BossController>();
        components.Register<BossHealthHud>();
        components.Register<BossDebuffHud>();
        components.Register<BossBreakHud>();
        components.Register<BossBannerHud>();
        components.Register<BossClashHud>();
        components.Register<BossCinematicHud>();
        components.Register<BossClashLight>();
        components.Register<PlayerElementLight>();
        components.Register<LockOnTarget>();
        components.Register<PlayerCameraRig>();
        components.Register<FairyCompanion>();
        components.Register<WorldTime>();
        components.Register<SkillVisual>();
        components.Register<EffectSpawner>();
        components.Register<CombatSession>();
        components.Register<CombatHud>();
        components.Register<PlayerVitalsHud>();
        components.Register<PlayerSkillHud>();
        components.Register<GameManager>();
        components.Register<MouseController>();
        return components;

    }

}
