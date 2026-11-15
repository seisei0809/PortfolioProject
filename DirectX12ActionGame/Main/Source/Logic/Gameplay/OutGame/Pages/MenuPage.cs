using System.Numerics;
using Seisei3DActionGame.UI;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 画面の表示寿命と共通の選択入力をまとめる。個別の画面内容は派生側へ分ける。
/// </summary>
internal abstract class MenuPage : IDisposable {

    /// <summary>
    /// 画面内のButtonと表示の組を保持する。
    /// </summary>
    private readonly List<ButtonUI> buttons = [];
    /// <summary>
    /// メニューの選択担当を保持する。
    /// </summary>
    private MenuFocus? focus;
    /// <summary>
    /// この画面が停止を要求した背景Sceneを保持する。
    /// </summary>
    private Scene? pausedContent;

    /// <summary>
    /// 共通の実行情報と遷移先を取得する。
    /// </summary>
    protected FrontEndServices Services { get; }
    /// <summary>
    /// この画面の表示の所有範囲を取得する。
    /// </summary>
    protected MenuCanvas Canvas { get; }
    /// <summary>
    /// 項目の表示一覧を取得する。
    /// </summary>
    protected IReadOnlyList<ButtonUI> Buttons => buttons;
    /// <summary>
    /// 現在の選択番号を取得する。
    /// </summary>
    protected int SelectedIndex => focus?.Index ?? -1;
    /// <summary>
    /// 選択した項目を前後へ動かすための軸を取得する。
    /// </summary>
    protected virtual bool HorizontalNavigation => false;
    /// <summary>
    /// 必要な背景SceneのPathを取得する。nullなら現在のSceneを維持する。
    /// </summary>
    internal virtual string? ContentScene => Services.Catalog.PreviewScene;
    /// <summary>
    /// 表示開始時に黒からのフェードを使うかを取得する。
    /// </summary>
    internal virtual bool FadeIn => true;
    /// <summary>
    /// 操作や設定で中断しない鑑賞区間を再生しているかを取得する。
    /// </summary>
    internal virtual bool IsCinematic => false;
    /// <summary>
    /// 開始時のBGMを取得する。nullは継続、空文字は無音。
    /// </summary>
    internal virtual string? Music => null;

    /// <summary>
    /// 共通サービスと表示の所有範囲を接続する。
    /// </summary>
    /// <param name="services">確定した選択と画面遷移の共有先</param>
    /// <param name="view">Scene内の画面グループ名</param>
    protected MenuPage(FrontEndServices services, string view) {

        Services = services;
        Canvas = services.AcquireCanvas(view);

    }
    /// <summary>
    /// 画面を表示し、個別の内容を構築する。
    /// </summary>
    internal abstract void Enter();
    /// <summary>
    /// 参照と初期状態を揃えた画面のObject群を表示する。
    /// </summary>
    internal void Show() => Canvas.Show();
    /// <summary>
    /// 入力を1つの選択担当へ渡し、表示を実時間で更新する。
    /// </summary>
    /// <param name="input">このFrameだけ有効な操作</param>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal virtual void Update(MenuInputFrame input, float deltaSeconds) {

        int direction = HorizontalNavigation ? input.Horizontal : input.Vertical;
        if (direction != 0) {

            int previous = SelectedIndex;
            focus?.Move(direction);
            if (SelectedIndex != previous) {

                Services.Context.Sounds?.Play("ui_select");

            }

        }
        if (input.Confirm) {

            focus?.Confirm();

        }
        if (input.Cancel) {

            Services.Context.Sounds?.Play("ui_cancel");
            Back();

        }
        foreach (ButtonUI view in buttons) {

            view.Update(deltaSeconds);

        }

    }
    /// <summary>
    /// ボタンと決定時のゲーム処理を接続する。
    /// </summary>
    /// <param name="key">Sceneに配置したボタンの名前</param>
    /// <param name="action">決定後に呼び出す処理</param>
    /// <returns>表示を更新できるボタン</returns>
    protected ButtonUI AddButton(string key, Action action) {

        Button button = new();
        button.Activated += () => {

            Services.Context.Sounds?.Play("ui_confirm");
            action();

        };
        ButtonUI view = new(Canvas, button, key);
        buttons.Add(view);
        return view;

    }
    /// <summary>
    /// 全項目を作った後、初期選択を確定する。
    /// </summary>
    /// <param name="index">最初に選択する番号</param>
    protected void Focus(int index = 0) {

        focus = new MenuFocus(buttons.Select(view => view.Button).ToArray());
        for (int step = 0; step < index; ++step) {

            focus.Move(1);

        }

    }
    /// <summary>
    /// 戻る操作でタイトルへ移る。個別の戻り先は派生側で指定する。
    /// </summary>
    protected virtual void Back() => Services.Navigate(FrontEndPage.Title);
    /// <summary>
    /// 設定から現在の画面へ戻れるよう予約する。プレイ中はまずゲーム中のメニューを出す。
    /// </summary>
    protected void OpenSettings() {

        if (Services.CurrentPage is FrontEndPage.Battle or FrontEndPage.Tutorial) {

            Services.OpenMenu(MenuItems.Gameplay);
            return;

        }
        Services.ReturnPage = Services.CurrentPage;
        Services.Navigate(FrontEndPage.Settings);

    }
    /// <summary>
    /// 現在の背景Sceneへ、この画面が所有する停止を要求する。
    /// </summary>
    protected void PauseContent() {

        pausedContent = Services.Router.Current;
        pausedContent?.Pause.Set(this, true);

    }
    /// <summary>
    /// 状態の購読と、この画面が作った表示だけを解放する。
    /// </summary>
    public virtual void Dispose() {

        pausedContent?.Pause.Release(this);
        Services.Context.SimulationPause.Release(this);

        foreach (ButtonUI button in buttons) {

            button.Dispose();

        }
        buttons.Clear();
        Canvas.Dispose();

    }

}
