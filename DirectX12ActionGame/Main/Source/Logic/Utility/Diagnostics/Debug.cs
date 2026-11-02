namespace Seisei3DActionGame.Debugging;

/// <summary>
/// Debug BuildでConsoleへ診断Messageを出力する。
/// </summary>
public static class Debug {

    /// <summary>
    /// Debug BuildでMessageをConsoleへ出力する。
    /// </summary>
    /// <param name = "message">出力するMessage</param>
    [System.Diagnostics.Conditional("DEBUG")]
    public static void Log(object? message) => Console.WriteLine(message);

}
