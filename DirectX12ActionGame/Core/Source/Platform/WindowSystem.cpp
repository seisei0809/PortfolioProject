#include "pch.h"

#include "WindowSystem.h"

#include "AssetPack.h"
#include "CoreBuildSettings.h"
#include "CoreUtilities.h"
#include "DebugUi.h"
#include "InputManager.h"

namespace {

// 登録するWindow Classの名前の元。WindowSystemごとに番号を足す。
constexpr wchar_t WindowClassName[] = L"Seisei3DActionCoreWindowClass";
// Windowed時に使用する固定Size Window Styleを保持する。
constexpr DWORD WindowedStyle = WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX;

/// <summary>
/// Win32 Cursor表示Counterを指定状態へ揃える。
/// </summary>
/// <param name="visible">表示する場合はtrue</param>
void SetCursorVisible(bool visible) {

	if (visible) {

		while (ShowCursor(TRUE) < 0) {

		}

	} else {

		while (ShowCursor(FALSE) >= 0) {

		}

	}

}

/// <summary>
/// Win32 Windowへ届いたMessageをEngine Input / Close処理へ転送する。
/// </summary>
/// <param name="hwnd">描画対象Win32 WindowのHWND</param>
/// <param name="message">Win32のメッセージ識別子</param>
/// <param name="wparam">Win32 MessageのWPARAM</param>
/// <param name="lparam">Win32 MessageのLPARAM</param>
/// <returns>Win32 Window Messageの処理結果を返す。</returns>
LRESULT CALLBACK WindowProc(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam) {

	if (message == WM_INPUT) {

		InputManager::HandleRawInput(lparam);
		return DefWindowProc(hwnd, message, wparam, lparam);

	}

	if (DebugUi::HandleWindowMessage(hwnd, message, wparam, lparam)) {

		return 1;

	}

	switch (message) {

	case WM_DESTROY:
		PostQuitMessage(0);
		return 0;
	default:
		return DefWindowProc(hwnd, message, wparam, lparam);

	}

}

/// <summary>
/// Pack内のPNGからWindows用Iconを作る。呼出側がDestroyIconで解放する。
/// </summary>
/// <param name="logicalPath">Pack内のPNG Path</param>
/// <param name="width">Iconの横幅</param>
/// <param name="height">Iconの縦幅</param>
/// <returns>新しく所有するIcon Handle</returns>
HICON CreatePackedIcon(const std::string &logicalPath, int width, int height) {

	const AssetView image = AssetStore::Read(CoreUtilities::PathFromUtf8(logicalPath));
	constexpr std::array<std::uint8_t, 8> PngSignature = {137, 80, 78, 71, 13, 10, 26, 10};
	if (image.size < PngSignature.size() || image.size > std::numeric_limits<DWORD>::max() ||
	    !std::equal(PngSignature.begin(), PngSignature.end(), image.data)) {

		throw std::invalid_argument("ウィンドウアイコンにはPNGの画像データが必要です: " + logicalPath);

	}
	// PNG Resourceを直接変換し、GPUやCOMの初期化前にIconを用意する。
	std::vector<std::uint8_t> iconData(image.data, image.data + image.size);
	const HICON icon = CreateIconFromResourceEx(iconData.data(), static_cast<DWORD>(iconData.size()), TRUE, 0x00030000,
	                                            width, height, LR_DEFAULTCOLOR);
	CoreUtilities::CheckWin32Result(icon != nullptr, "CreateIconFromResourceEx");
	return icon;

}

/// <summary>
/// Windowを作る。最初の描画が済むまで表示しない。
/// </summary>
/// <param name="settings">CreateMainWindowへ適用する設定Data</param>
/// <param name="className">このWindowSystemが所有するClass名</param>
/// <param name="largeIcon">Window ClassとWindowが参照する大きいIcon</param>
/// <param name="smallIcon">Window ClassとWindowが参照する小さいIcon</param>
/// <returns>生成したMain Windowを返す。</returns>
HWND CreateMainWindow(const CoreBuildSettings &settings, const std::wstring &className, HICON largeIcon,
                      HICON smallIcon) {

	HINSTANCE instance = GetModuleHandle(nullptr);

	WNDCLASSEX windowClass{};
	windowClass.cbSize = sizeof(WNDCLASSEX);
	windowClass.style = CS_HREDRAW | CS_VREDRAW;
	windowClass.lpfnWndProc = WindowProc;
	windowClass.hInstance = instance;
	windowClass.hCursor = LoadCursor(nullptr, IDC_ARROW);
	windowClass.lpszClassName = className.c_str();
	windowClass.hIcon = largeIcon;
	windowClass.hIconSm = smallIcon;

	if (RegisterClassEx(&windowClass) == 0 && GetLastError() != ERROR_CLASS_ALREADY_EXISTS) {

		CoreUtilities::CheckWin32Result(FALSE, "RegisterClassEx");

	}

	RECT windowRect{0, 0, static_cast<LONG>(settings.windowWidth), static_cast<LONG>(settings.windowHeight)};
	CoreUtilities::CheckWin32Result(AdjustWindowRect(&windowRect, WindowedStyle, FALSE), "AdjustWindowRect");

	const int windowWidth = windowRect.right - windowRect.left;
	const int windowHeight = windowRect.bottom - windowRect.top;
	const std::wstring title = CoreUtilities::Utf8ToWideString(settings.windowTitle);

	return CreateWindowEx(0, className.c_str(), title.c_str(), WindowedStyle, CW_USEDEFAULT, CW_USEDEFAULT, windowWidth,
	                      windowHeight, nullptr, nullptr, instance, nullptr);

}

} // namespace

