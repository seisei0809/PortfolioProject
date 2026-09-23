using System.Numerics;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Coreが収集したKeyboardとMouse入力をGameplay Component向けに公開する。
/// </summary>
public sealed class Input
{
    /// <summary>
    /// Key Downかどうかを確認する。
    /// </summary>
    /// <param name="virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsKeyDown(int virtualKey) => _core.IsKeyDown(virtualKey);
    /// <summary>
    /// Key Pressedかどうかを確認する。
    /// </summary>
    /// <param name="virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsKeyPressed(int virtualKey) => _core.IsKeyPressed(virtualKey);

    /// <summary>
    /// Mouse Deltaを取得する。
    /// </summary>
    public Vector2 MouseDelta => _core.GetMouseDelta();

    /// <summary>
    /// Inputを初期化する。
    /// </summary>
    /// <param name="core">Native Core Runtime</param>
    internal Input(CoreRuntime core)
    {
        _core = core;
    }

    /// <summary>
    /// Coreを保持する。
    /// </summary>
    private readonly CoreRuntime _core;
}

/// <summary>
/// Gameplay側から指定できるWin32 Virtual-Key Codeを列挙する。
/// </summary>
public static class KeyCode
{
    /// <summary>
    /// Wを保持する。
    /// </summary>
    public const int W = 0x57;
    /// <summary>
    /// Aを保持する。
    /// </summary>
    public const int A = 0x41;
    /// <summary>
    /// Sを保持する。
    /// </summary>
    public const int S = 0x53;
    /// <summary>
    /// Dを保持する。
    /// </summary>
    public const int D = 0x44;
    /// <summary>
    /// Qを保持する。
    /// </summary>
    public const int Q = 0x51;
    /// <summary>
    /// Eを保持する。
    /// </summary>
    public const int E = 0x45;
    /// <summary>
    /// Escapeを保持する。
    /// </summary>
    public const int Escape = 0x1B;
}
