#include "pch.h"

#include "SceneLightManager.h"

namespace {

/// <summary>
/// Finite3かどうかを確認する。
/// </summary>
/// <param name="values">変換または検証する値一覧</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool IsFinite3(const float values[3]) {

	return std::isfinite(values[0]) &&
		std::isfinite(values[1]) &&
		std::isfinite(values[2]);

}

/// <summary>
/// Finite4かどうかを確認する。
/// </summary>
/// <param name="values">変換または検証する値一覧</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool IsFinite4(const float values[4]) {

	return std::isfinite(values[0]) &&
		std::isfinite(values[1]) &&
		std::isfinite(values[2]) &&
		std::isfinite(values[3]);

}

}

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
void SceneLightManager::Initialize() {

	m_lights.clear();

}

/// <summary>
/// Lightを生成する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="lightData">Lightへ適用する描画Data</param>
void SceneLightManager::CreateLight(
	std::uint64_t lightId,
	const CoreLightData& lightData) {

	if (lightId == 0) {

		throw std::invalid_argument("Light id must not be zero.");

	}
	const Light light = ConvertLightData(lightData);
	ValidateLightCount(0, light.type);
	if (std::any_of(
		m_lights.begin(),
		m_lights.end(),
		[lightId](const RuntimeLight& runtimeLight) { return runtimeLight.id == lightId; })) {

		throw std::invalid_argument("Light id is already registered.");

	}
	m_lights.push_back({ lightId, light, true });

}

/// <summary>
/// Light Enabledを設定する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void SceneLightManager::SetLightEnabled(std::uint64_t lightId, bool enabled) {

	RuntimeLight& runtimeLight = FindLight(lightId);
	if (runtimeLight.enabled == enabled) {

		return;

	}
	if (enabled) {

		ValidateLightCount(lightId, runtimeLight.light.type);

	}
	runtimeLight.enabled = enabled;

}

/// <summary>
/// Light Dataを設定する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="lightData">Lightへ適用する描画Data</param>
void SceneLightManager::SetLightData(
	std::uint64_t lightId,
	const CoreLightData& lightData) {

	const Light light = ConvertLightData(lightData);
	ValidateLightCount(lightId, light.type);
	FindLight(lightId).light = light;

}

/// <summary>
/// Lightを破棄する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
void SceneLightManager::DestroyLight(std::uint64_t lightId) {

	const auto iterator = std::find_if(
		m_lights.begin(),
		m_lights.end(),
		[lightId](const RuntimeLight& light) { return light.id == lightId; });
	if (iterator == m_lights.end()) {

		throw std::runtime_error("Light resource was not found.");

	}
	m_lights.erase(iterator);

}

/// <summary>
/// 有効なDirectional / Point / Spot LightをShader用Scene Constantへ詰める。
/// </summary>
/// <param name="constantBuffer">GPUへBindするConstant Buffer Resource</param>
/// <param name="cameraPosition">World SpaceのCamera Position</param>
void SceneLightManager::FillSceneConstants(
	SceneConstantBuffer& constantBuffer,
	const DirectX::XMFLOAT3& cameraPosition) const{

	constantBuffer.cameraPosition = {
		cameraPosition.x,
		cameraPosition.y,
		cameraPosition.z,
		1.0f
	};
	constantBuffer.lightPosition = { 0.0f, 0.0f, 0.0f, 1.0f };
	constantBuffer.lightDirection = { 0.0f, -1.0f, 0.0f, 0.0f };
	constantBuffer.lightColor = { 0.0f, 0.0f, 0.0f, 1.0f };
	constantBuffer.ambientLight = { 0.0f, 0.0f, 0.0f, 1.0f };
	for (GpuSceneLight& gpuLight : constantBuffer.sceneLights) {

		gpuLight = {};

	}

	const RuntimeLight* directional = FindDirectionalLight();
	if (directional != nullptr) {

		const Light& light = directional->light;
		constantBuffer.lightPosition = {
			light.position.x,
			light.position.y,
			light.position.z,
			1.0f
		};
		constantBuffer.lightDirection = {
			light.direction.x,
			light.direction.y,
			light.direction.z,
			0.0f
		};
		constantBuffer.lightColor = light.color;
		constantBuffer.ambientLight = light.ambientColor;

	}

	UINT localLightCount = 0;
	for (const RuntimeLight& runtimeLight : m_lights) {

			if (!runtimeLight.enabled) {

				continue;

			}
			const Light& light = runtimeLight.light;
		if (light.type == LightType::Directional ||
			light.type == LightType::None) {

			continue;

		}
		if (localLightCount >= SceneLightCount) {

			break;

		}

		GpuSceneLight& gpuLight = constantBuffer.sceneLights[localLightCount++];
		gpuLight.positionRange = {
			light.position.x,
			light.position.y,
			light.position.z,
			light.range
		};
		const bool isSpot = light.type == LightType::Spot;
		gpuLight.directionInner = {
			light.direction.x,
			light.direction.y,
			light.direction.z,
			isSpot
				? std::cos(DirectX::XMConvertToRadians(light.innerConeAngleDegrees))
				: 0.0f
		};
		gpuLight.colorOuter = {
			light.color.x,
			light.color.y,
			light.color.z,
			isSpot
				? std::cos(DirectX::XMConvertToRadians(light.outerConeAngleDegrees))
				: 0.0f
		};

	}

	constantBuffer.lightParams = {
		directional != nullptr
			? static_cast<float>(static_cast<UINT>(LightType::Directional))
			: static_cast<float>(static_cast<UINT>(LightType::None)),
		static_cast<float>(localLightCount),
		0.0f,
		0.0f
	};

}

