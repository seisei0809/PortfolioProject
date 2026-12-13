#include "pch.h"

#include "Renderer.h"

namespace {

// ゲーム側の描画先を消す色。何も描かなかった所は透明の黒になる。
constexpr std::array<float, 4> RenderTextureClearColor = {0.0f, 0.0f, 0.0f, 0.0f};

/// <summary>
/// C APIの色の形式をDXGIの形式へ直す。
/// </summary>
/// <param name="format">C APIの色の形式</param>
/// <returns>DXGIの形式</returns>
DXGI_FORMAT ToDxgiFormat(CoreRenderTextureFormat format) {

	switch (format) {

	case CoreRenderTextureFormat_RGBA8:
		return DXGI_FORMAT_R8G8B8A8_UNORM;
	case CoreRenderTextureFormat_RGBA16F:
		return DXGI_FORMAT_R16G16B16A16_FLOAT;
	case CoreRenderTextureFormat_RGBA32F:
		return DXGI_FORMAT_R32G32B32A32_FLOAT;
	case CoreRenderTextureFormat_RG16F:
		return DXGI_FORMAT_R16G16_FLOAT;
	case CoreRenderTextureFormat_R16F:
		return DXGI_FORMAT_R16_FLOAT;
	case CoreRenderTextureFormat_R32F:
		return DXGI_FORMAT_R32_FLOAT;
	case CoreRenderTextureFormat_R8:
		return DXGI_FORMAT_R8_UNORM;

	}
	throw std::invalid_argument("RenderTextureの色の形式が不正です。");

}

} // namespace

/// <summary>
/// 汎用の命令の描画先を切り替え、指定に応じて色・深度・ステンシルを消す。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunSetRenderTargetPass(const RenderPassStep &step) {

	EndGenericRenderTarget();
	if (step.targets[0] != 0) {

		// 描画先の色を書ける状態にする。破棄された描画先が混じっていたら既定の描画先のままにする。
		bool available = true;
		for (std::uint64_t id : step.targets) {

			available = available && (id == 0 || FindRenderTexture(id) != nullptr);

		}
		if (available) {

			m_genericTarget = step;
			m_genericTargetActive = true;
			for (std::uint64_t id : step.targets) {

				if (id != 0) {

					TransitionResource(FindRenderTexture(id)->color.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
					                   D3D12_RESOURCE_STATE_RENDER_TARGET);

				}

			}

		}

	}
	BindCurrentRenderTarget();
	const bool clearColor = (step.flags & ClearColorFlag) != 0;
	D3D12_CLEAR_FLAGS depthFlags = static_cast<D3D12_CLEAR_FLAGS>(0);
	if ((step.flags & ClearDepthFlag) != 0) {

		depthFlags |= D3D12_CLEAR_FLAG_DEPTH;

	}
	if ((step.flags & ClearStencilFlag) != 0) {

		depthFlags |= D3D12_CLEAR_FLAG_STENCIL;

	}
	if (clearColor) {

		// ゲーム側の描画先は透明の黒、既定の描画先は背景の色で消す。
		const float *color = m_genericTargetActive ? RenderTextureClearColor.data() : m_clearColor.data();
		for (UINT slot = 0; slot < m_boundTarget.layout.colorCount; ++slot) {

			m_commandList->ClearRenderTargetView(m_boundTarget.rtvs[slot], color, 0, nullptr);

		}

	}
	if (depthFlags != 0 && m_boundTarget.dsv.ptr != 0) {

		const auto stencil = static_cast<UINT8>((step.flags >> 8) & 0xFFu);
		m_commandList->ClearDepthStencilView(m_boundTarget.dsv, depthFlags, 1.0f, stencil, 0, nullptr);

	}

}

