using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Debugging;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// DefaultSceneに残り、画面の登録・遷移とScene差し替えの完了を接続する。
/// </summary>
[SceneComponent("FrontEndFlow")]
public sealed class FrontEndFlow : Component {

    /// <summary>
    /// 画面共通の選択と設定を保持する。
    /// </summary>
    private FrontEndServices? services;
    /// <summary>
    /// 最初の全Asset準備を担当する部品を保持する。
    /// </summary>
    private AssetPreloader? preloader;
    /// <summary>
    /// 画面ごとの生成担当を保持する。
    /// </summary>
    private Dictionary<FrontEndPage, Func<MenuPage>> pages = [];
    /// <summary>
    /// このFrameで表示と操作を行う画面を保持する。
    /// </summary>
    private MenuPage? page;
    /// <summary>
    /// Scene準備の後に表示する画面を保持する。
    /// </summary>
    private MenuPage? destination;
    /// <summary>
    /// Scene準備の後に表示する画面の識別子を保持する。
    /// </summary>
    private FrontEndPage destinationId;
    /// <summary>
    /// メニュー入力の読取担当を保持する。
    /// </summary>
    private MenuInput? input;
    /// <summary>
    /// 再CaptureするFrameの入力漏れを防ぐ共通Mouse部品を保持する。
    /// </summary>
    private MouseController? cursor;

    /// <summary>
    /// Sceneを差し替えても保持するフェード表示を所有する。
    /// </summary>
    private MenuCanvas? overlay;
    /// <summary>
    /// 黒いフェードの矩形を保持する。
    /// </summary>
    private SpriteRenderer? fade;
    /// <summary>
    /// フェードの残りの強さを保持する。
    /// </summary>
    private float fadeAmount;
    /// <summary>
    /// メニューを閉じた操作が戦闘へ漏れないようにする待機秒数を保持する。
    /// </summary>
    private float inputGuard;
    /// <summary>
    /// 最初の準備に失敗したかを保持する。
    /// </summary>
    private bool bootFailed;
    /// <summary>
    /// 準備完了の表示を保持する時間を保持する。
    /// </summary>
    private float readyHold;
    /// <summary>
    /// 固定の共通Sceneから取得したFPS表示部品を保持する。
    /// </summary>
    private FpsHud[] fpsHuds = [];
    /// <summary>
    /// メニューとゲームで切り替える入力Mapを保持する。
    /// </summary>
    private InputActionMap[] gameplayMaps = [];
    /// <summary>
    /// この所有者が最後に適用した入力可否を保持し、同じ制限の再作成を避ける。
    /// </summary>
    private bool? gameplayEnabled;

#if EDITOR
    /// <summary>
    /// 開発画面へ、既存のScene遷移と選択の窓口を渡す。
    /// </summary>
    internal FrontEndServices? DevelopmentServices => services;
#endif
    /// <summary>
    /// 保存済み設定に応じたFPSの表示可否を取得する。
    /// </summary>
    public bool ShowFps => services?.Settings.ShowFps == true;
    /// <summary>
    /// 表示中の画面名を取得する。
    /// </summary>
    public string CurrentPage => services?.CurrentPage.ToString() ?? "Loading";
    /// <summary>
    /// 共有サービスと画面の生成一覧を作り、最初のロード画面を表示する。
    /// </summary>
    public override void Start() {

        Context.PresentationReady = false;
        foreach (Seisei3DActionGame.UI.GameObjectGroup group in Scene.GetComponents<Seisei3DActionGame.UI.GameObjectGroup>()) {

            group.Initialize();

        }
        services = new FrontEndServices(Context, Scene, FrontEndCatalog.Load(Assets));
        preloader = Scene.GetComponents<AssetPreloader>().Single();
        input = new MenuInput(Input);
        cursor = Scene.GetComponents<MouseController>().Single();
        fpsHuds = Scene.GetComponents<FpsHud>().ToArray();
        gameplayMaps = [Input.GetActionMap("Player"), Input.GetActionMap("Camera")];
        services.Router.Loaded += ConfigureContent;
        services.Settings.Apply(Context);
        pages = new Dictionary<FrontEndPage, Func<MenuPage>> {

            #if EDITOR
            [FrontEndPage.Workshop] = () => new EditorWorkshopPage(services),
            [FrontEndPage.CinematicWorkshop] = () => new EditorWorkshopPage(services, cinematic: true),
#endif
            [FrontEndPage.Loading] = () => new LoadingPage(services),
            [FrontEndPage.Title] = () => new TitlePage(services),
            [FrontEndPage.Controls] = () => new ControlsPage(services),
            [FrontEndPage.Tutorial] = () => new TutorialPage(services),
            [FrontEndPage.TutorialFinish] = () => new TutorialFinishPage(services),
            [FrontEndPage.TutorialChoice] = () => new TutorialChoicePage(services),
            [FrontEndPage.Stages] = () => new StageSelectPage(services),
            [FrontEndPage.Elements] = () => new ElementSelectPage(services),
            [FrontEndPage.Battle] = () => new BattlePage(services),
            [FrontEndPage.Death] = () => new DeathPage(services),
            [FrontEndPage.Outcome] = () => new OutcomePage(services),
            [FrontEndPage.Result] = () => new ResultPage(services),
            [FrontEndPage.Settings] = () => new SettingsPage(services),
            [FrontEndPage.Pause] = () => new PausePage(services),
            [FrontEndPage.PauseControls] = () => new ControlsPage(services, fromPause: true),
            [FrontEndPage.LeaveBattle] = () => new LeaveBattlePage(services, "タイトルへ戻りますか？", "タイトルへ", () => services.Navigate(FrontEndPage.Title)),
            [FrontEndPage.LeaveBattleToStages] = () => new LeaveBattlePage(services, "ステージ選択へ戻りますか？", "ステージ選択へ", () => services.Navigate(FrontEndPage.Stages)),
            [FrontEndPage.LeaveBattleToElements] = () => new LeaveBattlePage(services, "属性選択へ戻りますか？", "属性選択へ", () => services.Navigate(FrontEndPage.Elements)),
            [FrontEndPage.ConfirmRestart] = () => new LeaveBattlePage(services, "再挑戦しますか？", "再挑戦", services.RestartStage),
            [FrontEndPage.DeleteData] = () => new DeleteDataPage(services),
            [FrontEndPage.Quit] = () => new QuitPage(services),
            [FrontEndPage.Error] = () => new ErrorPage(services)

        };
        overlay = new MenuCanvas(Scene, "overlay");
        fade = overlay.Rectangle("Fade");
        overlay.Show();
        Show(pages[FrontEndPage.Loading](), FrontEndPage.Loading);

    }
    /// <summary>
    /// 素材準備、Scene差し替え、画面入力、予約した遷移の順に進める。
    /// </summary>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (this.services is not { } services || preloader is null || input is null) {

