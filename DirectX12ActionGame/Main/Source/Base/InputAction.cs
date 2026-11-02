using System.Numerics;
using System.Runtime.CompilerServices;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Input Actionが返す値の形を定義する。
/// </summary>
public enum InputActionValueType {

    Button,
    Axis1D,
    Axis2D

}

/// <summary>
/// Bindingの読取りを絞り込む入力Deviceを表す。UIの表示Deviceとは独立する。
/// </summary>
public enum InputDevice {

    /// <summary>
    /// キーボードのBindingだけを読む。
    /// </summary>
    Keyboard,
    /// <summary>
    /// マウスのBindingだけを読む。
    /// </summary>
    Mouse,
    /// <summary>
    /// ゲームパッドのBindingだけを読む。
    /// </summary>
    Gamepad

}

/// <summary>
/// Bindingを許可する機器の組合せを表す。
/// </summary>
[Flags]
public enum InputDevices {

    None = 0,
    Keyboard = 1,
    Mouse = 2,
    Gamepad = 4,
    All = Keyboard | Mouse | Gamepad

}

/// <summary>
/// 関連するInput Actionを名前付きの有効化単位としてまとめる。
/// </summary>
public sealed class InputActionMap {

    /// <summary>
    /// Device入力の読取元を保持する。
    /// </summary>
    private readonly IInputDeviceReader _reader;
    /// <summary>
    /// 名前で検索できるAction一覧を保持する。
    /// </summary>
    private readonly Dictionary<string, InputAction> _actions;
    /// <summary>
    /// 所有者ごとの許可Action名を保持する。空集合はこのMap全体の禁止を表す。
    /// </summary>
    private readonly Dictionary<object, HashSet<string>> restrictions = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Action Map名を取得する。
    /// </summary>
    public string Name { get; }
    /// <summary>
    /// Action Mapが入力を返す状態かを取得する。
    /// </summary>
    public bool Enabled { get; private set; }
    /// <summary>
    /// Action一覧を取得する。
    /// </summary>
    public IReadOnlyCollection<InputAction> Actions => _actions.Values;
    /// <summary>
    /// 読み取りを許可する機器の組合せを取得または設定する。
    /// </summary>
    public InputDevices AllowedDevices { get; set; } = InputDevices.All;
    /// <summary>
    /// 選択した操作端末だけへBindingを限定するMapかを取得する。
    /// </summary>
    public bool FollowsSelectedDevice { get; }
    /// <summary>
    /// 指定機器のBindingが許可されているかを返す。
    /// </summary>
    /// <param name="device">Bindingの機器</param>
    /// <returns>許可されていればtrue</returns>
    internal bool AllowsDevice(InputDevice device) => (AllowedDevices & (InputDevices)(1 << (int)device)) != 0;

    /// <summary>
    /// この所有者が許可するActionを設定する。nullならこの所有者の制限を解除する。
    /// </summary>
    /// <param name="owner">制限を解除する責任を持つ所有者</param>
    /// <param name="allowedActions">許可するAction名。空なら全禁止、nullなら制限解除</param>
    public void Restrict(object owner, IEnumerable<string>? allowedActions) {

        ArgumentValidation.NotNull(owner);
        if (allowedActions is null) {

            restrictions.Remove(owner);
            return;

        }
        HashSet<string> allowed = new(allowedActions, StringComparer.OrdinalIgnoreCase);
        if (allowed.Any(name => !_actions.ContainsKey(name))) {

            throw new ArgumentException("入力制限に未登録のアクションが含まれています。", nameof(allowedActions));

        }
        restrictions[owner] = allowed;

    }
    /// <summary>
    /// Mapの基本状態と全所有者の制限を合わせて、Actionを受け付けるか調べる。
    /// </summary>
    /// <param name="name">Action名</param>
    /// <returns>すべての制限で許可されていればtrue</returns>
    internal bool AllowsAction(string name) {

        if (!Enabled) {

            return false;

        }
        foreach (HashSet<string> allowed in restrictions.Values) {

            if (!allowed.Contains(name)) {

                return false;

            }

        }
        return true;

    }
    /// <summary>
    /// Action Mapを有効化する。
    /// </summary>
    public void Enable() => Enabled = true;
    /// <summary>
    /// Action Mapを無効化する。
    /// </summary>
    public void Disable() => Enabled = false;
    /// <summary>
    /// 名前からActionを取得する。
    /// </summary>
    /// <param name = "name">Action名</param>
    /// <returns>一致したActionを返す。</returns>
    public InputAction GetAction(string name) {

        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        return _actions.TryGetValue(name,
            out InputAction? action) ? action : throw new KeyNotFoundException($"入力アクションマップ{Name}にアクションが見つかりません: {name}");

    }

