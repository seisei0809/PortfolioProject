namespace Seisei3DActionGame.Framework;

/// <summary>
/// JSONのBinding Pathを1つのControl部品へ変換する。Control名の対応表はこのクラスだけが持つ。
/// </summary>
internal static class InputControlParser {

    /// <summary>
    /// Keyboard Pathの接頭辞を保持する。
    /// </summary>
    private const string KeyboardPrefix = "<Keyboard>/";
    /// <summary>
    /// Mouse Pathの接頭辞を保持する。
    /// </summary>
    private const string MousePrefix = "<Mouse>/";
    /// <summary>
    /// Gamepad Pathの接頭辞を保持する。
    /// </summary>
    private const string GamepadPrefix = "<Gamepad>/";

    /// <summary>
    /// Binding Pathを解析し、対応するControl部品を生成する。
    /// </summary>
    /// <param name = "binding">解析するBinding定義</param>
    /// <returns>読み取り部品を返す。</returns>
    internal static IInputControl Parse(InputBindingDefinition binding) {

        ArgumentNullException.ThrowIfNull(binding);
        string path = binding.Path.Trim();
        if (path.StartsWith(KeyboardPrefix, StringComparison.OrdinalIgnoreCase)) {

            return new VirtualKeyInputControl(InputDevice.Keyboard, ResolveKeyboardControl(path[KeyboardPrefix.Length..]));

        }

        if (path.Equals("<Mouse>/delta", StringComparison.OrdinalIgnoreCase)) {

            return new MouseDeltaInputControl(MouseDeltaAxis.Both);

        }

        if (path.StartsWith(MousePrefix, StringComparison.OrdinalIgnoreCase)) {

            return ParseMouseControl(path[MousePrefix.Length..]);

        }

        if (path.StartsWith(GamepadPrefix, StringComparison.OrdinalIgnoreCase)) {

            return ParseGamepadControl(path[GamepadPrefix.Length..], binding.Gamepad, binding.Deadzone);

        }

        throw new InvalidDataException($"Unsupported input binding path: {binding.Path}");

    }

