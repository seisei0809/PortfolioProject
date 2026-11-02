namespace Seisei3DActionGame.UI;

/// <summary>
/// 画面を切り替えても残す短い通知と、その表示時間を管理する。
/// </summary>
public sealed class NotificationCenter {

    /// <summary>
    /// 通知を表示できる残り秒数を保持する。
    /// </summary>
    private float remaining;

    /// <summary>
    /// 現在の通知文を取得する。
    /// </summary>
    public string Message { get; private set; } = string.Empty;
    /// <summary>
    /// 通知を表示する必要があるかを取得する。
    /// </summary>
    public bool IsVisible => remaining > 0;
    /// <summary>
    /// 通知を差し替え、指定した時間だけ表示する。
    /// </summary>
    /// <param name="message">表示する短い文</param>
    /// <param name="seconds">表示する実時間の秒数</param>
    public void Show(string message, float seconds = 3) {

        if (string.IsNullOrWhiteSpace(message)) {

            throw new ArgumentException("通知文は空にできません。", nameof(message));

        }
        if (!float.IsFinite(seconds) || seconds <= 0) {

            throw new ArgumentOutOfRangeException(nameof(seconds), "表示時間には正の有限値を指定してください。");

        }
        Message = message;
        remaining = seconds;

    }
    /// <summary>
    /// ゲームの一時停止とは独立した実時間で通知を終了する。
    /// </summary>
    /// <param name="deltaSeconds">前の更新から経過した秒数</param>
    internal void Advance(float deltaSeconds) {

        remaining = Math.Max(0, remaining - deltaSeconds);
        if (remaining == 0) {

            Message = string.Empty;

        }

    }

}
