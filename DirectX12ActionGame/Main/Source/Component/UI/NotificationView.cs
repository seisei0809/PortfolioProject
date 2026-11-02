using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.UI;

/// <summary>
/// 共通Sceneに置いた小さなパネルで、どの画面からの通知も表示する。
/// </summary>
[SceneComponent("NotificationView")]
public sealed class NotificationView : Component {

    /// <summary>
    /// 通知の背景と子の文字をまとめるパネルを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? panel = null;
    /// <summary>
    /// 通知文の表示先を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? label = null;

    /// <summary>
    /// 開始時に取得した文字の描画部品を保持する。
    /// </summary>
    private TextRenderer? text;

    /// <summary>
    /// 配置済みの通知を参照し、最初はパネルを隠す。
    /// </summary>
    public override void Start() {

        text = label.RequireComponent<TextRenderer>("通知の文字表示が設定されていません。");
        ArgumentValidation.NotNull(panel);
        panel.Active = false;

    }
    /// <summary>
    /// 一時停止中も通知の残り時間と表示を更新する。
    /// </summary>
    /// <param name="deltaSeconds">前の更新から経過した実時間</param>
    public override void Update(float deltaSeconds) {

        Context.Notifications.Advance(deltaSeconds);
        if (text is not null && panel is not null) {

            text.Text = Context.Notifications.Message;
            panel.Active = Context.Notifications.IsVisible;

        }

    }

}
