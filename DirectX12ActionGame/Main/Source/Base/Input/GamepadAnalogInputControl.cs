using System.Numerics;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Gamepadのアナログ入力（Stick・Trigger）の読み取り元を表す。
/// </summary>
internal enum GamepadAnalogSource {

    LeftStick,
    LeftStickX,
    LeftStickY,
    RightStick,
    RightStickX,
    RightStickY,
    LeftTrigger,
    RightTrigger

}

/// <summary>
/// Gamepad Stick・Triggerを、Deadzoneを適用した値として読み取るControlを表す。
/// </summary>
internal sealed class GamepadAnalogInputControl : IInputControl {

    /// <summary>
    /// 読み取るGamepad Slotを保持する。
    /// </summary>
    private readonly int _gamepadSlot;
    /// <summary>
    /// 読み取るアナログ入力の種類を保持する。
    /// </summary>
    private readonly GamepadAnalogSource _source;
    /// <summary>
    /// 読み取り時に適用するDeadzoneを保持する。
    /// </summary>
    private readonly float _deadzone;

    /// <summary>
    /// このControlが属するDevice種別を取得する。
    /// </summary>
    public InputDevice Device => InputDevice.Gamepad;
    /// <summary>
    /// Stickは2D、成分とTriggerは1Dの値を返す。
    /// </summary>
    public InputControlValueType ValueType => _source switch {

        GamepadAnalogSource.LeftStick or GamepadAnalogSource.RightStick => InputControlValueType.Axis2D,
        _ => InputControlValueType.Axis1D};

    /// <summary>
    /// Gamepadアナログ Controlを生成する。
    /// </summary>
    /// <param name = "gamepadSlot">0始まりのGamepad Slot</param>
    /// <param name = "source">読み取るアナログ入力</param>
    /// <param name = "deadzone">0以上1未満のDeadzone</param>
    internal GamepadAnalogInputControl(int gamepadSlot, GamepadAnalogSource source, float deadzone) {

        _gamepadSlot = gamepadSlot;
        _source = source;
        _deadzone = deadzone;

    }

    /// <summary>
    /// アナログ入力を読み取り、Deadzone適用後の値を返す。接続されていない場合は既定値を返す。
    /// </summary>
    /// <param name = "reader">Device状態の読取元</param>
    /// <returns>読み取ったControl状態を返す。</returns>
    public InputControlSample Read(IInputDeviceReader reader) {

        GamepadState state = reader.GetGamepadState(_gamepadSlot);
        if (!state.Connected) {

            return default;

        }

        return _source switch {

            GamepadAnalogSource.LeftStick => new InputControlSample(0.0f, ApplyRadialDeadzone(state.LeftStick,
                _deadzone), false, false, false),
            GamepadAnalogSource.LeftStickX => CreateSignedAxisSample(ApplyRadialDeadzone(state.LeftStick, _deadzone).X),
            GamepadAnalogSource.LeftStickY => CreateSignedAxisSample(ApplyRadialDeadzone(state.LeftStick, _deadzone).Y),
            GamepadAnalogSource.RightStick => new InputControlSample(0.0f, ApplyRadialDeadzone(state.RightStick,
                _deadzone), false, false, false),
            GamepadAnalogSource.RightStickX => CreateSignedAxisSample(ApplyRadialDeadzone(state.RightStick, _deadzone).X),
            GamepadAnalogSource.RightStickY => CreateSignedAxisSample(ApplyRadialDeadzone(state.RightStick, _deadzone).Y),
            GamepadAnalogSource.LeftTrigger => CreateAxisSample(state.LeftTrigger, _deadzone),
            _ => CreateAxisSample(state.RightTrigger, _deadzone)

        };

    }

    /// <summary>
    /// StickへRadial Deadzoneを適用する。Deadzone値はロード時に検証済みとする。
    /// </summary>
    /// <param name = "value">元のStick値</param>
    /// <param name = "deadzone">0以上1未満のDeadzone</param>
    /// <returns>Deadzone適用後のStick値を返す。</returns>
    private static Vector2 ApplyRadialDeadzone(Vector2 value, float deadzone) {

        float length = Math.Min(value.Length(), 1.0f);
        if (length <= deadzone || length <= float.Epsilon) {

            return Vector2.Zero;

        }

        float normalizedLength = (length - deadzone) / (1.0f - deadzone);
        return Vector2.Normalize(value) * normalizedLength;

    }
    /// <summary>
    /// 1D AxisへDeadzoneを適用してSampleを生成する。Deadzone値はロード時に検証済みとする。
    /// </summary>
    /// <param name = "value">元のAxis値</param>
    /// <param name = "deadzone">0以上1未満のDeadzone</param>
    /// <returns>Deadzone適用後のSampleを返す。</returns>
    private static InputControlSample CreateAxisSample(float value, float deadzone) {

        float normalizedValue = value <= deadzone ? 0.0f : (value - deadzone) / (1.0f - deadzone);
        return new InputControlSample(normalizedValue, Vector2.Zero, false, false, false);

    }
    /// <summary>
    /// 符号付き1D値を-1から1へ丸めてAxis Sampleを生成する。
    /// </summary>
    /// <param name = "value">符号付き1D値</param>
    /// <returns>Axis Sampleを返す。</returns>
    private static InputControlSample CreateSignedAxisSample(float value) => new(Math.Clamp(value, -1.0f, 1.0f),
        Vector2.Zero, false, false, false);

}
