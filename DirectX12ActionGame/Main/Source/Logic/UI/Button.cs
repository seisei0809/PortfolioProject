namespace Seisei3DActionGame.UI;

/// <summary>
/// 選択と操作可能状態、決定の通知を持つ。描画とゲームの遷移は扱わない。
/// </summary>
public sealed class Button {

    /// <summary>
    /// 選択されているかを保持する。
    /// </summary>
    private bool selected;
    /// <summary>
    /// 決定を受け付けるかを保持する。
    /// </summary>
    private bool enabled = true;

    /// <summary>
    /// 決定が成立したことを通知する。
    /// </summary>
    public event Action? Activated;
    /// <summary>
    /// 表示へ選択・操作可能状態の変更を通知する。
    /// </summary>
    public event Action? Changed;
    /// <summary>
    /// 選択されているかを取得する。
    /// </summary>
    public bool Selected => selected;
    /// <summary>
    /// 操作可能かを取得する。
    /// </summary>
    public bool Enabled => enabled;
    /// <summary>
    /// 選択状態を変更する。
    /// </summary>
    /// <param name="selected">選択するならtrue</param>
    public void Select(bool selected) {

        if (this.selected == selected) {

            return;

        }
        this.selected = selected;
        Changed?.Invoke();

    }
    /// <summary>
    /// 操作可能状態を変更する。
    /// </summary>
    /// <param name="enabled">操作可能にするならtrue</param>
    public void SetEnabled(bool enabled) {

        this.enabled = enabled;
        Changed?.Invoke();

    }
    /// <summary>
    /// 選択中で操作可能な場合にだけ決定を通知する。
    /// </summary>
    public void Activate() {

        if (enabled && selected) {

            Activated?.Invoke();

        }

    }

}
