#include "pch.h"

#include "WindowSystem.h"

#include "CoreBuildSettings.h"
#include "CoreUtilities.h"
#include "DebugUi.h"

namespace {

// Window Class Nameを保持する。
constexpr wchar_t WindowClassName[] = L"Seisei3DActionCoreWindowClass";
// Windowed時に使用する固定Size Window Styleを保持する。
constexpr DWORD WindowedStyle = WS_OVERLAPPED | WS_CAPTION | WS_SYSMENU | WS_MINIMIZEBOX;

/// <summary>
/// Win32 Windowへ届いたMessageをEngine Input / Close処理へ転送する。
/// </summary>
/// <param name="hwnd">描画対象Win32 WindowのHWND</param>
/// <param name="message">Win32 Message ID</param>
/// <param name="wparam">Win32 MessageのWPARAM</param>
/// <param name="lparam">Win32 MessageのLPARAM</param>
/// <returns>Win32 Window Messageの処理結果を返す。</returns>
LRESULT CALLBACK WindowProc(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam) {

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
/// Main Windowを生成する。
/// </summary>
/// <param name="settings">CreateMainWindowへ適用する設定Data</param>
/// <returns>生成したMain Windowを返す。</returns>
HWND CreateMainWindow(const CoreBuildSettings& settings) {

	HINSTANCE instance = GetModuleHandle(nullptr);

	WNDCLASSEX windowClass{};
	windowClass.cbSize = sizeof(WNDCLASSEX);
	windowClass.style = CS_HREDRAW | CS_VREDRAW;
	windowClass.lpfnWndProc = WindowProc;
	windowClass.hInstance = instance;
	windowClass.hCursor = LoadCursor(nullptr, IDC_ARROW);
	windowClass.lpszClassName = WindowClassName;

	if (RegisterClassEx(&windowClass) == 0 && GetLastError() != ERROR_CLASS_ALREADY_EXISTS) {

		CoreUtilities::CheckWin32Result(FALSE, "RegisterClassEx");

	}

	RECT windowRect{
		0,
		0,
		static_cast<LONG>(settings.windowWidth),
		static_cast<LONG>(settings.windowHeight)
		};
		CoreUtilities::CheckWin32Result(
			AdjustWindowRect(&windowRect, WindowedStyle, FALSE),
			"AdjustWindowRect");

	const int windowWidth = windowRect.right - windowRect.left;
	const int windowHeight = windowRect.bottom - windowRect.top;
	const std::wstring title = CoreUtilities::Utf8ToWideString(settings.windowTitle);

	return CreateWindowEx(
			0,
			WindowClassName,
			title.c_str(),
			WindowedStyle,
		CW_USEDEFAULT,
		CW_USEDEFAULT,
		windowWidth,
		windowHeight,
		nullptr,
		nullptr,
		instance,
		nullptr);

}

}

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
void WindowSystem::Initialize(const CoreBuildSettings& settings) {

	if (m_window != nullptr) {

		throw std::runtime_error("WindowSystem is already initialized.");

	}
	m_window = CreateMainWindow(settings);
	CoreUtilities::CheckWin32Result(m_window != nullptr, "CreateWindowEx");
	m_visible = false;

}

/// <summary>
/// 所有するResourceを終了処理して解放する。
/// </summary>
void WindowSystem::Shutdown() {

	if (m_window != nullptr && IsWindow(m_window)) {

		DestroyWindow(m_window);

	}
	m_window = nullptr;
	m_borderlessFullscreen = false;
	m_visible = false;
	m_windowedRect = {};
	m_windowedStyle = 0;

}

/// <summary>
/// Eventsを処理する。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool WindowSystem::PumpEvents() const{

