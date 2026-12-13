using System.Diagnostics;
using System.Globalization;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Configuration;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Debugging;
#if EDITOR
using Seisei3DActionGame.Editor;
#endif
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

        // 主処理の外の例外も、利用者のPCへ書き残す。
        CrashLog.Install();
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
#if EDITOR
            EditorAssetWorkspace workspace = EditorWorkshopDefinition.OpenWorkspace();
            CoreAssetReader assetReader = new(core, workspace.ReadText);
#else
            CoreAssetReader assetReader = new(core);
#endif
            using AssetManager assets = new(core, assetReader);
            // SceneManagerを先にDisposeするusing順にして、Native ResourceをCoreより先に破棄する。
            using SceneManager sceneManager = new();
            Input input = new(core, assets.ReadText(settings.InputActions));
            GameContext context = new GameContext.Builder().WithCore(core).WithAssets(assets).WithSceneManager(sceneManager).WithInput(input).WithReferenceWidth(settings.ReferenceWidth).WithReferenceHeight(settings.ReferenceHeight).Build();
            // 描く順番と画面全体の効果の掛け方はエンジンに固定せず、ゲームの描画パイプラインが決める。
            core.SetRenderPipeline(new GameRenderPipeline(core, context.ScreenEffectStack));
            ComponentRegistry components = ComponentRegistry.CreateDefault();
            Scene scene = assets.LoadScene(settings.Scene, components);
            sceneManager.Initialize(context, scene, components);
#if EDITOR
            using EditorSession editor = new(context, scene, workspace);
#endif
#if DEBUG
            // 開発用の敵AIパネル（F4）。DebugとEditorのビルドだけ。
            BossAiPanel aiPanel = new(input);
#endif
            bool firstGameFrame = true;
            Stopwatch stopwatch = Stopwatch.StartNew();
            double previousSeconds = stopwatch.Elapsed.TotalSeconds;
            while (core.PumpEvents()) {

                double currentSeconds = stopwatch.Elapsed.TotalSeconds;
                float deltaSeconds = (float)Math.Clamp(currentSeconds - previousSeconds, 0.0, 0.1);
                previousSeconds = currentSeconds;
                // 演出のスキップ中は、全ての更新へ同じ倍率の経過時間を渡して早送りし、効果音を止める。
                context.CinematicSkip.BeginFrame();
                context.Audio.SuspendEffects(context.CinematicSkip.Skipping);
                deltaSeconds *= context.CinematicSkip.TimeScale;
                // Start()で非同期Loadを開始した直後の1Frame目は、Native状態の初期同期だけを行う。
                // AudioSource等のNative Resource確定は次Frame以降のUpdateで行うため、
                // 背景が一度も表示されていない状態でPlayOnStartだけが先行しない。
                if (!firstGameFrame) {

#if EDITOR
                    editor.Update(deltaSeconds);
#endif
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
#if DEBUG
                    aiPanel.Draw(context);
#endif
#if EDITOR
                    editor.Draw();
#endif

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
            string? log = CrashLog.Write("処理を続けられないエラー", exception);
            NativeDialogs.ShowError("ECREVIA エラー", $"処理を続けられないエラーが発生しました。\nエラーコード: {CrashLog.ErrorCode(exception)}\n\n" + exception.Message
                + (log is null ? string.Empty : "\n\n詳細を次のファイルへ保存しました:\n" + log));
            return 1;

        }

    }

}
