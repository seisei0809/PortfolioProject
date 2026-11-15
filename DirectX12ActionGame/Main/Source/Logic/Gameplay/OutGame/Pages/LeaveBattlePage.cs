namespace Seisei3DActionGame.Application;

/// <summary>
/// 進行中の戦闘を破棄する操作（再挑戦・属性選択・ステージ選択・タイトルへ戻る）の前に確認する。
/// 見出し・決定ボタンの文言・決定時の処理は開く側が渡す。
/// </summary>
internal sealed class LeaveBattlePage : MenuPage {

    /// <summary>
    /// 確認の見出しを保持する。
    /// </summary>
    private readonly string heading;
    /// <summary>
    /// 決定ボタンの文言を保持する。
    /// </summary>
    private readonly string caption;
    /// <summary>
    /// 決定した時に戦闘を破棄して行う処理を保持する。
    /// </summary>
    private readonly Action confirm;

    /// <summary>
    /// 確認中は戦闘Sceneを保持する。
    /// </summary>
    internal override string? ContentScene => null;
    /// <summary>
    /// ゲーム中のメニューと行き来するので、黒からのフェードを使わない。
    /// </summary>
    internal override bool FadeIn => false;
    /// <summary>
    /// 確認の文言と、決定時の処理を受け取る。
    /// </summary>
    /// <param name="services">アプリの共有情報</param>
    /// <param name="heading">確認の見出し</param>
    /// <param name="caption">決定ボタンの文言</param>
    /// <param name="confirm">決定した時の処理</param>
    internal LeaveBattlePage(FrontEndServices services, string heading, string caption, Action confirm) : base(services, "leavebattle") {

        this.heading = heading;
        this.caption = caption;
        this.confirm = confirm;

    }
    /// <summary>
    /// 戦闘を止めたまま、取り消しを初期選択にする。
    /// </summary>
    internal override void Enter() {

        PauseContent();
        Canvas.Rectangle("Shade");
        Canvas.Text("Heading").Text = heading;
        AddButton("Back", Back);
        AddButton("Leave", confirm).Caption = caption;
        Focus();

    }
    /// <summary>
    /// 戦闘を破棄せず、ゲーム中のメニューへ戻る。
    /// </summary>
    protected override void Back() => Services.Navigate(FrontEndPage.Pause);

}