/// <summary>
/// Materialの全画面Shaderを描画先へ掛ける。t0はsource（無ければ場面の色）、t1は場面の深度。
/// 場面の色へ掛ける時は、場面の色を読み替える形で描く。ステンシルを使うMaterialは描画先の深度のステンシルと比べる。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunBlitPass(const RenderPassStep &step) {

	// パスの並びに残ったMaterialや描画先が先に破棄されていたら、このパスは描かない。
	const RuntimeMaterialResource *material = TryFindRuntimeMaterial(step.material);
	RenderTextureResource *source = step.source != 0 ? FindRenderTexture(step.source) : nullptr;
	if (material == nullptr || (step.source != 0 && source == nullptr) ||
	    (step.targets[0] != 0 && FindRenderTexture(step.targets[0]) == nullptr)) {

		return;

	}
	const bool currentTarget =
	    step.targets[0] == 0 || (m_genericTargetActive && std::find(m_genericTarget.targets.begin(),
	                                                                m_genericTarget.targets.end(),
	                                                                step.targets[0]) != m_genericTarget.targets.end());
	RenderTextureResource *explicitTarget = currentTarget ? nullptr : FindRenderTexture(step.targets[0]);
	const bool sceneInPlace = currentTarget && !m_genericTargetActive && m_scenePhase;
	const bool useStencil = material->material.stencil.enabled;

	// 描く先の形・View・Viewport・深度を決める。
	BoundRenderTarget destination = m_boundTarget;
	bool sceneDepthAsStencil = false;
	if (explicitTarget != nullptr) {

		destination.layout = LayoutOf(*explicitTarget);
		destination.rtvs = {explicitTarget->rtvHeap->GetCPUDescriptorHandleForHeapStart()};
		destination.dsv = explicitTarget->withDepth ? explicitTarget->dsvHeap->GetCPUDescriptorHandleForHeapStart()
		                                            : D3D12_CPU_DESCRIPTOR_HANDLE{};
		destination.viewport = ViewportOf(*explicitTarget);
		destination.scissor = ScissorOf(*explicitTarget);

	} else if (sceneInPlace) {

		// 場面の色を読みながら同じTextureへは書けないので、霧と同じく読み替え先へ描いて入れ替える。
		destination.rtvs = {m_fogColor.rtv};

	}
	if (!m_genericTargetActive && explicitTarget == nullptr) {

		sceneDepthAsStencil = useStencil;

	}
	if (!useStencil) {

		destination.layout.depthFormat = DXGI_FORMAT_UNKNOWN;
		destination.dsv = {};

	} else if (destination.dsv.ptr == 0) {

		throw std::invalid_argument("ステンシルを使う全画面のMaterialは、深度を持つ描画先へ掛けてください。");

	}

	// 読む物をShaderから読める状態にする。場面の深度は、ステンシルと比べる時は読み取り専用の深度としても結ぶ。
	m_commandList->OMSetRenderTargets(0, nullptr, FALSE, nullptr);
	if (m_scenePhase) {

		TransitionResource(m_sceneColor.texture.Get(), D3D12_RESOURCE_STATE_RENDER_TARGET,
		                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

	}
	const D3D12_RESOURCE_STATES depthRead =
	    sceneDepthAsStencil ? D3D12_RESOURCE_STATE_DEPTH_READ | D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE
	                        : D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE;
	TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE, depthRead);
	if (sceneDepthAsStencil) {

		destination.dsv = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
		destination.dsv.ptr += static_cast<SIZE_T>(SceneDepthReadOnlyDsvIndex) *
		                       m_graphics.Device()->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_DSV);

	}
	if (explicitTarget != nullptr) {

		TransitionResource(explicitTarget->color.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
		                   D3D12_RESOURCE_STATE_RENDER_TARGET);

	} else if (sceneInPlace) {

		TransitionResource(m_fogColor.texture.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
		                   D3D12_RESOURCE_STATE_RENDER_TARGET);

	}

	const BlendMode blendMode = sceneInPlace ? BlendMode::Opaque : material->material.blendMode;
	m_commandList->OMSetRenderTargets(destination.layout.colorCount, destination.rtvs.data(), FALSE,
	                                  destination.dsv.ptr != 0 ? &destination.dsv : nullptr);
	m_commandList->SetPipelineState(ResolveBlitPipelineState(*material, destination.layout, blendMode));
	if (useStencil) {

		m_commandList->OMSetStencilRef(material->material.stencil.reference);

	}
	m_commandList->SetGraphicsRootDescriptorTable(1, source != nullptr ? m_textureSlots.Srv(source->textureIndex)
	                                                                     : m_sceneColor.srv);
	m_commandList->SetGraphicsRootDescriptorTable(2, m_sceneDepthSrvGpuHandle);
	BindCustomTextures(material->material);
	m_materialConstants.Bind(m_commandList.Get(), material->material.constants);
	DrawFullscreenQuad(nullptr, &destination.viewport);

	// 描いた先と、読んだ場面の色・深度を元の状態へ戻す。
	m_commandList->OMSetRenderTargets(0, nullptr, FALSE, nullptr);
	if (explicitTarget != nullptr) {

		TransitionResource(explicitTarget->color.Get(), D3D12_RESOURCE_STATE_RENDER_TARGET,
		                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

	} else if (sceneInPlace) {

		TransitionResource(m_fogColor.texture.Get(), D3D12_RESOURCE_STATE_RENDER_TARGET,
		                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
		std::swap(m_sceneColor.texture, m_fogColor.texture);
		std::swap(m_sceneColor.rtv, m_fogColor.rtv);
		std::swap(m_sceneColor.srv, m_fogColor.srv);

	}
	TransitionResource(m_depthBuffer.Get(), depthRead, D3D12_RESOURCE_STATE_DEPTH_WRITE);
	if (m_scenePhase) {

		TransitionResource(m_sceneColor.texture.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
		                   D3D12_RESOURCE_STATE_RENDER_TARGET);

	}
	SetCommonGraphicsState();
	BindCurrentRenderTarget();

}

/// <summary>
/// レイヤーのModelを今の描画先へ描く。flagsで不透明・半透明・Instancingの配置を選び、cameraで描くCameraを選ぶ。
/// Materialがあれば、そのShaderと値で描く（形を切り抜くTextureは元のまま）。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunDrawRenderersPass(const RenderPassStep &step) {

	if (step.material != 0) {

		m_overrideMaterial = TryFindRuntimeMaterial(step.material);
		if (m_overrideMaterial == nullptr) {

			return;

		}

	}
	if (step.camera > m_renderCameras.size()) {

		m_overrideMaterial = nullptr;
		return;

	}
	BindCurrentRenderTarget();
	BeginDrawCamera(step.camera, m_boundTarget.viewport.Width / m_boundTarget.viewport.Height);
	m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
	m_commandList->IASetIndexBuffer(&m_indexBufferView);
	const bool instanced = (step.flags & DrawRenderersInstancedFlag) != 0;
	if ((step.flags & DrawRenderersOpaqueFlag) != 0) {

		DrawOpaqueModels(std::nullopt, std::nullopt, step.argument);
		if (instanced) {

			DrawInstancedModelPass(std::nullopt, step.argument);

		}

	}
	if ((step.flags & DrawRenderersTransparentFlag) != 0) {

		DrawNonOpaqueModelPass(step.argument, std::nullopt, instanced);

	}
	m_drawCamera.reset();
	m_overrideMaterial = nullptr;

}

