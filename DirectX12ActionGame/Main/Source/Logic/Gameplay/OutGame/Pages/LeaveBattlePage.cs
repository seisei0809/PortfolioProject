using System.Numerics;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 進行中の戦闘を破棄する前に、タイトルへ戻る操作を確認する。
/// </summary>
internal sealed class LeaveBattlePage : MenuPage {

    /// <summary>
    /// 確認中は戦闘Sceneを保持する。
    /// </summary>
    internal override string? ContentScene => null;
    /// <summary>
    /// 戻り先と実行環境を受け取る。
    /// </summary>
    /// <param name="services">アプリの共有情報</param>
    internal LeaveBattlePage(FrontEndServices services) : base(services, "leavebattle") {

    }
    /// <summary>
    /// 戦闘を止めたまま、取り消しを初期選択にする。
    /// </summary>
    internal override void Enter() {

        PauseContent();
        Canvas.Rectangle("Shade");
        Canvas.Text("Heading");
        AddButton("Back", Back);
        AddButton("Leave", () => Services.Navigate(FrontEndPage.Title));
        Focus();

    }
    /// <summary>
    /// 戦闘を破棄せず戻る。
    /// </summary>
    protected override void Back() => Services.Navigate(FrontEndPage.Settings);

}