    /// <summary>
    /// JSON定義からAction Mapを生成する。
    /// </summary>
    /// <param name = "reader">Device入力の読取元</param>
    /// <param name = "definition">Action Map定義</param>
    internal InputActionMap(IInputDeviceReader reader, InputActionMapDefinition definition) {

        _reader = reader ?? throw new ArgumentNullException(nameof(reader), "参照にはnullを指定できません。");
        ArgumentValidation.NotNull(definition);
        SettingsValidation.Text(definition.Name, "actionMap.name");
        SettingsValidation.NotNull(definition.Actions, "actionMap.actions", "アクションを少なくとも一つ指定してください。");
        SettingsValidation.Require(definition.Actions.Count > 0, "actionMap.actions", "アクションを少なくとも一つ指定してください。");

        Name = definition.Name;
        Enabled = definition.Enabled;
        FollowsSelectedDevice = definition.FollowsSelectedDevice;
        _actions = new Dictionary<string, InputAction>(StringComparer.OrdinalIgnoreCase);
        foreach (InputActionDefinition actionDefinition in definition.Actions) {

            InputAction action = new(this, _reader, actionDefinition);
            if (!_actions.TryAdd(action.Name, action)) {

                throw new InvalidDataException($"{Name}の入力アクション名が重複しています: {action.Name}");

            }

        }

    }

}

/// <summary>
/// 複数Device Bindingを1つの名前付きGameplay入力へ統合する。
/// </summary>
public sealed class InputAction {

    /// <summary>
    /// 所属Action Mapを保持する。
    /// </summary>
    private readonly InputActionMap _actionMap;
    /// <summary>
    /// Device入力の読取元を保持する。
    /// </summary>
    private readonly IInputDeviceReader _reader;
    /// <summary>
    /// ロード時に解析済みのBinding一覧を保持する。
    /// </summary>
    private readonly InputBinding[] _bindings;
    /// <summary>
    /// Axis2D値を単位円内へ正規化するかを保持する。
    /// </summary>
    private readonly bool _normalize;

    /// <summary>
    /// Action名を取得する。
    /// </summary>
    public string Name { get; }
    /// <summary>
    /// このActionだけを許可するかを取得または設定する。Map全体の有効化とは独立する。
    /// </summary>
    public bool Enabled { get; set; } = true;
    /// <summary>
    /// Action Value Typeを取得する。
    /// </summary>
    public InputActionValueType Type { get; }
    /// <summary>
    /// 実際の読み取りと同じBinding定義を、操作表示用に取得する。
    /// </summary>
    public IReadOnlyList<InputBindingInfo> Bindings { get; }