/// <summary>
/// Window Systemを破棄する。
/// </summary>
WindowSystem::~WindowSystem() {

	Shutdown();

}

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
/// <param name="settings">Initializeへ適用する設定Data</param>
void WindowSystem::Initialize(const CoreBuildSettings &settings) {

	if (m_window != nullptr) {

		throw std::runtime_error("WindowSystemはすでに初期化されています。");

	}
	if (!settings.windowIcon.empty()) {

		m_largeIcon = CreatePackedIcon(settings.windowIcon, GetSystemMetrics(SM_CXICON), GetSystemMetrics(SM_CYICON));
		m_smallIcon =
		    CreatePackedIcon(settings.windowIcon, GetSystemMetrics(SM_CXSMICON), GetSystemMetrics(SM_CYSMICON));

	}
	// Class側も同じIconを参照させ、複数のRuntimeでHandleの寿命を共有しない。
	m_windowClassName = WindowClassName + std::wstring(L"_") + std::to_wstring(reinterpret_cast<std::uintptr_t>(this));
	m_window = CreateMainWindow(settings, m_windowClassName, m_largeIcon, m_smallIcon);
	CoreUtilities::CheckWin32Result(m_window != nullptr, "CreateWindowEx");
	if (m_largeIcon != nullptr) {

		SendMessage(m_window, WM_SETICON, ICON_BIG, reinterpret_cast<LPARAM>(m_largeIcon));
		SendMessage(m_window, WM_SETICON, ICON_SMALL, reinterpret_cast<LPARAM>(m_smallIcon));

	}
	m_quitRequested = false;
	m_lastClientWidth = settings.windowWidth;
	m_lastClientHeight = settings.windowHeight;

	RAWINPUTDEVICE rawMouse{};
	rawMouse.usUsagePage = 0x01;
	rawMouse.usUsage = 0x02;
	rawMouse.dwFlags = 0;
	rawMouse.hwndTarget = m_window;
	CoreUtilities::CheckWin32Result(RegisterRawInputDevices(&rawMouse, 1, sizeof(rawMouse)),
	                                "RegisterRawInputDevices mouse");
	m_visible = false;
	m_cursorLocked = false;
	m_cursorLockApplied = false;

}

/// <summary>
/// 所有するResourceを終了処理して解放する。
/// </summary>
void WindowSystem::Shutdown() {

	m_cursorLocked = false;
	ApplyCursorLockState();
	if (m_window != nullptr && IsWindow(m_window)) {

		DestroyWindow(m_window);

	}
	m_window = nullptr;
	// Classも解除してからIconを解放し、次のRuntimeへ無効なHandleを残さない。
	if (!m_windowClassName.empty()) {

		UnregisterClass(m_windowClassName.c_str(), GetModuleHandle(nullptr));
		m_windowClassName.clear();

	}
	if (m_largeIcon != nullptr) {

		DestroyIcon(m_largeIcon);
		m_largeIcon = nullptr;

	}
	if (m_smallIcon != nullptr) {

		DestroyIcon(m_smallIcon);
		m_smallIcon = nullptr;

	}
	m_borderlessFullscreen = false;
	m_visible = false;
	m_cursorLocked = false;
	m_cursorLockApplied = false;
	m_windowedRect = {};
	m_windowedStyle = 0;

}

