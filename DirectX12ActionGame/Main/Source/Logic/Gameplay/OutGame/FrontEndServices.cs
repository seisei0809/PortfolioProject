using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// アウトゲームで遷移できる画面の識別子。
/// </summary>
internal enum FrontEndPage {

#if EDITOR
    Workshop,
    CinematicWorkshop,
#endif
    Loading,
    Title,
    Controls,
    Tutorial,
    TutorialFinish,
    TutorialChoice,
    Stages,
    Elements,
    Battle,
    Outcome,
    Death,
    Result,
    Settings,
    Pause,
    PauseControls,
    LeaveBattle,
    LeaveBattleToStages,
    LeaveBattleToElements,
    ConfirmRestart,
    DeleteData,
    Quit,
    Error

}

/// <summary>
/// 各画面が共有する確定した選択・設定と、遷移の要求だけを保持する。
/// </summary>
internal sealed class FrontEndServices {

    /// <summary>
    /// 次に表示する画面の予約を保持する。
    /// </summary>
    private FrontEndPage? requested;
    /// <summary>
    /// Scene配置の画面と初期表示状態を、Sceneの寿命中保持する。
    /// </summary>
    private readonly Dictionary<string, MenuCanvas> views = [];

    /// <summary>
    /// 共通の実行環境を取得する。
    /// </summary>
    internal GameContext Context { get; }
    /// <summary>
    /// 共通UIを所有するSceneを取得する。
    /// </summary>
    internal Scene DefaultScene { get; }
    /// <summary>
    /// タイトルとステージの定義を取得する。
    /// </summary>
    internal FrontEndCatalog Catalog { get; }
    /// <summary>
    /// 属性定義の正本を取得する。
    /// </summary>
    internal PlayerProfile Profile { get; }
    /// <summary>
    /// 選択したステージを取得または設定する。
    /// </summary>
    internal StageDefinition Stage { get; set; }
    /// <summary>
    /// 選択した属性を取得または設定する。
    /// </summary>
    internal ElementDefinition Element { get; set; }
    /// <summary>
    /// 共通のScene差し替え部品を取得する。
    /// </summary>
    internal SceneRouter Router { get; }
#if EDITOR
    /// <summary>
    /// 台本調整で開く戦闘Sceneのパスを取得または設定する。
    /// </summary>
    internal string? CinematicPreviewScene { get; set; }
#endif
    /// <summary>
    /// 設定の保存先を取得する。
    /// </summary>
    internal SettingsStore SettingsStore { get; }
    /// <summary>
    /// 保存が確定している設定を取得または設定する。
    /// </summary>
    internal UserSettings Settings { get; set; }
    /// <summary>
    /// ステージと属性ごとのクリア記録を保持する。
    /// </summary>
    internal StageRecordStore Records { get; }
    /// <summary>
    /// 現在表示中の画面を取得または設定する。
    /// </summary>
    internal FrontEndPage CurrentPage { get; set; }
    /// <summary>
    /// 設定を閉じた時に戻す画面を取得または設定する。
    /// </summary>
    internal FrontEndPage ReturnPage { get; set; } = FrontEndPage.Title;
    /// <summary>
    /// メニューを閉じた時に戻す、メニューを開いた画面を取得する。
    /// </summary>
    internal FrontEndPage MenuReturnPage { get; private set; } = FrontEndPage.Battle;
    /// <summary>
    /// 開いているメニューに並べる項目を取得する。
    /// </summary>
    internal MenuItems MenuItems { get; private set; } = MenuItems.Gameplay;
    /// <summary>
    /// メニューを開いた画面がプレイ中で、開いている間はプレイを止めるかを取得する。
    /// </summary>
    internal bool MenuPausesGameplay => MenuReturnPage is FrontEndPage.Battle or FrontEndPage.Tutorial or FrontEndPage.Outcome;
    /// <summary>
    /// 設定を開いた元の画面を取得する。メニューから開いた時は、メニューを開いた画面を返す。
    /// </summary>
    internal FrontEndPage SettingsOrigin => ReturnPage == FrontEndPage.Pause ? MenuReturnPage : ReturnPage;
    /// <summary>
    /// リザルトへ渡す戦闘の計測値を取得または設定する。
    /// </summary>
    internal BattleSummary? Summary { get; set; }
    /// <summary>
    /// ロード画面で表示する進捗を取得または設定する。
    /// </summary>
    internal float LoadProgress { get; set; }
    /// <summary>
    /// 最初の素材準備が完了したかを取得または設定する。
    /// </summary>
    internal bool BootComplete { get; set; }