    /// <summary>
    /// Axis2D Actionの現在値を取得する。
    /// </summary>
    /// <returns>統合後の2D値を返す。</returns>
    public Vector2 ReadVector2() => ReadVector2ForDevice(null);
    /// <summary>
    /// 指定Deviceに割り当てたBindingだけからAxis2Dの現在値を取得する。
    /// </summary>
    /// <param name="device">読み取るDevice</param>
    /// <returns>指定Device内で統合した2D値</returns>
    public Vector2 ReadVector2(InputDevice device) => ReadVector2ForDevice(RequireDevice(device));
    /// <summary>
    /// Action Typeに対応する値を指定型で取得する。値はボックス化せず返す。
    /// </summary>
    /// <typeparam name = "T">float、Vector2、boolのいずれか</typeparam>
    /// <returns>Actionの現在値を返す。</returns>
    public T ReadValue<T>()
        where T : struct {

        if (typeof(T) == typeof(Vector2)) {

            Vector2 vector = ReadVector2();
            return Unsafe.As<Vector2, T>(ref vector);

        }

        if (typeof(T) == typeof(float)) {

            float scalar = ReadFloat();
            return Unsafe.As<float, T>(ref scalar);

        }

        if (typeof(T) == typeof(bool)) {

            bool pressed = IsPressed();
            return Unsafe.As<bool, T>(ref pressed);

        }

        throw new NotSupportedException($"InputAction.ReadValueは{typeof(T).Name}に対応していません。");

    }
    /// <summary>
    /// Axis1D Actionの現在値を取得する。
    /// </summary>
    /// <returns>統合後の1D値を返す。</returns>
    public float ReadFloat() {

        RequireType(InputActionValueType.Axis1D);
        if (!_actionMap.AllowsAction(Name) || !Enabled) {

            return 0.0f;

        }

        float value = 0.0f;
        foreach (InputBinding binding in _bindings) {

            if (!_actionMap.AllowsDevice(binding.Device)) {

                continue;

            }

            value += binding.ReadAxis1D(_reader);

        }

        return Math.Clamp(value, -1.0f, 1.0f);

    }
    /// <summary>
    /// Button Actionが現在押されているか確認する。
    /// </summary>
    /// <returns>いずれかのBindingが押されている場合はtrueを返す。</returns>
    public bool IsPressed() {

        RequireType(InputActionValueType.Button);
        return _actionMap.AllowsAction(Name) && Enabled && ReadButtonState().Current;

    }
    /// <summary>
    /// 指定Deviceに割り当てたButtonが現在押されているかを確認する。
    /// </summary>
    /// <param name="device">読み取るDevice</param>
    /// <returns>指定DeviceのBindingに押下があるか</returns>
    public bool IsPressed(InputDevice device) {

        RequireType(InputActionValueType.Button);
        InputDevice target = RequireDevice(device);
        return _actionMap.AllowsAction(Name) && Enabled && ReadButtonState(device: target).Current;

    }
    /// <summary>
    /// Button ActionがこのFrameで押されたか確認する。
    /// </summary>
    /// <returns>Action全体が未押下から押下へ変化した場合はtrueを返す。</returns>
    public bool WasPressedThisFrame() {

        return WasPressedThisFrame(includeMouse: true);

    }

    /// <summary>
    /// Capture用Clickを除外し、残るKeyboard・Gamepadの押下を判定する。
    /// </summary>
    /// <param name = "includeMouse">Mouse Bindingを判定へ含めるか</param>
    /// <returns>対象のBinding全体が未押下から押下へ変化した場合はtrue</returns>
    internal bool WasPressedThisFrame(bool includeMouse) {

        RequireType(InputActionValueType.Button);
        if (!_actionMap.AllowsAction(Name) || !Enabled) {

            return false;

        }

        (bool Current, bool Previous) state = ReadButtonState(includeMouse);
        return state.Current && !state.Previous;

    }