/// <summary>
/// Eventsを処理する。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool WindowSystem::PumpEvents() {

	MSG message{};
	while (PeekMessage(&message, nullptr, 0, 0, PM_REMOVE)) {

		if (message.message == WM_QUIT) {

			m_quitRequested = true;
			continue;

		}
		TranslateMessage(&message);
		DispatchMessage(&message);

	}
	ApplyCursorLockState();
	return !m_quitRequested;

}

/// <summary>
/// 非Active・最小化中はMessageを処理しながら待ち、描画を再開できるまでFrameを休止する。
/// </summary>
/// <returns>Windowを閉じた場合はfalse、Frameを再開できる場合はtrue</returns>
bool WindowSystem::WaitUntilActive() {

	while (PumpEvents()) {

		// 非表示の初回FrameはPresentを済ませてからWindowを表示する。
		// 背面・最小化中はGPUへ仕事を追加せず、Activation / Closeで直ちに起きる。
		if (!m_visible || (GetForegroundWindow() == m_window && !IsIconic(m_window))) {

			return true;

		}
		const DWORD waitResult = MsgWaitForMultipleObjectsEx(0, nullptr, INFINITE, QS_ALLINPUT, MWMO_INPUTAVAILABLE);
		CoreUtilities::CheckWin32Result(waitResult != WAIT_FAILED, "Wait for window activation");

	}
	return false;

}

/// <summary>
/// GPU完了EventとWindow Messageを同時に待ち、届いたMessageを処理する。
/// </summary>
/// <param name="eventHandle">完了を待つEvent Handle</param>
/// <param name="timeoutMilliseconds">Device状態を再確認するまでの最大待ち時間</param>
/// <returns>Eventが完了した場合はtrue、Message処理またはTimeoutの場合はfalse</returns>
bool WindowSystem::WaitForEvent(HANDLE eventHandle, DWORD timeoutMilliseconds) {

	const DWORD waitResult =
	    MsgWaitForMultipleObjectsEx(1, &eventHandle, timeoutMilliseconds, QS_ALLINPUT, MWMO_INPUTAVAILABLE);
	CoreUtilities::CheckWin32Result(waitResult != WAIT_FAILED, "Wait for GPU event or window messages");
	if (waitResult == WAIT_OBJECT_0 + 1) {

		// Quitを保持して次のCore_PumpEventsへ渡す。GPU完了前にAllocatorを再利用しない。
		PumpEvents();

	}
	return waitResult == WAIT_OBJECT_0;

}

/// <summary>
/// Cursor Lock状態を設定する。
/// </summary>
/// <param name="locked">Window中央へ固定して非表示にする場合はtrue</param>
void WindowSystem::SetCursorLocked(bool locked) {

	if (m_cursorLocked == locked) {

		ApplyCursorLockState();
		return;

	}
	m_cursorLocked = locked;
	ApplyCursorLockState();

}

/// <summary>
/// Cursor Lock要求中か返す。
/// </summary>
/// <returns>Cursor Lock要求中ならtrue</returns>
bool WindowSystem::IsCursorLocked() const {

	return m_cursorLocked;

}

