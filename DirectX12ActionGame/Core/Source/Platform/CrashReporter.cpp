#include "pch.h"

#include "CrashReporter.h"

// exeのフォルダー（末尾の区切り付き）。
wchar_t CrashReporter::s_directory[MAX_PATH] = {};
wchar_t CrashReporter::s_applicationName[128] = L"Application";
// 報告の依頼を書き出し用のThreadへ知らせるEvent。
HANDLE CrashReporter::s_requestEvent = nullptr;
// 書き出しが終わった事を知らせるEvent。
HANDLE CrashReporter::s_finishedEvent = nullptr;
// 報告する例外の記録の写し。
EXCEPTION_RECORD CrashReporter::s_record = {};
// 報告する例外の時点のCPUの状態の写し。
CONTEXT CrashReporter::s_context = {};
// ダンプへ渡す、例外の記録とCPUの状態の組。
EXCEPTION_POINTERS CrashReporter::s_pointers = {};
// 例外を起こしたThreadのID。
DWORD CrashReporter::s_threadId = 0;
// 起きた事の説明。
const wchar_t *CrashReporter::s_reason = L"";
// 最初の報告だけを受け付けるための印。
volatile LONG CrashReporter::s_reporting = 0;
// 用意が済んだかの印。
volatile LONG CrashReporter::s_installed = 0;

namespace {

	// abort（std::terminateを含む）を表す例外コード。
	constexpr DWORD AbortCode = 0x40000015;
	// CRT関数への不正な引数を表す例外コード。
	constexpr DWORD InvalidParameterCode = 0xC0000417;
	// ヒープの破損を表す例外コード。
	constexpr DWORD HeapCorruptionCode = 0xC0000374;
	// 呼出し履歴へ書く最大の段数。
	constexpr int MaximumFrames = 64;

	/// <summary>
	/// 書式付きの1行をUTF-8でファイルへ書く。ヒープを使わず、固定の大きさのStackの領域で変換する。
	/// </summary>
	/// <param name="file">書くファイル</param>
	/// <param name="format">書式</param>
	/// <param name="...">書式の値</param>
	void WriteLine(HANDLE file, const wchar_t *format, ...) {

		wchar_t wide[1024];
		va_list arguments;
		va_start(arguments, format);
		const int length = _vsnwprintf_s(wide, _countof(wide), _TRUNCATE, format, arguments);
		va_end(arguments);
		char utf8[3200];
		int bytes = WideCharToMultiByte(CP_UTF8, 0, wide, length < 0 ? static_cast<int>(wcslen(wide)) : length, utf8, sizeof(utf8) - 2, nullptr, nullptr);
		utf8[bytes++] = '\r';
		utf8[bytes++] = '\n';
		DWORD written = 0;
		WriteFile(file, utf8, static_cast<DWORD>(bytes), &written, nullptr);

	}
	/// <summary>
	/// アドレスを含むModuleの名前と、Module先頭からのずれを求める。
	/// </summary>
	/// <param name="address">調べるアドレス</param>
	/// <param name="name">Module名の書込先</param>
	/// <param name="nameLength">書込先の文字数</param>
	/// <param name="offset">Module先頭からのずれの書込先</param>
	/// <returns>Moduleが見つかればtrue</returns>
	bool FindModule(const void *address, wchar_t *name, size_t nameLength, std::uintptr_t &offset) {

		HMODULE module = nullptr;
		if (!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
			static_cast<LPCWSTR>(address), &module)) {

			return false;

		}
		wchar_t path[MAX_PATH] = {};
		GetModuleFileNameW(module, path, MAX_PATH);
		const wchar_t *fileName = wcsrchr(path, L'\\');
		wcsncpy_s(name, nameLength, fileName == nullptr ? path : fileName + 1, _TRUNCATE);
		offset = reinterpret_cast<std::uintptr_t>(address) - reinterpret_cast<std::uintptr_t>(module);
		return true;

	}

}

