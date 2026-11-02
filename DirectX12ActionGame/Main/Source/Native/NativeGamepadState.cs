using System.Numerics;

namespace Seisei3DActionGame.Native;

/// <summary>
/// Native Coreから受け取った1台分のGamepad SnapshotをManaged側で保持する。
/// </summary>
/// <param name = "Connected">Gamepadが接続されている場合はtrue</param>
/// <param name = "Buttons">現在押されているButton bit</param>
/// <param name = "PressedButtons">このFrameで押されたButton bit</param>
/// <param name = "ReleasedButtons">このFrameで離されたButton bit</param>
/// <param name = "LeftStick">Left Stick値</param>
/// <param name = "RightStick">Right Stick値</param>
/// <param name = "LeftTrigger">Left Trigger値</param>
/// <param name = "RightTrigger">Right Trigger値</param>
internal readonly record struct NativeGamepadState(bool Connected, uint Buttons, uint PressedButtons,
    uint ReleasedButtons, Vector2 LeftStick, Vector2 RightStick, float LeftTrigger, float RightTrigger);
