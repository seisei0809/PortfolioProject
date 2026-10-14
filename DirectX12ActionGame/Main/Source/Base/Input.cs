using System.Numerics;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Gamepad Buttonを物理配置ベースの名前で表す。
/// </summary>
[Flags]
public enum GamepadButton : uint {

    None = 0,
    DPadUp = 1 << 0,
    DPadDown = 1 << 1,
    DPadLeft = 1 << 2,
    DPadRight = 1 << 3,
    Menu = 1 << 4,
    View = 1 << 5,
    LeftStick = 1 << 6,
    RightStick = 1 << 7,
    LeftShoulder = 1 << 8,
    RightShoulder = 1 << 9,
    ButtonSouth = 1 << 10,
    ButtonEast = 1 << 11,
    ButtonWest = 1 << 12,
    ButtonNorth = 1 << 13

}

/// <summary>
/// Gameplay側へ公開する1台分のGamepad Snapshot。
/// </summary>
/// <param name = "Connected">Gamepadが接続されている場合はtrue</param>
/// <param name = "Buttons">現在押されているButton</param>
/// <param name = "PressedButtons">このFrameで押されたButton</param>
/// <param name = "ReleasedButtons">このFrameで離されたButton</param>
/// <param name = "LeftStick">Left Stick値</param>
/// <param name = "RightStick">Right Stick値</param>
/// <param name = "LeftTrigger">Left Trigger値</param>
/// <param name = "RightTrigger">Right Trigger値</param>
public readonly record struct GamepadState(bool Connected, GamepadButton Buttons, GamepadButton PressedButtons, GamepadButton ReleasedButtons, Vector2 LeftStick, Vector2 RightStick, float LeftTrigger, float RightTrigger);
/// <summary>
/// Coreが収集したDevice入力とJSON Action MapをGameplay Component向けに公開する。
/// </summary>
public sealed class Input {

    /// <summary>
    /// Coreを保持する。
    /// </summary>
    private readonly CoreRuntime _core;
    /// <summary>
    /// 名前で検索できるAction Mapを保持する。
    /// </summary>
    private readonly Dictionary<string, InputActionMap> _actionMaps;

    /// <summary>
    /// Mouse Deltaを取得する。
    /// </summary>
    public Vector2 MouseDelta => _core.GetMouseDelta();
    /// <summary>
    /// 読み込み済みAction Map一覧を取得する。
    /// </summary>
    public IReadOnlyCollection<InputActionMap> ActionMaps => _actionMaps.Values;

    /// <summary>
    /// Key Downかどうかを確認する。
    /// </summary>
    /// <param name = "virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsKeyDown(int virtualKey) => _core.IsKeyDown(virtualKey);
    /// <summary>
    /// Key Pressedかどうかを確認する。
    /// </summary>
    /// <param name = "virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsKeyPressed(int virtualKey) => _core.IsKeyPressed(virtualKey);
    /// <summary>
    /// Key Releasedかどうかを確認する。
    /// </summary>
    /// <param name = "virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsKeyReleased(int virtualKey) => _core.IsKeyReleased(virtualKey);
    /// <summary>
    /// 指定Gamepad Slotの現在状態を取得する。
    /// </summary>
    /// <param name = "gamepadIndex">0始まりのGamepad Slot</param>
    /// <returns>Gamepadの現在状態を返す。</returns>
    public GamepadState GetGamepadState(int gamepadIndex) {

        NativeGamepadState state = _core.GetGamepadState(gamepadIndex);
        return new GamepadState(state.Connected, (GamepadButton)state.Buttons, (GamepadButton)state.PressedButtons, (GamepadButton)state.ReleasedButtons, state.LeftStick, state.RightStick, state.LeftTrigger, state.RightTrigger);

    }
    /// <summary>
    /// 名前からAction Mapを取得する。
    /// </summary>
    /// <param name = "name">Action Map名</param>
    /// <returns>一致したAction Mapを返す。</returns>
    public InputActionMap GetActionMap(string name) {

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return _actionMaps.TryGetValue(name, out InputActionMap? actionMap) ? actionMap : throw new KeyNotFoundException($"Input Action Map was not found: {name}");

    }
    /// <summary>
    /// Action Map名とAction名からInput Actionを取得する。
    /// </summary>
    /// <param name = "actionMapName">Action Map名</param>
    /// <param name = "actionName">Action名</param>
    /// <returns>一致したInput Actionを返す。</returns>
    public InputAction GetAction(string actionMapName, string actionName) => GetActionMap(actionMapName).GetAction(actionName);