/// <summary>
/// Directional Light Directionを取得する。
/// </summary>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT3 SceneLightManager::GetDirectionalLightDirection() const{

	const RuntimeLight* directional = FindDirectionalLight();
	return directional != nullptr
		? directional->light.direction
		: DirectX::XMFLOAT3{ 0.0f, -1.0f, 0.0f };

}

/// <summary>
/// Light Dataを変換する。
/// </summary>
/// <param name="lightData">Lightへ適用する描画Data</param>
/// <returns>変換したLight Dataを返す。</returns>
Light SceneLightManager::ConvertLightData(const CoreLightData& lightData) {

	if (!IsFinite3(lightData.position) ||
		!IsFinite3(lightData.direction) ||
		!IsFinite4(lightData.color) ||
		!IsFinite4(lightData.ambientColor) ||
		!std::isfinite(lightData.range) ||
		!std::isfinite(lightData.innerConeAngleDegrees) ||
		!std::isfinite(lightData.outerConeAngleDegrees)) {

		throw std::invalid_argument("Light data must contain finite values.");

	}

	Light light;
	switch (lightData.type) {
	case CoreLightType_Directional:
		light.type = LightType::Directional;
		break;
	case CoreLightType_Point:
		light.type = LightType::Point;
		break;
	case CoreLightType_Spot:
		light.type = LightType::Spot;
		break;
	default:
		throw std::invalid_argument("Light type is invalid.");
	}
	if (light.type != LightType::Directional && lightData.range <= 0.0f) {

		throw std::invalid_argument("Point and Spot Light range must be greater than zero.");

	}
	if (light.type == LightType::Spot &&
		(lightData.innerConeAngleDegrees < 0.0f ||
			lightData.outerConeAngleDegrees <= 0.0f ||
			lightData.innerConeAngleDegrees > lightData.outerConeAngleDegrees ||
			lightData.outerConeAngleDegrees >= 90.0f)) {

		throw std::invalid_argument("Spot Light cone angles are invalid.");

	}

	light.position = {
		lightData.position[0],
		lightData.position[1],
		lightData.position[2]
	};
	light.direction = {
		lightData.direction[0],
		lightData.direction[1],
		lightData.direction[2]
	};
	light.color = {
		lightData.color[0],
		lightData.color[1],
		lightData.color[2],
		lightData.color[3]
	};
	light.ambientColor = {
		lightData.ambientColor[0],
		lightData.ambientColor[1],
		lightData.ambientColor[2],
		lightData.ambientColor[3]
	};
	light.range = lightData.range;
	light.innerConeAngleDegrees = lightData.innerConeAngleDegrees;
	light.outerConeAngleDegrees = lightData.outerConeAngleDegrees;
	return light;

}

/// <summary>
/// Light Countを検証する。
/// </summary>
/// <param name="replacingLightId">操作対象replacingLightのRuntime ID</param>
/// <param name="type">生成または変換対象の種別</param>
void SceneLightManager::ValidateLightCount(
	std::uint64_t replacingLightId,
	LightType type) const{

	UINT directionalCount = 0;
	UINT localCount = 0;
	for (const RuntimeLight& runtimeLight : m_lights) {

			if (runtimeLight.id == replacingLightId || !runtimeLight.enabled) {

			continue;

		}
		if (runtimeLight.light.type == LightType::Directional) {

			++directionalCount;

		}
		else if (runtimeLight.light.type == LightType::Point ||
			runtimeLight.light.type == LightType::Spot) {

			++localCount;

		}

	}

	if (type == LightType::Directional && directionalCount >= 1) {

		throw std::invalid_argument("Only one Directional Light is supported by the current shadow pipeline.");

	}
	if ((type == LightType::Point || type == LightType::Spot) &&
		localCount >= SceneLightCount) {

		throw std::invalid_argument("The current shader supports up to nine Point/Spot Lights.");

	}

}

/// <summary>
/// Lightを検索する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <returns>検索したLightを返す。</returns>
SceneLightManager::RuntimeLight& SceneLightManager::FindLight(std::uint64_t lightId) {

	const auto iterator = std::find_if(
		m_lights.begin(),
		m_lights.end(),
		[lightId](const RuntimeLight& light) { return light.id == lightId; });
	if (iterator == m_lights.end()) {

		throw std::runtime_error("Light resource was not found.");

	}
	return *iterator;

}

/// <summary>
/// Directional Lightを検索する。
/// </summary>
/// <returns>検索したDirectional Lightを返す。</returns>
const SceneLightManager::RuntimeLight* SceneLightManager::FindDirectionalLight() const{

	const auto iterator = std::find_if(
		m_lights.begin(),
		m_lights.end(),
		[](const RuntimeLight& light) {

				return light.enabled && light.light.type == LightType::Directional;

		});
	return iterator != m_lights.end() ? &*iterator : nullptr;

}
