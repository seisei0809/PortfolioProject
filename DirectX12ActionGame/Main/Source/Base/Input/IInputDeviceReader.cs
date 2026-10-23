using System.Numerics;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Input Controlが現在のDevice状態を読むために必要な機能だけを公開する。
/// </summary>
internal interface IInputDeviceReader {

    /// <summary>
    /// このFrameのMouse移動量を取得する。
    /// </summary>
    /// <returns>Mouse移動量を返す。</returns>
    Vector2 GetMouseDelta();
    /// <summary>
    /// Virtual-Key Codeが押されているかを確認する。
    /// </summary>
    /// <param name = "virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>押されている場合はtrueを返す。</returns>
    bool IsKeyDown(int virtualKey);
    /// <summary>
    /// Virtual-Key CodeがこのFrameで押されたかを確認する。
    /// </summary>
    /// <param name = "virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>このFrameで押された場合はtrueを返す。</returns>
    bool IsKeyPressed(int virtualKey);
    /// <summary>
    /// Virtual-Key CodeがこのFrameで離されたかを確認する。
    /// </summary>
    /// <param name = "virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>このFrameで離された場合はtrueを返す。</returns>
    bool IsKeyReleased(int virtualKey);
    /// <summary>
    /// 指定Gamepad Slotの現在状態を取得する。
    /// </summary>
    /// <param name = "gamepadIndex">0始まりのGamepad Slot</param>
    /// <returns>Gamepadの現在状態を返す。</returns>
    GamepadState GetGamepadState(int gamepadIndex);

}
