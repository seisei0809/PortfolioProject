#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

/// <summary>
/// 今のFrameのCameraを設定する。
/// </summary>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
void D3D12Renderer::SetCamera(const CoreCameraData &camera) {

	const DirectX::XMFLOAT3 position = {camera.position[0], camera.position[1], camera.position[2]};
	const DirectX::XMFLOAT3 forward = {camera.forward[0], camera.forward[1], camera.forward[2]};
	const DirectX::XMFLOAT3 up = {camera.up[0], camera.up[1], camera.up[2]};
	if (!std::isfinite(camera.fovYDegrees) || camera.fovYDegrees <= 0.0f || camera.fovYDegrees >= 180.0f ||
	    !std::isfinite(camera.nearZ) || !std::isfinite(camera.farZ) || camera.nearZ <= 0.0f ||
	    camera.farZ <= camera.nearZ) {

		throw std::invalid_argument("カメラの投影設定が不正です。");

	}
	m_camera.eye = position;
	m_camera.target = {position.x + forward.x, position.y + forward.y, position.z + forward.z};
	m_camera.up = up;
	m_camera.fovY = camera.fovYDegrees;
	m_camera.nearZ = camera.nearZ;
	m_camera.farZ = camera.farZ;

}

/// <summary>
/// 背景の色・Bloom・影・描画の方式を変える。
/// </summary>
/// <param name="settings">Bloomなどの描画設定</param>
void D3D12Renderer::SetRenderSettings(const CoreRenderSettingsData &settings) {

	const std::array<float, 16> finiteValues = {settings.clearColor[0],
	                                            settings.clearColor[1],
	                                            settings.clearColor[2],
	                                            settings.clearColor[3],
	                                            settings.bloomThreshold,
	                                            settings.bloomKnee,
	                                            settings.bloomStrength,
	                                            settings.bloomBlurScale,
	                                            settings.directionalShadowDistance,
	                                            settings.directionalShadowSize,
	                                            settings.directionalShadowNearZ,
	                                            settings.directionalShadowFarZ,
	                                            settings.directionalShadowViewDistance,
	                                            settings.directionalShadowNearSplit,
	                                            settings.directionalShadowMiddleSplit,
	                                            settings.directionalShadowBlendFraction};
	if (std::any_of(finiteValues.begin(), finiteValues.end(),
	                [](float value) {

		                return !std::isfinite(value);

	                }) ||
	    settings.bloomThreshold < 0.0f || settings.bloomKnee < 0.0f || settings.bloomStrength < 0.0f ||
	    settings.bloomBlurScale <= 0.0f || settings.directionalShadowDistance <= 0.0f ||
	    settings.directionalShadowViewDistance <= 0.0f || settings.directionalShadowSize <= 0.0f ||
	    settings.directionalShadowNearZ <= 0.0f ||
	    settings.directionalShadowFarZ <= settings.directionalShadowNearZ ||
	    settings.directionalShadowNearSplit <= 0 ||
	    settings.directionalShadowMiddleSplit <= settings.directionalShadowNearSplit ||
	    settings.directionalShadowMiddleSplit >= settings.directionalShadowViewDistance ||
	    settings.directionalShadowBlendFraction < 0 || settings.directionalShadowBlendFraction > 0.5f) {

		throw std::invalid_argument("描画の設定が不正です。");

	}

	m_clearColor = {settings.clearColor[0], settings.clearColor[1], settings.clearColor[2], settings.clearColor[3]};
	m_normalTextureEnabled = settings.normalMappingEnabled != 0;
	m_gpuInstancingEnabled = settings.gpuInstancingEnabled != 0;
	m_bloomEnabled = settings.bloomEnabled != 0;
	m_particleTrailEnabled = settings.particleTrailEnabled != 0;
	m_debugUiEnabled = settings.debugUiEnabled != 0;
	m_physicsDebugDrawEnabled = settings.physicsDebugDrawEnabled != 0;
	m_modelPhysics.SetEnabled(settings.swayEnabled != 0);
	m_bloomThreshold = settings.bloomThreshold;
	m_bloomKnee = settings.bloomKnee;
	m_bloomStrength = settings.bloomStrength;
	m_bloomBlurScale = settings.bloomBlurScale;
	m_shadowCameraDistance = settings.directionalShadowDistance;
	m_shadowCameraSize = settings.directionalShadowSize;
	m_shadowCameraNearZ = settings.directionalShadowNearZ;
	m_shadowCameraFarZ = settings.directionalShadowFarZ;
	m_shadowViewDistance = settings.directionalShadowViewDistance;
	m_shadowNearSplit = settings.directionalShadowNearSplit;
	m_shadowMiddleSplit = settings.directionalShadowMiddleSplit;
	m_shadowBlendFraction = settings.directionalShadowBlendFraction;

}

