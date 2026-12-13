#pragma once

#include <Core/CoreAPI.h>

/// <summary>
/// Keyboard・Mouse・Gamepadの状態を毎Frame読み、前のFrameとの差で押した瞬間を判定する。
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
	/// 接続中の物理Slotの名前と識別子を取得する。
	/// </summary>
	/// <param name="gamepadIndex">0から3の物理Slot</param>
	/// <returns>未接続時はconnected=0の情報</returns>
	static CoreGamepadInfo GetGamepadInfo(int gamepadIndex);
	/// <summary>
	/// 使用機器を選び、ボタンを一度離すまで新しい入力を渡さない。
	/// </summary>
	/// <param name="identity">識別子。空ならKeyboard/Mouse</param>
	static void SelectGamepad(const std::string &identity);
	/// <summary>
	/// 選択中の機器が接続されているSlotを探す。
	/// </summary>
	/// <returns>未接続またはKeyboardなら-1</returns>
	static int GetSelectedGamepadIndex();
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
	/// <param name="virtualKey">Win32の仮想キーコード</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	static bool IsKeyDown(int virtualKey);
	/// <summary>
	/// Key Pressedかどうかを確認する。
	/// </summary>
	/// <param name="virtualKey">Win32の仮想キーコード</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	static bool IsKeyPressed(int virtualKey);
	/// <summary>
	/// Key Releasedかどうかを確認する。
	/// </summary>
	/// <param name="virtualKey">Win32の仮想キーコード</param>
	/// <returns>このFrameで離された場合はtrue</returns>
	static bool IsKeyReleased(int virtualKey);
	/// <summary>
	/// 前のFrameからのMouseの移動量を返す。
	/// </summary>
	/// <returns>前のFrameからのマウスの移動量</returns>
	static DirectX::XMFLOAT2 GetMouseDelta();
	/// <summary>
	/// Client領域を基準にしたマウス位置を取得する。
	/// </summary>
	/// <returns>左上基準のPixel位置。非Focus時は負値</returns>
	static DirectX::XMFLOAT2 GetMousePosition();
	/// <summary>
	/// 指定Gamepad Slotの現在状態を取得する。
	/// </summary>
	/// <param name="gamepadIndex">0始まりのGamepad Slot</param>
	/// <returns>指定SlotのGamepad状態を返す。</returns>
	static CoreGamepadState GetGamepadState(int gamepadIndex);
	/// <summary>
	/// 選択中のGamepadだけへRumbleを送る。強さ0で止まる。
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
	/// <summary>
	/// 停止の予定時刻を過ぎていれば、選択中のGamepadへ停止をもう一度送る。
	/// </summary>
	static void ConfirmRumbleStopped();

	// 今のFrameで押されているKey。仮想Key Codeの番号順。
	static std::array<bool, 256> s_currentKeys;
	// 前のFrameで押されていたKey。押した瞬間と離した瞬間の判定に使う。
	static std::array<bool, 256> s_previousKeys;
	// 前のFrameからのマウスの移動量（pixel）。
	static DirectX::XMFLOAT2 s_mouseDelta;
	// Client座標へ変換したマウス位置を保持する。
	static DirectX::XMFLOAT2 s_mousePosition;
	// Message Pump中に届いた相対Mouse移動量を保持する。
	static DirectX::XMFLOAT2 s_pendingMouseDelta;
	// 最大4台分のGamepad状態を保持する。
	static std::array<CoreGamepadState, MaxGamepadCount> s_gamepads;
	// 各Gamepad Slotへ割り当てたSDL Gamepadを保持する。未接続Slotはnullptrを保持する。
	static std::array<SDL_Gamepad *, MaxGamepadCount> s_openedGamepads;
	// SDLのGamepad Subsystemを初期化できたかを保持する。
	static bool s_gamepadSubsystemInitialized;
	// 各物理Slotの接続名と持続する識別子を保持する。
	static std::array<CoreGamepadInfo, MaxGamepadCount> s_gamepadInfos;
	// 接続直後や選択直後の押しっぱなしを捨てるための解放確認を保持する。
	static std::array<bool, MaxGamepadCount> s_gamepadArmed;
	// 切断しても捨てず、同じ機器だけを再取得する識別子を保持する。
	static std::string s_selectedIdentity;
	// 最後に送った振動が0より大きい強さだったかを保持する。
	static bool s_rumbleActive;
	// 停止を送り直す時刻（SDLのミリ秒）を保持する。0なら送り直しの予定はない。
	static Uint64 s_rumbleStopConfirmTicks;

};
