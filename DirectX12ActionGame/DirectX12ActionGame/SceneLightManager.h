#pragma once

#include "GameTypes.h"

#include <array>

// ライト調整の主な場所:
// 1. SceneLightCount / DemoPointLightCount / DemoSpotLightCount … 使用する灯数
// 2. このファイル … Point/Spot の色・射程・角度・配置オフセット
// 3. SceneLightManager.cpp … SetupDemoLights() の配置
// 4. Shaders/PixelShader.hlsl … pointLightIntensity / spotLightIntensity

inline constexpr float DemoLightColorScale = 1.0f;
inline constexpr float DemoCenterLightColorScale = 1.0f;
inline constexpr float DemoSpotLightColorScale = 1.0f;
inline constexpr float DemoSpotDeepRedR = 1.0f;
inline constexpr float DemoSpotDeepRedG = 0.0f;
inline constexpr float DemoSpotDeepRedB = 0.0f;
inline constexpr float DemoGroundHalfExtentX = 4.5f;
inline constexpr float DemoGroundHalfExtentZ = 4.5f;
inline constexpr float DemoPointLightHeight = 0.08f;
inline constexpr float DemoSpotLightHeight = -4.0f;
inline constexpr float DemoSpotPositionX = -1.55f;
inline constexpr float DemoSpotPositionZ = 0.0f;
inline constexpr float DemoSpotTargetX = -1.55f;
inline constexpr float DemoSpotTargetY = 1.0f;
inline constexpr float DemoSpotTargetZ = 0.0f;
inline constexpr float DemoPointLightRange = 4.8f;
inline constexpr float DemoSpotLightRange = 10.0f;
inline constexpr float DemoSpotInnerConeDegrees = 1.0f;
inline constexpr float DemoSpotOuterConeDegrees = 60.0f;
inline constexpr float DemoLocalLightAmbient = 0.05f;
inline constexpr float DemoNoneLightAmbient = 0.15f;

class SceneLightManager{

public:

	void Initialize();

	void UpdateInput();

	void FillSceneConstants(
		SceneConstantBuffer& constantBuffer,
		const DirectX::XMFLOAT3& cameraPosition) const;

	LightType GetLightType() const;

private:

	void SetupDemoLights();

	void SetupSpotLightDirections();

	DirectX::XMFLOAT4 MakeDemoColor(float red, float green, float blue, float colorScale = DemoLightColorScale) const;

	DirectX::XMFLOAT4 MakeSpotColor() const;

	Light m_light;
	std::array<SceneLightSetup, SceneLightCount> m_pointLights{};
	std::array<SceneLightSetup, SceneLightCount> m_spotLights{};

};