	MSG message{};
	while (PeekMessage(&message, nullptr, 0, 0, PM_REMOVE)) {

		if (message.message == WM_QUIT) {

			return false;

		}
		TranslateMessage(&message);
		DispatchMessage(&message);

	}
	return true;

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
/// Client Sizeを取得する。
/// </summary>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
void WindowSystem::GetClientSize(std::uint32_t& width, std::uint32_t& height) const{

	CoreUtilities::CheckWin32Result(m_window != nullptr, "GetClientSize window handle");
	RECT clientRect{};
	CoreUtilities::CheckWin32Result(GetClientRect(m_window, &clientRect), "GetClientRect");
	width = static_cast<std::uint32_t>(std::max<LONG>(clientRect.right - clientRect.left, 0));
	height = static_cast<std::uint32_t>(std::max<LONG>(clientRect.bottom - clientRect.top, 0));

}

/// <summary>
/// Borderless Fullscreenへ遷移し、必要なRuntime状態を設定する。
/// </summary>
void WindowSystem::EnterBorderlessFullscreen() {

	if (m_borderlessFullscreen) {

		return;

	}
	CoreUtilities::CheckWin32Result(
		GetWindowRect(m_window, &m_windowedRect),
		"GetWindowRect before borderless fullscreen");

	m_windowedStyle = GetWindowLongPtr(m_window, GWL_STYLE);
	CoreUtilities::CheckWin32Result(
		m_windowedStyle != 0,
		"GetWindowLongPtr before borderless fullscreen");

	HMONITOR monitor = MonitorFromWindow(m_window, MONITOR_DEFAULTTONEAREST);
	CoreUtilities::CheckWin32Result(monitor != nullptr, "MonitorFromWindow for borderless fullscreen");
	MONITORINFO monitorInfo{};
	monitorInfo.cbSize = sizeof(MONITORINFO);
	CoreUtilities::CheckWin32Result(
		GetMonitorInfo(monitor, &monitorInfo),
		"GetMonitorInfo for borderless fullscreen");

	SetLastError(ERROR_SUCCESS);
	const LONG_PTR previousStyle = SetWindowLongPtr(
		m_window,
		GWL_STYLE,
		m_windowedStyle & ~static_cast<LONG_PTR>(WS_OVERLAPPEDWINDOW));
	if (previousStyle == 0 && GetLastError() != ERROR_SUCCESS) {

		CoreUtilities::CheckWin32Result(FALSE, "SetWindowLongPtr for borderless fullscreen");

	}

	const RECT& monitorRect = monitorInfo.rcMonitor;
	CoreUtilities::CheckWin32Result(
		SetWindowPos(
			m_window,
			HWND_TOP,
			monitorRect.left,
			monitorRect.top,
			monitorRect.right - monitorRect.left,
			monitorRect.bottom - monitorRect.top,
			SWP_FRAMECHANGED | SWP_NOOWNERZORDER),
		"SetWindowPos for borderless fullscreen");
	m_borderlessFullscreen = true;

}

/// <summary>
/// Borderless Fullscreenを終了し、遷移前の状態へ戻す。
/// </summary>
void WindowSystem::ExitBorderlessFullscreen() {

	if (!m_borderlessFullscreen) {

		return;

	}

	SetLastError(ERROR_SUCCESS);
	const LONG_PTR previousStyle = SetWindowLongPtr(m_window, GWL_STYLE, m_windowedStyle);
	if (previousStyle == 0 && GetLastError() != ERROR_SUCCESS) {

		CoreUtilities::CheckWin32Result(FALSE, "SetWindowLongPtr after borderless fullscreen");

	}

	CoreUtilities::CheckWin32Result(
		SetWindowPos(
			m_window,
			HWND_NOTOPMOST,
			m_windowedRect.left,
			m_windowedRect.top,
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
bool WindowSystem::IsBorderlessFullscreen() const{

	return m_borderlessFullscreen;

}

/// <summary>
/// 所有中Win32 WindowのHWNDを返し、所有権は移さない。
/// </summary>
/// <returns>所有中WindowのHWNDを返す。</returns>
HWND WindowSystem::Handle() const{

	return m_window;

}
