using System.Numerics;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Mouse移動量の全体、X成分、Y成分のどれを読むかを表す。
/// </summary>
internal enum MouseDeltaAxis {

    Both,
    X,
    Y

}

/// <summary>
/// Mouse Deltaを読み取るControlを表す。
/// </summary>
internal sealed class MouseDeltaInputControl : IInputControl {

    /// <summary>
    /// 読み取るMouse移動量の成分を保持する。
    /// </summary>
    private readonly MouseDeltaAxis _axis;

    /// <summary>
    /// このControlが属するDevice種別を取得する。
    /// </summary>
    public InputDevice Device => InputDevice.Mouse;
    /// <summary>
    /// 全体は2D、成分指定は1Dの値を返す。
    /// </summary>
    public InputControlValueType ValueType => _axis == MouseDeltaAxis.Both ? InputControlValueType.Axis2D : InputControlValueType.Axis1D;

    /// <summary>
    /// Mouse Delta Controlを生成する。
    /// </summary>
    /// <param name = "axis">読み取る成分</param>
    internal MouseDeltaInputControl(MouseDeltaAxis axis) {

        _axis = axis;

    }

    /// <summary>
    /// 指定成分のMouse移動量を読み取る。
    /// </summary>
    /// <param name = "reader">Device状態の読取元</param>
    /// <returns>読み取ったControl状態を返す。</returns>
    public InputControlSample Read(IInputDeviceReader reader) {

        Vector2 delta = reader.GetMouseDelta();
        return _axis switch {

            MouseDeltaAxis.X => new InputControlSample(delta.X, Vector2.Zero, false, false, false),
            MouseDeltaAxis.Y => new InputControlSample(delta.Y, Vector2.Zero, false, false, false),
            _ => new InputControlSample(0.0f, delta, false, false, false)

        };

    }

}
