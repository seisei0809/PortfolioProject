#include "pch.h"

#include "InputManager.h"

// Current Keysかどうかを保持する。
std::array<bool, 256> InputManager::s_currentKeys{};
// Previous Keysかどうかを保持する。
std::array<bool, 256> InputManager::s_previousKeys{};
// Mouse Deltaを保持する。
DirectX::XMFLOAT2 InputManager::s_mouseDelta{};
// Message Pump中に届いた相対Mouse移動量を保持する。
DirectX::XMFLOAT2 InputManager::s_pendingMouseDelta{};
// 最大4台分のGamepad状態を保持する。
std::array<CoreGamepadState, InputManager::MaxGamepadCount> InputManager::s_gamepads{};
// 各Gamepad Slotへ割り当てたSDL Gamepadを保持する。未接続Slotはnullptrを保持する。
std::array<SDL_Gamepad*, InputManager::MaxGamepadCount> InputManager::s_openedGamepads{};
// SDLのGamepad Subsystemを初期化できたかを保持する。
bool InputManager::s_gamepadSubsystemInitialized = false;

namespace {

// SDLのButton配置とCore側のDevice非依存bitの対応表を保持する。
// Face ButtonはXbox / PlayStation / Switchの刻印ではなく、South / East / West / Northの位置で対応させる。
constexpr std::array<std::pair<SDL_GamepadButton, std::uint32_t>, 14> GamepadButtonMappings = { {
	{ SDL_GAMEPAD_BUTTON_DPAD_UP, CoreGamepadButton_DPadUp },
	{ SDL_GAMEPAD_BUTTON_DPAD_DOWN, CoreGamepadButton_DPadDown },
	{ SDL_GAMEPAD_BUTTON_DPAD_LEFT, CoreGamepadButton_DPadLeft },
	{ SDL_GAMEPAD_BUTTON_DPAD_RIGHT, CoreGamepadButton_DPadRight },
	{ SDL_GAMEPAD_BUTTON_START, CoreGamepadButton_Menu },
	{ SDL_GAMEPAD_BUTTON_BACK, CoreGamepadButton_View },
	{ SDL_GAMEPAD_BUTTON_LEFT_STICK, CoreGamepadButton_LeftStick },
	{ SDL_GAMEPAD_BUTTON_RIGHT_STICK, CoreGamepadButton_RightStick },
	{ SDL_GAMEPAD_BUTTON_LEFT_SHOULDER, CoreGamepadButton_LeftShoulder },
	{ SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER, CoreGamepadButton_RightShoulder },
	{ SDL_GAMEPAD_BUTTON_SOUTH, CoreGamepadButton_ButtonSouth },
	{ SDL_GAMEPAD_BUTTON_EAST, CoreGamepadButton_ButtonEast },
	{ SDL_GAMEPAD_BUTTON_WEST, CoreGamepadButton_ButtonWest },
	{ SDL_GAMEPAD_BUTTON_NORTH, CoreGamepadButton_ButtonNorth },
} };

/// <summary>
/// SDL Gamepadの押下中ButtonをCore側のDevice非依存bitへ変換する。
/// </summary>
/// <param name="gamepad">読み取り対象のSDL Gamepad</param>
/// <returns>押下中ButtonのCoreGamepadButton bitを返す。</returns>
std::uint32_t ReadGamepadButtons(SDL_Gamepad* gamepad) {

	std::uint32_t result = CoreGamepadButton_None;
	for (const auto& [sdlButton, coreButton] : GamepadButtonMappings) {

		if (SDL_GetGamepadButton(gamepad, sdlButton)) {

			result |= coreButton;

		}

	}
	return result;

}

/// <summary>
/// SDLのStick軸値（signed 16-bit）を-1～1へ正規化する。
/// </summary>
/// <param name="value">SDL_GetGamepadAxisで取得した軸値</param>
/// <returns>-1～1へ正規化した軸値を返す。</returns>
float NormalizeStickAxis(Sint16 value) {

	if (value < 0) {

		return std::max(-1.0f, static_cast<float>(value) / 32768.0f);

	}
	return std::min(1.0f, static_cast<float>(value) / 32767.0f);

}

/// <summary>
/// SDLのTrigger軸値（0～32767）を0～1へ正規化する。
/// </summary>
/// <param name="value">SDL_GetGamepadAxisで取得したTrigger値</param>
/// <returns>0～1へ正規化したTrigger値を返す。</returns>
float NormalizeTriggerAxis(Sint16 value) {

	return std::clamp(static_cast<float>(value) / 32767.0f, 0.0f, 1.0f);

}

}

