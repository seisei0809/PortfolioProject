using System.Numerics;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// 1つのBindingを、ロード時に解析したControlと合成係数としてまとめる。毎Frameは解析をせず読むだけにする。
/// </summary>
internal sealed class InputBinding {

    /// <summary>
    /// 読み取り部品を保持する。
    /// </summary>
    private readonly IInputControl _control;
    /// <summary>
    /// Binding値へ掛ける倍率を保持する。
    /// </summary>
    private readonly float _scale;
    /// <summary>
    /// Axis1Dの符号を保持する。Axis1D以外では使わない。
    /// </summary>
    private readonly float _axisDirection;
    /// <summary>
    /// Axis2DのComposite Partが指す方向を保持する。
    /// </summary>
    private readonly Vector2 _vectorDirection;
    /// <summary>
    /// Axis2DでComposite Partを使うかを保持する。
    /// </summary>
    private readonly bool _hasVectorPart;

    /// <summary>
    /// このBindingが読むDevice種別を取得する。
    /// </summary>
    internal InputDevice Device => _control.Device;
    /// <summary>
    /// 操作表示へ渡す検証済みBindingを取得する。
    /// </summary>
    internal InputBindingInfo Info { get; }
    /// <summary>
    /// Bindingを解析し、Action Value Typeとの組み合わせを検証する。
    /// </summary>
    /// <param name = "definition">Binding定義</param>
    /// <param name = "actionType">Bindingを所有するAction Value Type</param>
    internal InputBinding(InputBindingDefinition definition, InputActionValueType actionType) {

        ArgumentValidation.NotNull(definition);
        _control = InputControlParser.Parse(definition);
        Info = new InputBindingInfo(Device, definition.Path.Trim(), definition.Part ?? string.Empty);
        _scale = definition.Scale;
        string part = definition.Part ?? string.Empty;
        switch (actionType) {

            case InputActionValueType.Button:
                SettingsValidation.Require(_control.ValueType == InputControlValueType.Button, definition.Path,
                    "ボタン形式のアクションにはボタンの割り当てが必要です。");
                SettingsValidation.Require(part.Trim().Length == 0, definition.Path, "ボタン形式のアクションには複合入力の要素を指定できません。");

                break;
            case InputActionValueType.Axis1D:
                if (_control.ValueType == InputControlValueType.Axis2D) {

                    throw new InvalidDataException($"Axis1Dのアクションから2次元の入力を直接読み取ることはできません: {definition.Path}");

                }

                _axisDirection = ResolveAxisDirection(part);
                break;
            case InputActionValueType.Axis2D:
                _hasVectorPart = !string.IsNullOrWhiteSpace(part);
                if (!_hasVectorPart) {

                    if (_control.ValueType != InputControlValueType.Axis2D) {

                        throw new InvalidDataException($"Axis2Dには2次元の入力か名前付きの複合入力要素が必要です: {definition.Path}");

                    }

                }
                else {

                    if (_control.ValueType == InputControlValueType.Axis2D) {

                        throw new InvalidDataException($"Axis2Dのベクトル入力には複合入力の要素を併用できません: {definition.Path}");

                    }

                    _vectorDirection = ResolveVectorPart(part);

                }

                break;
            default:
                throw new InvalidDataException($"対応していない入力アクションの型です: {actionType}");

        }

    }
    /// <summary>
    /// Controlの現在値とFrame変化を読み取る。
    /// </summary>
    /// <param name = "reader">Device状態の読取元</param>
    /// <returns>読み取ったControl状態を返す。</returns>
    internal InputControlSample ReadSample(IInputDeviceReader reader) => _control.Read(reader);
    /// <summary>
    /// Axis1D Actionへこの寄与を加算する値を返す。
    /// </summary>
    /// <param name = "reader">Device状態の読取元</param>
    /// <returns>符号と倍率を掛けた寄与を返す。</returns>
    internal float ReadAxis1D(IInputDeviceReader reader) => ReadSample(reader).Scalar * _axisDirection * _scale;
    /// <summary>
    /// Axis2D Actionへこの寄与を加算する値を返す。Composite Partがある場合は方向へ変換する。
    /// </summary>
    /// <param name = "reader">Device状態の読取元</param>
    /// <returns>倍率を掛けた寄与を返す。</returns>
    internal Vector2 ReadAxis2D(IInputDeviceReader reader) {

        InputControlSample sample = ReadSample(reader);
        return _hasVectorPart ? _vectorDirection * sample.Scalar * _scale : sample.Vector * _scale;

    }

    /// <summary>
    /// Axis2D Composite Part名を方向Vectorへ変換する。
    /// </summary>
    /// <param name = "part">Composite Part名</param>
    /// <returns>対応する方向Vectorを返す。</returns>
    private static Vector2 ResolveVectorPart(string part) => part.ToLowerInvariant() switch {

        "up" => Vector2.UnitY,
        "down" => -Vector2.UnitY,
        "left" => -Vector2.UnitX,
        "right" => Vector2.UnitX,
        _ => throw new InvalidDataException($"Axis2Dの割り当て要素に対応していません: {part}")

    };
    /// <summary>
    /// Axis1D Composite Part名を符号へ変換する。
    /// </summary>
    /// <param name = "part">Composite Part名</param>
    /// <returns>対応する符号を返す。</returns>
    private static float ResolveAxisDirection(string part) => part.ToLowerInvariant() switch {

        "" => 1.0f,
        "positive" => 1.0f,
        "negative" => -1.0f,
        _ => throw new InvalidDataException($"Axis1Dの割り当て要素に対応していません: {part}")

    };

}