    /// <summary>
    /// Mouse Control名を解析する。
    /// </summary>
    /// <param name = "control">Mouse Control名（接頭辞を除く）</param>
    /// <returns>Mouse Control部品を返す。</returns>
    private static IInputControl ParseMouseControl(string control) {

        if (control.Equals("delta/x", StringComparison.OrdinalIgnoreCase)) {

            return new MouseDeltaInputControl(MouseDeltaAxis.X);

        }

        if (control.Equals("delta/y", StringComparison.OrdinalIgnoreCase)) {

            return new MouseDeltaInputControl(MouseDeltaAxis.Y);

        }

        return new VirtualKeyInputControl(InputDevice.Mouse, ResolveMouseButton(control));

    }
    /// <summary>
    /// Gamepad Control名を解析する。Stick・Triggerのアナログ入力とButtonを区別する。
    /// </summary>
    /// <param name = "control">Gamepad Control名（接頭辞を除く）</param>
    /// <param name = "gamepadSlot">0始まりのGamepad Slot</param>
    /// <param name = "deadzone">アナログ入力へ適用するDeadzone</param>
    /// <returns>Gamepad Control部品を返す。</returns>
    private static IInputControl ParseGamepadControl(string control, int gamepadSlot, float deadzone) {

        GamepadAnalogSource? analog = ResolveAnalogSource(control);
        if (analog is not null) {

            return new GamepadAnalogInputControl(gamepadSlot, analog.Value, deadzone);

        }

        return new GamepadButtonInputControl(gamepadSlot, ResolveGamepadButton(control));

    }
    /// <summary>
    /// Gamepadのアナログ入力名を解析する。Buttonの場合はnullを返す。
    /// </summary>
    /// <param name = "control">Gamepad Control名</param>
    /// <returns>アナログ入力の種類、またはnull</returns>
    private static GamepadAnalogSource? ResolveAnalogSource(string control) => control.ToLowerInvariant() switch {

        "leftstick" => GamepadAnalogSource.LeftStick,
        "leftstick/x" => GamepadAnalogSource.LeftStickX,
        "leftstick/y" => GamepadAnalogSource.LeftStickY,
        "rightstick" => GamepadAnalogSource.RightStick,
        "rightstick/x" => GamepadAnalogSource.RightStickX,
        "rightstick/y" => GamepadAnalogSource.RightStickY,
        "lefttrigger" => GamepadAnalogSource.LeftTrigger,
        "righttrigger" => GamepadAnalogSource.RightTrigger,
        _ => null};
    /// <summary>
    /// Keyboard Control名をWin32 Virtual-Key Codeへ変換する。
    /// </summary>
    /// <param name = "control">Keyboard Control名</param>
    /// <returns>Win32 Virtual-Key Codeを返す。</returns>
    private static int ResolveKeyboardControl(string control) {

        if (control.Length == 1) {

            char character = char.ToUpperInvariant(control[0]);
            if (character is >= 'A' and <= 'Z' or >= '0' and <= '9') {

                return character;

            }

        }

        return control.ToLowerInvariant() switch {

            "escape" => KeyCode.Escape,
            "space" => KeyCode.Space,
            "enter" => KeyCode.Enter,
            "tab" => KeyCode.Tab,
            "leftarrow" => KeyCode.LeftArrow,
            "rightarrow" => KeyCode.RightArrow,
            "uparrow" => KeyCode.UpArrow,
            "downarrow" => KeyCode.DownArrow,
            "leftshift" => KeyCode.LeftShift,
            "rightshift" => KeyCode.RightShift,
            "f2" => KeyCode.F2,
            "f3" => KeyCode.F3,
            "f11" => KeyCode.F11,
            _ => throw new InvalidDataException($"Unsupported keyboard control: {control}")

        };

    }
    /// <summary>
    /// Gamepad Control名をButtonへ変換する。
    /// </summary>
    /// <param name = "control">Gamepad Control名</param>
    /// <returns>対応するButtonを返す。</returns>
    private static GamepadButton ResolveGamepadButton(string control) => control.ToLowerInvariant() switch {

        "dpadup" => GamepadButton.DPadUp,
        "dpaddown" => GamepadButton.DPadDown,
        "dpadleft" => GamepadButton.DPadLeft,
        "dpadright" => GamepadButton.DPadRight,
        "menu" => GamepadButton.Menu,
        "view" => GamepadButton.View,
        "leftstickbutton" => GamepadButton.LeftStick,
        "rightstickbutton" => GamepadButton.RightStick,
        "leftshoulder" => GamepadButton.LeftShoulder,
        "rightshoulder" => GamepadButton.RightShoulder,
        "buttonsouth" => GamepadButton.ButtonSouth,
        "buttoneast" => GamepadButton.ButtonEast,
        "buttonwest" => GamepadButton.ButtonWest,
        "buttonnorth" => GamepadButton.ButtonNorth,
        _ => throw new InvalidDataException($"Unsupported gamepad control: {control}")

    };
    /// <summary>
    /// Mouse Control名をWin32 Virtual-Key Codeへ変換する。
    /// </summary>
    /// <param name = "control">Mouse Control名</param>
    /// <returns>Win32 Virtual-Key Codeを返す。</returns>
    private static int ResolveMouseButton(string control) => control.ToLowerInvariant() switch {

        "leftbutton" => KeyCode.MouseLeft,
        "rightbutton" => KeyCode.MouseRight,
        "middlebutton" => KeyCode.MouseMiddle,
        "xbutton1" => KeyCode.MouseX1,
        "xbutton2" => KeyCode.MouseX2,
        _ => throw new InvalidDataException($"Unsupported mouse control: {control}")

    };

}