    /// <summary>
    /// Inputを初期化する。
    /// </summary>
    /// <param name = "core">Native Core Runtime</param>
    /// <param name = "actionMapJson">Action Map定義JSON</param>
    internal Input(CoreRuntime core, string actionMapJson) {

        _core = core ?? throw new ArgumentNullException(nameof(core));
        _actionMaps = LoadActionMaps(actionMapJson);

    }
    /// <summary>
    /// 1Bindingの現在値とFrame変化を読み取る。
    /// </summary>
    /// <param name = "binding">読み取るBinding定義</param>
    /// <returns>読み取ったControl状態を返す。</returns>
    internal InputControlSample ReadBinding(InputBindingDefinition binding) {

        ArgumentNullException.ThrowIfNull(binding);
        string path = binding.Path.Trim();
        if (path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase)) {

            int virtualKey = ResolveKeyboardControl(path["<Keyboard>/".Length..]);
            bool down = IsKeyDown(virtualKey);
            return new InputControlSample(down ? 1.0f : 0.0f, Vector2.Zero, down, IsKeyPressed(virtualKey), IsKeyReleased(virtualKey));

        }

        if (path.Equals("<Mouse>/delta", StringComparison.OrdinalIgnoreCase)) {

            return new InputControlSample(0.0f, MouseDelta, false, false, false);

        }

        if (path.StartsWith("<Mouse>/", StringComparison.OrdinalIgnoreCase)) {

            return ReadMouseBinding(path["<Mouse>/".Length..]);

        }

        if (path.StartsWith("<Gamepad>/", StringComparison.OrdinalIgnoreCase)) {

            return ReadGamepadBinding(path["<Gamepad>/".Length..], binding);

        }