    /// <summary>
    /// 配置済みの画面を再利用し、非表示のまま初期状態へ戻す。
    /// </summary>
    /// <param name="view">Scene内の画面グループ名</param>
    /// <returns>再利用する表示の参照</returns>
    internal MenuCanvas AcquireCanvas(string view) {

        if (!views.TryGetValue(view, out MenuCanvas? canvas)) {

            canvas = new MenuCanvas(DefaultScene, view);
            views.Add(view, canvas);

        }
        canvas.Reset();
        return canvas;

    }
    /// <summary>
    /// 画面共通の情報を組み立て、保存した設定を読む。
    /// </summary>
    /// <param name="context">Core・入力・Assetの共有環境</param>
    /// <param name="scene">共通UIを置くScene</param>
    /// <param name="catalog">検証済みの画面とステージ定義</param>
    internal FrontEndServices(GameContext context, Scene scene, FrontEndCatalog catalog) {

        Context = context;
        DefaultScene = scene;
        Catalog = catalog;
        Profile = PlayerProfile.Load(context.Assets, catalog.PlayerProfile);
        Stage = catalog.Stages.FirstOrDefault(stage => stage.Available) ?? catalog.Stages[0];
        Element = Profile.Elements.Get(Profile.StartElement);
        Router = new SceneRouter(context);
        // Editorの試遊は設定と記録を起動中のメモリだけに持ち、レジストリへ何も残さない。
#if EDITOR
        UserDataStorage userData = new MemoryUserData();
#else
        UserDataStorage userData = new RegistryUserData();
#endif
        userData.OperationFailed += operation => context.Notifications.Show(operation == UserDataOperation.Delete
            ? "データの削除に失敗しました" : "保存に失敗しました");
        SettingsStore = new SettingsStore(userData);
        Settings = SettingsStore.Load();
        Records = new StageRecordStore(userData);

    }
    /// <summary>
    /// 遷移を予約する。入力処理中に表示を破棄しない。
    /// </summary>
    /// <param name="page">遷移先の画面</param>
    internal void Navigate(FrontEndPage page) => requested = page;
    /// <summary>
    /// 今の画面の上へ、指定した項目だけを並べたメニューを開く予約をする。閉じると今の画面へ戻る。
    /// </summary>
    /// <param name="items">並べる項目の組み合わせ</param>
    internal void OpenMenu(MenuItems items) {

        MenuReturnPage = CurrentPage;
        MenuItems = items;
        Navigate(FrontEndPage.Pause);

    }
    /// <summary>
    /// 予約を一度だけ取り出す。
    /// </summary>
    /// <returns>遷移先、未予約ならnull</returns>
    internal FrontEndPage? TakeRequest() {

        FrontEndPage? result = requested;
        requested = null;
        return result;

    }
    /// <summary>
    /// 選択済みのステージと属性を維持し、Sceneを作り直して再挑戦する。
    /// </summary>
    internal void RestartStage() {

        Summary = null;
        Router.Begin(Stage.Scene);
        Navigate(Stage.PlayPage);

    }
    /// <summary>
    /// 保存した設定・操作機器・記録を削除して初期値へ戻す。既定値は書き戻さない。
    /// </summary>
    /// <returns>削除と初期値の適用が完了したか</returns>
    internal bool ResetUserData() {

        bool settingsDeleted = SettingsStore.Delete();
        bool recordsDeleted = Records.Delete();
        if (!settingsDeleted || !recordsDeleted) {

            return false;

        }
        UserSettings defaults = new();
        defaults.Apply(Context);
        Settings = defaults;
        Summary = null;
        Stage = Catalog.Stages.FirstOrDefault(stage => stage.Available) ?? Catalog.Stages[0];
        Element = Profile.Elements.Get(Profile.StartElement);
        ReturnPage = FrontEndPage.Title;
        return true;

    }
    /// <summary>
    /// 戦闘HUDに所属するGameObjectだけをまとめて切り替える。
    /// </summary>
    /// <param name="visible">HUDを表示するならtrue</param>
    internal void SetBattleHud(bool visible) {

        if (Router.Current is not { } scene) {

            return;

        }
        foreach (BattleHudScene hud in scene.GetComponents<BattleHudScene>()) {

            hud.SetVisible(visible);

        }

    }

}

/// <summary>
/// 戦闘の終了時点で固定したリザルトの情報。
/// </summary>
/// <param name="Victory">勝利したか</param>
/// <param name="Seconds">操作できる戦闘時間</param>
/// <param name="Health">終了時の残りHP</param>
internal sealed record BattleSummary(bool Victory, float Seconds, float Health);
