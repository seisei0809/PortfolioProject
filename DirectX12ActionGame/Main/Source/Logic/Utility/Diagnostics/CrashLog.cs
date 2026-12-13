using System.Runtime.InteropServices;
using System.Reflection;
using System.Text;

namespace Seisei3DActionGame.Debugging;

/// <summary>
/// 続けられないエラーの内容を、exeと同じフォルダーへ書き残す。
/// 遊んでもらった人から原因を受け取れるよう、例外の全文とPCの基本情報を1ファイルにまとめる。
/// ネイティブ側で落ちた時は、CoreのCrashReporterが同じフォルダーへ同じ名前の付け方でログとダンプを書く。
/// </summary>
public static class CrashLog {

    /// <summary>
    /// 残しておくログ・ダンプの種類ごとの最大数を保持する。古いものから消す。
    /// </summary>
    private const int MaximumFiles = 20;

    /// <summary>
    /// ログを書くフォルダーを取得する。
    /// </summary>
    public static string Directory => Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;

    /// <summary>
    /// 画面とログに共通のエラーコードを取得する。
    /// </summary>
    /// <param name="exception">終了の原因になった例外</param>
    /// <returns>例外のHRESULTを表す16進数</returns>
    internal static string ErrorCode(Exception exception) => $"0x{exception.HResult:X8}";

    /// <summary>
    /// 主処理の外で起きた例外（別スレッドなど）も書き残すよう登録し、古いログを整理する。起動直後に一度だけ呼ぶ。
    /// </summary>
    public static void Install() {

        TryRemoveOldFiles();
        AppDomain.CurrentDomain.UnhandledException += (_, args) => Write("別スレッドの例外", args.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, args) => Write("待たれなかった非同期処理の例外", args.Exception);

    }
    /// <summary>
    /// 例外の内容とPCの基本情報を書く。書けなくてもゲームの終了処理は妨げない。
    /// </summary>
    /// <param name="title">起きた場所の説明</param>
    /// <param name="exception">例外。無ければnull</param>
    /// <returns>書いたファイルのパス。書けなければnull</returns>
    public static string? Write(string title, Exception? exception) {

        try {

            string path = Path.Combine(Directory, $"crash-{DateTime.Now:yyyyMMdd-HHmmss-fff}.txt");
            StringBuilder text = new();
            text.AppendLine($"ECREVIA {title}");
            text.AppendLine($"時刻: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            text.AppendLine($"実行ファイル: {Environment.ProcessPath}");
            text.AppendLine($"ビルド構成: {typeof(CrashLog).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration}");
            if (exception is not null) {

                text.AppendLine($"エラーコード: {ErrorCode(exception)}");

            }
            text.AppendLine($"OS: {RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})");
            text.AppendLine($".NET: {RuntimeInformation.FrameworkDescription}");
            text.AppendLine($"CPU論理コア数: {Environment.ProcessorCount}");
            text.AppendLine($"使用メモリ: {Environment.WorkingSet / (1024 * 1024)} MB");
            text.AppendLine($"空き物理メモリ: {AvailablePhysicalMemoryMegabytes()} MB");
            text.AppendLine();
            text.AppendLine(exception?.ToString() ?? "(例外の情報なし)");
            File.WriteAllText(path, text.ToString(), new UTF8Encoding(true));
            RemoveOldFiles();
            return path;

        }
        catch (IOException) {

            return null;

        }
        catch (UnauthorizedAccessException) {

            return null;

        }

    }

    /// <summary>
    /// 古いログとダンプを消し、種類ごとに最大数を超えないようにする。
    /// </summary>
    private static void RemoveOldFiles() {

        foreach (string pattern in new[] { "crash-*.txt", "crash-*.dmp" }) {

            foreach (FileInfo old in new DirectoryInfo(Directory).GetFiles(pattern).OrderByDescending(file => file.Name).Skip(MaximumFiles)) {

                old.Delete();

            }

        }

    }
    /// <summary>
    /// 起動時の整理。消せなくてもゲームの起動は妨げない。
    /// </summary>
    private static void TryRemoveOldFiles() {

        try {

            RemoveOldFiles();

        }
        catch (IOException) {

            // 整理できなくても起動を続ける。

        }
        catch (UnauthorizedAccessException) {

            // 書き込めないフォルダーでも起動を続ける。

        }

    }
    /// <summary>
    /// 空いている物理メモリ（MB）を返す。取得できなければ-1。
    /// </summary>
    /// <returns>空き物理メモリ（MB）</returns>
    private static long AvailablePhysicalMemoryMegabytes() {

        MemoryStatus status = new() { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        return GlobalMemoryStatusEx(ref status) ? (long)(status.AvailablePhysical / (1024 * 1024)) : -1;

    }
    /// <summary>
    /// Windowsのメモリの状況を取得する。
    /// </summary>
    /// <param name="status">結果の書込先</param>
    /// <returns>成功ならtrue</returns>
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);

    /// <summary>
    /// GlobalMemoryStatusExの受け取り先。
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus {

        /// <summary>
        /// 構造体の大きさを保持する。
        /// </summary>
        public uint Length;
        /// <summary>
        /// 使用中のメモリの割合を保持する。
        /// </summary>
        public uint MemoryLoad;
        /// <summary>
        /// 物理メモリの総量を保持する。
        /// </summary>
        public ulong TotalPhysical;
        /// <summary>
        /// 空いている物理メモリを保持する。
        /// </summary>
        public ulong AvailablePhysical;
        /// <summary>
        /// ページファイルを含む総量を保持する。
        /// </summary>
        public ulong TotalPageFile;
        /// <summary>
        /// ページファイルを含む空き容量を保持する。
        /// </summary>
        public ulong AvailablePageFile;
        /// <summary>
        /// 仮想アドレスの総量を保持する。
        /// </summary>
        public ulong TotalVirtual;
        /// <summary>
        /// 空いている仮想アドレスを保持する。
        /// </summary>
        public ulong AvailableVirtual;
        /// <summary>
        /// 予約を保持する。
        /// </summary>
        public ulong AvailableExtendedVirtual;

    }

}
