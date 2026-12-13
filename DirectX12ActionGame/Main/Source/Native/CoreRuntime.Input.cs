using System.Runtime.InteropServices;
using System.Text;
using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Native;

public unsafe sealed partial class CoreRuntime {

    /// <summary>
    /// 接続中の機器の現在のSlot、または未接続を表す-1を取得する。
    /// </summary>
    public int SelectedGamepadIndex {

        get {

            int value = -1;
            CoreException.ThrowIfFailed(NativeMethods.Core_InputGetSelectedGamepadIndex(Handle, &value));
            return value;

        }

    }

    /// <summary>
    /// 接続中の機器情報を取得する。未接続のSlotはConnected=falseになる。
    /// </summary>
    /// <param name="slot">0から3の物理Slot</param>
    /// <returns>名前と持続する識別子</returns>
    public GamepadDeviceInfo GetGamepadInfo(int slot) {

        CoreGamepadInfo info = default;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputGetGamepadInfo(Handle, slot, &info));
        return new(slot, Marshal.PtrToStringUTF8((nint)(&info.identity.e0)) ?? string.Empty,
            Marshal.PtrToStringUTF8((nint)(&info.name.e0)) ?? string.Empty, (GamepadLayout)info.layout, info.connected != 0);

    }
    /// <summary>
    /// 選択する機器を接続順と独立した識別子で指定する。
    /// </summary>
    /// <param name="identity">未接続でも保持する識別子。空ならKeyboard/Mouse</param>
    public void SelectGamepad(string identity) {

        ArgumentValidation.NotNull(identity);
        if (identity.Contains('\0') || Encoding.UTF8.GetByteCount(identity) >= 1024) {

            throw new ArgumentException("コントローラーの識別子が終端NULを含むUTF-8バッファに収まりません。", nameof(identity));

        }
        using NativeUtf8String text = new(identity);
        CoreException.ThrowIfFailed(NativeMethods.Core_InputSelectGamepad(Handle, text.Pointer));

    }
    /// <summary>
    /// Client領域の左上を基準にしたマウス位置を取得する。
    /// </summary>
    /// <returns>Pixel位置。非Focus時は負値</returns>
    public Vector2 GetMousePosition() {

        float x = 0, y = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputGetMousePosition(Handle, &x, &y));
        return new Vector2(x, y);

    }
    /// <summary>
    /// Key Downかどうかを確認する。
    /// </summary>
    /// <param name="virtualKey">Win32の仮想キーコード</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    internal bool IsKeyDown(int virtualKey) {

        int isDown = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputIsKeyDown(Handle, virtualKey, &isDown));
        return isDown != 0;

    }
    /// <summary>
    /// Key Pressedかどうかを確認する。
    /// </summary>
    /// <param name="virtualKey">Win32の仮想キーコード</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    internal bool IsKeyPressed(int virtualKey) {

        int isPressed = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputIsKeyPressed(Handle, virtualKey, &isPressed));
        return isPressed != 0;

    }
    /// <summary>
    /// Key Releasedかどうかを確認する。
    /// </summary>
    /// <param name="virtualKey">Win32の仮想キーコード</param>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    internal bool IsKeyReleased(int virtualKey) {

        int isReleased = 0;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputIsKeyReleased(Handle, virtualKey, &isReleased));
        return isReleased != 0;

    }
    /// <summary>
    /// Mouse Deltaを取得する。
    /// </summary>
    /// <returns>前のFrameからのマウスの移動量</returns>
    internal Vector2 GetMouseDelta() {

        float deltaX = 0.0f;
        float deltaY = 0.0f;
        CoreException.ThrowIfFailed(NativeMethods.Core_InputGetMouseDelta(Handle, &deltaX, &deltaY));
        return new Vector2(deltaX, deltaY);

    }
    /// <summary>
    /// 指定Gamepad Slotの現在状態を取得する。
    /// </summary>
    /// <param name="gamepadIndex">0始まりのGamepad Slot</param>
    /// <returns>Gamepadの現在状態とこのFrameのButton変化を返す。</returns>
    internal NativeGamepadState GetGamepadState(int gamepadIndex) {

        CoreGamepadState native = new() {

            connected = 0,
            buttons = 0,
            pressedButtons = 0,
            releasedButtons = 0,
            leftTrigger = 0.0f,
            rightTrigger = 0.0f,
            leftStickX = 0.0f,
            leftStickY = 0.0f,
            rightStickX = 0.0f,
            rightStickY = 0.0f

        };
        CoreException.ThrowIfFailed(NativeMethods.Core_InputGetGamepadState(Handle, gamepadIndex, &native));
        return new NativeGamepadState(native.connected != 0, native.buttons, native.pressedButtons,
            native.releasedButtons, new Vector2(native.leftStickX, native.leftStickY), new Vector2(native.rightStickX,
            native.rightStickY), native.leftTrigger, native.rightTrigger);

    }
    /// <summary>
    /// 接続中の全GamepadへRumbleを送る。
    /// </summary>
    /// <param name="lowFrequency">低周波モーターの強さ（0から1）</param>
    /// <param name="highFrequency">高周波モーターの強さ（0から1）</param>
    /// <param name="durationMilliseconds">Rumbleの持続時間（ミリ秒）</param>
    internal void SetGamepadRumble(float lowFrequency, float highFrequency,
        uint durationMilliseconds) => CoreException.ThrowIfFailed(NativeMethods.Core_InputSetGamepadRumble(Handle,
        lowFrequency, highFrequency, durationMilliseconds));

}
