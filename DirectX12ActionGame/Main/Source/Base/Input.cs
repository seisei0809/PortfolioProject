using Seisei3DActionGame.Gameplay;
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
public sealed class Input : IInputDeviceReader {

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
    /// 指定Gamepad Slotの現在状態を取得する。
    /// </summary>
    /// <param name = "gamepadIndex">0始まりのGamepad Slot</param>
    /// <returns>Gamepadの現在状態を返す。</returns>
    public GamepadState GetGamepadState(int gamepadIndex) {

        NativeGamepadState state = _core.GetGamepadState(gamepadIndex);
        return new GamepadState(state.Connected, (GamepadButton)state.Buttons, (GamepadButton)state.PressedButtons, (GamepadButton)state.ReleasedButtons, state.LeftStick, state.RightStick, state.LeftTrigger, state.RightTrigger);

    }
    /// <summary>
    /// 接続中の全Gamepadを指定の強さで振動させる。強さ0で止まる。
    /// </summary>
    /// <param name = "lowFrequency">低周波モーターの強さ（0から1）</param>
    /// <param name = "highFrequency">高周波モーターの強さ（0から1）</param>
    /// <param name = "seconds">振動の持続時間（秒、0より大きい有限値）</param>
    public void SetGamepadRumble(float lowFrequency, float highFrequency, float seconds) {

        ValidateRumbleIntensity(lowFrequency, nameof(lowFrequency));
        ValidateRumbleIntensity(highFrequency, nameof(highFrequency));
        if (!float.IsFinite(seconds) || seconds <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Rumble duration must be a finite number greater than 0.");

        }

        // 持続時間をミリ秒へ丸め、Native側のUInt32に収まる範囲に抑える。
        double milliseconds = Math.Round(Math.Min(seconds * 1000.0, uint.MaxValue));
        _core.SetGamepadRumble(lowFrequency, highFrequency, (uint)milliseconds);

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
    /// Inputを初期化し、Action Map定義を解析する。
    /// </summary>
    /// <param name = "core">Native Core Runtime</param>
    /// <param name = "actionMapJson">Action Map定義JSON</param>
    internal Input(CoreRuntime core, string actionMapJson) {

        _core = core ?? throw new ArgumentNullException(nameof(core));
        _actionMaps = LoadActionMaps(actionMapJson);

    }
    /// <summary>
    /// Mouse Deltaを取得する。
    /// </summary>
    /// <returns>Mouse移動量を返す。</returns>
    Vector2 IInputDeviceReader.GetMouseDelta() => MouseDelta;
    /// <summary>
    /// Virtual-Key Codeが押されているかを確認する。
    /// </summary>
    /// <param name = "virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>押されている場合はtrueを返す。</returns>
    bool IInputDeviceReader.IsKeyDown(int virtualKey) => _core.IsKeyDown(virtualKey);
    /// <summary>
    /// Virtual-Key CodeがこのFrameで押されたかを確認する。
    /// </summary>
    /// <param name = "virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>このFrameで押された場合はtrueを返す。</returns>
    bool IInputDeviceReader.IsKeyPressed(int virtualKey) => _core.IsKeyPressed(virtualKey);
    /// <summary>
    /// Virtual-Key CodeがこのFrameで離されたかを確認する。
    /// </summary>
    /// <param name = "virtualKey">Win32 Virtual-Key Code</param>
    /// <returns>このFrameで離された場合はtrueを返す。</returns>
    bool IInputDeviceReader.IsKeyReleased(int virtualKey) => _core.IsKeyReleased(virtualKey);
    /// <summary>
    /// 指定Gamepad Slotの現在状態を取得する。
    /// </summary>
    /// <param name = "gamepadIndex">0始まりのGamepad Slot</param>
    /// <returns>Gamepadの現在状態を返す。</returns>
    GamepadState IInputDeviceReader.GetGamepadState(int gamepadIndex) => GetGamepadState(gamepadIndex);
    /// <summary>
    /// 振動の強さが0から1までの有限値か検証する。
    /// </summary>
    /// <param name = "value">検証する強さ</param>
    /// <param name = "paramName">引数名</param>
    private static void ValidateRumbleIntensity(float value, string paramName) {

        if (!float.IsFinite(value) || value < 0.0f || value > 1.0f) {

            throw new ArgumentOutOfRangeException(paramName, value, "Rumble intensity must be a finite number from 0 to 1.");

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
        SettingsValidation.NotNull(asset.ActionMaps, "actionMaps", "at least one action map required");
        SettingsValidation.Require(asset.ActionMaps.Count > 0, "actionMaps", "at least one action map required");

        Dictionary<string, InputActionMap> actionMaps = new(StringComparer.OrdinalIgnoreCase);
        foreach (InputActionMapDefinition definition in asset.ActionMaps) {

            InputActionMap actionMap = new(this, definition);
            if (!actionMaps.TryAdd(actionMap.Name, actionMap)) {

                throw new InvalidDataException($"Duplicate input action map: {actionMap.Name}");

            }

        }

        return actionMaps;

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
    /// <summary>
    /// F2 KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int F2 = 0x71;
    /// <summary>
    /// F3 KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int F3 = 0x72;
    /// <summary>
    /// F11 KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int F11 = 0x7A;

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
