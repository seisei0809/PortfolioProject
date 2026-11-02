#pragma once

#include <Core/CoreAPI.h>

/// <summary>
/// CoreBuildSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct CoreBuildSettings {

	// Window Titleを保持する。
	std::string windowTitle = "Seisei 3D Action Game";
	// Window Iconに使うPack内PNG Path。空なら既定表示を使う。
	std::string windowIcon;
	// Asset Pack Pathを保持する。
	std::string assetPackPath = "GameAssets.pack";
	// Window Widthを保持する。
	std::uint32_t windowWidth = 1280;
	// Window Heightを保持する。
	std::uint32_t windowHeight = 720;
	// Back Buffer Countを保持する。
	std::uint32_t backBufferCount = 2;
	// Shadow Map Sizeを保持する。
	std::uint32_t shadowMapSize = 4096;
	// Window Modeを保持する。
	CoreWindowMode windowMode = CoreWindowMode_Windowed;
	// Vsync Enabledかどうかを保持する。
	bool vsyncEnabled = true;
	// Gravityを保持する。
	std::array<float, 3> gravity = {0.0f, -9.81f, 0.0f};
	// Physics Fixed Delta Secondsを保持する。
	float physicsFixedDeltaSeconds = 1.0f / 60.0f;
	// Render Settingsを保持する。
	CoreRenderSettingsData renderSettings = {{0.0f, 0.0f, 0.1f, 1.0f},
	                                         0,
	                                         1,
	                                         1,
	                                         1,
	                                         0,
	                                         0,
	                                         1,
	                                         0.8f,
	                                         0.5f,
	                                         0.3f,
	                                         3.0f,
	                                         8.0f,
	                                         9.0f,
	                                         0.1f,
	                                         20.0f,
	                                         30.0f,
	                                         8.0f,
	                                         20.0f,
	                                         0.1f};

};
