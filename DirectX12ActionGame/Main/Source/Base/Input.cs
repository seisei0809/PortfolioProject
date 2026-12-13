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
/// <param name="Connected">Gamepadが接続されている場合はtrue</param>
/// <param name="Buttons">現在押されているButton</param>
/// <param name="PressedButtons">このFrameで押されたButton</param>
/// <param name="ReleasedButtons">このFrameで離されたButton</param>
/// <param name="LeftStick">Left Stick値</param>
/// <param name="RightStick">Right Stick値</param>
/// <param name="LeftTrigger">Left Trigger値</param>
/// <param name="RightTrigger">Right Trigger値</param>
public readonly record struct GamepadState(bool Connected, GamepadButton Buttons, GamepadButton PressedButtons,
    GamepadButton ReleasedButtons, Vector2 LeftStick, Vector2 RightStick, float LeftTrigger, float RightTrigger);
/// <summary>
/// Coreが収集したDevice入力とJSON Action MapをGameplay Component向けに公開する。
/// </summary>
public sealed class Input : IInputDeviceReader {

    /// <summary>
    /// Keyboard・Mouse・Gamepadの状態を読むCoreRuntimeを保持する。
    /// </summary>
    private readonly CoreRuntime _core;
    /// <summary>
    /// 名前で検索できるAction Mapを保持する。
    /// </summary>
    private readonly Dictionary<string, InputActionMap> _actionMaps;
    /// <summary>
    /// 切断中も維持する選択機器の識別子を保持する。
    /// </summary>
    private string _selectedIdentity = string.Empty;
    /// <summary>
    /// 切断中に案内がKeyboardへ変わらないよう、最後に取得した機種情報を保持する。
    /// </summary>
    private GamepadDeviceInfo? _selectedInfo;
    /// <summary>
    /// メニューなど、使用端末の選択に関係なく全機器から読むMap用の読取元を保持する。
    /// </summary>
    private readonly AllGamepadsReader _allGamepads;

    /// <summary>
    /// Mouse Deltaを取得する。
    /// </summary>
    public Vector2 MouseDelta => UsesGamepad ? Vector2.Zero : _core.GetMouseDelta();
    /// <summary>
    /// Client領域の左上を基準にしたマウス位置を取得する。
    /// </summary>
    public Vector2 MousePosition => _core.GetMousePosition();
    /// <summary>
    /// 読み込み済みAction Map一覧を取得する。
    /// </summary>
    public IReadOnlyCollection<InputActionMap> ActionMaps => _actionMaps.Values;
    /// <summary>
    /// 選択したGamepadが接続中かを取得する。切断中は識別子を残してKeyboard/Mouseへ戻る。
    /// </summary>
    public bool UsesGamepad => _selectedIdentity.Length > 0 && _core.SelectedGamepadIndex >= 0;
    /// <summary>
    /// 選択中の機器の識別子を取得する。空ならKeyboard/Mouse。
    /// </summary>
    public string SelectedDeviceIdentity => _selectedIdentity;
    /// <summary>
    /// 選択した機器の機種を取得する。切断中は最後の機種を返す。
    /// </summary>
    public GamepadDeviceInfo? SelectedGamepad {

        get {

            GamepadDeviceInfo? connected = ConnectedGamepads.FirstOrDefault(item => item.Identity == _selectedIdentity);
            if (connected is not null) {

                _selectedInfo = connected;
                return connected;

            }
            return _selectedInfo is null ? null : _selectedInfo with { Connected = false };

        }

    }
    /// <summary>
    /// 現在接続しているGamepadだけを新しい一覧として取得する。
    /// </summary>
    public IReadOnlyList<GamepadDeviceInfo> ConnectedGamepads => Enumerable.Range(0,
        4).Select(_core.GetGamepadInfo).Where(item => item.Connected).ToArray();
    /// <summary>
    /// 使用する機器を選び、戦闘とカメラのBindingをその機器に限定する。メニューはKeyboardでも復帰できる。
    /// </summary>
    /// <param name="identity">機器識別子。空ならKeyboard/Mouse</param>
    public void SelectDevice(string identity) {

        ArgumentValidation.NotNull(identity);
        _core.SelectGamepad(identity);
        if (_selectedIdentity != identity) {

            _selectedInfo = null;

        }
        _selectedIdentity = identity;
        _selectedInfo = ConnectedGamepads.FirstOrDefault(item => item.Identity == identity) ?? _selectedInfo;
        RefreshSelectedDevice();

    }
    /// <summary>
    /// 接続状態に応じてBindingの機器を更新する。別のPadへ選択を移さない。
    /// </summary>
    internal void RefreshSelectedDevice() {

        InputDevices devices = UsesGamepad ? InputDevices.Gamepad : InputDevices.Keyboard | InputDevices.Mouse;
        foreach (InputActionMap map in _actionMaps.Values.Where(map => map.FollowsSelectedDevice)) {

            map.AllowedDevices = devices;

        }

    }
    /// <summary>
    /// ゲーム入力枠0に割り当てた選択機器の状態を取得する。
    /// </summary>
    /// <param name="gamepadIndex">0始まりのGamepad Slot</param>
    /// <returns>Gamepadの現在状態を返す。</returns>
    public GamepadState GetGamepadState(int gamepadIndex) {

        // ゲームの入力枠0は、選択した機器へだけ接続する。物理SlotはCore側の列挙APIで扱う。
        int physicalSlot = gamepadIndex == 0 ? _core.SelectedGamepadIndex : -1;
        if (physicalSlot < 0) {

            return default;

        }
        NativeGamepadState state = _core.GetGamepadState(physicalSlot);
        return new GamepadState(state.Connected, (GamepadButton)state.Buttons, (GamepadButton)state.PressedButtons,
            (GamepadButton)state.ReleasedButtons, state.LeftStick, state.RightStick, state.LeftTrigger, state.RightTrigger);

    }
    /// <summary>
    /// 選択中のGamepadだけを指定の強さで振動させる。強さ0で止まる。
    /// </summary>
    /// <param name="lowFrequency">低周波モーターの強さ（0から1）</param>
    /// <param name="highFrequency">高周波モーターの強さ（0から1）</param>
    /// <param name="seconds">振動の持続時間（秒、0より大きい有限値）</param>
    public void SetGamepadRumble(float lowFrequency, float highFrequency, float seconds) {

        ValidateRumbleIntensity(lowFrequency, nameof(lowFrequency));
        ValidateRumbleIntensity(highFrequency, nameof(highFrequency));
        if (!float.IsFinite(seconds) || seconds <= 0.0f) {

            throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "振動の継続時間には0より大きい有限値を指定してください。");

        }