    /// <summary>
    /// JSON定義からActionを生成し、全Bindingを解析・検証する。
    /// </summary>
    /// <param name = "actionMap">所属Action Map</param>
    /// <param name = "reader">Device入力の読取元</param>
    /// <param name = "definition">Action定義</param>
    internal InputAction(InputActionMap actionMap, IInputDeviceReader reader, InputActionDefinition definition) {

        _actionMap = actionMap ?? throw new ArgumentNullException(nameof(actionMap), "参照にはnullを指定できません。");
        _reader = reader ?? throw new ArgumentNullException(nameof(reader), "参照にはnullを指定できません。");
        ArgumentValidation.NotNull(definition);
        SettingsValidation.Text(definition.Name, "action.name");
        SettingsValidation.NotNull(definition.Bindings, "action.bindings", "入力の割り当てを少なくとも一つ指定してください。");
        SettingsValidation.Require(definition.Bindings.Count > 0, "action.bindings", "入力の割り当てを少なくとも一つ指定してください。");
        SettingsValidation.Require(Enum.IsDefined(definition.Type), "action.type", "定義済みの値の型を指定してください。");
        SettingsValidation.Require(!(definition.Normalize && definition.Type != InputActionValueType.Axis2D),
            "action.normalize", "normalizeはAxis2Dでのみ指定できます。");

        _bindings = new InputBinding[definition.Bindings.Count];
        for (int index = 0; index < definition.Bindings.Count; ++index) {

            InputBindingDefinition bindingDefinition = definition.Bindings[index];
            SettingsValidation.Text(bindingDefinition.Path, $"{definition.Name}.bindings.path");
            SettingsValidation.Finite(bindingDefinition.Scale, $"{definition.Name}.bindings.scale");
            SettingsValidation.Number(bindingDefinition.Deadzone, $"{definition.Name}.bindings.deadzone", 0.0f, 1.0f,
                inclusiveMaximum: false);
            SettingsValidation.Require(bindingDefinition.Gamepad is >= 0 and <= 3,
                $"{definition.Name}.bindings.gamepad", "コントローラーの番号は0から3の範囲で指定してください。");

            _bindings[index] = new InputBinding(bindingDefinition, definition.Type);

        }

        Bindings = Array.AsReadOnly(_bindings.Select(binding => binding.Info).ToArray());
        Name = definition.Name;
        Type = definition.Type;
        _normalize = definition.Normalize;

    }

    /// <summary>
    /// Device条件に一致する2D Bindingを統合し、単位円内へ整える。
    /// </summary>
    /// <param name="device">読み取り対象のDevice。nullなら全Device</param>
    /// <returns>統合した移動値</returns>
    private Vector2 ReadVector2ForDevice(InputDevice? device) {

        RequireType(InputActionValueType.Axis2D);
        if (!_actionMap.AllowsAction(Name) || !Enabled) {

            return Vector2.Zero;

        }

        Vector2 value = Vector2.Zero;
        foreach (InputBinding binding in _bindings) {

            if (!_actionMap.AllowsDevice(binding.Device)) {

                continue;

            }

            if (device is not null && binding.Device != device) {

                continue;

            }

            value += binding.ReadAxis2D(_reader);

        }

        if (_normalize && value.LengthSquared() > 1.0f) {

            value = Vector2.Normalize(value);

        }

        return value;

    }
    /// <summary>
    /// Button Action全体の現在Frameと前Frameの状態を取得する。
    /// </summary>
    /// <param name = "includeMouse">Mouse Bindingを判定へ含めるか</param>
    /// <param name="device">読み取り対象のDevice。nullなら全Device</param>
    /// <returns>現在と前Frameの押下状態を返す。</returns>
    private (bool Current, bool Previous) ReadButtonState(bool includeMouse = true, InputDevice? device = null) {

        bool current = false;
        bool previous = false;
        foreach (InputBinding binding in _bindings) {

            if (!_actionMap.AllowsDevice(binding.Device)) {

                continue;

            }

            if (device is not null && binding.Device != device) {

                continue;

            }

            if (!includeMouse && binding.Device == InputDevice.Mouse) {

                continue;

            }

            InputControlSample sample = binding.ReadSample(_reader);
            current |= sample.Down;
            previous |= sample.Pressed ? false : sample.Released ? true : sample.Down;

        }

        return (current, previous);

    }
    /// <summary>
    /// Device列挙値が定義済みであることを確認する。
    /// </summary>
    /// <param name="device">確認するDevice</param>
    /// <returns>検証済みのDeviceを返す。</returns>
    private static InputDevice RequireDevice(InputDevice device) {

        if (!Enum.IsDefined(device)) {

            throw new ArgumentOutOfRangeException(nameof(device), "指定された値が許容範囲外です。");

        }

        return device;

    }
    /// <summary>
    /// ActionのValue Typeが要求と一致することを確認する。
    /// </summary>
    /// <param name = "requiredType">要求するValue Type</param>
    private void RequireType(InputActionValueType requiredType) {

        if (Type != requiredType) {

            throw new InvalidOperationException($"入力アクション'{Name}'の型は{Type}です。必要な型は{requiredType}です。");

        }

    }

}
