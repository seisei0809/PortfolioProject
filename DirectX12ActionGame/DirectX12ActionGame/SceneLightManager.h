#pragma once

#include "GameTypes.h"

#include <array>

// 第21回のBloom確認用に、中央上手前のPointを1灯だけ足す。
inline constexpr UINT DemoNormalSceneLightCount = 1;
inline constexpr float DemoPointLightColorScale = 1.2f;
inline constexpr float DemoPointLightPositionX = 0.0f;
inline constexpr float DemoPointLightHeight = 2.8f;
inline constexpr float DemoPointLightPositionZ = -1.5f;
inline constexpr float DemoPointLightRange = 9.0f;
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

	DirectX::XMFLOAT4 MakeDemoColor(float red, float green, float blue, float colorScale) const;

	Light m_light;
	std::array<SceneLightSetup, SceneLightCount> m_pointLights{};
	std::array<SceneLightSetup, SceneLightCount> m_spotLights{};

};