        // 持続時間をミリ秒へ丸め、Native側のUInt32に収まる範囲に抑える。
        double milliseconds = Math.Round(Math.Min(seconds * 1000.0, uint.MaxValue));
        _core.SetGamepadRumble(lowFrequency, highFrequency, (uint)milliseconds);

    }
    /// <summary>
    /// 名前からAction Mapを取得する。
    /// </summary>
    /// <param name="name">Action Map名</param>
    /// <returns>一致したAction Mapを返す。</returns>
    public InputActionMap GetActionMap(string name) {

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return _actionMaps.TryGetValue(name,
            out InputActionMap? actionMap) ? actionMap : throw new KeyNotFoundException($"入力アクションマップが見つかりません: {name}");

    }
    /// <summary>
    /// Inputを初期化し、Action Map定義を解析する。
    /// </summary>
    /// <param name="core">Coreの実行基盤</param>
    /// <param name="actionMapJson">Action Map定義JSON</param>
    internal Input(CoreRuntime core, string actionMapJson) {

        _core = core ?? throw new ArgumentNullException(nameof(core), "参照にはnullを指定できません。");
        _allGamepads = new AllGamepadsReader(this);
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
    /// <param name="virtualKey">Win32の仮想キーコード</param>
    /// <returns>押されている場合はtrueを返す。</returns>
    bool IInputDeviceReader.IsKeyDown(int virtualKey) => _core.IsKeyDown(virtualKey);
    /// <summary>
    /// Virtual-Key CodeがこのFrameで押されたかを確認する。
    /// </summary>
    /// <param name="virtualKey">Win32の仮想キーコード</param>
    /// <returns>このFrameで押された場合はtrueを返す。</returns>
    bool IInputDeviceReader.IsKeyPressed(int virtualKey) => _core.IsKeyPressed(virtualKey);
    /// <summary>
    /// Virtual-Key CodeがこのFrameで離されたかを確認する。
    /// </summary>
    /// <param name="virtualKey">Win32の仮想キーコード</param>
    /// <returns>このFrameで離された場合はtrueを返す。</returns>
    bool IInputDeviceReader.IsKeyReleased(int virtualKey) => _core.IsKeyReleased(virtualKey);
    /// <summary>
    /// ゲーム入力枠0に割り当てた選択機器の状態を取得する。
    /// </summary>
    /// <param name="gamepadIndex">0始まりのGamepad Slot</param>
    /// <returns>Gamepadの現在状態を返す。</returns>
    GamepadState IInputDeviceReader.GetGamepadState(int gamepadIndex) => GetGamepadState(gamepadIndex);
    /// <summary>
    /// 振動の強さが0から1までの有限値か検証する。
    /// </summary>
    /// <param name="value">検証する強さ</param>
    /// <param name="paramName">引数名</param>
    private static void ValidateRumbleIntensity(float value, string paramName) {

        if (!float.IsFinite(value) || value < 0.0f || value > 1.0f) {

            throw new ArgumentOutOfRangeException(paramName, value, "振動の強さには0から1の有限値を指定してください。");

        }

    }
    /// <summary>
    /// JSONからAction Map一覧を読み込む。
    /// </summary>
    /// <param name="json">Action Map定義JSON</param>
    /// <returns>名前で検索できるAction Map一覧を返す。</returns>
    private Dictionary<string, InputActionMap> LoadActionMaps(string json) {

        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        InputActionAssetDefinition asset = DataSerializer.Deserialize<InputActionAssetDefinition>(json);
        SettingsValidation.NotNull(asset.ActionMaps, "actionMaps", "アクションマップを少なくとも一つ指定してください。");
        SettingsValidation.Require(asset.ActionMaps.Count > 0, "actionMaps", "アクションマップを少なくとも一つ指定してください。");

        Dictionary<string, InputActionMap> actionMaps = new(StringComparer.OrdinalIgnoreCase);
        foreach (InputActionMapDefinition definition in asset.ActionMaps) {

            // 使用端末に従うMap（戦闘・カメラ）は選択機器だけ、メニューなどは接続中の全Gamepadとキーボードから読む。
            IInputDeviceReader reader = definition.FollowsSelectedDevice ? this : _allGamepads;
            InputActionMap actionMap = new(reader, definition);
            if (!actionMaps.TryAdd(actionMap.Name, actionMap)) {

                throw new InvalidDataException($"入力アクションマップの名前が重複しています: {actionMap.Name}");

            }

        }

        return actionMaps;

    }
    /// <summary>
    /// 接続中の全Gamepadのボタンを合わせ、スティックとトリガーは一番大きく倒したものを返す。
    /// </summary>
    /// <returns>全Gamepadをまとめた状態を返す。</returns>
    private GamepadState ReadAllGamepads() {

        bool connected = false;
        GamepadButton buttons = GamepadButton.None, pressed = GamepadButton.None, released = GamepadButton.None;
        Vector2 left = Vector2.Zero, right = Vector2.Zero;
        float leftTrigger = 0.0f, rightTrigger = 0.0f;
        for (int slot = 0; slot < 4; slot++) {

            NativeGamepadState state = _core.GetGamepadState(slot);
            if (!state.Connected) {

                continue;

            }
            connected = true;
            buttons |= (GamepadButton)state.Buttons;
            pressed |= (GamepadButton)state.PressedButtons;
            released |= (GamepadButton)state.ReleasedButtons;
            left = state.LeftStick.LengthSquared() > left.LengthSquared() ? state.LeftStick : left;
            right = state.RightStick.LengthSquared() > right.LengthSquared() ? state.RightStick : right;
            leftTrigger = MathF.Max(leftTrigger, state.LeftTrigger);
            rightTrigger = MathF.Max(rightTrigger, state.RightTrigger);

        }
        return new GamepadState(connected, buttons, pressed, released, left, right, leftTrigger, rightTrigger);

    }

    /// <summary>
    /// キーボードとマウスはそのまま、Gamepadは接続中の全台から読む読取元。
    /// </summary>
    /// <param name="input">元の入力</param>
    private sealed class AllGamepadsReader(Input input) : IInputDeviceReader {

        /// <summary>
        /// Mouse移動量を取得する。
        /// </summary>
        /// <returns>Mouse移動量を返す。</returns>
        public Vector2 GetMouseDelta() => input._core.GetMouseDelta();
        /// <summary>
        /// キーが押されているかを返す。
        /// </summary>
        /// <param name="virtualKey">Win32の仮想キーコード</param>
        /// <returns>押されていればtrue</returns>
        public bool IsKeyDown(int virtualKey) => input._core.IsKeyDown(virtualKey);
        /// <summary>
        /// キーがこのFrameで押されたかを返す。
        /// </summary>
        /// <param name="virtualKey">Win32の仮想キーコード</param>
        /// <returns>押されたらtrue</returns>
        public bool IsKeyPressed(int virtualKey) => input._core.IsKeyPressed(virtualKey);
        /// <summary>
        /// キーがこのFrameで離されたかを返す。
        /// </summary>
        /// <param name="virtualKey">Win32の仮想キーコード</param>
        /// <returns>離されたらtrue</returns>
        public bool IsKeyReleased(int virtualKey) => input._core.IsKeyReleased(virtualKey);
        /// <summary>
        /// 入力枠0には接続中の全Gamepadをまとめた状態を返す。
        /// </summary>
        /// <param name="gamepadIndex">0始まりのGamepad Slot</param>
        /// <returns>まとめた状態を返す。</returns>
        public GamepadState GetGamepadState(int gamepadIndex) => gamepadIndex == 0 ? input.ReadAllGamepads() : default;

    }

}

/// <summary>
/// Gameplay側から指定できるWin32の仮想キーコードを列挙する。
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
    /// F4 KeyのVirtual-Key Codeを保持する。
    /// </summary>
    public const int F4 = 0x73;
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
    /// 使用端末の選択に合わせて、Bindingの機器を限定するかを取得または設定する。
    /// </summary>
    public bool FollowsSelectedDevice { get; set; }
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
    /// 値の種類（ボタン・1軸・2軸）を取得または設定する。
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