        throw new InvalidDataException($"Unsupported input binding path: {binding.Path}");

    }
    /// <summary>
    /// Binding PathとAction Value Typeの組み合わせを起動時に検証する。
    /// </summary>
    /// <param name = "binding">検証するBinding定義</param>
    /// <param name = "actionType">Bindingを所有するAction Value Type</param>
    internal void ValidateBinding(InputBindingDefinition binding, InputActionValueType actionType) {

        ArgumentNullException.ThrowIfNull(binding);
        InputControlValueType controlType = ResolveBindingValueType(binding);
        string part = binding.Part.Trim();
        switch (actionType) {

            case InputActionValueType.Button:
                if (controlType != InputControlValueType.Button || part.Length != 0) {

                    throw new InvalidDataException($"Button action needs a button binding without a composite part: {binding.Path}");

                }

                break;
            case InputActionValueType.Axis1D:
                if (controlType == InputControlValueType.Axis2D) {

                    throw new InvalidDataException($"Axis1D action cannot read a 2D control directly: {binding.Path}");

                }

                _ = InputAction.ResolveAxisDirection(part);
                break;
            case InputActionValueType.Axis2D:
                if (part.Length == 0) {

                    if (controlType != InputControlValueType.Axis2D) {

                        throw new InvalidDataException($"Axis2D action needs a 2D control or a named composite part: {binding.Path}");

                    }

                }
                else {

                    if (controlType == InputControlValueType.Axis2D) {

                        throw new InvalidDataException($"Axis2D vector controls cannot also use a composite part: {binding.Path}");

                    }

                    _ = InputAction.ResolveVectorPart(part);

                }

                break;
            default:
                throw new InvalidDataException($"Unsupported input action type: {actionType}");

        }

    }

    /// <summary>
    /// JSONからAction Map一覧を読み込む。
    /// </summary>
    /// <param name = "json">Action Map定義JSON</param>
    /// <returns>名前で検索できるAction Map一覧を返す。</returns>
    private Dictionary<string, InputActionMap> LoadActionMaps(string json) {

        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        InputActionAssetDefinition asset = DataSerializer.Deserialize<InputActionAssetDefinition>(json);
        if (asset.ActionMaps is null || asset.ActionMaps.Count == 0) {

            throw new InvalidDataException("Input Action JSON needs at least one action map.");

        }

        Dictionary<string, InputActionMap> actionMaps = new(StringComparer.OrdinalIgnoreCase);
        foreach (InputActionMapDefinition definition in asset.ActionMaps) {

            InputActionMap actionMap = new(this, definition);
            if (!actionMaps.TryAdd(actionMap.Name, actionMap)) {

                throw new InvalidDataException($"Duplicate input action map: {actionMap.Name}");

            }

        }

        return actionMaps;

    }
    /// <summary>
    /// Gamepad Bindingを読み取る。
    /// </summary>
    /// <param name = "control">Gamepad Control名</param>
    /// <param name = "binding">Binding設定</param>
    /// <returns>読み取ったControl状態を返す。</returns>
    private InputControlSample ReadGamepadBinding(string control, InputBindingDefinition binding) {

        GamepadState state = GetGamepadState(binding.Gamepad);
        if (control.Equals("leftStick", StringComparison.OrdinalIgnoreCase)) {

            if (!state.Connected) {

                return default;

            }

            return new InputControlSample(0.0f, ApplyRadialDeadzone(state.LeftStick, binding.Deadzone), false, false, false);

        }

        if (control.Equals("leftStick/x", StringComparison.OrdinalIgnoreCase)) {

            if (!state.Connected) {

                return default;

            }

            return CreateSignedAxisSample(ApplyRadialDeadzone(state.LeftStick, binding.Deadzone).X);

        }

        if (control.Equals("leftStick/y", StringComparison.OrdinalIgnoreCase)) {

            if (!state.Connected) {

                return default;

            }

            return CreateSignedAxisSample(ApplyRadialDeadzone(state.LeftStick, binding.Deadzone).Y);

        }

        if (control.Equals("rightStick", StringComparison.OrdinalIgnoreCase)) {

            if (!state.Connected) {

                return default;

            }

            return new InputControlSample(0.0f, ApplyRadialDeadzone(state.RightStick, binding.Deadzone), false, false, false);

        }

        if (control.Equals("rightStick/x", StringComparison.OrdinalIgnoreCase)) {

            if (!state.Connected) {

                return default;

            }

            return CreateSignedAxisSample(ApplyRadialDeadzone(state.RightStick, binding.Deadzone).X);

        }

        if (control.Equals("rightStick/y", StringComparison.OrdinalIgnoreCase)) {

            if (!state.Connected) {

                return default;

            }

            return CreateSignedAxisSample(ApplyRadialDeadzone(state.RightStick, binding.Deadzone).Y);

        }

        if (control.Equals("leftTrigger", StringComparison.OrdinalIgnoreCase)) {

            if (!state.Connected) {

                return default;

            }

            return CreateAxisSample(state.LeftTrigger, binding.Deadzone);

        }

        if (control.Equals("rightTrigger", StringComparison.OrdinalIgnoreCase)) {

            if (!state.Connected) {

                return default;

            }

            return CreateAxisSample(state.RightTrigger, binding.Deadzone);

        }

        GamepadButton button = ResolveGamepadButton(control);
        return new InputControlSample((state.Buttons & button) != 0 ? 1.0f : 0.0f, Vector2.Zero, (state.Buttons & button) != 0, (state.PressedButtons & button) != 0, (state.ReleasedButtons & button) != 0);

    }
    /// <summary>
    /// Binding Pathが返す値の種類を判定し、Control名も検証する。
    /// </summary>
    /// <param name = "binding">検証するBinding定義</param>
    /// <returns>Controlが返す値の種類を返す。</returns>
    private static InputControlValueType ResolveBindingValueType(InputBindingDefinition binding) {

        string path = binding.Path.Trim();
        if (path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase)) {

            _ = ResolveKeyboardControl(path["<Keyboard>/".Length..]);
            return InputControlValueType.Button;

        }

        if (path.StartsWith("<Mouse>/", StringComparison.OrdinalIgnoreCase)) {

            string control = path["<Mouse>/".Length..];
            if (control.Equals("delta", StringComparison.OrdinalIgnoreCase)) {

                return InputControlValueType.Axis2D;

            }

            if (control.Equals("delta/x", StringComparison.OrdinalIgnoreCase) || control.Equals("delta/y", StringComparison.OrdinalIgnoreCase)) {

                return InputControlValueType.Axis1D;

            }

            _ = ResolveMouseButton(control);
            return InputControlValueType.Button;

        }

        if (path.StartsWith("<Gamepad>/", StringComparison.OrdinalIgnoreCase)) {

            string control = path["<Gamepad>/".Length..];
            if (control.Equals("leftStick", StringComparison.OrdinalIgnoreCase) || control.Equals("rightStick", StringComparison.OrdinalIgnoreCase)) {

                return InputControlValueType.Axis2D;

            }

            if (control.Equals("leftStick/x", StringComparison.OrdinalIgnoreCase) || control.Equals("leftStick/y", StringComparison.OrdinalIgnoreCase) || control.Equals("rightStick/x", StringComparison.OrdinalIgnoreCase) || control.Equals("rightStick/y", StringComparison.OrdinalIgnoreCase) || control.Equals("leftTrigger", StringComparison.OrdinalIgnoreCase) || control.Equals("rightTrigger", StringComparison.OrdinalIgnoreCase)) {

                return InputControlValueType.Axis1D;

            }

            _ = ResolveGamepadButton(control);
            return InputControlValueType.Button;

        }

        throw new InvalidDataException($"Unsupported input binding path: {binding.Path}");

    }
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
            _ => throw new InvalidDataException($"Unsupported keyboard control: {control}")};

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
        _ => throw new InvalidDataException($"Unsupported gamepad control: {control}")};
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
        _ => throw new InvalidDataException($"Unsupported mouse control: {control}")};
    /// <summary>
    /// Mouse Bindingを読み取る。
    /// </summary>
    /// <param name = "control">Mouse Control名</param>
    /// <returns>読み取ったControl状態を返す。</returns>
    private InputControlSample ReadMouseBinding(string control) {

        if (control.Equals("delta/x", StringComparison.OrdinalIgnoreCase)) {

            return new InputControlSample(MouseDelta.X, Vector2.Zero, false, false, false);

        }

        if (control.Equals("delta/y", StringComparison.OrdinalIgnoreCase)) {

            return new InputControlSample(MouseDelta.Y, Vector2.Zero, false, false, false);

        }

        int virtualKey = ResolveMouseButton(control);
        bool down = IsKeyDown(virtualKey);
        return new InputControlSample(down ? 1.0f : 0.0f, Vector2.Zero, down, IsKeyPressed(virtualKey), IsKeyReleased(virtualKey));

    }
    /// <summary>
    /// StickへRadial Deadzoneを適用する。
    /// </summary>
    /// <param name = "value">元のStick値</param>
    /// <param name = "deadzone">0から1未満のDeadzone</param>
    /// <returns>Deadzone適用後のStick値を返す。</returns>
    private static Vector2 ApplyRadialDeadzone(Vector2 value, float deadzone) {

        ValidateDeadzone(deadzone);
        float length = Math.Min(value.Length(), 1.0f);
        if (length <= deadzone || length <= float.Epsilon) {

            return Vector2.Zero;

        }

        float normalizedLength = (length - deadzone) / (1.0f - deadzone);
        return Vector2.Normalize(value) * normalizedLength;

    }
    /// <summary>
    /// 1D AxisへDeadzoneを適用してSampleを生成する。
    /// </summary>
    /// <param name = "value">元のAxis値</param>
    /// <param name = "deadzone">0から1未満のDeadzone</param>
    /// <returns>Deadzone適用後のSampleを返す。</returns>
    private static InputControlSample CreateAxisSample(float value, float deadzone) {

        ValidateDeadzone(deadzone);
        float normalizedValue = value <= deadzone ? 0.0f : (value - deadzone) / (1.0f - deadzone);
        return new InputControlSample(normalizedValue, Vector2.Zero, false, false, false);

    }
    /// <summary>
    /// 符号付き1D値からAxis Sampleを生成する。
    /// </summary>
    /// <param name = "value">符号付き1D値</param>
    /// <returns>Axis Sampleを返す。</returns>
    private static InputControlSample CreateSignedAxisSample(float value) => new(Math.Clamp(value, -1.0f, 1.0f), Vector2.Zero, false, false, false);
    /// <summary>
    /// Deadzone設定を検証する。
    /// </summary>
    /// <param name = "deadzone">検証するDeadzone</param>
    private static void ValidateDeadzone(float deadzone) {

        if (!float.IsFinite(deadzone) || deadzone < 0.0f || deadzone >= 1.0f) {

            throw new InvalidDataException("Input binding deadzone must be between 0 and 1.");

        }

    }

}

