using System.Runtime.InteropServices;

namespace Seisei3DActionGame.Native;

/// <summary>
/// C ABIへ渡すNull終端UTF-8文字列のUnmanaged BufferをScope単位で所有する。
/// </summary>
internal unsafe ref struct NativeUtf8String
{
    /// <summary>
    /// NativeUtf8Stringを初期化する。
    /// </summary>
    /// <param name="value">変換する文字列。nullの場合はNull Pointerを保持する。</param>
    internal NativeUtf8String(string? value)
    {
        _memory = value is null
            ? IntPtr.Zero
            : Marshal.StringToCoTaskMemUTF8(value);
    }

    /// <summary>
    /// C ABIへ渡すUTF-8文字列Pointerを取得する。
    /// </summary>
    internal sbyte* Pointer => (sbyte*)_memory;

    /// <summary>
    /// 所有しているUnmanaged Bufferを解放する。
    /// </summary>
    internal void Dispose()
    {
        if (_memory != IntPtr.Zero)
        {
            Marshal.FreeCoTaskMem(_memory);
            _memory = IntPtr.Zero;
        }
    }

    /// <summary>
    /// UTF-8文字列を格納したUnmanaged BufferのAddressを保持する。
    /// </summary>
    private IntPtr _memory;
}
