using System.Runtime.InteropServices;
using System.Text;

namespace Seisei3DActionGame.Native;

/// <summary>
/// CoreResultとNative Error MessageをC#例外として保持する。
/// </summary>
public sealed class CoreException : Exception
{
    /// <summary>
    /// CoreExceptionを初期化する。
    /// </summary>
    /// <param name="result">API呼出しの成功・失敗結果</param>
    /// <param name="message">Coreから取得したUTF-8 Error Message</param>
    internal CoreException(CoreResult result, string message)
        : base($"{message} (CoreResult: {result})")
    {
        Result = result;
    }

    /// <summary>
    /// Resultを取得する。
    /// </summary>
    internal CoreResult Result { get; }

    /// <summary>
    /// Failedの場合に例外を送出する。
    /// </summary>
    /// <param name="result">API呼出しの成功・失敗結果</param>
    internal static void ThrowIfFailed(CoreResult result)
    {
        if (result == CoreResult.CoreResult_Success)
        {
            return;
        }

        throw new CoreException(result, ReadLastError());
    }

    /// <summary>
    /// Last Errorを読み取る。
    /// </summary>
    /// <returns>読み取ったDataを返す。</returns>
    private static unsafe string ReadLastError()
    {
        /// <summary>
        /// requiredSizeを保持する。
        /// </summary>
        uint requiredSize = NativeMethods.Core_GetLastError(null, 0);
        if (requiredSize <= 1)
        {
            return "Core operation failed.";
        }

        /// <summary>
        /// bufferを保持する。
        /// </summary>
        IntPtr buffer = Marshal.AllocHGlobal(checked((int)requiredSize));
        try
        {
            NativeMethods.Core_GetLastError((sbyte*)buffer, requiredSize);
            /// <summary>
            /// bytesを保持する。
            /// </summary>
            byte[] bytes = new byte[requiredSize - 1];
            Marshal.Copy(buffer, bytes, 0, bytes.Length);
            return Encoding.UTF8.GetString(bytes);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }
}