/// <summary>
/// Gameplay側から指定できるWin32 Virtual-Key Codeを列挙する。
/// </summary>
public static class KeyCode {

    /// <summary>
    /// Mouse Left ButtonのVirtual-Key Codeを保持する。
    /// </summary>
    public const int MouseLeft = 0x01;
    /// <summary>
    /// Mouse Right ButtonのVirtual-Key Codeを保持する。
    /// </summary>
    public const int MouseRight = 0x02;
    /// <summary>
    /// Mouse Middle ButtonのVirtual-Key Codeを保持する。
    /// </summary>
    public const int MouseMiddle = 0x04;
    /// <summary>
    /// Mouse X Button 1のVirtual-Key Codeを保持する。
    /// </summary>
    public const int MouseX1 = 0x05;
    /// <summary>
    /// Mouse X Button 2のVirtual-Key Codeを保持する。
    /// </summary>
    public const int MouseX2 = 0x06;
    /// <summary>
    /// W KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int W = 0x57;
    /// <summary>
    /// A KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int A = 0x41;
    /// <summary>
    /// S KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int S = 0x53;
    /// <summary>
    /// D KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int D = 0x44;
    /// <summary>
    /// Q KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int Q = 0x51;
    /// <summary>
    /// E KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int E = 0x45;
    /// <summary>
    /// Escape KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int Escape = 0x1B;
    /// <summary>
    /// Space KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int Space = 0x20;
    /// <summary>
    /// Enter KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int Enter = 0x0D;
    /// <summary>
    /// Tab KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int Tab = 0x09;
    /// <summary>
    /// Left Arrow KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int LeftArrow = 0x25;
    /// <summary>
    /// Up Arrow KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int UpArrow = 0x26;
    /// <summary>
    /// Right Arrow KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int RightArrow = 0x27;
    /// <summary>
    /// Down Arrow KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int DownArrow = 0x28;
    /// <summary>
    /// Left Shift KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int LeftShift = 0xA0;
    /// <summary>
    /// Right Shift KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int RightShift = 0xA1;

}

