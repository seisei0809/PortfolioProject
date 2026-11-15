#pragma once

#include <Core/CoreAPI.h>

/// <summary>
/// CoreBuildSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct CoreBuildSettings {

	// Windowの題名。
	std::string windowTitle = "Seisei 3D Action Game";
	// Window Iconに使うPack内PNG Path。空なら既定表示を使う。
	std::string windowIcon;
	// 読み込むPackのPath。
	std::string assetPackPath = "GameAssets.pack";
	// Windowの描画領域の幅（pixel）。
	std::uint32_t windowWidth = 1280;
	// Windowの描画領域の高さ（pixel）。
	std::uint32_t windowHeight = 720;
	// Back Bufferの数。
	std::uint32_t backBufferCount = 2;
	// 影のMapの1辺の大きさ（pixel）。
	std::uint32_t shadowMapSize = 4096;
	// 起動時のWindowの表示方法。
	CoreWindowMode windowMode = CoreWindowMode_Windowed;
	// 垂直同期を待って表示するか。
	bool vsyncEnabled = true;
	// 物理の重力（m/秒の2乗）。
	std::array<float, 3> gravity = {0.0f, -9.81f, 0.0f};
	// 物理の固定Stepの秒数。
	float physicsFixedDeltaSeconds = 1.0f / 60.0f;
	// 背景の色・Bloom・影などの描画の設定。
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
