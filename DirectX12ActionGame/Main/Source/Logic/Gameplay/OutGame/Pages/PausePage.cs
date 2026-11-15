using System.Numerics;

namespace Seisei3DActionGame.Application;

/// <summary>
/// メニューボタンで開く画面。開く時に指定した項目（MenuItems）だけを、Sceneに並べた順に上から詰めて出す。
/// プレイ中に開いた時はプレイを止める。再挑戦と戦闘を離れる操作は確認の画面を挟む。
/// </summary>
internal sealed class PausePage : MenuPage {

    /// <summary>
    /// プレイ中のSceneを止めたまま保つ。
    /// </summary>
    internal override string? ContentScene => null;
    /// <summary>
    /// プレイ中の画面へ重ねるので、黒からのフェードを使わない。
    /// </summary>
    internal override bool FadeIn => false;

    /// <summary>
    /// 共有情報を受け取る。
    /// </summary>
    /// <param name="services">戻り先と遷移先を持つ共有情報</param>
    internal PausePage(FrontEndServices services) : base(services, "pause") {

    }
    /// <summary>
    /// 指定された項目を並べる。プレイ中ならプレイを止めて戦闘の表示を隠す。初期選択は一番上の項目。
    /// </summary>
    internal override void Enter() {

        if (Services.MenuPausesGameplay) {

            PauseContent();
            Services.Context.SimulationPause.Set(this, true);

        }
        Services.SetBattleHud(false);
        Services.Context.Input.SetGamepadRumble(0, 0, 0.1f);
        Canvas.Rectangle("Shade");
        Canvas.Text("Heading");
        (MenuItems Item, string Key, Action Action)[] entries = [
            (MenuItems.Resume, "Resume", Back),
            (MenuItems.Restart, "Restart", () => Services.Navigate(FrontEndPage.ConfirmRestart)),
            (MenuItems.Settings, "Settings", () => {

                Services.ReturnPage = FrontEndPage.Pause;
                Services.Navigate(FrontEndPage.Settings);

            }),
            (MenuItems.Controls, "Controls", () => Services.Navigate(FrontEndPage.PauseControls)),
            (MenuItems.Elements, "Elements", () => Services.Navigate(FrontEndPage.LeaveBattleToElements)),
            (MenuItems.Stages, "Stages", () => Services.Navigate(FrontEndPage.LeaveBattleToStages)),
            (MenuItems.Leave, "Leave", () => Services.Navigate(FrontEndPage.LeaveBattle))
        ];

        // Sceneに置いた全項目の位置を枠として控え、出す項目だけを上の枠から順に詰める。
        Vector2[] slots = entries.Select(entry => Canvas.Layout(entry.Key + ".Background").Position).ToArray();
        int slot = 0;
        foreach (var entry in entries) {

            if ((Services.MenuItems & entry.Item) == 0) {

                continue;

            }
            AddButton(entry.Key, entry.Action);
            Canvas.Layout(entry.Key + ".Background").Position = slots[slot++];

        }
        Focus();

    }
    /// <summary>
    /// メニューボタンをもう一度押したら、プレイへ戻る。
    /// </summary>
    /// <param name="input">メニュー入力</param>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        if (input.Settings) {

            Back();
            return;

        }
        base.Update(input, deltaSeconds);

    }
    /// <summary>
    /// メニューを開く前の画面へ戻る。
    /// </summary>
    protected override void Back() => Services.Navigate(Services.MenuReturnPage);

}