/// <summary>
/// SDLのGamepad Subsystemを初期化し、入力状態を空にする。
/// 初期化に失敗してもKeyboard / Mouseは使えるよう、例外にせずGamepadなしで続行する。
/// </summary>
void InputManager::Initialize() {

	Reset();
	if (s_gamepadSubsystemInitialized) {

		return;

	}

	// Window Focusの判定はUpdate側で行うため、SDLには非Focus時もGamepad状態を更新させる。
	// Ctrl+CなどのConsole SignalはMain側の終了処理に任せ、SDLには奪わせない。
	SDL_SetHint(SDL_HINT_JOYSTICK_ALLOW_BACKGROUND_EVENTS, "1");
	SDL_SetHint(SDL_HINT_NO_SIGNAL_HANDLERS, "1");
	if (!SDL_Init(SDL_INIT_GAMEPAD)) {

		const std::string message = std::string("SDL gamepad initialization failed: ") + SDL_GetError() + "\n";
		OutputDebugStringA(message.c_str());
		return;

	}

	// Gamepad Eventは使わず毎Frame状態を直接読むため、Event生成を止めてQueueへ溜めない。
	SDL_SetJoystickEventsEnabled(false);
	SDL_SetGamepadEventsEnabled(false);
	s_gamepadSubsystemInitialized = true;

}

/// <summary>
/// 接続中のGamepadを閉じ、SDLのGamepad Subsystemを終了する。
/// </summary>
void InputManager::Shutdown() {

	for (SDL_Gamepad*& gamepad : s_openedGamepads) {

		if (gamepad != nullptr) {

			// 終了後に振動が残らないよう、閉じる前に強さ0を送って止める。
			SDL_RumbleGamepad(gamepad, 0, 0, 0);
			SDL_CloseGamepad(gamepad);
			gamepad = nullptr;

		}

	}

	if (s_gamepadSubsystemInitialized) {

		SDL_QuitSubSystem(SDL_INIT_GAMEPAD);
		SDL_Quit();
		s_gamepadSubsystemInitialized = false;

	}
	Reset();

}

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="windowHandle">入力を受け付けるGame WindowのHandle</param>
void InputManager::Update(HWND windowHandle) {

	s_previousKeys = s_currentKeys;
	RefreshGamepadSlots();

	const bool isForeground =
		windowHandle != nullptr && GetForegroundWindow() == windowHandle;
	if (!isForeground) {

		// 非Focus中は接続状態だけ残し、押下中だったButtonはすべて離した扱いにする。
		s_currentKeys.fill(false);
		s_mouseDelta = {};
		s_pendingMouseDelta = {};
		for (int gamepadIndex = 0; gamepadIndex < MaxGamepadCount; ++gamepadIndex) {

			const std::uint32_t previousButtons = s_gamepads[gamepadIndex].buttons;
			CoreGamepadState nextState{};
			nextState.connected = s_openedGamepads[gamepadIndex] != nullptr ? 1 : 0;
			nextState.releasedButtons = previousButtons;
			s_gamepads[gamepadIndex] = nextState;

		}
		return;

	}

	for (int key = 0; key < static_cast<int>(s_currentKeys.size()); ++key) {

		s_currentKeys[key] = (GetAsyncKeyState(key) & 0x8000) != 0;

	}

	for (int gamepadIndex = 0; gamepadIndex < MaxGamepadCount; ++gamepadIndex) {

		const std::uint32_t previousButtons = s_gamepads[gamepadIndex].buttons;
		CoreGamepadState nextState{};
		SDL_Gamepad* gamepad = s_openedGamepads[gamepadIndex];
		if (gamepad != nullptr) {

			// SDLのStick Y軸は下が正なので、上が正になるよう符号を反転する。
			nextState.connected = 1;
			nextState.buttons = ReadGamepadButtons(gamepad);
			nextState.leftTrigger = NormalizeTriggerAxis(SDL_GetGamepadAxis(gamepad, SDL_GAMEPAD_AXIS_LEFT_TRIGGER));
			nextState.rightTrigger = NormalizeTriggerAxis(SDL_GetGamepadAxis(gamepad, SDL_GAMEPAD_AXIS_RIGHT_TRIGGER));
			nextState.leftStickX = NormalizeStickAxis(SDL_GetGamepadAxis(gamepad, SDL_GAMEPAD_AXIS_LEFTX));
			nextState.leftStickY = -NormalizeStickAxis(SDL_GetGamepadAxis(gamepad, SDL_GAMEPAD_AXIS_LEFTY));
			nextState.rightStickX = NormalizeStickAxis(SDL_GetGamepadAxis(gamepad, SDL_GAMEPAD_AXIS_RIGHTX));
			nextState.rightStickY = -NormalizeStickAxis(SDL_GetGamepadAxis(gamepad, SDL_GAMEPAD_AXIS_RIGHTY));

		}
		nextState.pressedButtons = nextState.buttons & ~previousButtons;
		nextState.releasedButtons = previousButtons & ~nextState.buttons;
		s_gamepads[gamepadIndex] = nextState;

	}

	s_mouseDelta = s_pendingMouseDelta;
	s_pendingMouseDelta = {};

}