/// <summary>
/// Window Focusに応じてCursor Lockの実状態を更新する。
/// </summary>
void WindowSystem::ApplyCursorLockState() {

	const bool shouldApply =
	    m_cursorLocked && m_window != nullptr && IsWindow(m_window) && GetForegroundWindow() == m_window;
	if (!shouldApply) {

		if (m_cursorLockApplied) {

			ClipCursor(nullptr);
			SetCursorVisible(true);
			m_cursorLockApplied = false;

		}
		return;

	}

	RECT clientRect{};
	CoreUtilities::CheckWin32Result(GetClientRect(m_window, &clientRect), "GetClientRect for cursor lock");
	POINT clientPoints[2] = {{clientRect.left, clientRect.top}, {clientRect.right, clientRect.bottom}};
	SetLastError(ERROR_SUCCESS);
	const int mappedPoints = MapWindowPoints(m_window, nullptr, clientPoints, 2);
	CoreUtilities::CheckWin32Result(mappedPoints != 0 || GetLastError() == ERROR_SUCCESS,
	                                "MapWindowPoints for cursor lock");
	RECT screenRect{clientPoints[0].x, clientPoints[0].y, clientPoints[1].x, clientPoints[1].y};
	CoreUtilities::CheckWin32Result(ClipCursor(&screenRect), "ClipCursor lock");

	const int centerX = screenRect.left + (screenRect.right - screenRect.left) / 2;
	const int centerY = screenRect.top + (screenRect.bottom - screenRect.top) / 2;
	CoreUtilities::CheckWin32Result(SetCursorPos(centerX, centerY), "SetCursorPos lock");

	if (!m_cursorLockApplied) {

		SetCursorVisible(false);
		m_cursorLockApplied = true;

	}

}

/// <summary>
/// 初回Present完了後にWindowを一度だけ表示し、未Clear Windowを見せない。
/// </summary>
void WindowSystem::ShowAfterFirstPresent() {

	if (m_visible) {

		return;

	}
	CoreUtilities::CheckWin32Result(m_window != nullptr, "Show window handle");
	ShowWindow(m_window, SW_SHOWDEFAULT);
	UpdateWindow(m_window);
	m_visible = true;

}

/// <summary>
/// Windowedの描画領域の大きさを変更し、SwapChainを同期する。
/// </summary>
/// <param name="width">Client領域の横幅</param>
/// <param name="height">Client領域の縦幅</param>
void WindowSystem::SetWindowSize(std::uint32_t width, std::uint32_t height) {

	if (width < 640 || height < 360 || width > 7680 || height > 4320) {

		throw std::invalid_argument("ウィンドウの大きさが対応範囲外です。");

	}
	RECT bounds = {0, 0, static_cast<LONG>(width), static_cast<LONG>(height)};
	const DWORD style = static_cast<DWORD>(GetWindowLongPtr(m_window, GWL_STYLE));
	const DWORD extended = static_cast<DWORD>(GetWindowLongPtr(m_window, GWL_EXSTYLE));
	CoreUtilities::CheckWin32Result(AdjustWindowRectEx(&bounds, style, FALSE, extended),
	                                "AdjustWindowRectEx for runtime window size");
	MONITORINFO monitor{};
	monitor.cbSize = sizeof(monitor);
	CoreUtilities::CheckWin32Result(GetMonitorInfo(MonitorFromWindow(m_window, MONITOR_DEFAULTTONEAREST), &monitor),
	                                "GetMonitorInfo for runtime window size");
	const int x = monitor.rcWork.left +
	              std::max<LONG>(0, ((monitor.rcWork.right - monitor.rcWork.left) - (bounds.right - bounds.left)) / 2);
	const int y = monitor.rcWork.top +
	              std::max<LONG>(0, ((monitor.rcWork.bottom - monitor.rcWork.top) - (bounds.bottom - bounds.top)) / 2);
	// 検証済みの指定Sizeを使い、DefWindowProcの最大Track Sizeで描画領域を縮めない。
	CoreUtilities::CheckWin32Result(SetWindowPos(m_window, nullptr, x, y, bounds.right - bounds.left,
	                                             bounds.bottom - bounds.top,
	                                             SWP_NOZORDER | SWP_NOACTIVATE | SWP_NOSENDCHANGING),
	                                "SetWindowPos for runtime window size");

}

/// <summary>
/// 描画領域の大きさを返す。最小化中は直前の有効な大きさを返す。
/// </summary>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
void WindowSystem::GetClientSize(std::uint32_t &width, std::uint32_t &height) const {

	CoreUtilities::CheckWin32Result(m_window != nullptr, "GetClientSize window handle");
	RECT clientRect{};
	CoreUtilities::CheckWin32Result(GetClientRect(m_window, &clientRect), "GetClientRect");
	const LONG clientWidth = clientRect.right - clientRect.left;
	const LONG clientHeight = clientRect.bottom - clientRect.top;
	if (clientWidth > 0 && clientHeight > 0) {

		m_lastClientWidth = static_cast<std::uint32_t>(clientWidth);
		m_lastClientHeight = static_cast<std::uint32_t>(clientHeight);

	}
	// PumpEventsを抜けた直後に最小化されても、Render同期へFont Size 0を渡さない。
	width = m_lastClientWidth;
	height = m_lastClientHeight;

}

