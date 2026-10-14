using System.Numerics;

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
/// 関連するInput Actionを名前付きの有効化単位としてまとめる。
/// </summary>
public sealed class InputActionMap {

    /// <summary>
    /// Action Mapを所有するInputを保持する。
    /// </summary>
    private readonly Input _input;
    /// <summary>
    /// 名前で検索できるAction一覧を保持する。
    /// </summary>
    private readonly Dictionary<string, InputAction> _actions;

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
        return _actions.TryGetValue(name, out InputAction? action) ? action : throw new KeyNotFoundException($"Input Action was not found in {Name}: {name}");

    }

    /// <summary>
    /// JSON定義からAction Mapを生成する。
    /// </summary>
    /// <param name = "input">Device入力の読取元</param>
    /// <param name = "definition">Action Map定義</param>
    internal InputActionMap(Input input, InputActionMapDefinition definition) {

        _input = input ?? throw new ArgumentNullException(nameof(input));
        ArgumentNullException.ThrowIfNull(definition);
        if (string.IsNullOrWhiteSpace(definition.Name) || definition.Actions is null || definition.Actions.Count == 0) {

            throw new InvalidDataException("Input Action Map needs a name and at least one action.");

        }

        Name = definition.Name;
        Enabled = definition.Enabled;
        _actions = new Dictionary<string, InputAction>(StringComparer.OrdinalIgnoreCase);
        foreach (InputActionDefinition actionDefinition in definition.Actions) {

            InputAction action = new(this, _input, actionDefinition);
            if (!_actions.TryAdd(action.Name, action)) {

                throw new InvalidDataException($"Duplicate input action in {Name}: {action.Name}");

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
    private readonly Input _input;
    /// <summary>
    /// Actionへ割り当てたBinding一覧を保持する。
    /// </summary>
    private readonly InputBindingDefinition[] _bindings;
    /// <summary>
    /// Axis2D値を単位円内へ正規化するかを保持する。
    /// </summary>
    private readonly bool _normalize;

    /// <summary>
    /// Action名を取得する。
    /// </summary>
    public string Name { get; }
    /// <summary>
    /// Action Value Typeを取得する。
    /// </summary>
    public InputActionValueType Type { get; }

    /// <summary>
    /// Axis2D Actionの現在値を取得する。
    /// </summary>
    /// <returns>統合後の2D値を返す。</returns>
    public Vector2 ReadVector2() {

        RequireType(InputActionValueType.Axis2D);
        if (!_actionMap.Enabled) {

            return Vector2.Zero;

        }

        Vector2 value = Vector2.Zero;
        foreach (InputBindingDefinition binding in _bindings) {

            InputControlSample sample = _input.ReadBinding(binding);
            if (string.IsNullOrWhiteSpace(binding.Part)) {

                value += sample.Vector * binding.Scale;
                continue;

            }

            value += ResolveVectorPart(binding.Part) * sample.Scalar * binding.Scale;

        }

        if (_normalize && value.LengthSquared() > 1.0f) {

            value = Vector2.Normalize(value);

        }

        return value;

    }
    /// <summary>
    /// Action Typeに対応する値を指定型で取得する。
    /// </summary>
    /// <typeparam name = "T">float、Vector2、boolのいずれか</typeparam>
    /// <returns>Actionの現在値を返す。</returns>
    public T ReadValue<T>()
        where T : struct {

        object value = typeof(T) == typeof(Vector2) ? ReadVector2() : typeof(T) == typeof(float) ? ReadFloat() : typeof(T) == typeof(bool) ? IsPressed() : throw new NotSupportedException($"InputAction.ReadValue does not support {typeof(T).Name}.");
        return (T)value;

    }
    /// <summary>
    /// Axis1D Actionの現在値を取得する。
    /// </summary>
    /// <returns>統合後の1D値を返す。</returns>
    public float ReadFloat() {

        RequireType(InputActionValueType.Axis1D);
        if (!_actionMap.Enabled) {

            return 0.0f;

        }

        float value = 0.0f;
        foreach (InputBindingDefinition binding in _bindings) {

            InputControlSample sample = _input.ReadBinding(binding);
            float direction = ResolveAxisDirection(binding.Part);
            value += sample.Scalar * direction * binding.Scale;

        }

        return Math.Clamp(value, -1.0f, 1.0f);

    }
    /// <summary>
    /// Button Actionが現在押されているか確認する。
    /// </summary>
    /// <returns>いずれかのBindingが押されている場合はtrueを返す。</returns>
    public bool IsPressed() {

        RequireType(InputActionValueType.Button);
        return _actionMap.Enabled && ReadButtonState().Current;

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
        if (!_actionMap.Enabled) {

            return false;

        }

        (bool Current, bool Previous) state = ReadButtonState(includeMouse);
        return state.Current && !state.Previous;

    }

    /// <summary>
    /// Button ActionがこのFrameで離されたか確認する。
    /// </summary>
    /// <returns>Action全体が押下から未押下へ変化した場合はtrueを返す。</returns>
    public bool WasReleasedThisFrame() {

        RequireType(InputActionValueType.Button);
        if (!_actionMap.Enabled) {

            return false;

        }

        (bool Current, bool Previous) state = ReadButtonState();
        return !state.Current && state.Previous;

    }

    /// <summary>
    /// JSON定義からActionを生成する。
    /// </summary>
    /// <param name = "actionMap">所属Action Map</param>
    /// <param name = "input">Device入力の読取元</param>
    /// <param name = "definition">Action定義</param>
    internal InputAction(InputActionMap actionMap, Input input, InputActionDefinition definition) {

        _actionMap = actionMap ?? throw new ArgumentNullException(nameof(actionMap));
        _input = input ?? throw new ArgumentNullException(nameof(input));
        ArgumentNullException.ThrowIfNull(definition);
        if (string.IsNullOrWhiteSpace(definition.Name) || definition.Bindings is null || definition.Bindings.Count == 0 || !Enum.IsDefined(definition.Type) || (definition.Normalize && definition.Type != InputActionValueType.Axis2D)) {

            throw new InvalidDataException("Input Action needs a name and at least one binding.");

        }

        for (int index = 0; index < definition.Bindings.Count; ++index) {

            if (string.IsNullOrWhiteSpace(definition.Bindings[index].Path) || !float.IsFinite(definition.Bindings[index].Scale) || !float.IsFinite(definition.Bindings[index].Deadzone) || definition.Bindings[index].Deadzone < 0.0f || definition.Bindings[index].Deadzone >= 1.0f || definition.Bindings[index].Gamepad is < 0 or > 3) {

                throw new InvalidDataException($"Input Action has an invalid binding: {definition.Name}");

            }

            _input.ValidateBinding(definition.Bindings[index], definition.Type);

        }

        Name = definition.Name;
        Type = definition.Type;
        _normalize = definition.Normalize;
        _bindings = [..definition.Bindings];

    }

    /// <summary>
    /// Button Action全体の現在Frameと前Frameの状態を取得する。
    /// </summary>
    /// <returns>現在と前Frameの押下状態を返す。</returns>
    /// <param name = "includeMouse">Mouse Bindingを判定へ含めるか</param>
    private (bool Current, bool Previous) ReadButtonState(bool includeMouse = true) {

        bool current = false;
        bool previous = false;
        foreach (InputBindingDefinition binding in _bindings) {

            if (!includeMouse && binding.Path.StartsWith("<Mouse>/", StringComparison.OrdinalIgnoreCase)) {

                continue;

            }

            InputControlSample sample = _input.ReadBinding(binding);
            current |= sample.Down;
            previous |= sample.Pressed ? false : sample.Released ? true : sample.Down;

        }

        return (current, previous);

    }

    /// <summary>
    /// Axis2D Composite Part名を方向Vectorへ変換する。
    /// </summary>
    /// <param name = "part">Composite Part名</param>
    /// <returns>対応する方向Vectorを返す。</returns>
    internal static Vector2 ResolveVectorPart(string part) => part.ToLowerInvariant() switch {

        "up" => Vector2.UnitY,
        "down" => -Vector2.UnitY,
        "left" => -Vector2.UnitX,
        "right" => Vector2.UnitX,
        _ => throw new InvalidDataException($"Unsupported Axis2D binding part: {part}")};
    /// <summary>
    /// Axis1D Composite Part名を符号へ変換する。
    /// </summary>
    /// <param name = "part">Composite Part名</param>
    /// <returns>対応する符号を返す。</returns>
    internal static float ResolveAxisDirection(string part) => part.ToLowerInvariant() switch {

        "" => 1.0f,
        "positive" => 1.0f,
        "negative" => -1.0f,
        _ => throw new InvalidDataException($"Unsupported Axis1D binding part: {part}")};

    /// <summary>
    /// ActionのValue Typeが要求と一致することを確認する。
    /// </summary>
    /// <param name = "requiredType">要求するValue Type</param>
    private void RequireType(InputActionValueType requiredType) {

        if (Type != requiredType) {

            throw new InvalidOperationException($"Input Action '{Name}' is {Type}, not {requiredType}.");

        }

    }

}
