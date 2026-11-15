using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// タイトルの設定から要求されたデータ削除を確認し、確定後だけ初期化する。
/// </summary>
internal sealed class DeleteDataPage : MenuPage {


    /// <summary>
    /// 確認中の背景Sceneを保持する。
    /// </summary>
    internal override string? ContentScene => null;

    /// <summary>
    /// 初期化と遷移を接続する。
    /// </summary>
    /// <param name="services">保存先と現在の設定</param>
    internal DeleteDataPage(FrontEndServices services) : base(services, "deletedata") {

    }
    /// <summary>
    /// 削除対象を短く示し、取り消しを初期選択にする。
    /// </summary>
    internal override void Enter() {

        PauseContent();
        Canvas.Rectangle("Shade");
        Canvas.Rectangle("Background");
        Canvas.Text("Heading");
        Canvas.Text("Detail");
        AddButton("Back", Back);
        AddButton("Delete", Delete);
        Focus();

    }
    /// <summary>
    /// タイトル以外からの要求を拒否し、削除が完了した時だけタイトルへ戻る。
    /// </summary>
    private void Delete() {

        try {

            if (Services.SettingsOrigin == FrontEndPage.Title && Services.ResetUserData()) {

                Services.Navigate(FrontEndPage.Title);
                return;

            }

        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException) {

            Console.Error.WriteLine("ユーザーデータの初期化に失敗しました: " + exception.Message);

        }
        Services.Context.Notifications.Show("データの削除に失敗しました");

    }
    /// <summary>
    /// 保存値を変更せず設定へ戻る。
    /// </summary>
    protected override void Back() => Services.Navigate(FrontEndPage.Settings);

}
