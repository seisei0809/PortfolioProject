#include "pch.h"

#include "InputManager.h"
#include "SceneLightManager.h"

void SceneLightManager::Initialize(){

	SetupDemoLights();

}

void SceneLightManager::UpdateInput(){

	if (InputManager::IsKeyPressed('1')){

		m_light.type = LightType::Directional;

	}

	if (InputManager::IsKeyPressed('2')){

		m_light.type = LightType::Point;

	}

	if (InputManager::IsKeyPressed('3')){

		m_light.type = LightType::Spot;

	}

	if (InputManager::IsKeyPressed('4')){

		m_light.type = LightType::None;

	}

}

void SceneLightManager::FillSceneConstants(
	SceneConstantBuffer& constantBuffer,
	const DirectX::XMFLOAT3& cameraPosition) const{

	constantBuffer.cameraPosition = { cameraPosition.x, cameraPosition.y, cameraPosition.z, 1.0f };
	constantBuffer.lightPosition = { m_light.position.x, m_light.position.y, m_light.position.z, 1.0f };
	constantBuffer.lightDirection = { m_light.direction.x, m_light.direction.y, m_light.direction.z, 0.0f };
	constantBuffer.lightColor = m_light.color;

	if (m_light.type == LightType::Directional){

		constantBuffer.ambientLight = m_light.ambientColor;

	}
	else if (m_light.type == LightType::None){

		constantBuffer.ambientLight = { DemoNoneLightAmbient, DemoNoneLightAmbient, DemoNoneLightAmbient, 1.0f };

	}
	else{

		constantBuffer.ambientLight = { DemoLocalLightAmbient, DemoLocalLightAmbient, DemoLocalLightAmbient, 1.0f };

	}

	const float innerConeCos = cosf(DirectX::XMConvertToRadians(m_light.innerConeAngleDegrees));
	const float outerConeCos = cosf(DirectX::XMConvertToRadians(m_light.outerConeAngleDegrees));
	UINT activeLightCount = 0;
	if (m_light.type == LightType::Point){

		activeLightCount = DemoPointLightCount;

	}
	else if (m_light.type == LightType::Spot){

		activeLightCount = DemoSpotLightCount;

	}

	constantBuffer.lightParams = {
		static_cast<float>(static_cast<UINT>(m_light.type)),
		static_cast<float>(activeLightCount),
		innerConeCos,
		outerConeCos
	};

	if (m_light.type == LightType::Directional || m_light.type == LightType::None){

		return;

	}

	const std::array<SceneLightSetup, SceneLightCount>& sceneLights =
		m_light.type == LightType::Point ? m_pointLights : m_spotLights;

	for (size_t lightIndex = 0; lightIndex < activeLightCount; ++lightIndex){

		const SceneLightSetup& sceneLight = sceneLights[lightIndex];
		const float sceneInnerConeCos = cosf(DirectX::XMConvertToRadians(sceneLight.innerConeAngleDegrees));
		const float sceneOuterConeCos = cosf(DirectX::XMConvertToRadians(sceneLight.outerConeAngleDegrees));

		GpuSceneLight& gpuLight = constantBuffer.sceneLights[lightIndex];
		gpuLight.positionRange = {
			sceneLight.position.x,
			sceneLight.position.y,
			sceneLight.position.z,
			sceneLight.range
		};
		gpuLight.directionInner = {
			sceneLight.direction.x,
			sceneLight.direction.y,
			sceneLight.direction.z,
			sceneInnerConeCos
		};
		gpuLight.colorOuter = {
			sceneLight.color.x,
			sceneLight.color.y,
			sceneLight.color.z,
			sceneOuterConeCos
		};

	}

}

LightType SceneLightManager::GetLightType() const{

	return m_light.type;

}

DirectX::XMFLOAT4 SceneLightManager::MakeDemoColor(float red, float green, float blue, float colorScale) const{

	return {
		red * colorScale,
		green * colorScale,
		blue * colorScale,
		1.0f
	};

}

DirectX::XMFLOAT4 SceneLightManager::MakeSpotColor() const{

	return MakeDemoColor(
		DemoSpotDeepRedR,
		DemoSpotDeepRedG,
		DemoSpotDeepRedB,
		DemoSpotLightColorScale);

}

