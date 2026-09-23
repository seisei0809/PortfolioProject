#include "pch.h"

#include "InputManager.h"

// Current Keysかどうかを保持する。
std::array<bool, 256> InputManager::s_currentKeys{};
// Previous Keysかどうかを保持する。
std::array<bool, 256> InputManager::s_previousKeys{};
// Previous Cursor Positionを保持する。
POINT InputManager::s_previousCursorPosition{};
// Mouse Deltaを保持する。
DirectX::XMFLOAT2 InputManager::s_mouseDelta{};
// Has Previous Cursor Positionかどうかを保持する。
bool InputManager::s_hasPreviousCursorPosition = false;

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
void InputManager::Update() {

	s_previousKeys = s_currentKeys;

	for (int key = 0; key < static_cast<int>(s_currentKeys.size()); ++key) {

		s_currentKeys[key] = (GetAsyncKeyState(key) & 0x8000) != 0;

	}

	POINT cursorPosition{};
	if (GetCursorPos(&cursorPosition)) {

		if (s_hasPreviousCursorPosition) {

			s_mouseDelta = {
				static_cast<float>(cursorPosition.x - s_previousCursorPosition.x),
				static_cast<float>(cursorPosition.y - s_previousCursorPosition.y)
			};

		}
		else {

			s_mouseDelta = {};
			s_hasPreviousCursorPosition = true;

		}
		s_previousCursorPosition = cursorPosition;

	}
	else {

		s_mouseDelta = {};

	}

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
