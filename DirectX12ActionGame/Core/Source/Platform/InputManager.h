#pragma once

#include <Core/CoreAPI.h>

/// <summary>
/// InputManagerが担当するResource一覧とLifecycleを一元管理する。
/// </summary>
class InputManager {
public:
	// 同時に扱えるGamepad Slot数（C APIのgamepadIndexは0からこの値未満）。
	static constexpr int MaxGamepadCount = 4;

	/// <summary>
	/// SDLのGamepad Subsystemを初期化し、入力状態を空にする。
	/// 初期化に失敗してもKeyboard / Mouseは使えるよう、例外にせずGamepadなしで続行する。
	/// </summary>
	static void Initialize();
	/// <summary>
	/// 接続中のGamepadを閉じ、SDLのGamepad Subsystemを終了する。
	/// </summary>
	static void Shutdown();
	/// <summary>
	/// 1Frame分の状態を更新する。
	/// </summary>
	/// <param name="windowHandle">入力を受け付けるGame WindowのHandle</param>
	static void Update(HWND windowHandle);
	/// <summary>
	/// 保持中のKeyboard / Mouse / Gamepad状態を初期化する。
	/// </summary>
	static void Reset();
	/// <summary>
	/// WM_INPUTで届いた相対Mouse移動量を次のFrame用に蓄積する。
	/// </summary>
	/// <param name="lparam">WM_INPUT Messageから受け取ったLPARAM</param>
	static void HandleRawInput(LPARAM lparam);
	/// <summary>
	/// Key Downかどうかを確認する。
	/// </summary>
	/// <param name="virtualKey">Win32 Virtual-Key Code</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	static bool IsKeyDown(int virtualKey);
	/// <summary>
	/// Key Pressedかどうかを確認する。
	/// </summary>
	/// <param name="virtualKey">Win32 Virtual-Key Code</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	static bool IsKeyPressed(int virtualKey);
	/// <summary>
	/// Key Releasedかどうかを確認する。
	/// </summary>
	/// <param name="virtualKey">Win32 Virtual-Key Code</param>
	/// <returns>このFrameで離された場合はtrue</returns>
	static bool IsKeyReleased(int virtualKey);
	/// <summary>
	/// Mouse Deltaを取得する。
	/// </summary>
	/// <returns>現在状態から求めたベクトル値を返す。</returns>
	static DirectX::XMFLOAT2 GetMouseDelta();
	/// <summary>
	/// 指定Gamepad Slotの現在状態を取得する。
	/// </summary>
	/// <param name="gamepadIndex">0始まりのGamepad Slot</param>
	/// <returns>指定SlotのGamepad状態を返す。</returns>
	static CoreGamepadState GetGamepadState(int gamepadIndex);
	/// <summary>
	/// 接続中の全GamepadへRumbleを送る。強さ0で止まる。
	/// </summary>
	/// <param name="lowFrequency">低周波モーターの強さ（0から1）</param>
	/// <param name="highFrequency">高周波モーターの強さ（0から1）</param>
	/// <param name="durationMilliseconds">Rumbleの持続時間（ミリ秒）</param>
	static void SetGamepadRumble(float lowFrequency, float highFrequency, std::uint32_t durationMilliseconds);

private:
	/// <summary>
	/// SDLのGamepad状態を更新し、抜かれたGamepadを閉じて新しく繋がれたGamepadを空きSlotへ割り当てる。
	/// </summary>
	static void RefreshGamepadSlots();

	// current Keysかどうかを保持する。
	static std::array<bool, 256> s_currentKeys;
	// previous Keysかどうかを保持する。
	static std::array<bool, 256> s_previousKeys;
	// mouse Deltaを保持する。
	static DirectX::XMFLOAT2 s_mouseDelta;
	// Message Pump中に届いた相対Mouse移動量を保持する。
	static DirectX::XMFLOAT2 s_pendingMouseDelta;
	// 最大4台分のGamepad状態を保持する。
	static std::array<CoreGamepadState, MaxGamepadCount> s_gamepads;
	// 各Gamepad Slotへ割り当てたSDL Gamepadを保持する。未接続Slotはnullptrを保持する。
	static std::array<SDL_Gamepad*, MaxGamepadCount> s_openedGamepads;
	// SDLのGamepad Subsystemを初期化できたかを保持する。
	static bool s_gamepadSubsystemInitialized;

};
