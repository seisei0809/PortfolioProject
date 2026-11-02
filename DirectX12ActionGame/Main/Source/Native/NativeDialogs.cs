using System.Runtime.InteropServices;

namespace Seisei3DActionGame.Native;

/// <summary>
/// ゲーム画面を使えない致命的なエラーを、Windowsのダイアログで通知する。
/// </summary>
internal static class NativeDialogs {

    /// <summary>
    /// 日本語を含むエラーの説明をUnicodeで表示する。
    /// </summary>
    /// <param name="title">ダイアログの見出し</param>
    /// <param name="message">利用者へ知らせる説明</param>
    internal static void ShowError(string title, string message) => MessageBoxW(0, message, title, 0x10);
    /// <summary>
    /// Windowsのメッセージダイアログを表示する。
    /// </summary>
    /// <param name="owner">所有するウィンドウ。0なら指定しない</param>
    /// <param name="text">表示する本文</param>
    /// <param name="caption">見出し</param>
    /// <param name="type">アイコンと操作ボタンの組み合わせ</param>
    /// <returns>選ばれたボタンの識別値</returns>
    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MessageBoxW(nint owner, string text, string caption, uint type);

}