/// <summary>
/// 環境ShaderとSkybox Textureを準備し設定を適用する。
/// </summary>
/// <param name="environment">SkyboxとFogの設定</param>
void D3D12Renderer::SetEnvironment(const CoreEnvironmentData &environment) {

	EnvironmentRenderer::Validate(environment);
	const std::string path = environment.skyboxTexturePathUtf8 != nullptr ? environment.skyboxTexturePathUtf8 : "";
	const UINT index =
	    path.empty() ? InvalidTextureIndex : CreateTextureFromFile(CoreUtilities::PathFromUtf8(path));
	if (index != InvalidTextureIndex) {

		const auto description = m_textureSlots.Resource(index)->GetDesc();
		if (description.Width % 4 != 0 || description.Height % 3 != 0 ||
		    description.Width / 4 != description.Height / 3) {

			throw std::invalid_argument("スカイボックスには正方形の面を4×3に並べた十字型のキューブマップが必要です。");

		}

	}
	m_environment.Configure(environment, m_pipelineStateManager);
	m_directionalShadowStrength = environment.directionalShadowStrength;
	m_skyboxTextureIndex = index;
	m_skyboxTextureCacheKey =
	    path.empty() ? std::wstring{} : NormalizeTextureCacheKey(CoreUtilities::PathFromUtf8(path));

}

/// <summary>
/// Materialと全投影箱の検証が成功した場合だけ一覧を更新する。
/// </summary>
/// <param name="decals">新しいデカールの一覧</param>
void D3D12Renderer::SetDecals(const std::vector<DecalDrawData> &decals) {

	if (!decals.empty()) {

		m_decals.Prepare(m_pipelineStateManager);

	}
	for (const auto &decal : decals) {

		const auto &resource = FindRuntimeMaterial(decal.materialId);
		if (!resource.customShader && resource.builtinShader != "Decal") {

			throw std::invalid_argument("投影デカールにはDecalまたは独自のデカール用PixelShaderが必要です。");

		}
		m_decals.Pipeline(resource.material.blendMode);
		if (resource.customShader) {

			// 場面（HDR）と画面（Back Buffer）のどちらへ投影しても止まらないよう、両方を先に作る。
			ResolveFullscreenPipelineState(resource, true, true);
			ResolveFullscreenPipelineState(resource, true, false);

		}

	}
	m_decals.Set(decals);

}

/// <summary>
/// 平行光かPoint / Spot Lightを作り、実行時IDを返す。
/// </summary>
/// <param name="lightData">Lightへ適用する描画Data</param>
/// <returns>作ったLightのID</returns>
std::uint64_t D3D12Renderer::CreateLight(const CoreLightData &lightData) {

	const std::uint64_t lightId = m_nextRuntimeResourceId++;
	m_sceneLightManager.CreateLight(lightId, lightData);
	return lightId;

}

/// <summary>
/// Lightの色・強さ・向き・範囲を変える。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="lightData">Lightへ適用する描画Data</param>
void D3D12Renderer::SetLightData(std::uint64_t lightId, const CoreLightData &lightData) {

	m_sceneLightManager.SetLightData(lightId, lightData);

}

/// <summary>
/// Lightを点けるか消すかを切り替える。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void D3D12Renderer::SetLightEnabled(std::uint64_t lightId, bool enabled) {

	m_sceneLightManager.SetLightEnabled(lightId, enabled);

}

/// <summary>
/// Lightを破棄する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
void D3D12Renderer::DestroyLight(std::uint64_t lightId) {

	m_sceneLightManager.DestroyLight(lightId);

}

/// <summary>
/// CameraのView行列を作る。
/// </summary>
/// <returns>Cameraの視点の行列</returns>
DirectX::XMMATRIX D3D12Renderer::CreateViewMatrix() const {

	// Cameraの位置、注視点、上方向からView行列を作る。
	// LookAtなので、eyeを動かしてもtargetを見続ける。
	const DirectX::XMVECTOR eye = DirectX::XMLoadFloat3(&m_camera.eye);
	const DirectX::XMVECTOR target = DirectX::XMLoadFloat3(&m_camera.target);
	const DirectX::XMVECTOR up = DirectX::XMLoadFloat3(&m_camera.up);

	return DirectX::XMMatrixLookAtLH(eye, target, up);

}

/// <summary>
/// Cameraの画角と描画領域の縦横比から投影行列を作る。
/// </summary>
/// <returns>透視投影の行列</returns>
DirectX::XMMATRIX D3D12Renderer::CreateProjectionMatrix() const {

	// 画面の縦横比に合わせて透視投影行列を作る。
	const float aspectRatio = static_cast<float>(m_clientWidth) / static_cast<float>(m_clientHeight);

	return DirectX::XMMatrixPerspectiveFovLH(DirectX::XMConvertToRadians(m_camera.fovY), aspectRatio,
	                                         m_camera.nearZ, m_camera.farZ);

}
