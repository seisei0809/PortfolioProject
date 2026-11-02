using System.Numerics;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Gamepad Buttonの押下を読み取るControlを表す。
/// </summary>
internal sealed class GamepadButtonInputControl : IInputControl {

    /// <summary>
    /// 読み取るGamepad Slotを保持する。
    /// </summary>
    private readonly int _gamepadSlot;
    /// <summary>
    /// 読み取るGamepad Buttonを保持する。
    /// </summary>
    private readonly GamepadButton _button;

    /// <summary>
    /// このControlが属するDevice種別を取得する。
    /// </summary>
    public InputDevice Device => InputDevice.Gamepad;
    /// <summary>
    /// Buttonとして値を返すため、常にButtonを返す。
    /// </summary>
    public InputControlValueType ValueType => InputControlValueType.Button;

    /// <summary>
    /// Gamepad Button Controlを生成する。
    /// </summary>
    /// <param name = "gamepadSlot">0始まりのGamepad Slot</param>
    /// <param name = "button">読み取るGamepad Button</param>
    internal GamepadButtonInputControl(int gamepadSlot, GamepadButton button) {

        _gamepadSlot = gamepadSlot;
        _button = button;

    }

    /// <summary>
    /// Gamepad Buttonの押下、押下Frame、解放Frameを読み取る。
    /// </summary>
    /// <param name = "reader">Device状態の読取元</param>
    /// <returns>読み取ったControl状態を返す。</returns>
    public InputControlSample Read(IInputDeviceReader reader) {

        GamepadState state = reader.GetGamepadState(_gamepadSlot);
        bool down = (state.Buttons & _button) != 0;
        return new InputControlSample(down ? 1.0f : 0.0f, Vector2.Zero, down, (state.PressedButtons & _button) != 0,
            (state.ReleasedButtons & _button) != 0);

    }

}
