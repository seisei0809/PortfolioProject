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
	/// Windowを作る前の状態で作る。
	/// </summary>
	WindowSystem() = default;
	/// <summary>
	/// Window Systemを破棄する。
	/// </summary>
	~WindowSystem();
	/// <summary>
	/// Window SystemのCopyを禁止する。
	/// </summary>
	WindowSystem(const WindowSystem &) = delete;
	/// <summary>
	/// Window SystemのCopy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	WindowSystem &operator=(const WindowSystem &) = delete;
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	/// <param name="settings">Initializeへ適用する設定Data</param>
	void Initialize(const CoreBuildSettings &settings);
	/// <summary>
	/// 所有するResourceを終了処理して解放する。
	/// </summary>
	void Shutdown();
	/// <summary>
	/// Eventsを処理する。
	/// </summary>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool PumpEvents();
	/// <summary>
	/// 非Active・最小化中はMessageを処理しながら待ち、描画を再開できるまでFrameを休止する。
	/// </summary>
	/// <returns>Windowを閉じた場合はfalse、Frameを再開できる場合はtrue</returns>
	bool WaitUntilActive();
	/// <summary>
	/// GPU完了EventとWindow Messageを同時に待ち、届いたMessageを処理する。
	/// </summary>
	/// <param name="eventHandle">完了を待つEvent Handle</param>
	/// <param name="timeoutMilliseconds">Device状態を再確認するまでの最大待ち時間</param>
	/// <returns>Eventが完了した場合はtrue、Message処理またはTimeoutの場合はfalse</returns>
	bool WaitForEvent(HANDLE eventHandle, DWORD timeoutMilliseconds);
	/// <summary>
	/// Cursor Lock状態を設定する。
	/// </summary>
	/// <param name="locked">Window中央へ固定して非表示にする場合はtrue</param>
	void SetCursorLocked(bool locked);
	/// <summary>
	/// Cursor Lock要求中か返す。
	/// </summary>
	/// <returns>Cursor Lock要求中ならtrue</returns>
	bool IsCursorLocked() const;
	/// <summary>
	/// 初回Present完了後にWindowを一度だけ表示し、未Clear Windowを見せない。
	/// </summary>
	void ShowAfterFirstPresent();
	/// <summary>
	/// WindowedのClient Sizeを変更する。
	/// </summary>
	/// <param name="width">Client領域の横幅</param>
	/// <param name="height">Client領域の縦幅</param>
	void SetWindowSize(std::uint32_t width, std::uint32_t height);
	/// <summary>
	/// 描画領域の大きさを返す。最小化中は直前の有効な大きさを返す。
	/// 最小化への遷移中は、UI計算用に直前の非Zero Sizeを返す。
	/// </summary>
	/// <param name="width">対象の横幅</param>
	/// <param name="height">対象の縦幅</param>
	void GetClientSize(std::uint32_t &width, std::uint32_t &height) const;
	/// <summary>
	/// Borderless Fullscreenへ遷移し、必要なRuntime状態を設定する。
	/// </summary>
	void EnterBorderlessFullscreen();
	/// <summary>
	/// 現在の表示状態を保ち、Borderless遷移前の枠と位置へ戻す。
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
	/// <summary>
	/// Window Focusに応じてCursor Lockの実状態を更新する。
	/// </summary>
	void ApplyCursorLockState();

	// 作ったWindowのHandle。
	HWND m_window = nullptr;
	// このWindow専用に登録したClass名を保持する。
	std::wstring m_windowClassName;
	// Windowが参照する大きいIconを所有する。
	HICON m_largeIcon = nullptr;
	// Title Bar用の小さいIconを所有する。
	HICON m_smallIcon = nullptr;
	// Fullscreenにする前のWindowの位置と大きさ。戻す時に使う。
	RECT m_windowedRect{};
	// Fullscreenにする前のWindowのStyle。戻す時に使う。
	LONG_PTR m_windowedStyle = 0;
	// 枠なしの全画面表示か。
	bool m_borderlessFullscreen = false;
	// 表示しているか。
	bool m_visible = false;
	// Cursor Lock要求中かを保持する。
	bool m_cursorLocked = false;
	// Cursor LockをWindowへ実適用中かを保持する。
	bool m_cursorLockApplied = false;
	// WM_QUITを受け取った後も終了要求を失わないよう保持する。
	bool m_quitRequested = false;
	// 最小化中もUIのScaleをZeroにしないため、直前の有効なClient幅を保持する。
	mutable std::uint32_t m_lastClientWidth = 0;
	// 最小化中もUIのScaleをZeroにしないため、直前の有効なClient高さを保持する。
	mutable std::uint32_t m_lastClientHeight = 0;

};