/// <summary>
/// 保持中のKeyboard / Mouse / Gamepad状態を初期化する。
/// </summary>
void InputManager::Reset() {

	s_currentKeys.fill(false);
	s_previousKeys.fill(false);
	s_mouseDelta = {};
	s_pendingMouseDelta = {};
	s_gamepads.fill({});

}

/// <summary>
/// WM_INPUTで届いた相対Mouse移動量を次のFrame用に蓄積する。
/// </summary>
/// <param name="lparam">WM_INPUT Messageから受け取ったLPARAM</param>
void InputManager::HandleRawInput(LPARAM lparam) {

	RAWINPUT rawInput{};
	UINT rawInputSize = sizeof(rawInput);
	const UINT readSize = GetRawInputData(
		reinterpret_cast<HRAWINPUT>(lparam),
		RID_INPUT,
		&rawInput,
		&rawInputSize,
		sizeof(RAWINPUTHEADER));
	if (readSize == static_cast<UINT>(-1) ||
		rawInput.header.dwType != RIM_TYPEMOUSE ||
		(rawInput.data.mouse.usFlags & MOUSE_MOVE_ABSOLUTE) != 0) {

		return;

	}

	s_pendingMouseDelta.x += static_cast<float>(rawInput.data.mouse.lLastX);
	s_pendingMouseDelta.y += static_cast<float>(rawInput.data.mouse.lLastY);

}

/// <summary>
/// Mouse Deltaを取得する。
/// </summary>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT2 InputManager::GetMouseDelta() {

	return s_mouseDelta;

}

/// <summary>
/// Key Downかどうかを確認する。
/// </summary>
/// <param name="virtualKey">Win32 Virtual-Key Code</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool InputManager::IsKeyDown(int virtualKey) {

	if (virtualKey < 0 || virtualKey >= static_cast<int>(s_currentKeys.size())) {

		return false;

	}

	return s_currentKeys[virtualKey];

}

/// <summary>
/// Key Pressedかどうかを確認する。
/// </summary>
/// <param name="virtualKey">Win32 Virtual-Key Code</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool InputManager::IsKeyPressed(int virtualKey) {

	if (virtualKey < 0 || virtualKey >= static_cast<int>(s_currentKeys.size())) {

		return false;

	}

	return s_currentKeys[virtualKey] && !s_previousKeys[virtualKey];

}

