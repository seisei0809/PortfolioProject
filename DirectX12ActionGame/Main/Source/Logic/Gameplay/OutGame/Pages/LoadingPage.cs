using Seisei3DActionGame.UI;
using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 読込中と準備完了を、1本の進捗バーで表示する。
/// </summary>
internal sealed class LoadingPage : MenuPage {

    /// <summary>
    /// ドットを一つ進めるまでの秒数。
    /// </summary>
    private const float DotIntervalSeconds = 0.4f;

    /// <summary>
    /// 読込状態の文字を保持する。
    /// </summary>
    private TextRenderer? status;
    /// <summary>
    /// 進捗の塗りを保持する。
    /// </summary>
    private SpriteRenderer? fill;
    /// <summary>
    /// ドット表示の一周の中で経過した秒数を保持する。
    /// </summary>
    private float dotTime;

    /// <summary>
    /// 読込中は新しいSceneを要求しない。
    /// </summary>
    internal override string? ContentScene => null;
    /// <summary>
    /// 読込中の文字とバーへ黒いフェードを重ねない。
    /// </summary>
    internal override bool FadeIn => false;
    /// <summary>
    /// 読込開始前に、文字とバーのNative表示が準備できたかを取得する。
    /// </summary>
    internal bool IsReady => status?.IsReady == true && fill?.IsReady == true;
    /// <summary>
    /// 読込の共有情報を受け取る。
    /// </summary>
    /// <param name="services">読込状態を持つ共有情報</param>
    internal LoadingPage(FrontEndServices services) : base(services, "loading") {

    }
    /// <summary>
    /// 黒背景と読込状態だけを作る。
    /// </summary>
    internal override void Enter() {

        Canvas.Rectangle("Background");
        status = Canvas.Text("Status");
        Canvas.Rectangle("Track");
        fill = Canvas.Rectangle("Fill");

    }
    /// <summary>
    /// 進捗を1本のバーへ反映し、完了時にReady!へ切り替える。
    /// </summary>
    /// <param name="input">読込中は操作しない</param>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        float progress = Math.Clamp(Services.LoadProgress, 0, 1);
        if (status is not null && fill is not null) {

            dotTime = (dotTime + deltaSeconds) % (3 * DotIntervalSeconds);
            status.Text = progress >= 1 ? "Ready!" : dotTime switch {
                < DotIntervalSeconds => "Loading.",
                < 2 * DotIntervalSeconds => "Loading..",
                _ => "Loading..."
            };
            GaugeLayout.SetRatio(fill, progress);

        }

    }

}

/// <summary>
/// ロード失敗から、終了またはタイトルへの再試行を選べる画面。
/// </summary>
internal sealed class ErrorPage : MenuPage {

    /// <summary>
    /// エラー画面ではSceneを追加で読み込まない。
    /// </summary>
    internal override string? ContentScene => null;
    /// <summary>
    /// 戻り先を受け取る。
    /// </summary>
    /// <param name="services">アプリの共有環境</param>
    internal ErrorPage(FrontEndServices services) : base(services, "error") {

    }
    /// <summary>
    /// Stack Traceを画面へ出さず、利用者が選べる復帰先を表示する。
    /// </summary>
    internal override void Enter() {

        Canvas.Rectangle("Shade");
        Canvas.Text("Heading");
        if (Services.BootComplete) {

            AddButton("Back", () => Services.Navigate(FrontEndPage.Title));

        }
        AddButton("Quit", Services.Context.RequestExit);
        Focus();

    }
    /// <summary>
    /// 最初の素材準備に失敗した場合は、未準備のタイトルへ進まず終了する。
    /// </summary>
    protected override void Back() {

        if (Services.BootComplete) {

            Services.Navigate(FrontEndPage.Title);

        }
        else {

            Services.Context.RequestExit();

        }

    }

}

/// <summary>
/// 誤操作で終了しないよう、終了の決定を別に受け付ける。
/// </summary>
internal sealed class QuitPage : MenuPage {

    /// <summary>
    /// タイトル側の情報を受け取る。
    /// </summary>
    /// <param name="services">アプリの共有環境</param>
    internal QuitPage(FrontEndServices services) : base(services, "quit") {

    }
    /// <summary>
    /// 終了確認と戻る項目を表示する。
    /// </summary>
    internal override void Enter() {

        Canvas.Rectangle("Shade");
        Canvas.Text("Heading");
        AddButton("Back", () => Services.Navigate(FrontEndPage.Title));
        AddButton("Quit", Services.Context.RequestExit);
        Focus();

    }

}
