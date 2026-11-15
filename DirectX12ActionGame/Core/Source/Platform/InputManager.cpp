#include "pch.h"

#include "InputManager.h"

// 今のFrameで押されているKey。仮想Key Codeの番号順。
std::array<bool, 256> InputManager::s_currentKeys{};
// Client座標へ変換したマウス位置を保持する。
DirectX::XMFLOAT2 InputManager::s_mousePosition{-1, -1};
// 前のFrameで押されていたKey。押した瞬間と離した瞬間の判定に使う。
std::array<bool, 256> InputManager::s_previousKeys{};
// 前のFrameからのマウスの移動量（pixel）。
DirectX::XMFLOAT2 InputManager::s_mouseDelta{};
// Message Pump中に届いた相対Mouse移動量を保持する。
DirectX::XMFLOAT2 InputManager::s_pendingMouseDelta{};
// 最大4台分のGamepad状態を保持する。
std::array<CoreGamepadState, InputManager::MaxGamepadCount> InputManager::s_gamepads{};
// 各Gamepad Slotへ割り当てたSDL Gamepadを保持する。未接続Slotはnullptrを保持する。
std::array<SDL_Gamepad *, InputManager::MaxGamepadCount> InputManager::s_openedGamepads{};
// SDLのGamepad Subsystemを初期化できたかを保持する。
bool InputManager::s_gamepadSubsystemInitialized = false;
// 物理Slotごとの機器情報を保持する。
std::array<CoreGamepadInfo, InputManager::MaxGamepadCount> InputManager::s_gamepadInfos{};
// 押しっぱなしの再接続入力を防ぐ解放確認を保持する。
std::array<bool, InputManager::MaxGamepadCount> InputManager::s_gamepadArmed{};
// 切断中も維持する選択済み識別子を保持する。
std::string InputManager::s_selectedIdentity;
// 最後に送った振動が0より大きい強さだったかを保持する。
bool InputManager::s_rumbleActive = false;
// 停止を送り直す時刻（SDLのミリ秒）を保持する。0なら送り直しの予定はない。
Uint64 InputManager::s_rumbleStopConfirmTicks = 0;

