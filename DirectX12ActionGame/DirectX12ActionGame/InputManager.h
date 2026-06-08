#pragma once

#include <array>

class InputManager{

public:
	static void Update();

	static bool IsKeyDown(int virtualKey);

	static bool IsKeyPressed(int virtualKey);

private:
	static std::array<bool, 256> s_currentKeys;
	static std::array<bool, 256> s_previousKeys;

};

