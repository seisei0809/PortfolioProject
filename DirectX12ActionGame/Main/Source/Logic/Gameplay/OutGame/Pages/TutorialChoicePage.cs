using Seisei3DActionGame.Gameplay;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 練習場に入った時に、チュートリアルを受けるか、飛ばして自由練習から始めるかを選ぶ。
/// </summary>
internal sealed class TutorialChoicePage : MenuPage {

    /// <summary>
    /// 読み込んだ練習のSceneを保つ。
    /// </summary>
    internal override string? ContentScene => null;

    /// <summary>
    /// 選択画面と共有情報を接続する。
    /// </summary>
    /// <param name="services">画面の共有情報</param>
    internal TutorialChoicePage(FrontEndServices services) : base(services, "tutorialchoice") {

    }
    /// <summary>
    /// 練習を止めたまま、受けるを初期選択として表示する。
    /// </summary>
    internal override void Enter() {

        PauseContent();
        Services.SetBattleHud(false);
        Canvas.Rectangle("Shade");
        Canvas.Text("Heading");
        Canvas.Text("Description");
        AddButton("Begin", () => Choose(session => session.Begin()));
        AddButton("Skip", () => Choose(session => session.Skip()));
        Focus();

    }
    /// <summary>
    /// 選んでいる項目の内容を説明する。
    /// </summary>
    /// <param name="input">メニュー入力</param>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        base.Update(input, deltaSeconds);
        Canvas.Text("Description").Text = SelectedIndex == 0 ? "基本の操作を順番に練習します" : "説明を省いて、自由練習から始めます";

    }
    /// <summary>
    /// 練習をせずにステージ選択へ戻る。
    /// </summary>
    protected override void Back() => Services.Navigate(FrontEndPage.Stages);
    /// <summary>
    /// 選んだ始め方を練習へ伝えて、練習の画面へ進む。
    /// </summary>
    /// <param name="start">始め方</param>
    private void Choose(Action<TutorialSession> start) {

        start(Services.Router.Current?.GetComponents<TutorialSession>().Single() ?? throw new InvalidOperationException("チュートリアルのシーンを取得できません。"));
        Services.Navigate(FrontEndPage.Tutorial);

    }

}
