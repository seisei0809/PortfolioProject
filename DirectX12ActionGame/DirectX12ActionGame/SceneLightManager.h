#pragma once

#include "GameTypes.h"

#include <array>

// ライト調整の主な場所:
// 1. DemoNormalSceneLightCount … Point と Spot を合わせた使用灯数
// 2. このファイル … Point/Spot の色・射程・角度・配置オフセット
// 3. SceneLightManager.cpp … SetupDemoLights() の配置
// 4. Shaders/PhongPixelShader.hlsl … localLightIntensity

inline constexpr UINT DemoNormalSceneLightCount = 2;
inline constexpr float DemoPointLightColorScale = 2.0f;
inline constexpr float DemoSpotLightColorScale = 1.0f;
inline constexpr float DemoPointLightPositionX = -1.55f;
inline constexpr float DemoPointLightHeight = 2.4f;
inline constexpr float DemoPointLightPositionZ = 0.0f;
inline constexpr float DemoSpotLightPositionX = 1.55f;
inline constexpr float DemoSpotLightHeight = 3.0f;
inline constexpr float DemoSpotPositionZ = 0.0f;
inline constexpr float DemoSpotTargetX = 1.55f;
inline constexpr float DemoSpotTargetY = 0.6f;
inline constexpr float DemoSpotTargetZ = 0.0f;
inline constexpr float DemoPointLightRange = 5.5f;
inline constexpr float DemoSpotLightRange = 5.0f;
inline constexpr float DemoSpotInnerConeDegrees = 12.0f;
inline constexpr float DemoSpotOuterConeDegrees = 28.0f;
inline constexpr float DemoAmbientLight = 0.12f;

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

	DirectX::XMFLOAT4 MakeDemoColor(float red, float green, float blue, float colorScale) const;

	DirectX::XMFLOAT4 MakeSpotColor() const;

	Light m_light;
	std::array<SceneLightSetup, SceneLightCount> m_pointLights{};
	std::array<SceneLightSetup, SceneLightCount> m_spotLights{};

};