            return;

        }
        foreach (FpsHud hud in fpsHuds) {

            hud.DisplayEnabled = services.Settings.ShowFps;

        }
        fadeAmount = Math.Max(0.0f, fadeAmount - deltaSeconds * 4.0f);
        if (fade is not null) {

            fade.Color = new Vector4(0, 0, 0, fadeAmount);

        }
        MenuInputFrame frame = input.Read(deltaSeconds, cursor?.AllowsGameplayMouse == true);
        if (!services.BootComplete && !bootFailed) {

            // 小さな起動UIを先に表示し、その後で大きな素材の準備を始める。
            if (!preloader.HasStarted) {

                Context.PresentationReady = page is LoadingPage { IsReady: true };
                if (!Context.PresentationReady || !Context.HasPresented) {

                    page?.Update(default, deltaSeconds);
                    return;

                }
                preloader.BeginLoad();

            }
            // 初回は素材準備とタイトル背景を一続きのロードとして表示する。
            services.LoadProgress = preloader.Progress * 0.9f;
            if (preloader.Failure is not null) {

                bootFailed = true;
                Show(pages[FrontEndPage.Error](), FrontEndPage.Error);

            }
            else if (preloader.IsLoaded) {

                services.BootComplete = true;
#if EDITOR
                Navigate(FrontEndPage.Workshop);
#else
                Navigate(FrontEndPage.Title);
#endif

            }
            page?.Update(default, deltaSeconds);
            return;

        }
        services.Router.Update(deltaSeconds);
        if (services.Router.Failure is not null && services.CurrentPage == FrontEndPage.Loading) {

            destination?.Dispose();
            destination = null;
            Show(pages[FrontEndPage.Error](), FrontEndPage.Error);

        }
        else if (destination is { } readyPage && !services.Router.IsLoading) {

            services.LoadProgress = 1.0f;
            Context.SimulationPause.Set(this, true);
            if (services.Router.Current is { } prepared) {

                prepared.TimePause.Set(this, true);

            }
            readyHold += deltaSeconds;
            if (readyHold >= 0.35f) {

                destination = null;
                Show(readyPage, destinationId);

            }
            else {

                page?.Update(default, deltaSeconds);

            }
            return;

        }
        services.LoadProgress = services.Router.IsLoading ? Math.Max(services.LoadProgress, Math.Min(Assets.Progress, 0.99f)) : 1.0f;
        inputGuard = Math.Max(0.0f, inputGuard - deltaSeconds);
        bool captureFrame = Core.CursorLocked && cursor is { AllowsGameplayMouse: false };
        bool cinematic = page?.IsCinematic == true;
        bool gameplay = !cinematic && (services.CurrentPage is FrontEndPage.Battle or FrontEndPage.Tutorial) && inputGuard <= 0.0f && !captureFrame;
#if EDITOR
        gameplay |= services.CurrentPage == FrontEndPage.Workshop && Core.CursorLocked && !captureFrame;