/// <summary>
/// 1つのDevice Controlから読み取った値とButton変化をまとめる。
/// </summary>
/// <param name = "Scalar">1D値</param>
/// <param name = "Vector">2D値</param>
/// <param name = "Down">現在押下中の場合はtrue</param>
/// <param name = "Pressed">このFrameで押された場合はtrue</param>
/// <param name = "Released">このFrameで離された場合はtrue</param>
internal readonly record struct InputControlSample(float Scalar, Vector2 Vector, bool Down, bool Pressed, bool Released);
/// <summary>
/// 1つのBinding Pathが返す値の種類を表す。
/// </summary>
internal enum InputControlValueType {

    Button,
    Axis1D,
    Axis2D

}

/// <summary>
/// Input Action Asset JSON全体のDeserialize先。
/// </summary>
internal sealed class InputActionAssetDefinition {

    /// <summary>
    /// Action Map一覧を取得または設定する。
    /// </summary>
    public List<InputActionMapDefinition> ActionMaps { get; set; } = [];

}

/// <summary>
/// 1つのAction Map JSON定義。
/// </summary>
internal sealed class InputActionMapDefinition {

    /// <summary>
    /// Action Map名を取得または設定する。
    /// </summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>
    /// 起動時に有効化するかを取得または設定する。
    /// </summary>
    public bool Enabled { get; set; } = true;
    /// <summary>
    /// Action一覧を取得または設定する。
    /// </summary>
    public List<InputActionDefinition> Actions { get; set; } = [];

}

/// <summary>
/// 1つのAction JSON定義。
/// </summary>
internal sealed class InputActionDefinition {

    /// <summary>
    /// Action名を取得または設定する。
    /// </summary>
    public string Name { get; set; } = string.Empty;
    /// <summary>
    /// Action Value Typeを取得または設定する。
    /// </summary>
    public InputActionValueType Type { get; set; }
    /// <summary>
    /// Axis2D値を単位円内へ正規化するかを取得または設定する。
    /// </summary>
    public bool Normalize { get; set; }
    /// <summary>
    /// Binding一覧を取得または設定する。
    /// </summary>
    public List<InputBindingDefinition> Bindings { get; set; } = [];

}

/// <summary>
/// 1つのInput Binding JSON定義。
/// </summary>
internal sealed class InputBindingDefinition {

    /// <summary>
    /// Device / Control Pathを取得または設定する。
    /// </summary>
    public string Path { get; set; } = string.Empty;
    /// <summary>
    /// Composite内での役割を取得または設定する。
    /// </summary>
    public string Part { get; set; } = string.Empty;
    /// <summary>
    /// Binding値へ掛ける倍率を取得または設定する。
    /// </summary>
    public float Scale { get; set; } = 1.0f;
    /// <summary>
    /// Analog Controlへ適用するDeadzoneを取得または設定する。
    /// </summary>
    public float Deadzone { get; set; }
    /// <summary>
    /// 使用するGamepad Slotを取得または設定する。
    /// </summary>
    public int Gamepad { get; set; }

}
