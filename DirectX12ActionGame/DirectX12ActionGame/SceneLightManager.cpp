#include "pch.h"

#include "SceneLightManager.h"

void SceneLightManager::Initialize(){

	SetupDemoLights();

}

void SceneLightManager::UpdateInput(){

}

void SceneLightManager::FillSceneConstants(
	SceneConstantBuffer& constantBuffer,
	const DirectX::XMFLOAT3& cameraPosition) const{

	constantBuffer.cameraPosition = { cameraPosition.x, cameraPosition.y, cameraPosition.z, 1.0f };
	constantBuffer.lightPosition = { m_light.position.x, m_light.position.y, m_light.position.z, 1.0f };
	constantBuffer.lightDirection = { m_light.direction.x, m_light.direction.y, m_light.direction.z, 0.0f };
	constantBuffer.lightColor = m_light.color;
	constantBuffer.ambientLight = { DemoAmbientLight, DemoAmbientLight, DemoAmbientLight, 1.0f };

	constantBuffer.lightParams = {
		static_cast<float>(static_cast<UINT>(m_light.type)),
		static_cast<float>(DemoNormalSceneLightCount),
		0.0f,
		0.0f
	};

	const SceneLightSetup& pointLight = m_pointLights[0];
	GpuSceneLight& gpuPointLight = constantBuffer.sceneLights[0];
	gpuPointLight.positionRange = {
		pointLight.position.x,
		pointLight.position.y,
		pointLight.position.z,
		pointLight.range
	};
	gpuPointLight.directionInner = { 0.0f, -1.0f, 0.0f, 0.0f };
	gpuPointLight.colorOuter = {
		pointLight.color.x,
		pointLight.color.y,
		pointLight.color.z,
		0.0f
	};

}

LightType SceneLightManager::GetLightType() const{

	return m_light.type;

}

DirectX::XMFLOAT3 SceneLightManager::GetDirectionalLightDirection() const{

	return m_light.direction;

}

DirectX::XMFLOAT4 SceneLightManager::MakeDemoColor(float red, float green, float blue, float colorScale) const{

	return {
		red * colorScale,
		green * colorScale,
		blue * colorScale,
		1.0f
	};

}

void SceneLightManager::SetupDemoLights(){

	m_light.type = LightType::Directional;
	m_light.direction = { 0.0f, -0.5f, 1.0f };
	m_light.color = { 1.0f, 1.0f, 1.0f, 1.0f };
	m_light.ambientColor = { DemoAmbientLight, DemoAmbientLight, DemoAmbientLight, 1.0f };

	m_pointLights[0] = SceneLightSetup{
		{ DemoPointLightPositionX, DemoPointLightHeight, DemoPointLightPositionZ },
		DemoPointLightRange,
		{},
		{},
		MakeDemoColor(1.0f, 0.12f, 0.08f, DemoPointLightColorScale),
		{}
	};

}

