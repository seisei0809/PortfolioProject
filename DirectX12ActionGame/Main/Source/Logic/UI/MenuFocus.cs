namespace Seisei3DActionGame.UI;

/// <summary>
/// メニュー内の選択を1つに保ち、操作不能な項目を飛ばして移動する。
/// </summary>
public sealed class MenuFocus {

    /// <summary>
    /// 移動の対象となるボタン一覧を保持する。
    /// </summary>
    private readonly IReadOnlyList<Button> buttons;
    /// <summary>
    /// 現在選択している項目の番号を保持する。
    /// </summary>
    private int index = -1;

    /// <summary>
    /// 選択中の番号を取得する。選択可能な項目がない場合は-1。
    /// </summary>
    public int Index => index;
    /// <summary>
    /// 表示とは独立したボタン一覧を受け取り、最初の選択を作る。
    /// </summary>
    /// <param name="buttons">入力を受ける順序のボタン一覧</param>
    public MenuFocus(IReadOnlyList<Button> buttons) {

        this.buttons = buttons;
        Move(1);

    }
    /// <summary>
    /// 有効な項目へ選択を進める。端では反対側へ戻る。
    /// </summary>
    /// <param name="direction">前へ進む場合は正、戻る場合は負</param>
    public void Move(int direction) {

        if (buttons.Count == 0 || direction == 0) {

            return;

        }
        int candidate = index;
        for (int step = 0; step < buttons.Count; ++step) {

            candidate = (candidate + Math.Sign(direction) + buttons.Count) % buttons.Count;
            if (!buttons[candidate].Enabled) {

                continue;

            }
            if (index >= 0) {

                buttons[index].Select(false);

            }
            index = candidate;
            buttons[index].Select(true);
            return;

        }

    }
    /// <summary>
    /// 指定した有効な項目へ選択を移す。
    /// </summary>
    /// <param name="target">選択する項目の番号</param>
    public void Select(int target) {

        if (target < 0 || target >= buttons.Count || !buttons[target].Enabled || target == index) {

            return;

        }
        if (index >= 0) {

            buttons[index].Select(false);

        }
        index = target;
        buttons[index].Select(true);

    }
    /// <summary>
    /// 選択している1つの項目へ決定を渡す。
    /// </summary>
    public void Confirm() {

        if (index >= 0) {

            buttons[index].Activate();

        }

    }

}
