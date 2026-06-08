#include "InputManager.h"

#include <Windows.h>

std::array<bool, 256> InputManager::s_currentKeys{};
std::array<bool, 256> InputManager::s_previousKeys{};

void InputManager::Update(){

	s_previousKeys = s_currentKeys;

	for (int key = 0; key < static_cast<int>(s_currentKeys.size()); ++key){

		s_currentKeys[key] = (GetAsyncKeyState(key) & 0x8000) != 0;

	}

}

bool InputManager::IsKeyDown(int virtualKey){

	if (virtualKey < 0 || virtualKey >= static_cast<int>(s_currentKeys.size())){

		return false;

	}

	return s_currentKeys[virtualKey];

}

bool InputManager::IsKeyPressed(int virtualKey){

	if (virtualKey < 0 || virtualKey >= static_cast<int>(s_currentKeys.size())){

		return false;

	}

	return s_currentKeys[virtualKey] && !s_previousKeys[virtualKey];

}

