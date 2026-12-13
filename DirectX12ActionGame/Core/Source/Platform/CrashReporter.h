#pragma once

/// <summary>
/// ネイティブ側の致命的な例外を、.NETより先に呼ばれるVectored Exception Handlerで受け取る。
/// exeと同じフォルダーへ内容とダンプを書き、エラーのダイアログを出してから終了させる。
/// </summary>
class CrashReporter {
public:

	/// <summary>
	/// 例外の受け取りと、書き出し用のThreadを用意する。何度呼んでも1回だけ行う。
	/// </summary>
	/// <param name="applicationName">ダイアログと記録の見出しに出すアプリの名前（Windowの題名）</param>
	static void Install(const std::wstring &applicationName);

private:

	/// <summary>
	/// 全ての例外の最初に呼ばれ、ネイティブのコードで起きた致命的な例外だけを報告する。
	/// </summary>
	/// <param name="exceptionPointers">例外の記録とCPUの状態</param>
	/// <returns>報告しない例外は次の処理へ渡す値</returns>
	static LONG CALLBACK OnException(EXCEPTION_POINTERS *exceptionPointers);
	/// <summary>
	/// CRTのabort（std::terminateを含む）を受け取り、今の状態を報告する。
	/// </summary>
	/// <param name="signal">受け取ったSignal番号</param>
	static void OnAbortSignal(int signal);
	/// <summary>
	/// 純粋仮想関数の呼出しを受け取り、今の状態を報告する。
	/// </summary>
	static void OnPureCall();
	/// <summary>
	/// CRT関数への不正な引数を受け取り、今の状態を報告する。
	/// </summary>
	/// <param name="expression">失敗した式（Releaseではnull）</param>
	/// <param name="function">関数名（Releaseではnull）</param>
	/// <param name="file">ファイル名（Releaseではnull）</param>
	/// <param name="line">行番号</param>
	/// <param name="reserved">予約</param>
	static void OnInvalidParameter(const wchar_t *expression, const wchar_t *function, const wchar_t *file, unsigned int line, uintptr_t reserved);
	/// <summary>
	/// 今の位置で例外を作り、書き出し用のThreadへ報告を頼んでから終了する。
	/// </summary>
	/// <param name="code">記録する例外コード</param>
	/// <param name="reason">起きた事の説明</param>
	[[noreturn]] static void ReportCurrentState(DWORD code, const wchar_t *reason);
	/// <summary>
	/// 書き出し用のThreadへ報告を頼み、終わるまで待ってから終了する。
	/// </summary>
	/// <param name="exceptionPointers">例外の記録とCPUの状態</param>
	/// <param name="reason">起きた事の説明</param>
	[[noreturn]] static void RequestReport(EXCEPTION_POINTERS *exceptionPointers, const wchar_t *reason);
	/// <summary>
	/// 報告の依頼を待ち、ログ・ダンプ・ダイアログを出す。例外を起こしたThreadとは別のStackで動く。
	/// </summary>
	/// <param name="parameter">未使用</param>
	/// <returns>未使用</returns>
	static DWORD WINAPI ReporterThread(void *parameter);
	/// <summary>
	/// 例外の記録・Module・呼出し履歴・PCの情報をテキストで書く。
	/// </summary>
	/// <param name="path">書くファイルのパス</param>
	/// <returns>書けたらtrue</returns>
	static bool WriteLog(const wchar_t *path);
	/// <summary>
	/// 例外の時点のダンプを書く。
	/// </summary>
	/// <param name="path">書くファイルのパス</param>
	/// <returns>書けたらtrue</returns>
	static bool WriteDump(const wchar_t *path);
	/// <summary>
	/// 例外コードを日本語の短い説明にする。
	/// </summary>
	/// <param name="code">例外コード</param>
	/// <returns>説明</returns>
	static const wchar_t *DescribeCode(DWORD code);
	/// <summary>
	/// 報告の対象にする、続けられない種類の例外コードかを返す。
	/// </summary>
	/// <param name="code">例外コード</param>
	/// <returns>対象ならtrue</returns>
	static bool IsFatalCode(DWORD code);
	/// <summary>
	/// アドレスが、.NETの実行時コード以外のネイティブのModuleの中かを返す。
	/// JITのコード（Moduleなし）・.NETのアセンブリ・exe本体（単一ファイルの.NETの実行環境）は除く。
	/// </summary>
	/// <param name="address">例外が起きたアドレス</param>
	/// <returns>ネイティブのModuleの中ならtrue</returns>
	static bool IsNativeAddress(void *address);

	// exeのフォルダー（末尾の区切り付き）を保持する。
	static wchar_t s_directory[MAX_PATH];
	// ダイアログと記録の見出しに出すアプリの名前を保持する。例外の最中に確保しないよう固定長にする。
	static wchar_t s_applicationName[128];
	// 報告の依頼を書き出し用のThreadへ知らせるEventを保持する。
	static HANDLE s_requestEvent;
	// 書き出しが終わった事を知らせるEventを保持する。
	static HANDLE s_finishedEvent;
	// 報告する例外の記録の写しを保持する。
	static EXCEPTION_RECORD s_record;
	// 報告する例外の時点のCPUの状態の写しを保持する。
	static CONTEXT s_context;
	// 例外の記録とCPUの状態を指す、ダンプへ渡す組を保持する。
	static EXCEPTION_POINTERS s_pointers;
	// 例外を起こしたThreadのIDを保持する。
	static DWORD s_threadId;
	// 起きた事の説明を保持する。
	static const wchar_t *s_reason;
	// 最初の報告だけを受け付けるための印を保持する。
	static volatile LONG s_reporting;
	// 用意が済んだかを保持する。
	static volatile LONG s_installed;

};