/// <summary>
/// 例外の受け取りと、書き出し用のThreadを用意する。何度呼んでも1回だけ行う。
/// </summary>
/// <param name="applicationName">ダイアログと記録の見出しに出すアプリの名前（Windowの題名）</param>
void CrashReporter::Install(const std::wstring &applicationName) {

	if (InterlockedCompareExchange(&s_installed, 1, 0) != 0) {

		return;

	}
	if (!applicationName.empty()) {

		wcsncpy_s(s_applicationName, applicationName.c_str(), _TRUNCATE);

	}

	// ログはexeと同じフォルダーへ書く。
	const DWORD length = GetModuleFileNameW(nullptr, s_directory, MAX_PATH);
	wchar_t *separator = wcsrchr(s_directory, L'\\');
	if (length == 0 || length >= MAX_PATH || separator == nullptr) {

		s_directory[0] = L'\0';

	} else {

		separator[1] = L'\0';

	}

	// 例外を起こしたThreadのStackは壊れている事があるため、書き出しは別のThreadで行う。
	s_requestEvent = CreateEventW(nullptr, FALSE, FALSE, nullptr);
	s_finishedEvent = CreateEventW(nullptr, TRUE, FALSE, nullptr);
	HANDLE thread = s_requestEvent != nullptr && s_finishedEvent != nullptr
		? CreateThread(nullptr, 512 * 1024, ReporterThread, nullptr, 0, nullptr) : nullptr;
	if (thread == nullptr) {

		s_requestEvent = nullptr;
		return;

	}
	CloseHandle(thread);

	// .NETの処理より先に受け取るため、先頭へ登録する。CRTの異常終了もここへ集める。
	AddVectoredExceptionHandler(1, OnException);
	signal(SIGABRT, OnAbortSignal);
	_set_abort_behavior(0, _WRITE_ABORT_MSG | _CALL_REPORTFAULT);
	_set_purecall_handler(OnPureCall);
	_set_invalid_parameter_handler(OnInvalidParameter);

}
/// <summary>
/// 全ての例外の最初に呼ばれ、ネイティブのコードで起きた致命的な例外だけを報告する。
/// </summary>
/// <param name="exceptionPointers">例外の記録とCPUの状態</param>
/// <returns>報告しない例外は次の処理へ渡す値</returns>
LONG CALLBACK CrashReporter::OnException(EXCEPTION_POINTERS *exceptionPointers) {

	// デバッガーが付いている時は、いつも通りデバッガーで止める。
	const EXCEPTION_RECORD *record = exceptionPointers->ExceptionRecord;
	if (s_requestEvent == nullptr || IsDebuggerPresent() || !IsFatalCode(record->ExceptionCode)
		|| !IsNativeAddress(record->ExceptionAddress)) {

		return EXCEPTION_CONTINUE_SEARCH;

	}
	RequestReport(exceptionPointers, L"ネイティブ側の処理を続けられないエラー");

}
/// <summary>
/// CRTのabort（std::terminateを含む）を受け取り、今の状態を報告する。
/// </summary>
/// <param name="signal">受け取ったSignal番号</param>
void CrashReporter::OnAbortSignal(int signal) {

	(void)signal;
	ReportCurrentState(AbortCode, L"ネイティブ側の強制終了（abort / std::terminate）");

}
/// <summary>
/// 純粋仮想関数の呼出しを受け取り、今の状態を報告する。
/// </summary>
void CrashReporter::OnPureCall() {

	ReportCurrentState(AbortCode, L"ネイティブ側の純粋仮想関数の呼出し");

}
/// <summary>
/// CRT関数への不正な引数を受け取り、今の状態を報告する。
/// </summary>
/// <param name="expression">失敗した式（Releaseではnull）</param>
/// <param name="function">関数名（Releaseではnull）</param>
/// <param name="file">ファイル名（Releaseではnull）</param>
/// <param name="line">行番号</param>
/// <param name="reserved">予約</param>
void CrashReporter::OnInvalidParameter(const wchar_t *expression, const wchar_t *function, const wchar_t *file, unsigned int line, uintptr_t reserved) {

	(void)expression;
	(void)function;
	(void)file;
	(void)line;
	(void)reserved;
	ReportCurrentState(InvalidParameterCode, L"ネイティブ側のCRT関数への不正な引数");

}
/// <summary>
/// 今の位置で例外を作り、書き出し用のThreadへ報告を頼んでから終了する。
/// </summary>
/// <param name="code">記録する例外コード</param>
/// <param name="reason">起きた事の説明</param>
void CrashReporter::ReportCurrentState(DWORD code, const wchar_t *reason) {

	CONTEXT context = {};
	RtlCaptureContext(&context);
	EXCEPTION_RECORD record = {};
	record.ExceptionCode = code;
	record.ExceptionAddress = reinterpret_cast<void *>(context.Rip);
	EXCEPTION_POINTERS pointers = {&record, &context};
	if (s_requestEvent == nullptr) {

		__fastfail(FAST_FAIL_FATAL_APP_EXIT);

	}
	RequestReport(&pointers, reason);

}
/// <summary>
/// 書き出し用のThreadへ報告を頼み、終わるまで待ってから終了する。
/// </summary>
/// <param name="exceptionPointers">例外の記録とCPUの状態</param>
/// <param name="reason">起きた事の説明</param>
void CrashReporter::RequestReport(EXCEPTION_POINTERS *exceptionPointers, const wchar_t *reason) {

	// 2つ目以降のThreadは、最初の報告がプロセスを終わらせるまで止めておく。
	if (InterlockedExchange(&s_reporting, 1) != 0) {

		for (;;) {

			Sleep(INFINITE);

		}

	}

	// 例外の記録を写してから書き出し用のThreadを起こし、ダイアログを閉じるまで待つ。
	s_record = *exceptionPointers->ExceptionRecord;
	s_context = *exceptionPointers->ContextRecord;
	s_pointers = {&s_record, &s_context};
	s_threadId = GetCurrentThreadId();
	s_reason = reason;
	SetEvent(s_requestEvent);
	WaitForSingleObject(s_finishedEvent, INFINITE);
	TerminateProcess(GetCurrentProcess(), s_record.ExceptionCode);
	__fastfail(FAST_FAIL_FATAL_APP_EXIT);

}
/// <summary>
/// 報告の依頼を待ち、ログ・ダンプ・ダイアログを出す。例外を起こしたThreadとは別のStackで動く。
/// </summary>
/// <param name="parameter">未使用</param>
/// <returns>未使用</returns>
DWORD WINAPI CrashReporter::ReporterThread(void *parameter) {

	(void)parameter;
	WaitForSingleObject(s_requestEvent, INFINITE);

	// C#側のログと同じ名前の付け方にして、同じフォルダーへ並べる。
	SYSTEMTIME time = {};
	GetLocalTime(&time);
	wchar_t logPath[MAX_PATH] = {};
	wchar_t dumpPath[MAX_PATH] = {};
	swprintf_s(logPath, L"%scrash-%04u%02u%02u-%02u%02u%02u-%03u.txt", s_directory, time.wYear, time.wMonth, time.wDay,
		time.wHour, time.wMinute, time.wSecond, time.wMilliseconds);
	swprintf_s(dumpPath, L"%scrash-%04u%02u%02u-%02u%02u%02u-%03u.dmp", s_directory, time.wYear, time.wMonth, time.wDay,
		time.wHour, time.wMinute, time.wSecond, time.wMilliseconds);
	const bool logWritten = WriteLog(logPath);
	const bool dumpWritten = WriteDump(dumpPath);

	// C#側のエラーと同じ見出しで、エラーコードと保存先を知らせる。
	wchar_t message[2048] = {};
	swprintf_s(message, L"処理を続けられないエラーが発生しました。\nエラーコード: 0x%08X（%s）\n\n%s%s%s%s",
		s_record.ExceptionCode, DescribeCode(s_record.ExceptionCode),
		logWritten || dumpWritten ? L"詳細を次のファイルへ保存しました:\n" : L"詳細のファイルを保存できませんでした。",
		logWritten ? logPath : L"", logWritten && dumpWritten ? L"\n" : L"", dumpWritten ? dumpPath : L"");
	OutputDebugStringW(message);
	wchar_t title[160] = {};
	swprintf_s(title, L"%s エラー", s_applicationName);
	MessageBoxW(nullptr, message, title, MB_OK | MB_ICONERROR | MB_TOPMOST | MB_SETFOREGROUND);
	SetEvent(s_finishedEvent);
	return 0;

}
/// <summary>
/// 例外の記録・Module・呼出し履歴・PCの情報をテキストで書く。
/// </summary>
/// <param name="path">書くファイルのパス</param>
/// <returns>書けたらtrue</returns>
bool CrashReporter::WriteLog(const wchar_t *path) {

	HANDLE file = CreateFileW(path, GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
	if (file == INVALID_HANDLE_VALUE) {

		return false;

	}
	DWORD written = 0;
	const unsigned char bom[] = {0xEF, 0xBB, 0xBF};
	WriteFile(file, bom, sizeof(bom), &written, nullptr);

	// 何が起きたか。
	SYSTEMTIME time = {};
	GetLocalTime(&time);
	wchar_t exePath[MAX_PATH] = {};
	GetModuleFileNameW(nullptr, exePath, MAX_PATH);
	WriteLine(file, L"%s %s", s_applicationName, s_reason);
	WriteLine(file, L"時刻: %04u-%02u-%02u %02u:%02u:%02u", time.wYear, time.wMonth, time.wDay, time.wHour, time.wMinute, time.wSecond);
	WriteLine(file, L"実行ファイル: %s", exePath);
#ifdef _DEBUG
	WriteLine(file, L"ビルド構成: Debug");
#else
	WriteLine(file, L"ビルド構成: Release");
#endif
	WriteLine(file, L"エラーコード: 0x%08X（%s）", s_record.ExceptionCode, DescribeCode(s_record.ExceptionCode));
	wchar_t moduleName[MAX_PATH] = {};
	std::uintptr_t offset = 0;
	if (FindModule(s_record.ExceptionAddress, moduleName, MAX_PATH, offset)) {

		WriteLine(file, L"起きた場所: %s+0x%llX（0x%p）", moduleName, static_cast<unsigned long long>(offset), s_record.ExceptionAddress);

	} else {

		WriteLine(file, L"起きた場所: 0x%p", s_record.ExceptionAddress);

	}
	if (s_record.ExceptionCode == EXCEPTION_ACCESS_VIOLATION && s_record.NumberParameters >= 2) {

		const ULONG_PTR kind = s_record.ExceptionInformation[0];
		const wchar_t *action = kind == 0 ? L"読み込み" : kind == 1 ? L"書き込み" : L"実行";
		WriteLine(file, L"アクセス: 0x%p の%s", reinterpret_cast<void *>(s_record.ExceptionInformation[1]), action);

	}
	WriteLine(file, L"スレッドID: %lu", s_threadId);

	// 実行していたPCの状態。
	using RtlGetVersionFunction = LONG(WINAPI *)(OSVERSIONINFOW *);
	OSVERSIONINFOW version = {sizeof(version)};
	const auto rtlGetVersion = reinterpret_cast<RtlGetVersionFunction>(GetProcAddress(GetModuleHandleW(L"ntdll.dll"), "RtlGetVersion"));
	if (rtlGetVersion != nullptr && rtlGetVersion(&version) == 0) {

		WriteLine(file, L"OS: Windows %lu.%lu.%lu", version.dwMajorVersion, version.dwMinorVersion, version.dwBuildNumber);

	}
	SYSTEM_INFO system = {};
	GetSystemInfo(&system);
	WriteLine(file, L"CPU論理コア数: %lu", system.dwNumberOfProcessors);
	PROCESS_MEMORY_COUNTERS memory = {sizeof(memory)};
	if (K32GetProcessMemoryInfo(GetCurrentProcess(), &memory, sizeof(memory))) {

		WriteLine(file, L"使用メモリ: %llu MB（確保 %llu MB）", static_cast<unsigned long long>(memory.WorkingSetSize / (1024 * 1024)),
			static_cast<unsigned long long>(memory.PagefileUsage / (1024 * 1024)));

	}
	MEMORYSTATUSEX status = {sizeof(status)};
	if (GlobalMemoryStatusEx(&status)) {

		WriteLine(file, L"空き物理メモリ: %llu MB / %llu MB", status.ullAvailPhys / (1024 * 1024), status.ullTotalPhys / (1024 * 1024));

	}

	// 呼出し履歴。PDBがexeの隣にあれば関数名と行番号も書く。JITのコードの所で辿れなくなる事がある。
	WriteLine(file, L"");
	WriteLine(file, L"[呼出し履歴]");
	HANDLE process = GetCurrentProcess();
	SymSetOptions(SYMOPT_UNDNAME | SYMOPT_DEFERRED_LOADS | SYMOPT_LOAD_LINES | SYMOPT_FAIL_CRITICAL_ERRORS | SYMOPT_NO_PROMPTS);
	const bool symbols = SymInitializeW(process, s_directory[0] == L'\0' ? nullptr : s_directory, TRUE) != FALSE;
	CONTEXT context = s_context;
	STACKFRAME64 frame = {};
	frame.AddrPC.Offset = context.Rip;
	frame.AddrPC.Mode = AddrModeFlat;
	frame.AddrFrame.Offset = context.Rbp;
	frame.AddrFrame.Mode = AddrModeFlat;
	frame.AddrStack.Offset = context.Rsp;
	frame.AddrStack.Mode = AddrModeFlat;
	HANDLE thread = OpenThread(THREAD_ALL_ACCESS, FALSE, s_threadId);
	for (int index = 0; index < MaximumFrames; ++index) {

		if (!StackWalk64(IMAGE_FILE_MACHINE_AMD64, process, thread, &frame, &context, nullptr,
			SymFunctionTableAccess64, SymGetModuleBase64, nullptr)) {

			break;

		}
		const DWORD64 address = frame.AddrPC.Offset;
		if (address == 0) {

			break;

		}
		wchar_t frameModule[MAX_PATH] = {};
		std::uintptr_t frameOffset = 0;
		if (!FindModule(reinterpret_cast<const void *>(address), frameModule, MAX_PATH, frameOffset)) {

			// C#のメソッドなどJITが作ったコードはModuleに属さないので、アドレスだけを書く。
			WriteLine(file, L"%2d  0x%016llX  (Moduleなし: C#などJITのコード)", index, static_cast<unsigned long long>(address));
			continue;

		}
		alignas(SYMBOL_INFOW) unsigned char symbolBuffer[sizeof(SYMBOL_INFOW) + 256 * sizeof(wchar_t)] = {};
		SYMBOL_INFOW *symbol = reinterpret_cast<SYMBOL_INFOW *>(symbolBuffer);
		symbol->SizeOfStruct = sizeof(SYMBOL_INFOW);
		symbol->MaxNameLen = 256;
		DWORD64 displacement = 0;
		IMAGEHLP_LINEW64 line = {sizeof(line)};
		DWORD lineDisplacement = 0;
		if (symbols && SymFromAddrW(process, address, &displacement, symbol)) {

			if (SymGetLineFromAddrW64(process, address, &lineDisplacement, &line)) {

				WriteLine(file, L"%2d  %s+0x%llX  %s  (%s:%lu)", index, frameModule, static_cast<unsigned long long>(frameOffset), symbol->Name,
					line.FileName, line.LineNumber);

			} else {

				WriteLine(file, L"%2d  %s+0x%llX  %s", index, frameModule, static_cast<unsigned long long>(frameOffset), symbol->Name);

			}

		} else {

			WriteLine(file, L"%2d  %s+0x%llX", index, frameModule, static_cast<unsigned long long>(frameOffset));

		}

	}
	if (thread != nullptr) {

		CloseHandle(thread);

	}
	if (symbols) {

		SymCleanup(process);

	}
	CloseHandle(file);
	return true;

}
/// <summary>
/// 例外の時点のダンプを書く。
/// </summary>
/// <param name="path">書くファイルのパス</param>
/// <returns>書けたらtrue</returns>
bool CrashReporter::WriteDump(const wchar_t *path) {

	HANDLE file = CreateFileW(path, GENERIC_WRITE, 0, nullptr, CREATE_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
	if (file == INVALID_HANDLE_VALUE) {

		return false;

	}
	MINIDUMP_EXCEPTION_INFORMATION exception = {s_threadId, &s_pointers, FALSE};
	const MINIDUMP_TYPE type = static_cast<MINIDUMP_TYPE>(MiniDumpNormal | MiniDumpWithThreadInfo | MiniDumpWithUnloadedModules);
	const bool written = MiniDumpWriteDump(GetCurrentProcess(), GetCurrentProcessId(), file, type, &exception, nullptr, nullptr) != FALSE;
	CloseHandle(file);
	if (!written) {

		DeleteFileW(path);

	}
	return written;

}
/// <summary>
/// 例外コードを日本語の短い説明にする。
/// </summary>
/// <param name="code">例外コード</param>
/// <returns>説明</returns>
const wchar_t *CrashReporter::DescribeCode(DWORD code) {

	switch (code) {

	case EXCEPTION_ACCESS_VIOLATION:
		return L"不正なメモリアクセス";
	case EXCEPTION_STACK_OVERFLOW:
		return L"スタックの溢れ";
	case EXCEPTION_ILLEGAL_INSTRUCTION:
	case EXCEPTION_PRIV_INSTRUCTION:
		return L"実行できない命令";
	case EXCEPTION_INT_DIVIDE_BY_ZERO:
		return L"整数の0除算";
	case EXCEPTION_IN_PAGE_ERROR:
		return L"ページの読み込みの失敗";
	case EXCEPTION_DATATYPE_MISALIGNMENT:
		return L"データの位置合わせの違反";
	case EXCEPTION_ARRAY_BOUNDS_EXCEEDED:
		return L"配列の範囲外";
	case HeapCorruptionCode:
		return L"ヒープの破損";
	case AbortCode:
		return L"強制終了";
	case InvalidParameterCode:
		return L"CRT関数への不正な引数";
	default:
		return L"その他の例外";

	}

}
/// <summary>
/// 報告の対象にする、続けられない種類の例外コードかを返す。
/// </summary>
/// <param name="code">例外コード</param>
/// <returns>対象ならtrue</returns>
bool CrashReporter::IsFatalCode(DWORD code) {

	switch (code) {

	case EXCEPTION_ACCESS_VIOLATION:
	case EXCEPTION_STACK_OVERFLOW:
	case EXCEPTION_ILLEGAL_INSTRUCTION:
	case EXCEPTION_PRIV_INSTRUCTION:
	case EXCEPTION_INT_DIVIDE_BY_ZERO:
	case EXCEPTION_IN_PAGE_ERROR:
	case EXCEPTION_DATATYPE_MISALIGNMENT:
	case EXCEPTION_ARRAY_BOUNDS_EXCEEDED:
	case HeapCorruptionCode:
		return true;
	default:
		return false;

	}

}
/// <summary>
/// アドレスが、.NETの実行時コード以外のネイティブのModuleの中かを返す。
/// JITのコード（Moduleなし）・.NETのアセンブリ・exe本体（単一ファイルの.NETの実行環境）は除く。
/// </summary>
/// <param name="address">例外が起きたアドレス</param>
/// <returns>ネイティブのModuleの中ならtrue</returns>
bool CrashReporter::IsNativeAddress(void *address) {

	// .NETは管理側のnull参照などをハードウェア例外として受けて例外へ直すため、その範囲を除く。
	HMODULE module = nullptr;
	if (!GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
		static_cast<LPCWSTR>(address), &module) || module == GetModuleHandleW(nullptr)) {

		return false;

	}

	// .NETのアセンブリ（CLRヘッダーを持つPE）を除く。
	const auto *dos = reinterpret_cast<const IMAGE_DOS_HEADER *>(module);
	const auto *nt = reinterpret_cast<const IMAGE_NT_HEADERS64 *>(reinterpret_cast<const unsigned char *>(module) + dos->e_lfanew);
	if (nt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_COM_DESCRIPTOR].VirtualAddress != 0) {

		return false;

	}

	// .NETの実行環境のDLL（単一ファイルでない時）を除く。
	wchar_t path[MAX_PATH] = {};
	GetModuleFileNameW(module, path, MAX_PATH);
	const wchar_t *fileName = wcsrchr(path, L'\\');
	fileName = fileName == nullptr ? path : fileName + 1;
	return _wcsicmp(fileName, L"coreclr.dll") != 0 && _wcsicmp(fileName, L"clrjit.dll") != 0;

}