/// <summary>
/// Borderless Fullscreenへ遷移し、必要なRuntime状態を設定する。
/// </summary>
void WindowSystem::EnterBorderlessFullscreen() {

	if (m_borderlessFullscreen) {

		return;

	}
	CoreUtilities::CheckWin32Result(GetWindowRect(m_window, &m_windowedRect),
	                                "GetWindowRect before borderless fullscreen");

	m_windowedStyle = GetWindowLongPtr(m_window, GWL_STYLE);
	CoreUtilities::CheckWin32Result(m_windowedStyle != 0, "GetWindowLongPtr before borderless fullscreen");

	HMONITOR monitor = MonitorFromWindow(m_window, MONITOR_DEFAULTTONEAREST);
	CoreUtilities::CheckWin32Result(monitor != nullptr, "MonitorFromWindow for borderless fullscreen");
	MONITORINFO monitorInfo{};
	monitorInfo.cbSize = sizeof(MONITORINFO);
	CoreUtilities::CheckWin32Result(GetMonitorInfo(monitor, &monitorInfo), "GetMonitorInfo for borderless fullscreen");

	SetLastError(ERROR_SUCCESS);
	const LONG_PTR previousStyle =
	    SetWindowLongPtr(m_window, GWL_STYLE, m_windowedStyle & ~static_cast<LONG_PTR>(WS_OVERLAPPEDWINDOW));
	if (previousStyle == 0 && GetLastError() != ERROR_SUCCESS) {

		CoreUtilities::CheckWin32Result(FALSE, "SetWindowLongPtr for borderless fullscreen");

	}

	const RECT &monitorRect = monitorInfo.rcMonitor;
	CoreUtilities::CheckWin32Result(
	    SetWindowPos(m_window, HWND_TOP, monitorRect.left, monitorRect.top, monitorRect.right - monitorRect.left,
	                 monitorRect.bottom - monitorRect.top, SWP_FRAMECHANGED | SWP_NOOWNERZORDER),
	    "SetWindowPos for borderless fullscreen");
	m_borderlessFullscreen = true;

}

/// <summary>
/// 現在の表示状態を保ち、Borderless遷移前の枠と位置へ戻す。
/// </summary>
void WindowSystem::ExitBorderlessFullscreen() {

	if (!m_borderlessFullscreen) {

		return;

	}

	// 起動時の保存Styleは初回Present前でWS_VISIBLEを持たない。表示状態は過去値へ戻さない。
	const LONG_PTR visibility = GetWindowLongPtr(m_window, GWL_STYLE) & static_cast<LONG_PTR>(WS_VISIBLE);
	const LONG_PTR restoredStyle = (m_windowedStyle & ~static_cast<LONG_PTR>(WS_VISIBLE)) | visibility;
	SetLastError(ERROR_SUCCESS);
	const LONG_PTR previousStyle = SetWindowLongPtr(m_window, GWL_STYLE, restoredStyle);
	if (previousStyle == 0 && GetLastError() != ERROR_SUCCESS) {

		CoreUtilities::CheckWin32Result(FALSE, "SetWindowLongPtr after borderless fullscreen");

	}

	CoreUtilities::CheckWin32Result(SetWindowPos(m_window, HWND_NOTOPMOST, m_windowedRect.left, m_windowedRect.top,
	                                             m_windowedRect.right - m_windowedRect.left,
	                                             m_windowedRect.bottom - m_windowedRect.top,
	                                             SWP_FRAMECHANGED | SWP_NOOWNERZORDER),
	                                "SetWindowPos after borderless fullscreen");
	m_borderlessFullscreen = false;

}

/// <summary>
/// Borderless Fullscreenかどうかを確認する。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool WindowSystem::IsBorderlessFullscreen() const {

	return m_borderlessFullscreen;

}

/// <summary>
/// 所有中Win32 WindowのHWNDを返し、所有権は移さない。
/// </summary>
/// <returns>所有中WindowのHWNDを返す。</returns>
HWND WindowSystem::Handle() const {

	return m_window;

}
