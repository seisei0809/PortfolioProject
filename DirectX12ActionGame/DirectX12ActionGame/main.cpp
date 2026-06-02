#include <Windows.h>

constexpr wchar_t kWindowClassName[] = L"DirectX12ActionGameWindowClass";
constexpr wchar_t kWindowTitle[] = L"DirectX12 Fairy Boss Game";
constexpr int kClientWidth = 1280;
constexpr int kClientHeight = 720;

LRESULT CALLBACK WindowProc(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam)
{
	switch (message)
	{
	case WM_DESTROY:
		PostQuitMessage(0);
		return 0;
	default:
		return DefWindowProc(hwnd, message, wparam, lparam);
	}
}

HWND CreateMainWindow()
{
	HINSTANCE instance = GetModuleHandle(nullptr);

	WNDCLASSEX windowClass{};
	windowClass.cbSize = sizeof(WNDCLASSEX);
	windowClass.style = CS_HREDRAW | CS_VREDRAW;
	windowClass.lpfnWndProc = WindowProc;
	windowClass.hInstance = instance;
	windowClass.hCursor = LoadCursor(nullptr, IDC_ARROW);
	windowClass.lpszClassName = kWindowClassName;

	RegisterClassEx(&windowClass);

	RECT windowRect{ 0, 0, kClientWidth, kClientHeight };
	AdjustWindowRect(&windowRect, WS_OVERLAPPEDWINDOW, FALSE);

	const int windowWidth = windowRect.right - windowRect.left;
	const int windowHeight = windowRect.bottom - windowRect.top;

	return CreateWindowEx(
		0,
		kWindowClassName,
		kWindowTitle,
		WS_OVERLAPPEDWINDOW,
		CW_USEDEFAULT,
		CW_USEDEFAULT,
		windowWidth,
		windowHeight,
		nullptr,
		nullptr,
		instance,
		nullptr);
}

int Run(int commandShow)
{
	HWND hwnd = CreateMainWindow();
	if (hwnd == nullptr)
	{
		return -1;
	}

	ShowWindow(hwnd, commandShow);
	UpdateWindow(hwnd);

	MSG message{};
	while (message.message != WM_QUIT)
	{
		if (PeekMessage(&message, nullptr, 0, 0, PM_REMOVE))
		{
			TranslateMessage(&message);
			DispatchMessage(&message);
		}
		else
		{
			// The game update and render loop will be called here.
		}
	}

	return static_cast<int>(message.wParam);
}

#ifdef _DEBUG
int main()
{
	return Run(SW_SHOWDEFAULT);
}
#else
int WINAPI wWinMain(HINSTANCE, HINSTANCE, PWSTR, int commandShow)
{
	return Run(commandShow);
}
#endif
