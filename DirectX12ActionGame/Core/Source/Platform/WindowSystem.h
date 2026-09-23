#pragma once

#include <Core/CoreAPI.h>

struct CoreBuildSettings;

/// <summary>
/// Win32 Windowの生成、Message Pump、表示、Borderless Fullscreenを所有する。
/// DirectX12初期化中はWindowを非表示に保ち、Rendererの初回Present完了後に表示する。
/// </summary>
class WindowSystem final {
public:
	/// <summary>
	/// Window Systemを初期化する。
	/// </summary>
	WindowSystem() = default;
	/// <summary>
	/// Window Systemを破棄する。
	/// </summary>
	~WindowSystem();
	/// <summary>
	/// Window SystemのCopyを禁止する。
	/// </summary>
	WindowSystem(const WindowSystem&) = delete;
	/// <summary>
	/// Window SystemのCopy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	WindowSystem& operator=(const WindowSystem&) = delete;
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	/// <param name="settings">Initializeへ適用する設定Data</param>
	void Initialize(const CoreBuildSettings& settings);
	/// <summary>
	/// 所有するResourceを終了処理して解放する。
	/// </summary>
	void Shutdown();
	/// <summary>
	/// Eventsを処理する。
	/// </summary>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool PumpEvents() const;
	/// <summary>
	/// 初回Present完了後にWindowを一度だけ表示し、未Clear Windowを見せない。
	/// </summary>
	void ShowAfterFirstPresent();
	/// <summary>
	/// Client Sizeを取得する。
	/// </summary>
	/// <param name="width">対象の横幅</param>
	/// <param name="height">対象の縦幅</param>
	void GetClientSize(std::uint32_t& width, std::uint32_t& height) const;
	/// <summary>
	/// Borderless Fullscreenへ遷移し、必要なRuntime状態を設定する。
	/// </summary>
	void EnterBorderlessFullscreen();
	/// <summary>
	/// Borderless Fullscreenを終了し、遷移前の状態へ戻す。
	/// </summary>
	void ExitBorderlessFullscreen();
	/// <summary>
	/// Borderless Fullscreenかどうかを確認する。
	/// </summary>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsBorderlessFullscreen() const;
	/// <summary>
	/// 所有中Win32 WindowのHWNDを返し、所有権は移さない。
	/// </summary>
	/// <returns>所有中WindowのHWNDを返す。</returns>
	HWND Handle() const;
private:
	// Windowを保持する。
	HWND m_window = nullptr;
	// Windowed Rectを保持する。
	RECT m_windowedRect{};
	// Windowed Styleを保持する。
	LONG_PTR m_windowedStyle = 0;
	// Borderless Fullscreenかどうかを保持する。
	bool m_borderlessFullscreen = false;
	// Visibleかどうかを保持する。
	bool m_visible = false;

};
