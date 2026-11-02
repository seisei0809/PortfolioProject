using Seisei3DActionGame.Gameplay;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 練習終了を確認し、取り消しでは現在の段階をそのまま再開する。
/// </summary>
internal sealed class TutorialFinishPage : MenuPage {

    /// <summary>
    /// 練習Sceneを保持する。
    /// </summary>
    internal override string? ContentScene => null;
    /// <summary>
    /// 確認の開閉では画面全体を暗転させない。
    /// </summary>
    internal override bool FadeIn => false;
    /// <summary>
    /// 確認画面と共有情報を接続する。
    /// </summary>
    /// <param name="services">画面の共有情報</param>
    internal TutorialFinishPage(FrontEndServices services) : base(services, "tutorialfinish") {

    }
    /// <summary>
    /// 停止した練習の上に、戻るを初期選択として表示する。
    /// </summary>
    internal override void Enter() {

        PauseContent();
        Canvas.Rectangle("Shade");
        Canvas.Text("Heading");
        AddButton("Back", Back);
        AddButton("Finish", Finish);
        Focus();

    }
    /// <summary>
    /// 同じ練習段階へ戻る。
    /// </summary>
    protected override void Back() => Services.Navigate(FrontEndPage.Tutorial);
    /// <summary>
    /// 練習を終え、Sceneが保持する共通勝利Timelineを開始する。
    /// </summary>
    private void Finish() {

        TutorialSession session = Services.Router.Current?.GetComponents<TutorialSession>().Single() ?? throw new InvalidOperationException("チュートリアルのシーンを取得できません。");
        session.Finish();
        Services.Navigate(FrontEndPage.Tutorial);

    }

}
