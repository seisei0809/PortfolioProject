using System.Numerics;

namespace Seisei3DActionGame.Framework;

/// <summary>
/// Keyboard KeyとMouse Buttonのように、Win32 Virtual-Key Codeで押下を読む Controlを表す。
/// </summary>
internal sealed class VirtualKeyInputControl : IInputControl {

    /// <summary>
    /// 読み取るWin32 Virtual-Key Codeを保持する。
    /// </summary>
    private readonly int _virtualKey;

    /// <summary>
    /// このControlが属するDevice種別を取得する。
    /// </summary>
    public InputDevice Device { get; }
    /// <summary>
    /// Buttonとして値を返すため、常にButtonを返す。
    /// </summary>
    public InputControlValueType ValueType => InputControlValueType.Button;

    /// <summary>
    /// Virtual-Key Controlを生成する。
    /// </summary>
    /// <param name = "device">Keyboard または Mouse</param>
    /// <param name = "virtualKey">Win32 Virtual-Key Code</param>
    internal VirtualKeyInputControl(InputDevice device, int virtualKey) {

        Device = device;
        _virtualKey = virtualKey;

    }

    /// <summary>
    /// Virtual-Key Codeの押下、押下Frame、解放Frameを読み取る。
    /// </summary>
    /// <param name = "reader">Device状態の読取元</param>
    /// <returns>読み取ったControl状態を返す。</returns>
    public InputControlSample Read(IInputDeviceReader reader) {

        bool down = reader.IsKeyDown(_virtualKey);
        return new InputControlSample(down ? 1.0f : 0.0f, Vector2.Zero, down, reader.IsKeyPressed(_virtualKey), reader.IsKeyReleased(_virtualKey));

    }

}
