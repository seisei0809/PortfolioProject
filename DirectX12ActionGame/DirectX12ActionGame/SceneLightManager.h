#pragma once

#include "GameTypes.h"

#include <array>

// 第16回ではShadowMapの見え方を優先するため、補助用のPoint/Spotは使わない。
inline constexpr UINT DemoNormalSceneLightCount = 0;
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
inline constexpr float DemoAmbientLight = 0.05f;

class SceneLightManager{

public:

	void Initialize();

	void UpdateInput();

	void FillSceneConstants(
		SceneConstantBuffer& constantBuffer,
		const DirectX::XMFLOAT3& cameraPosition) const;

	LightType GetLightType() const;

	DirectX::XMFLOAT3 GetDirectionalLightDirection() const;

private:

	void SetupDemoLights();

	void SetupSpotLightDirections();

	DirectX::XMFLOAT4 MakeDemoColor(float red, float green, float blue, float colorScale) const;

	DirectX::XMFLOAT4 MakeSpotColor() const;

	Light m_light;
	std::array<SceneLightSetup, SceneLightCount> m_pointLights{};
	std::array<SceneLightSetup, SceneLightCount> m_spotLights{};

};


