#include "pch.h"
#include "EnvironmentRenderer.h"
#include "FileLoader.h"
#include "PipelineStateManager.h"

/// <summary>
/// Resourceを変更する前に非有限値や無効な範囲を拒否する。
/// </summary>
/// <param name="settings">適用する環境設定</param>
void EnvironmentRenderer::Validate(const CoreEnvironmentData &settings) {

	const float values[] = {settings.skyboxYawDegrees, settings.skyboxExposure,    settings.fogStart,
	                        settings.fogEnd,           settings.fogColor[0],       settings.fogColor[1],
	                        settings.fogColor[2],      settings.fogMaximumOpacity, settings.directionalShadowStrength};
	if (std::any_of(std::begin(values), std::end(values),
	                [](float value) {

		                return !std::isfinite(value);

	                }) ||
	    settings.skyboxExposure < 0 || settings.fogStart < 0 || settings.fogEnd <= settings.fogStart ||
	    settings.fogEnabled < 0 || settings.fogEnabled > 1 || settings.fogMaximumOpacity < 0 ||
	    settings.fogMaximumOpacity > 1 || settings.directionalShadowStrength < 0 ||
	    settings.directionalShadowStrength > 1 ||
	    std::any_of(std::begin(settings.fogColor), std::end(settings.fogColor), [](float value) {

		    return value < 0 || value > 1;

	    })) {

		throw std::invalid_argument("環境設定には有限値を指定してください。霧の範囲には正の値、RGBと不透明度には0から1の値が必要です。");

	}

}

/// <summary>
/// 検証後にPSOを準備して設定を複写する。
/// </summary>
/// <param name="settings">適用する環境設定</param>
/// <param name="pipelines">共有PSO生成担当</param>
void EnvironmentRenderer::Configure(const CoreEnvironmentData &settings, PipelineStateManager &pipelines) {

	Validate(settings);
	// ShaderはBuild済みPackから読み、描画中にCompileやPSO生成をしない。
	if (!m_skyPipeline) {

		const auto shader = FileLoader::LoadBinaryFile(L"Shaders/SkyboxPixelShader.cso");
		m_skyPipeline = pipelines.CreateCustomFullscreenPipelineState(shader.data(), shader.size(), true);

	}
	if (!m_fogPipeline) {

		const auto shader = FileLoader::LoadBinaryFile(L"Shaders/FogPixelShader.cso");
		m_fogPipeline = pipelines.CreateCustomFullscreenPipelineState(shader.data(), shader.size(), true);

	}
	m_settings = settings;
	m_settings.skyboxTexturePathUtf8 = nullptr;

}

/// <summary>
/// 並進を含めずCameraの基底と画角だけからSkyboxの定数を作る。
/// </summary>
/// <param name="camera">現在のCamera</param>
/// <param name="aspect">描画先の横縦比</param>
/// <returns>Skyboxの定数</returns>
MaterialConstants EnvironmentRenderer::SkyConstants(const Camera &camera, float aspect) const {

	using namespace DirectX;
	const auto forward = XMVector3Normalize(XMVectorSubtract(XMLoadFloat3(&camera.target), XMLoadFloat3(&camera.eye)));
	const auto right = XMVector3Normalize(XMVector3Cross(XMLoadFloat3(&camera.up), forward));
	const auto up = XMVector3Cross(forward, right);
	MaterialConstants result{};
	XMStoreFloat3(reinterpret_cast<XMFLOAT3 *>(result.diffuseColor), forward);
	XMStoreFloat3(reinterpret_cast<XMFLOAT3 *>(result.ambientColor), right);
	XMStoreFloat3(reinterpret_cast<XMFLOAT3 *>(result.specularColor), up);
	result.diffuseColor[3] = std::tan(XMConvertToRadians(camera.fovY) * 0.5f);
	result.ambientColor[3] = aspect;
	result.specularColor[3] = XMConvertToRadians(m_settings.skyboxYawDegrees);
	result.emissiveColor[0] = m_settings.skyboxExposure;
	return result;

}

/// <summary>
/// 正規Depthの逆変換と距離Fogの範囲を設定する。
/// </summary>
/// <param name="camera">現在のCamera</param>
/// <param name="aspect">描画先の横縦比</param>
/// <returns>Fogの定数</returns>
MaterialConstants EnvironmentRenderer::FogConstants(const Camera &camera, float aspect) const {

	MaterialConstants result{};
	std::copy(std::begin(m_settings.fogColor), std::end(m_settings.fogColor), result.diffuseColor);
	result.diffuseColor[3] = m_settings.fogMaximumOpacity;
	result.ambientColor[0] = m_settings.fogStart;
	result.ambientColor[1] = m_settings.fogEnd;
	result.ambientColor[2] = camera.nearZ;
	result.ambientColor[3] = camera.farZ;
	result.specularColor[0] = std::tan(DirectX::XMConvertToRadians(camera.fovY) * 0.5f);
	result.specularColor[1] = aspect;
	return result;

}

/// <summary>
/// Skybox PSOを参照する。
/// </summary>
/// <returns>所有PSO</returns>
ID3D12PipelineState *EnvironmentRenderer::SkyPipeline() const {

	return m_skyPipeline.Get();

}

/// <summary>
/// Fog PSOを参照する。
/// </summary>
/// <returns>所有PSO</returns>
ID3D12PipelineState *EnvironmentRenderer::FogPipeline() const {

	return m_fogPipeline.Get();

}

/// <summary>
/// Fogの設定を取得する。
/// </summary>
/// <returns>Fogが有効ならtrue</returns>
bool EnvironmentRenderer::FogEnabled() const {

	return m_settings.fogEnabled != 0;

}