/// <summary>
/// DrawRenderersのCameraの番号から、描く時のView行列・投影行列・位置を決める。
/// 場面のCameraで画面と同じ縦横比なら、毎Frame作った定数をそのまま使うので何もしない。
/// </summary>
/// <param name="camera">Cameraの番号。0なら場面のCamera</param>
/// <param name="aspectRatio">描画先の縦横比</param>
void D3D12Renderer::BeginDrawCamera(std::uint32_t camera, float aspectRatio) {

	m_drawCamera.reset();
	const float screenAspect = static_cast<float>(m_clientWidth) / static_cast<float>(m_clientHeight);
	if (camera == 0 && std::abs(aspectRatio - screenAspect) < 0.0001f) {

		return;

	}
	const Camera &source = camera == 0 ? m_camera : m_renderCameras[camera - 1];
	DrawCameraState state{};
	DirectX::XMStoreFloat4x4(&state.view,
	                         DirectX::XMMatrixLookAtLH(DirectX::XMLoadFloat3(&source.eye), DirectX::XMLoadFloat3(&source.target),
	                                                   DirectX::XMLoadFloat3(&source.up)));
	DirectX::XMStoreFloat4x4(&state.projection,
	                         DirectX::XMMatrixPerspectiveFovLH(DirectX::XMConvertToRadians(source.fovY), aspectRatio,
	                                                           source.nearZ, source.farZ));
	state.eye = source.eye;
	m_drawCamera = state;

}

