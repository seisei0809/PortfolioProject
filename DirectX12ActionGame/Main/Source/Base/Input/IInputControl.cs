using System.Numerics;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// 1つのDevice Controlを読み取る部品の契約。ロード時に生成し、毎Frameは読むだけにする。
/// </summary>
internal interface IInputControl {

    /// <summary>
    /// このControlが属するDevice種別を取得する。
    /// </summary>
    InputDevice Device { get; }
    /// <summary>
    /// このControlが返す値の種類を取得する。
    /// </summary>
    InputControlValueType ValueType { get; }
    /// <summary>
    /// Controlの現在値とFrame変化を読み取る。
    /// </summary>
    /// <param name = "reader">Device状態の読取元</param>
    /// <returns>読み取ったControl状態を返す。</returns>
    InputControlSample Read(IInputDeviceReader reader);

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