#endif
        SetGameplayInput(gameplay);
        if (frame.Settings && !cinematic && services.CurrentPage is not (FrontEndPage.Loading or FrontEndPage.Settings or FrontEndPage.Pause or FrontEndPage.PauseControls
                or FrontEndPage.LeaveBattle or FrontEndPage.LeaveBattleToStages or FrontEndPage.LeaveBattleToElements or FrontEndPage.ConfirmRestart
                or FrontEndPage.TutorialFinish or FrontEndPage.TutorialChoice or FrontEndPage.DeleteData or FrontEndPage.Error or FrontEndPage.Death or FrontEndPage.Result)) {

            // どの画面でもメニューを出す。プレイ中は全項目、それ以外は戻る・設定・操作方法だけ。
            services.OpenMenu(services.CurrentPage is FrontEndPage.Battle or FrontEndPage.Tutorial ? MenuItems.Gameplay : MenuItems.Basic);

        }
        else {

            page?.Update(frame, deltaSeconds);

        }
        if (services.TakeRequest() is { } request) {

            Navigate(request);

        }

    }
    /// <summary>
    /// 個別画面へ長いScene構築手順を置かず、必要な背景の準備へ接続する。
    /// </summary>
    /// <param name="id">次に表示する画面</param>
    private void Navigate(FrontEndPage id) {

        if (this.services is not { } services) {

            return;

        }
        // ボタン以外からの遷移予約でも、未設定のステージへ出撃させない。
        if ((id is FrontEndPage.Elements or FrontEndPage.Battle or FrontEndPage.Tutorial) && !services.Stage.Available) {

            id = FrontEndPage.Stages;

        }
        MenuPage next = pages[id]();
        if (next.ContentScene is { } path && (path != services.Router.CurrentPath || services.Router.IsLoading)) {

            if (destination is null) {

                services.LoadProgress = id == FrontEndPage.Title && services.CurrentPage == FrontEndPage.Loading ? services.LoadProgress : 0.0f;

            }

            destination?.Dispose();
            destination = next;
            destinationId = id;
            if (!services.Router.IsLoading) {

                services.Router.Begin(path);

            }
            Show(pages[FrontEndPage.Loading](), FrontEndPage.Loading);
            return;

        }
        Show(next, id);

    }
    /// <summary>
    /// 古い画面を解放してから、新しい画面の操作と表示を開始する。
    /// </summary>
    /// <param name="page">新しい画面の部品</param>
    /// <param name="id">画面の識別子</param>
    private void Show(MenuPage page, FrontEndPage id) {

        if (this.services is not { } services) {

            return;

        }
        this.page?.Dispose();
        this.page = page;
        services.CurrentPage = id;
        Context.SimulationPause.Set(this,
            id is FrontEndPage.Loading or FrontEndPage.LeaveBattle or FrontEndPage.LeaveBattleToStages or FrontEndPage.LeaveBattleToElements or FrontEndPage.ConfirmRestart
                or FrontEndPage.TutorialFinish or FrontEndPage.TutorialChoice or FrontEndPage.DeleteData or FrontEndPage.Result);
        inputGuard = 0.15f;
        SetGameplayInput(false);
        fadeAmount = page.FadeIn ? 1.0f : 0.0f;
        if (fade is not null) {

            fade.Color = new Vector4(0, 0, 0, fadeAmount);

        }
        readyHold = 0;
        if (services.Router.Current is { } content) {

            content.TimePause.Set(this, id == FrontEndPage.Loading);

        }
        page.Enter();
        page.Show();
        if (page.Music is string music) {

            Context.Sounds?.SetMusic(music);

        }

    }
    /// <summary>
    /// Sceneの初期化後、出撃前に選択した属性を渡す。
    /// </summary>
    /// <param name="scene">新しく作った表示用Scene</param>
    private void ConfigureContent(Scene scene) {

        if (this.services is { } services) {

            scene.GetComponents<PlayerController>().SingleOrDefault()?.SelectElement(services.Element.Id);

        }

    }
    /// <summary>
    /// メニュー操作と戦闘操作を同じFrameに受け付けないよう切り替える。
    /// </summary>
    /// <param name="enabled">戦闘の入力を有効にするならtrue</param>
    private void SetGameplayInput(bool enabled) {

        if (gameplayEnabled == enabled) {

            return;

        }
        foreach (InputActionMap map in gameplayMaps) {

            map.Restrict(this, enabled ? null : []);

        }
        gameplayEnabled = enabled;

    }
    /// <summary>
    /// 共通表示と画面の購読を解放し、停止状態を残さない。
    /// </summary>
    public override void OnDestroy() {

        destination?.Dispose();
        page?.Dispose();
        overlay?.Dispose();
        if (this.services is { } services) {

            services.Router.Loaded -= ConfigureContent;
            services.Router.Current?.TimePause.Release(this);
            services.Router.Dispose();

        }
        SetGameplayInput(true);
        Context.SimulationPause.Release(this);

    }

}