/// <summary>
/// パスのModelの場面の定数を結び付ける。場面以外のCameraで描く間は、そのCameraの定数を作って結ぶ。
/// </summary>
/// <param name="model">描くModel</param>
/// <param name="passIndex">パスの番号</param>
void D3D12Renderer::BindModelConstants(const ModelInstance &model, UINT passIndex) {

	if (!m_drawCamera.has_value()) {

		m_commandList->SetGraphicsRootConstantBufferView(0, PassConstantBufferAddress(model, passIndex));
		return;

	}
	SceneConstantBuffer constants =
	    CreateSceneConstants(PassWorldMatrix(model, passIndex), DirectX::XMLoadFloat4x4(&m_drawCamera->view),
	                         DirectX::XMLoadFloat4x4(&m_drawCamera->projection), &m_drawCamera->eye);
	constants.lightParams.x = model.visual.passes[passIndex].screenMarginPixels;
	m_commandList->SetGraphicsRootConstantBufferView(0, m_materialConstants.Upload(&constants, sizeof(constants)));

}

/// <summary>
/// Instancingの群の場面の定数を結び付ける。場面以外のCameraで描く間は、そのCameraの定数を作って結ぶ。
/// </summary>
/// <param name="group">描く群</param>
void D3D12Renderer::BindGroupConstants(const InstancedModelGroup &group) {

	if (!m_drawCamera.has_value()) {

		m_commandList->SetGraphicsRootConstantBufferView(0, group.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
		return;

	}
	const SceneConstantBuffer constants =
	    CreateSceneConstants(DirectX::XMMatrixIdentity(), DirectX::XMLoadFloat4x4(&m_drawCamera->view),
	                         DirectX::XMLoadFloat4x4(&m_drawCamera->projection), &m_drawCamera->eye);
	m_commandList->SetGraphicsRootConstantBufferView(0, m_materialConstants.Upload(&constants, sizeof(constants)));

}

/// <summary>
/// DrawRenderersで場面以外から描くためのCameraの一覧を設定する。
/// </summary>
/// <param name="cameras">Cameraの一覧。番号1が先頭</param>
void D3D12Renderer::SetRenderCameras(const std::vector<CoreCameraData> &cameras) {

	std::vector<Camera> converted;
	converted.reserve(cameras.size());
	for (const CoreCameraData &camera : cameras) {

		if (!std::isfinite(camera.fovYDegrees) || camera.fovYDegrees <= 0.0f || camera.fovYDegrees >= 180.0f ||
		    !std::isfinite(camera.nearZ) || !std::isfinite(camera.farZ) || camera.nearZ <= 0.0f ||
		    camera.farZ <= camera.nearZ) {

			throw std::invalid_argument("描画に使うカメラの投影設定が不正です。");

		}
		Camera result;
		result.eye = {camera.position[0], camera.position[1], camera.position[2]};
		result.target = {camera.position[0] + camera.forward[0], camera.position[1] + camera.forward[1],
		                 camera.position[2] + camera.forward[2]};
		result.up = {camera.up[0], camera.up[1], camera.up[2]};
		result.fovY = camera.fovYDegrees;
		result.nearZ = camera.nearZ;
		result.farZ = camera.farZ;
		converted.push_back(result);

	}
	m_renderCameras = std::move(converted);

}

/// <summary>
/// 汎用の命令の描画先を既定へ戻し、ゲーム側の描画先をShaderから読める状態へ戻す。
/// </summary>
void D3D12Renderer::EndGenericRenderTarget() {

	if (!m_genericTargetActive) {

		return;

	}
	for (std::uint64_t id : m_genericTarget.targets) {

		if (RenderTextureResource *renderTexture = id != 0 ? FindRenderTexture(id) : nullptr) {

			TransitionResource(renderTexture->color.Get(), D3D12_RESOURCE_STATE_RENDER_TARGET,
			                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

		}

	}
	m_genericTarget = {};
	m_genericTargetActive = false;

}

/// <summary>
/// 今の描画先（ゲーム側の描画先、場面の色と深度、Back Bufferと場面の深度）を結び付け、その形を覚える。
/// </summary>
void D3D12Renderer::BindCurrentRenderTarget() {

	BoundRenderTarget bound;
	bound.viewport = m_viewport;
	bound.scissor = m_scissorRect;
	bound.dsv = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
	if (m_genericTargetActive) {

		const RenderTextureResource &first = *FindRenderTexture(m_genericTarget.targets[0]);
		bound.layout.colorCount = 0;
		for (std::uint64_t id : m_genericTarget.targets) {

			if (id == 0) {

				break;

			}
			const RenderTextureResource &target = *FindRenderTexture(id);
			bound.rtvs[bound.layout.colorCount] = target.rtvHeap->GetCPUDescriptorHandleForHeapStart();
			bound.layout.colorFormats[bound.layout.colorCount] = target.colorFormat;
			++bound.layout.colorCount;

		}
		const RenderTextureResource *depth =
		    FindRenderTexture(m_genericTarget.depthTarget != 0 ? m_genericTarget.depthTarget : m_genericTarget.targets[0]);
		bound.dsv = depth != nullptr && depth->withDepth ? depth->dsvHeap->GetCPUDescriptorHandleForHeapStart()
		                                                 : D3D12_CPU_DESCRIPTOR_HANDLE{};
		bound.layout.depthFormat = bound.dsv.ptr != 0 ? DepthBufferFormat : DXGI_FORMAT_UNKNOWN;
		bound.viewport = ViewportOf(first);
		bound.scissor = ScissorOf(first);

	} else if (m_scenePhase) {

		bound.layout = SceneTargetLayout();
		bound.rtvs[0] = m_sceneColor.rtv;

	} else {

		bound.layout = ScreenTargetLayout();
		bound.rtvs[0] = GetCurrentBackBufferRtvHandle();

	}
	m_commandList->OMSetRenderTargets(bound.layout.colorCount, bound.rtvs.data(), FALSE,
	                                  bound.dsv.ptr != 0 ? &bound.dsv : nullptr);
	m_commandList->RSSetViewports(1, &bound.viewport);
	m_commandList->RSSetScissorRects(1, &bound.scissor);
	m_boundTarget = bound;

}

/// <summary>
/// 描画先の色1枚と深度の形を返す。
/// </summary>
/// <param name="renderTexture">描画先</param>
/// <returns>形</returns>
RenderTargetLayout D3D12Renderer::LayoutOf(const RenderTextureResource &renderTexture) {

	RenderTargetLayout layout;
	layout.colorCount = 1;
	layout.colorFormats[0] = renderTexture.colorFormat;
	layout.depthFormat = renderTexture.withDepth ? DepthBufferFormat : DXGI_FORMAT_UNKNOWN;
	return layout;

}

/// <summary>
/// 場面（HDRの色と場面の深度）の形を返す。
/// </summary>
/// <returns>場面の形</returns>
RenderTargetLayout D3D12Renderer::SceneTargetLayout() noexcept {

	RenderTargetLayout layout;
	layout.colorFormats[0] = SceneColorFormat;
	layout.depthFormat = DepthBufferFormat;
	return layout;

}

/// <summary>
/// 画面（Back Bufferと場面の深度）の形を返す。
/// </summary>
/// <returns>画面の形</returns>
RenderTargetLayout D3D12Renderer::ScreenTargetLayout() noexcept {

	RenderTargetLayout layout;
	layout.colorFormats[0] = ColorBufferFormat;
	layout.depthFormat = DepthBufferFormat;
	return layout;

}

/// <summary>
/// 描画先の大きさのViewportを返す。
/// </summary>
/// <param name="renderTexture">描画先</param>
/// <returns>Viewport</returns>
D3D12_VIEWPORT D3D12Renderer::ViewportOf(const RenderTextureResource &renderTexture) {

	return {0.0f, 0.0f, static_cast<float>(renderTexture.width), static_cast<float>(renderTexture.height), 0.0f, 1.0f};

}

/// <summary>
/// 描画先の大きさのScissorを返す。
/// </summary>
/// <param name="renderTexture">描画先</param>
/// <returns>Scissor</returns>
D3D12_RECT D3D12Renderer::ScissorOf(const RenderTextureResource &renderTexture) {

	return {0, 0, static_cast<LONG>(renderTexture.width), static_cast<LONG>(renderTexture.height)};

}

/// <summary>
/// Materialの任意名のTexture枠を、space1のt0から順に結び付ける。独自Shaderでも枠も無いMaterialでは何もしない。
/// 足りない枠と、破棄された描画先は白で埋める。
/// </summary>
/// <param name="material">描くMaterial</param>
void D3D12Renderer::BindCustomTextures(const Material &material) {

	if (material.customShaderPath.empty() && material.customTextures.empty()) {

		return;

	}
	for (UINT slot = 0; slot < MaterialCustomTextureCount; ++slot) {

		UINT textureIndex = m_whiteTextureIndex;
		if (slot < material.customTextures.size()) {

			const MaterialCustomTexture &texture = material.customTextures[slot];
			if (texture.renderTextureId != 0) {

				if (const RenderTextureResource *renderTexture = FindRenderTexture(texture.renderTextureId)) {

					textureIndex = renderTexture->textureIndex;

				}

			} else if (texture.textureIndex != InvalidTextureIndex) {

				textureIndex = texture.textureIndex;

			}

		}
		m_commandList->SetGraphicsRootDescriptorTable(CustomTextureRootIndex + slot, m_textureSlots.Srv(textureIndex));

	}

}

/// <summary>
/// 全画面のMaterialを描画先の形・ステンシル・合成で描くPipeline Stateを返す。作ったものは使い回す。
/// </summary>
/// <param name="material">描くMaterial</param>
/// <param name="target">描画先の形</param>
/// <param name="blendMode">合成の方法</param>
/// <returns>Pipeline State</returns>
ID3D12PipelineState *D3D12Renderer::ResolveBlitPipelineState(const RuntimeMaterialResource &material,
                                                             const RenderTargetLayout &target, BlendMode blendMode) {

	if (!material.customShader) {

		throw std::invalid_argument("全画面のMaterialには独自のPixelShaderが必要です。");

	}
	const StencilSettings &stencil = target.depthFormat != DXGI_FORMAT_UNKNOWN ? material.material.stencil : StencilSettings{};
	const std::string key = "blit|" + CoreUtilities::PathToUtf8(material.customShaderPath) + "|" +
	                        std::to_string(static_cast<int>(blendMode)) + "|" + target.Key() + "|" + stencil.Key();
	ComPtr<ID3D12PipelineState> &pipeline = m_variantPipelineStates[key];
	if (pipeline == nullptr) {

		pipeline = m_pipelineStateManager.CreateFullscreenVariantPipelineState(
		    material.customPixelShader.data(), material.customPixelShader.size(), blendMode, PipelineVariant{target, stencil});

	}
	return pipeline.Get();

}

/// <summary>
/// 場面の合成（Bloomの有無）を描画先の形で描くPipeline Stateを返す。画面へ描く時は標準の物を使う。
/// </summary>
/// <param name="bloom">Bloomを重ねるならtrue</param>
/// <param name="target">描画先の形</param>
/// <returns>Pipeline State</returns>
ID3D12PipelineState *D3D12Renderer::ResolveComposePipelineState(bool bloom, const RenderTargetLayout &target) {

	if (target.colorCount == 1 && target.colorFormats[0] == ColorBufferFormat) {

		return bloom ? m_pipelineStateManager.GetBloomCompositePipelineState()
		             : m_pipelineStateManager.GetFullscreenPipelineState();

	}
	const std::string key = std::string("compose|") + (bloom ? "B" : "N") + "|" + target.Key();
	ComPtr<ID3D12PipelineState> &pipeline = m_variantPipelineStates[key];
	if (pipeline == nullptr) {

		const std::vector<std::uint8_t> &shader =
		    LoadShaderBytecode(bloom ? L"Shaders/BloomCompositePixelShader.cso" : L"Shaders/FullscreenPixelShader.cso");
		pipeline = m_pipelineStateManager.CreateFullscreenVariantPipelineState(shader.data(), shader.size(),
		                                                                       BlendMode::Opaque, PipelineVariant{target});

	}
	return pipeline.Get();

}

/// <summary>
/// ゲーム側の描画先を作る。大きさが0なら画面の大きさに倍率を掛け、画面の大きさが変わると作り直す。
/// </summary>
/// <param name="desc">大きさと形式</param>
/// <returns>描画先の実行時ID</returns>
std::uint64_t D3D12Renderer::CreateRenderTexture(const CoreRenderTextureDesc &desc) {

	RenderTextureResource renderTexture;
	renderTexture.id = m_nextRenderTextureId++;
	renderTexture.withDepth = desc.depthFormat == CoreDepthFormat_Depth32Stencil8;
	renderTexture.fixedWidth = desc.width;
	renderTexture.fixedHeight = desc.height;
	renderTexture.screenScale = desc.width == 0 ? desc.screenScale : 1.0f;
	renderTexture.colorFormat = ToDxgiFormat(desc.colorFormat);
	renderTexture.textureIndex = AllocateTextureDescriptorIndex();
	CreateRenderTextureResources(renderTexture);
	m_renderTextures.push_back(std::move(renderTexture));
	return m_renderTextures.back().id;

}

/// <summary>
/// ゲーム側の描画先を破棄する。GPUが使い終えるのを待ってから解放する。
/// </summary>
/// <param name="renderTextureId">描画先の実行時ID</param>
void D3D12Renderer::DestroyRenderTexture(std::uint64_t renderTextureId) {

	const auto iterator = std::find_if(m_renderTextures.begin(), m_renderTextures.end(),
	                                   [renderTextureId](const RenderTextureResource &item) { return item.id == renderTextureId; });
	if (iterator == m_renderTextures.end()) {

		return;

	}
	WaitForGpu();
	m_textureSlots.Release(iterator->textureIndex);
	m_renderTextures.erase(iterator);

}

/// <summary>
/// ゲーム側の描画先を探す。
/// </summary>
/// <param name="renderTextureId">描画先の実行時ID</param>
/// <returns>見つかった描画先、またはnullptr</returns>
RenderTextureResource *D3D12Renderer::FindRenderTexture(std::uint64_t renderTextureId) {

	const auto iterator = std::find_if(m_renderTextures.begin(), m_renderTextures.end(),
	                                   [renderTextureId](const RenderTextureResource &item) { return item.id == renderTextureId; });
	return iterator == m_renderTextures.end() ? nullptr : &*iterator;

}

/// <summary>
/// 画面の大きさが変わった時に、画面の大きさに合わせるゲーム側の描画先を作り直す。
/// </summary>
void D3D12Renderer::RecreateRenderTextures() {

	for (RenderTextureResource &renderTexture : m_renderTextures) {

		if (renderTexture.fixedWidth == 0) {

			CreateRenderTextureResources(renderTexture);

		}

	}

}

/// <summary>
/// ゲーム側の描画先の色・深度・Viewを作る。色のViewはTexture枠の番号へ置き、Materialから読めるようにする。
/// </summary>
/// <param name="renderTexture">作る描画先</param>
void D3D12Renderer::CreateRenderTextureResources(RenderTextureResource &renderTexture) {

	ID3D12Device *device = m_graphics.Device();
	renderTexture.width = renderTexture.fixedWidth != 0
	                          ? renderTexture.fixedWidth
	                          : std::max<UINT>(1, static_cast<UINT>(std::lround(m_clientWidth * renderTexture.screenScale)));
	renderTexture.height = renderTexture.fixedHeight != 0
	                           ? renderTexture.fixedHeight
	                           : std::max<UINT>(1, static_cast<UINT>(std::lround(m_clientHeight * renderTexture.screenScale)));
	D3D12_HEAP_PROPERTIES heapProperties{};
	heapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;

	D3D12_RESOURCE_DESC colorDesc{};
	colorDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
	colorDesc.Width = renderTexture.width;
	colorDesc.Height = renderTexture.height;
	colorDesc.DepthOrArraySize = 1;
	colorDesc.MipLevels = 1;
	colorDesc.Format = renderTexture.colorFormat;
	colorDesc.SampleDesc.Count = 1;
	colorDesc.Flags = D3D12_RESOURCE_FLAG_ALLOW_RENDER_TARGET;
	D3D12_CLEAR_VALUE colorClear{};
	colorClear.Format = renderTexture.colorFormat;
	std::copy(RenderTextureClearColor.begin(), RenderTextureClearColor.end(), colorClear.Color);
	renderTexture.color.Reset();
	CoreUtilities::CheckHResult(device->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE, &colorDesc,
	                                                            D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, &colorClear,
	                                                            IID_PPV_ARGS(&renderTexture.color)),
	                            "CreateCommittedResource RenderTexture");

	D3D12_DESCRIPTOR_HEAP_DESC rtvHeapDesc{};
	rtvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_RTV;
	rtvHeapDesc.NumDescriptors = 1;
	renderTexture.rtvHeap.Reset();
	CoreUtilities::CheckHResult(device->CreateDescriptorHeap(&rtvHeapDesc, IID_PPV_ARGS(&renderTexture.rtvHeap)),
	                            "CreateDescriptorHeap RenderTexture RTV");
	device->CreateRenderTargetView(renderTexture.color.Get(), nullptr,
	                               renderTexture.rtvHeap->GetCPUDescriptorHandleForHeapStart());

	D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
	srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
	srvDesc.Format = renderTexture.colorFormat;
	srvDesc.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
	srvDesc.Texture2D.MipLevels = 1;
	D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	srvCpuHandle.ptr += static_cast<SIZE_T>(renderTexture.textureIndex) * m_srvDescriptorSize;
	device->CreateShaderResourceView(renderTexture.color.Get(), &srvDesc, srvCpuHandle);
	TextureResource texture;
	texture.resource = renderTexture.color;
	texture.srvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	texture.srvGpuHandle.ptr += static_cast<UINT64>(renderTexture.textureIndex) * m_srvDescriptorSize;
	m_textureSlots.Store(renderTexture.textureIndex, std::move(texture));

	renderTexture.depth.Reset();
	renderTexture.dsvHeap.Reset();
	if (!renderTexture.withDepth) {

		return;

	}
	// 深度は場面と同じ32bitの深度と8bitのステンシルにし、ModelのPipeline Stateの形を揃える。
	D3D12_RESOURCE_DESC depthDesc = colorDesc;
	depthDesc.Format = DepthBufferFormat;
	depthDesc.Flags = D3D12_RESOURCE_FLAG_ALLOW_DEPTH_STENCIL;
	D3D12_CLEAR_VALUE depthClear{};
	depthClear.Format = DepthBufferFormat;
	depthClear.DepthStencil.Depth = 1.0f;
	CoreUtilities::CheckHResult(device->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE, &depthDesc,
	                                                            D3D12_RESOURCE_STATE_DEPTH_WRITE, &depthClear,
	                                                            IID_PPV_ARGS(&renderTexture.depth)),
	                            "CreateCommittedResource RenderTexture Depth");
	D3D12_DESCRIPTOR_HEAP_DESC dsvHeapDesc{};
	dsvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_DSV;
	dsvHeapDesc.NumDescriptors = 1;
	CoreUtilities::CheckHResult(device->CreateDescriptorHeap(&dsvHeapDesc, IID_PPV_ARGS(&renderTexture.dsvHeap)),
	                            "CreateDescriptorHeap RenderTexture DSV");
	D3D12_DEPTH_STENCIL_VIEW_DESC dsvDesc{};
	dsvDesc.Format = DepthBufferFormat;
	dsvDesc.ViewDimension = D3D12_DSV_DIMENSION_TEXTURE2D;
	device->CreateDepthStencilView(renderTexture.depth.Get(), &dsvDesc,
	                               renderTexture.dsvHeap->GetCPUDescriptorHandleForHeapStart());

}