void SceneLightManager::SetupDemoLights(){

	// 外側 6 灯: 3列 x 2行の等間隔グリッド。
	// 中央 3 灯: キャラクター付近を追加で照らす（Point だけ明るさ控えめ）。
	constexpr std::array<float, 3> gridX = {
		-DemoGroundHalfExtentX,
		0.0f,
		DemoGroundHalfExtentX
	};
	constexpr std::array<float, 2> gridZ = {
		-DemoGroundHalfExtentZ,
		DemoGroundHalfExtentZ
	};

	constexpr std::array<DirectX::XMFLOAT3, DemoGridLightCount> gridBaseColors = {
		DirectX::XMFLOAT3{ 1.0f, 0.0f, 0.0f },
		DirectX::XMFLOAT3{ 0.0f, 0.0f, 1.0f },
		DirectX::XMFLOAT3{ 1.0f, 1.0f, 0.0f },
		DirectX::XMFLOAT3{ 0.0f, 1.0f, 0.0f },
		DirectX::XMFLOAT3{ 1.0f, 1.0f, 1.0f },
		DirectX::XMFLOAT3{ 1.0f, 0.0f, 1.0f }
	};

	constexpr std::array<DirectX::XMFLOAT3, DemoCenterLightCount> centerBaseColors = {
		DirectX::XMFLOAT3{ 1.0f, 1.0f, 0.0f },
		DirectX::XMFLOAT3{ 1.0f, 1.0f, 0.0f },
		DirectX::XMFLOAT3{ 1.0f, 1.0f, 0.0f }
	};

	constexpr std::array<DirectX::XMFLOAT3, DemoCenterLightCount> centerPositions = {
		DirectX::XMFLOAT3{ 0.0f, 0.0f, 0.0f },
		DirectX::XMFLOAT3{ -1.5f, 0.0f, 0.0f },
		DirectX::XMFLOAT3{ 1.5f, 0.0f, 0.0f }
	};

	const DirectX::XMFLOAT4 spotColor = MakeSpotColor();

	auto assignPointLight = [this](
		size_t lightIndex,
		float positionX,
		float positionZ,
		const DirectX::XMFLOAT4& lightColor){

		m_pointLights[lightIndex] = SceneLightSetup{
			{ positionX, DemoPointLightHeight, positionZ },
			DemoPointLightRange,
			{},
			{},
			lightColor,
			{}
		};

	};

	size_t lightIndex = 0;
	for (float gridZPosition : gridZ){

		for (float gridXPosition : gridX){

			const DirectX::XMFLOAT3& baseColor = gridBaseColors[lightIndex];
			const DirectX::XMFLOAT4 pointColor = MakeDemoColor(baseColor.x, baseColor.y, baseColor.z);
			assignPointLight(lightIndex, gridXPosition, gridZPosition, pointColor);
			++lightIndex;

		}

	}

	for (size_t centerLightIndex = 0; centerLightIndex < DemoCenterLightCount; ++centerLightIndex){

		const DirectX::XMFLOAT3& baseColor = centerBaseColors[centerLightIndex];
		const DirectX::XMFLOAT3& centerPosition = centerPositions[centerLightIndex];
		const DirectX::XMFLOAT4 pointColor = MakeDemoColor(
			baseColor.x,
			baseColor.y,
			baseColor.z,
			DemoCenterLightColorScale);
		assignPointLight(lightIndex, centerPosition.x, centerPosition.z, pointColor);
		++lightIndex;

	}

	m_spotLights[0] = SceneLightSetup{
		{ DemoSpotPositionX, DemoSpotLightHeight, DemoSpotPositionZ },
		DemoSpotLightRange,
		{},
		DemoSpotInnerConeDegrees,
		spotColor,
		DemoSpotOuterConeDegrees
	};

	SetupSpotLightDirections();

}

void SceneLightManager::SetupSpotLightDirections(){

	for (size_t lightIndex = 0; lightIndex < DemoSpotLightCount; ++lightIndex){

		SceneLightSetup& lightSetup = m_spotLights[lightIndex];

		const DirectX::XMFLOAT3 lookTarget = {
			DemoSpotTargetX,
			DemoSpotTargetY,
			DemoSpotTargetZ
		};

		const DirectX::XMVECTOR lightPosition = DirectX::XMLoadFloat3(&lightSetup.position);
		const DirectX::XMVECTOR targetPosition = DirectX::XMLoadFloat3(&lookTarget);
		DirectX::XMVECTOR direction = DirectX::XMVectorSubtract(targetPosition, lightPosition);
		direction = DirectX::XMVector3Normalize(direction);
		DirectX::XMStoreFloat3(&lightSetup.direction, direction);

	}

}