namespace {

// SDLのButton配置とCore側のDevice非依存bitの対応表を保持する。
// Face ButtonはXbox / PlayStation / Switchの刻印ではなく、South / East / West / Northの位置で対応させる。
constexpr std::array<std::pair<SDL_GamepadButton, std::uint32_t>, 14> GamepadButtonMappings = {{

    {SDL_GAMEPAD_BUTTON_DPAD_UP, CoreGamepadButton_DPadUp},
    {SDL_GAMEPAD_BUTTON_DPAD_DOWN, CoreGamepadButton_DPadDown},
    {SDL_GAMEPAD_BUTTON_DPAD_LEFT, CoreGamepadButton_DPadLeft},
    {SDL_GAMEPAD_BUTTON_DPAD_RIGHT, CoreGamepadButton_DPadRight},
    {SDL_GAMEPAD_BUTTON_START, CoreGamepadButton_Menu},
    {SDL_GAMEPAD_BUTTON_BACK, CoreGamepadButton_View},
    {SDL_GAMEPAD_BUTTON_LEFT_STICK, CoreGamepadButton_LeftStick},
    {SDL_GAMEPAD_BUTTON_RIGHT_STICK, CoreGamepadButton_RightStick},
    {SDL_GAMEPAD_BUTTON_LEFT_SHOULDER, CoreGamepadButton_LeftShoulder},
    {SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER, CoreGamepadButton_RightShoulder},
    {SDL_GAMEPAD_BUTTON_SOUTH, CoreGamepadButton_ButtonSouth},
    {SDL_GAMEPAD_BUTTON_EAST, CoreGamepadButton_ButtonEast},
    {SDL_GAMEPAD_BUTTON_WEST, CoreGamepadButton_ButtonWest},
    {SDL_GAMEPAD_BUTTON_NORTH, CoreGamepadButton_ButtonNorth},

}};

// 停止を送ってから、もう一度停止を送り直すまでの待ち時間（ミリ秒）。
// Xbox系はコントローラー本体が約2.5秒の持続時間で振動を続けるため、停止のパケットが連続送信の調整で取りこぼされると長く震える。
// Bluetoothの送信間隔（50ミリ秒）より長く待ち、送り直しが前の送信と重ならないようにする。
constexpr Uint64 RumbleStopConfirmDelayMilliseconds = 120;

/// <summary>
/// SDL Gamepadの押下中ButtonをCore側のDevice非依存bitへ変換する。
/// </summary>
/// <param name="gamepad">読み取り対象のSDL Gamepad</param>
/// <returns>押下中ButtonのCoreGamepadButton bitを返す。</returns>
std::uint32_t ReadGamepadButtons(SDL_Gamepad *gamepad) {

	std::uint32_t result = CoreGamepadButton_None;
	for (const auto &[sdlButton, coreButton] : GamepadButtonMappings) {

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

} // namespace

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

		const std::string message = std::string("SDLのコントローラー初期化に失敗しました: ") + SDL_GetError() + "\n";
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

	for (SDL_Gamepad *&gamepad : s_openedGamepads) {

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
	s_gamepadInfos = {};
	s_gamepadArmed = {};
	s_selectedIdentity.clear();
	s_rumbleActive = false;
	s_rumbleStopConfirmTicks = 0;
	Reset();

}

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="windowHandle">入力を受け付けるGame WindowのHandle</param>
void InputManager::Update(HWND windowHandle) {

	s_previousKeys = s_currentKeys;
	RefreshGamepadSlots();

	const bool isForeground = windowHandle != nullptr && GetForegroundWindow() == windowHandle;
	if (!isForeground) {

		// 非Focus中は接続状態だけ残し、押下中だったButtonはすべて離した扱いにする。
		s_currentKeys.fill(false);
		s_mouseDelta = {};
		s_pendingMouseDelta = {};
		s_mousePosition = {-1, -1};
		for (int gamepadIndex = 0; gamepadIndex < MaxGamepadCount; ++gamepadIndex) {

			const std::uint32_t previousButtons = s_gamepads[gamepadIndex].buttons;
			CoreGamepadState nextState{};
			nextState.connected = s_openedGamepads[gamepadIndex] != nullptr ? 1 : 0;
			nextState.releasedButtons = previousButtons;
			s_gamepads[gamepadIndex] = nextState;

		}
		return;

	}

	// マウスの絶対位置を描画領域の左上基準へ変換し、UIの範囲判定へ渡す。
	POINT cursor{};
	if (GetCursorPos(&cursor) && ScreenToClient(windowHandle, &cursor)) {

		s_mousePosition = {static_cast<float>(cursor.x), static_cast<float>(cursor.y)};

	}
	for (int key = 0; key < static_cast<int>(s_currentKeys.size()); ++key) {

		s_currentKeys[key] = (GetAsyncKeyState(key) & 0x8000) != 0;

	}

	for (int gamepadIndex = 0; gamepadIndex < MaxGamepadCount; ++gamepadIndex) {

		const std::uint32_t previousButtons = s_gamepads[gamepadIndex].buttons;
		CoreGamepadState nextState{};
		SDL_Gamepad *gamepad = s_openedGamepads[gamepadIndex];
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
		// 再接続や選択の決定ボタンを行動に流さず、全ての操作が中立に戻るまで待つ。
		if (gamepad != nullptr && !s_gamepadArmed[gamepadIndex]) {

			if (nextState.buttons == 0 && std::abs(nextState.leftStickX) < 0.2f &&
			    std::abs(nextState.leftStickY) < 0.2f && std::abs(nextState.rightStickX) < 0.2f &&
			    std::abs(nextState.rightStickY) < 0.2f && nextState.leftTrigger < 0.1f &&
			    nextState.rightTrigger < 0.1f) {

				s_gamepadArmed[gamepadIndex] = true;

			}
			nextState = {};
			nextState.connected = 1;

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
	s_mousePosition = {-1, -1};
	s_gamepads.fill({});

}

/// <summary>
/// WM_INPUTで届いた相対Mouse移動量を次のFrame用に蓄積する。
/// </summary>
/// <param name="lparam">WM_INPUT Messageから受け取ったLPARAM</param>
void InputManager::HandleRawInput(LPARAM lparam) {

	RAWINPUT rawInput{};
	UINT rawInputSize = sizeof(rawInput);
	const UINT readSize = GetRawInputData(reinterpret_cast<HRAWINPUT>(lparam), RID_INPUT, &rawInput, &rawInputSize,
	                                      sizeof(RAWINPUTHEADER));
	if (readSize == static_cast<UINT>(-1) || rawInput.header.dwType != RIM_TYPEMOUSE ||
	    (rawInput.data.mouse.usFlags & MOUSE_MOVE_ABSOLUTE) != 0) {

		return;

	}

	s_pendingMouseDelta.x += static_cast<float>(rawInput.data.mouse.lLastX);
	s_pendingMouseDelta.y += static_cast<float>(rawInput.data.mouse.lLastY);

}

/// <summary>
/// 前のFrameからのMouseの移動量を返す。
/// </summary>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT2 InputManager::GetMouseDelta() {

	return s_mouseDelta;

}

/// <summary>
/// Key Downかどうかを確認する。
/// </summary>
/// <param name="virtualKey">Win32の仮想キーコード</param>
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
/// <param name="virtualKey">Win32の仮想キーコード</param>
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
/// <param name="virtualKey">Win32の仮想キーコード</param>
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
/// 選択中のGamepadだけへRumbleを送る。強さ0で止まる。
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
	const int index = GetSelectedGamepadIndex();
	if (index >= 0) {

		SDL_RumbleGamepad(s_openedGamepads[index], low, high, durationMilliseconds);

	}

	// 振動中から止めた時だけ、少し後に停止を送り直す予定を入れる。新しい振動を送ったら予定を取り消す。
	const bool stopping = low == 0 && high == 0;
	if (stopping && s_rumbleActive) {

		s_rumbleStopConfirmTicks = SDL_GetTicks() + RumbleStopConfirmDelayMilliseconds;

	}
	else if (!stopping) {

		s_rumbleStopConfirmTicks = 0;

	}
	s_rumbleActive = !stopping;

}

/// <summary>
/// 停止の予定時刻を過ぎていれば、選択中のGamepadへ停止をもう一度送る。
/// </summary>
void InputManager::ConfirmRumbleStopped() {

	if (s_rumbleStopConfirmTicks == 0 || SDL_GetTicks() < s_rumbleStopConfirmTicks) {

		return;

	}

	s_rumbleStopConfirmTicks = 0;
	const int index = GetSelectedGamepadIndex();
	if (index < 0) {

		return;

	}

	// SDLは前回と同じ強さの要求を機器へ送らないため、聞こえない最小値を一度挟んでから0を送り、停止のパケットを確実に出し直す。
	SDL_Gamepad *gamepad = s_openedGamepads[index];
	SDL_RumbleGamepad(gamepad, 1, 1, 0);
	SDL_RumbleGamepad(gamepad, 0, 0, 0);

}

namespace {

/// <summary>
/// SDLのGamepadの種類から、ボタンの刻印の配置を決める。
/// </summary>
/// <param name="type">SDLのGamepadの種類</param>
/// <returns>刻印の配置</returns>
CoreGamepadLayout ToGamepadLayout(SDL_GamepadType type) {

	switch (type) {

	case SDL_GAMEPAD_TYPE_XBOX360:
	case SDL_GAMEPAD_TYPE_XBOXONE:
		return CoreGamepadLayout_Xbox;
	case SDL_GAMEPAD_TYPE_PS3:
	case SDL_GAMEPAD_TYPE_PS4:
	case SDL_GAMEPAD_TYPE_PS5:
		return CoreGamepadLayout_PlayStation;
	case SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_PRO:
	case SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_LEFT:
	case SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_RIGHT:
	case SDL_GAMEPAD_TYPE_NINTENDO_SWITCH_JOYCON_PAIR:
		return CoreGamepadLayout_Nintendo;
	default:
		return CoreGamepadLayout_Generic;

	}

}

/// <summary>
/// 抜き差しの後も同じ個体と分かる識別子を作る。製造番号があれば機種と番号、無ければ接続先のPath、どちらも無ければ今回の接続の番号を使う。
/// 型のGUIDは同型機で共通なので、個体識別の代わりには使わない。
/// </summary>
/// <param name="gamepad">開いたGamepad</param>
/// <param name="joystickId">今回の接続の番号</param>
/// <returns>個体の識別子</returns>
std::string GetGamepadIdentity(SDL_Gamepad *gamepad, SDL_JoystickID joystickId) {

	const char *serial = SDL_GetGamepadSerial(gamepad);
	if (serial != nullptr && serial[0] != '\0') {

		return "serial:" + std::to_string(SDL_GetGamepadVendor(gamepad)) + ":" +
		       std::to_string(SDL_GetGamepadProduct(gamepad)) + ":" + serial;

	}
	const char *path = SDL_GetGamepadPath(gamepad);
	if (path != nullptr && path[0] != '\0') {

		return std::string("path:") + path;

	}
	return "session:" + std::to_string(joystickId);

}

/// <summary>
/// 開いたGamepadの識別子・名前・刻印の配置を、C APIへ渡す情報にする。
/// </summary>
/// <param name="gamepad">開いたGamepad</param>
/// <param name="joystickId">今回の接続の番号</param>
/// <returns>接続中のGamepadの情報</returns>
CoreGamepadInfo CreateGamepadInfo(SDL_Gamepad *gamepad, SDL_JoystickID joystickId) {

	CoreGamepadInfo info{};
	info.connected = 1;
	const std::string identity = GetGamepadIdentity(gamepad, joystickId);
	if (identity.size() >= sizeof(info.identity)) {

		throw std::runtime_error("コントローラーの識別子が対応するUTF-8容量を超えています。");

	}
	SDL_utf8strlcpy(info.identity, identity.c_str(), sizeof(info.identity));
	const char *name = SDL_GetGamepadName(gamepad);
	SDL_utf8strlcpy(info.name, name != nullptr ? name : "Gamepad", sizeof(info.name));
	info.layout = ToGamepadLayout(SDL_GetGamepadType(gamepad));
	return info;

}

} // namespace

/// <summary>
/// SDLのGamepad状態を更新し、抜かれたGamepadを閉じて新しく繋がれたGamepadを空きSlotへ割り当てる。
/// 既にSlotへ割り当て済みのGamepadは同じSlotのまま使う。
/// </summary>
void InputManager::RefreshGamepadSlots() {

	if (!s_gamepadSubsystemInitialized) {

		return;

	}
	// Event生成を止めているため、接続検出と状態更新はSDL_UpdateGamepadsで明示的に進める。
	SDL_UpdateGamepads();
	ConfirmRumbleStopped();
	for (SDL_Gamepad *&gamepad : s_openedGamepads) {

		if (gamepad != nullptr && !SDL_GamepadConnected(gamepad)) {

			SDL_RumbleGamepad(gamepad, 0, 0, 0);
			SDL_CloseGamepad(gamepad);
			gamepad = nullptr;

		}

	}

	int connectedCount = 0;
	const std::unique_ptr<SDL_JoystickID, void (*)(void *)> connectedIds(SDL_GetGamepads(&connectedCount), SDL_free);
	if (connectedIds == nullptr) {

		return;

	}
	for (int connectedIndex = 0; connectedIndex < connectedCount; ++connectedIndex) {

		const SDL_JoystickID joystickId = connectedIds.get()[connectedIndex];
		const bool alreadyOpened = std::any_of(s_openedGamepads.begin(), s_openedGamepads.end(), [joystickId](SDL_Gamepad *gamepad) {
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
		const auto slot = static_cast<size_t>(std::distance(s_openedGamepads.begin(), freeSlot));
		s_gamepads[slot] = {};
		s_gamepadArmed[slot] = false;
		s_gamepadInfos[slot] = *freeSlot != nullptr ? CreateGamepadInfo(*freeSlot, joystickId) : CoreGamepadInfo{};

	}

}

/// <summary>
/// Client領域を基準にしたマウス位置を取得する。
/// </summary>
/// <returns>左上基準のPixel位置。非Focus時は負値</returns>
DirectX::XMFLOAT2 InputManager::GetMousePosition() {

	return s_mousePosition;

}

/// <summary>
/// Slotの現在の接続状態と、接続時に記録した機器情報を返す。
/// </summary>
/// <param name="gamepadIndex">物理Slot</param>
/// <returns>名前・識別子・配置・接続状態</returns>
CoreGamepadInfo InputManager::GetGamepadInfo(int gamepadIndex) {

	if (gamepadIndex < 0 || gamepadIndex >= MaxGamepadCount || s_openedGamepads[gamepadIndex] == nullptr) {

		return {};

	}
	return s_gamepadInfos[gamepadIndex];

}

/// <summary>
/// 古い機器の振動を止めて選択を保存し、新しい機器は一度操作を離すまで待つ。
/// </summary>
/// <param name="identity">切断中も保持する識別子。空ならKeyboard/Mouse</param>
void InputManager::SelectGamepad(const std::string &identity) {

	if (s_selectedIdentity == identity) {

		return;

	}
	SetGamepadRumble(0, 0, 0);
	s_selectedIdentity = identity;
	const int index = GetSelectedGamepadIndex();
	if (index >= 0) {

		s_gamepadArmed[index] = false;
		s_gamepads[index] = {};
		s_gamepads[index].connected = 1;

	}

}

/// <summary>
/// 選択した同一機器だけを物理Slotから探す。見つからなくても選択を捨てない。
/// </summary>
/// <returns>物理Slot。選択なし・未接続なら-1</returns>
int InputManager::GetSelectedGamepadIndex() {

	if (s_selectedIdentity.empty()) {

		return -1;

	}
	for (int index = 0; index < MaxGamepadCount; ++index) {

		if (s_openedGamepads[index] != nullptr && s_selectedIdentity == s_gamepadInfos[index].identity) {

			return index;

		}

	}
	return -1;

}
