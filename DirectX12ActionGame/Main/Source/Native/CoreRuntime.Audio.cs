using System.Text;

namespace Seisei3DActionGame.Native;

public unsafe sealed partial class CoreRuntime {

    /// <summary>
    /// 接続中の音声出力先を取得する。空文字列で選ぶシステム既定は一覧へ含めない。
    /// </summary>
    /// <returns>SetAudioOutputDeviceへそのまま渡せる機器名</returns>
    public IReadOnlyList<string> GetAudioOutputDevices() => ReadAudioOutputText(true);
    /// <summary>
    /// 実際に再生に使われている音声出力先を取得する。
    /// </summary>
    /// <returns>現在の機器名</returns>
    public string GetCurrentAudioOutputDevice() => ReadAudioOutputText(false).FirstOrDefault() ?? string.Empty;
    /// <summary>
    /// 準備済みのSourceを維持して音声出力を切り替える。失敗時は旧出力を保つ。
    /// </summary>
    /// <param name="deviceName">列挙された機器名。空ならシステム既定へ追従</param>
    public void SetAudioOutputDevice(string deviceName) {

        ArgumentValidation.NotNull(deviceName);
        if (deviceName.Contains('\0') || Encoding.UTF8.GetByteCount(deviceName) >= 4096) {

            throw new ArgumentException("音声出力名が終端NULを含むUTF-8バッファに収まりません。", nameof(deviceName));

        }
        using NativeUtf8String name = new(deviceName);
        CoreException.ThrowIfFailed(NativeMethods.Core_AudioSetOutputDevice(Handle, name.Pointer));

    }
    /// <summary>
    /// UTF-8 Bufferを確保し、問い合わせの間の機器追加で拡大した場合だけ取り直す。
    /// </summary>
    /// <param name="list">接続一覧ならtrue、現在名ならfalse</param>
    /// <returns>複写済みの機器名</returns>
    private string[] ReadAudioOutputText(bool list) {

        ulong size = 0;
        CoreException.ThrowIfFailed(list
            ? NativeMethods.Core_AudioGetOutputDevices(Handle, null, 0, &size)
            : NativeMethods.Core_AudioGetCurrentOutputDevice(Handle, null, 0, &size));
        for (int attempt = 0; attempt < 3; ++attempt) {

            if (size > int.MaxValue) {

                throw new InvalidDataException("音声出力の一覧が大きすぎます。");

            }
            if (size == 0) {

                return [];

            }
            byte[] data = new byte[(int)size];
            ulong written = 0;
            fixed (byte* destination = data) {

                CoreResult result = list
                    ? NativeMethods.Core_AudioGetOutputDevices(Handle, destination, size, &written)
                    : NativeMethods.Core_AudioGetCurrentOutputDevice(Handle, destination, size, &written);
                if (written > size && result == CoreResult.CoreResult_InvalidArgument) {

                    size = written;
                    continue;

                }
                CoreException.ThrowIfFailed(result);

            }
            return Encoding.UTF8.GetString(data, 0, checked((int)written)).Split('\0', StringSplitOptions.RemoveEmptyEntries);

        }
        throw new IOException("音声出力の列挙中にデバイスの構成が繰り返し変わりました。");

    }

}
