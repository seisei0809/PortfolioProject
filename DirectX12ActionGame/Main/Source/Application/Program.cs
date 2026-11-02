using System.Diagnostics;
using System.Globalization;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Configuration;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame;

/// <summary>
/// 設定読込からCore・Scene構築、Main Loop、終了処理までECREVIA.exeの起動順を組み立てる。
/// </summary>
internal static class Program {

    /// <summary>
    /// Build設定とCore / Sceneを構築し、Windowが閉じるまでMain Loopを実行する。
    /// </summary>
    /// <returns>正常終了なら0、継続できないエラーなら1</returns>
    private static int Main() {

        try {

            // 標準例外の説明も日本語を選ぶ。数値の解析や保存に使うカルチャーは変更しない。
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("ja-JP");
            DataSerializer.ConfigureConverters(GameplayJsonConverters.Create());
            BuildSettings settings = BuildSettings.Load();
            string packPath = Path.Combine(AppContext.BaseDirectory, settings.AssetPack);
            if (!File.Exists(packPath)) {

                throw new FileNotFoundException("GameAssets.packが見つかりません。Mainを再ビルドしてアセットパックを生成してください。",
                    packPath);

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
            ComponentRegistry components = ComponentRegistry.CreateDefault();
            Scene scene = assets.LoadScene(settings.Scene, components);
            sceneManager.Initialize(context, scene, components);
            bool firstGameFrame = true;
            Stopwatch stopwatch = Stopwatch.StartNew();
            double previousSeconds = stopwatch.Elapsed.TotalSeconds;
            while (core.PumpEvents()) {

                double currentSeconds = stopwatch.Elapsed.TotalSeconds;
                float deltaSeconds = (float)Math.Clamp(currentSeconds - previousSeconds, 0.0, 0.1);
                previousSeconds = currentSeconds;
                // Start()で非同期Loadを開始した直後の1Frame目は、Native状態の初期同期だけを行う。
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
                // 最初の表示を待つ間はNative Frameも開始しない。
                // Debug UIのNewFrameとRenderを必ず同じ描画Frameへ揃える。
                if (context.PresentationReady) {

                    core.Update(context.SimulationPaused ? 0.0f : deltaSeconds);

                }
                if (!firstGameFrame) {

                    // Dynamic Rigidbody等、Native simulationの結果をManaged Transformへ戻す。
                    sceneManager.LateUpdate(deltaSeconds);

                }

                // Render ComponentはDraw命令を直接発行せず、Camera / Transform / Light / Spriteなど
                // このFrameで使うNative状態をCoreへ同期する。ConstantBufferやSprite Uploadを行う
                // Core.BeginFrameより先に同期し、変更を同じFrameへ反映する。
                sceneManager.Render();
                // 起動UIが揃ってから最初のPresentでWindowを見せる。
                // 表示後の次のUpdateから大きな素材の読込を始める。
                if (context.PresentationReady) {

                    core.BeginFrame();
                    core.EndFrame();
                    context.HasPresented = true;

                }
                else {

                    // 非同期の最小UI準備を待つ間は、描画のない空回りを避ける。
                    Thread.Sleep(1);

                }
                firstGameFrame = false;

            }

            return 0;

        }
        catch (Exception exception) {

            Console.Error.WriteLine(exception);
            NativeDialogs.ShowError("ECREVIA エラー", "処理を続けられないエラーが発生しました。\n\n" + exception.Message);
            return 1;

        }

    }

}