/// <summary>
/// Key Releasedかどうかを確認する。
/// </summary>
/// <param name="virtualKey">Win32 Virtual-Key Code</param>
/// <returns>このFrameで離された場合はtrue</returns>
bool InputManager::IsKeyReleased(int virtualKey) {

	if (virtualKey < 0 || virtualKey >= static_cast<int>(s_currentKeys.size())) {

		return false;

	}

	return !s_currentKeys[virtualKey] && s_previousKeys[virtualKey];

}

/// <summary>
/// 指定Gamepad Slotの現在状態を取得する。
/// </summary>
/// <param name="gamepadIndex">0始まりのGamepad Slot</param>
/// <returns>指定SlotのGamepad状態を返す。</returns>
CoreGamepadState InputManager::GetGamepadState(int gamepadIndex) {

	if (gamepadIndex < 0 || gamepadIndex >= static_cast<int>(s_gamepads.size())) {

		return {};

	}

	return s_gamepads[gamepadIndex];

}

/// <summary>
/// 接続中の全GamepadへRumbleを送る。強さ0で止まる。
/// </summary>
/// <param name="lowFrequency">低周波モーターの強さ（0から1）</param>
/// <param name="highFrequency">高周波モーターの強さ（0から1）</param>
/// <param name="durationMilliseconds">Rumbleの持続時間（ミリ秒）</param>
void InputManager::SetGamepadRumble(float lowFrequency, float highFrequency, std::uint32_t durationMilliseconds) {

	// SDLが初期化されていなければ送り先のGamepadが無いため何もしない。
	if (!s_gamepadSubsystemInitialized) {

		return;

	}

	// 0から1の強さをSDLの0から0xFFFFへ変換する。
	const auto toMotorIntensity = [](float value) {

		const float clamped = std::clamp(value, 0.0f, 1.0f);
		return static_cast<Uint16>(clamped * 65535.0f + 0.5f);

	};
	const Uint16 low = toMotorIntensity(lowFrequency);
	const Uint16 high = toMotorIntensity(highFrequency);
	for (SDL_Gamepad* gamepad : s_openedGamepads) {

		if (gamepad != nullptr) {

			SDL_RumbleGamepad(gamepad, low, high, durationMilliseconds);

		}

	}

}

/// <summary>
/// SDLのGamepad状態を更新し、抜かれたGamepadを閉じて新しく繋がれたGamepadを空きSlotへ割り当てる。
/// </summary>
void InputManager::RefreshGamepadSlots() {

	if (!s_gamepadSubsystemInitialized) {

		return;

	}

	// Event生成を止めているため、接続検出と状態更新はSDL_UpdateGamepadsで明示的に進める。
	SDL_UpdateGamepads();

	for (SDL_Gamepad*& gamepad : s_openedGamepads) {

		if (gamepad != nullptr && !SDL_GamepadConnected(gamepad)) {

			SDL_CloseGamepad(gamepad);
			gamepad = nullptr;

		}

	}

	int connectedCount = 0;
	SDL_JoystickID* connectedIds = SDL_GetGamepads(&connectedCount);
	if (connectedIds == nullptr) {

		return;

	}

	// 既にSlotへ割り当て済みのGamepadは同じSlotのまま使い、未割り当ての物だけ空きSlotへ入れる。
	for (int connectedIndex = 0; connectedIndex < connectedCount; ++connectedIndex) {

		const SDL_JoystickID joystickId = connectedIds[connectedIndex];
		const bool alreadyOpened = std::any_of(
			s_openedGamepads.begin(),
			s_openedGamepads.end(),
			[joystickId](SDL_Gamepad* gamepad) {

				return gamepad != nullptr && SDL_GetGamepadID(gamepad) == joystickId;

			});
		if (alreadyOpened) {

			continue;

		}

		const auto freeSlot = std::find(s_openedGamepads.begin(), s_openedGamepads.end(), nullptr);
		if (freeSlot == s_openedGamepads.end()) {

			break;

		}
		*freeSlot = SDL_OpenGamepad(joystickId);

	}
	SDL_free(connectedIds);

}
