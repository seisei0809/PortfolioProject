#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

/// <summary>
/// 描画パイプラインのパスの並びを検証して設定する。不透明の段とレイヤーの深度の数も並びから決まる。
/// </summary>
/// <param name="passes">パスの並び</param>
/// <param name="count">パスの数</param>
void D3D12Renderer::SetRenderPasses(const RenderPassCommand *passes, std::uint32_t count) {

	// 並びの検証の前に、指すMaterialと描画先が使える物か、描画先の組み合わせが描ける物かを確かめる。
	// 汎用の命令の描画先の深度の有無を追い、深度の無い描画先へModelを描く並びを拒む。
	bool genericActive = false;
	bool genericHasDepth = true;
	std::array<std::uint64_t, 4> genericColors{};
	for (std::uint32_t index = 0; index < count && passes != nullptr; ++index) {

		const RenderPassCommand &pass = passes[index];
		const std::string position = "描画パイプラインの" + std::to_string(index) + "番目のパス";
		if (pass.material != 0) {

			const RuntimeMaterialResource *material = TryFindRuntimeMaterial(pass.material);
			if (material == nullptr) {

				throw std::invalid_argument(position + "のMaterialが見つかりません。");

			}
			if (pass.type == CoreRenderPass_Blit && !material->customShader) {

				throw std::invalid_argument(position + "（全画面のMaterial）には独自のPixelShaderのMaterialを指定してください。");

			}

		}
		const auto check = [this, &position](std::uint64_t id) {

			if (id != 0 && FindRenderTexture(id) == nullptr) {

				throw std::invalid_argument(position + "の描画先が見つかりません。");

			}

		};
		check(pass.source);
		check(pass.depthTarget);
		for (std::uint64_t target : pass.targets) {

			check(target);

		}
		if (!RenderPassSequence::IsGeneric(pass.type)) {

			genericActive = false;
			genericHasDepth = true;
			genericColors = {};

		}
		if (pass.type == CoreRenderPass_SetRenderTarget && pass.targets[0] != 0) {

			// 一緒に描く色は同じ大きさで、同じ描画先を2回指定しない。深度も同じ大きさにする。
			const RenderTextureResource &first = *FindRenderTexture(pass.targets[0]);
			for (std::uint32_t slot = 0; slot < pass.targets.size() && pass.targets[slot] != 0; ++slot) {

				const RenderTextureResource &target = *FindRenderTexture(pass.targets[slot]);
				if (target.width != first.width || target.height != first.height) {

					throw std::invalid_argument(position + "（描画先の切り替え）の色の描画先は全て同じ大きさにしてください。");

				}
				for (std::uint32_t other = 0; other < slot; ++other) {

					if (pass.targets[other] == pass.targets[slot]) {

						throw std::invalid_argument(position + "（描画先の切り替え）で同じ描画先を2回指定しています。");

					}

				}

			}
			const std::uint64_t depthId = pass.depthTarget != 0 ? pass.depthTarget : pass.targets[0];
			const RenderTextureResource &depth = *FindRenderTexture(depthId);
			if (pass.depthTarget != 0 && !depth.withDepth) {

				throw std::invalid_argument(position + "（描画先の切り替え）の深度の描画先は深度を持つ必要があります。");

			}
			if (depth.withDepth && (depth.width != first.width || depth.height != first.height)) {

				throw std::invalid_argument(position + "（描画先の切り替え）の深度は色と同じ大きさにしてください。");

			}
			genericActive = true;
			genericHasDepth = depth.withDepth;
			genericColors = pass.targets;

		} else if (pass.type == CoreRenderPass_SetRenderTarget) {

			genericActive = false;
			genericHasDepth = true;
			genericColors = {};

		}
		if (pass.type == CoreRenderPass_DrawRenderers && genericActive && !genericHasDepth) {

			throw std::invalid_argument(position + "（Modelの描き直し）の描画先は深度を持つ必要があります。");

		}
		if (pass.type == CoreRenderPass_Blit && pass.source != 0 && genericActive && pass.targets[0] == 0 &&
		    std::find(genericColors.begin(), genericColors.end(), pass.source) != genericColors.end()) {

			throw std::invalid_argument(position + "（全画面のMaterial）は、今の描画先を読みながら書くことはできません。");

		}

	}
	m_renderPasses.Assign(passes, count, MaxLayerDepths);
	m_layerDepthMasks.fill(0);
	const std::vector<std::uint32_t> &stageLayers = m_renderPasses.StageLayers();
	std::copy(stageLayers.begin(), stageLayers.end(), m_layerDepthMasks.begin());
	m_layerDepthCount = m_renderPasses.LayerDepthCount();

}

/// <summary>
/// 属するレイヤーから、不透明面を描く段の番号を返す。最初に重なる段で描き、どの段にも入らなければ-1。
/// </summary>
/// <param name="layers">属するレイヤー（ビットの組）</param>
/// <returns>段の番号、または-1</returns>
int D3D12Renderer::LayerDepthStage(std::uint32_t layers) const noexcept {

	for (std::uint32_t stage = 0; stage < m_layerDepthCount; ++stage) {

		if ((layers & m_layerDepthMasks[stage]) != 0) {

			return static_cast<int>(stage);

		}

	}
	return -1;

}

/// <summary>
/// Heapの末尾に予約した描画先などのViewの番号を返す。Heapの大きさは設定のTextureの数で変わる。
/// </summary>
/// <param name="slotFromEnd">Heapの末尾からの位置（1が最後）</param>
/// <returns>Heap内の番号</returns>
UINT D3D12Renderer::ReservedSrvIndex(UINT slotFromEnd) const noexcept {

	return m_textureCapacity + ReservedSrvCount - slotFromEnd;

}

/// <summary>
/// 段のレイヤーの深度のSRVを返す。
/// </summary>
/// <param name="stage">段の番号</param>
/// <returns>GPUから読むHandle</returns>
D3D12_GPU_DESCRIPTOR_HANDLE D3D12Renderer::LayerDepthSrv(std::uint32_t stage) const noexcept {

	D3D12_GPU_DESCRIPTOR_HANDLE handle = m_layerDepthSrvGpuHandle;
	handle.ptr += static_cast<UINT64>(stage) * m_srvDescriptorSize;
	return handle;

}

/// <summary>
/// 有効なModelのどれかが、その段のレイヤーの深度を読むMaterial（全Slotへの割り当て）で描かれるかを返す。
/// </summary>
/// <param name="stage">段の番号</param>
/// <returns>読むModelがあればtrue</returns>
bool D3D12Renderer::AnyModelReadsLayerDepth(std::uint32_t stage) const {

	return std::any_of(m_modelInstances.begin(), m_modelInstances.end(), [this, stage](const ModelInstance &model) {

		for (UINT passIndex = 0; passIndex < model.visual.passes.size(); ++passIndex) {

			const ModelPassState &pass = model.visual.passes[passIndex];
			if (IsPassDrawn(model, passIndex) && pass.allSlotsMaterialId != 0 &&
			    (FindRuntimeMaterial(pass.allSlotsMaterialId).material.layerDepthReads & (1u << stage)) != 0) {

				return true;

			}

		}
		return false;

	});

}

/// <summary>
/// 不透明面だけへ背景の深度で霧を重ね、透過演出の描画先を戻す。
/// </summary>
void D3D12Renderer::DrawFogPass() {

	// 値を見る表示では、色が霧で変わらないよう霧を掛けない。
	if (m_environment.FogEnabled() && m_sceneView == CoreSceneView_Lit) {

		// 手前の透過演出を背景の深度で減衰させないよう、不透明描画の直後に合成する。
		TransitionResource(m_sceneColor.texture.Get(), D3D12_RESOURCE_STATE_RENDER_TARGET,
		                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
		m_commandList->OMSetRenderTargets(0, nullptr, FALSE, nullptr);
		TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE,
		                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
		const auto constants =
		    m_environment.FogConstants(m_camera, static_cast<float>(m_clientWidth) / m_clientHeight);
		DrawPostEffectPass(m_fogColor.texture.Get(), m_fogColor.rtv, m_environment.FogPipeline(),
		                   m_sceneColor.srv, m_sceneDepthSrvGpuHandle, constants);
		TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
		                   D3D12_RESOURCE_STATE_DEPTH_WRITE);
		std::swap(m_sceneColor.texture, m_fogColor.texture);
		std::swap(m_sceneColor.rtv, m_fogColor.rtv);
		std::swap(m_sceneColor.srv, m_fogColor.srv);
		// HDR出力を透過物の描画先にし、元の深度で遮蔽できる状態へ戻す。
		TransitionResource(m_sceneColor.texture.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
		                   D3D12_RESOURCE_STATE_RENDER_TARGET);
		const auto depth = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
		m_commandList->OMSetRenderTargets(1, &m_sceneColor.rtv, FALSE, &depth);
		SetCommonGraphicsState();

	}

}

/// <summary>
/// その段の深度を使う物（最後の段は後描画の投影、どの段もそれを読むMaterial）があるFrameだけ、ここまでの不透明面の深度を写す。
/// </summary>
/// <param name="stage">段の番号</param>
void D3D12Renderer::CaptureLayerDepth(std::uint32_t stage) {

	const bool decalsNeed =
	    stage + 1 == m_layerDepthCount &&
	    std::any_of(m_decals.Items().begin(), m_decals.Items().end(), [](const DecalDrawData &decal) {

		    return decal.useLayerDepth && decal.opacity > 0;

	    });
	const bool needed = decalsNeed || AnyModelReadsLayerDepth(stage);
	if (!needed) {

		return;

	}
	m_commandList->OMSetRenderTargets(0, nullptr, FALSE, nullptr);
	TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE, D3D12_RESOURCE_STATE_COPY_SOURCE);
	ID3D12Resource *layerDepth = m_layerDepths[stage].Get();
	TransitionResource(layerDepth, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, D3D12_RESOURCE_STATE_COPY_DEST);
	m_commandList->CopyResource(layerDepth, m_depthBuffer.Get());
	TransitionResource(layerDepth, D3D12_RESOURCE_STATE_COPY_DEST,
	                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
	TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_COPY_SOURCE, D3D12_RESOURCE_STATE_DEPTH_WRITE);
	const auto depth = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
	m_commandList->OMSetRenderTargets(1, &m_sceneColor.rtv, FALSE, &depth);

}

/// <summary>
/// 指定層の投影を、共通の深度復元とMaterialのPSOで合成する。
/// </summary>
/// <param name="layers">投影するレイヤー（ビットの組）</param>
/// <param name="target">合成先のRTV</param>
/// <param name="hdrTarget">合成先がHDRの場面ならtrue</param>
void D3D12Renderer::DrawDecalPass(std::uint32_t layers, D3D12_CPU_DESCRIPTOR_HANDLE target, bool hdrTarget) {

	const bool needed =
	    std::any_of(m_decals.Items().begin(), m_decals.Items().end(), [layers](const DecalDrawData &decal) {

		    return (decal.layers & layers) != 0 && decal.opacity > 0;

	    });
	// 値を見る表示では、床の模様で値が隠れないよう投影しない。
	if (!needed || m_sceneView != CoreSceneView_Lit) {

		return;

	}
	m_commandList->OMSetRenderTargets(1, &target, FALSE, nullptr);
	TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE,
	                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
	m_commandList->SetGraphicsRootDescriptorTable(2, m_sceneDepthSrvGpuHandle);
	// 投影は最後の段の後の面（全ての段の不透明面）の深度と比べる。
	// 写したSlotが無い並びでも、Slot0を束ねて未設定のDescriptorを読まないようにする。
	m_commandList->SetGraphicsRootDescriptorTable(3, LayerDepthSrv(m_layerDepthCount == 0 ? 0 : m_layerDepthCount - 1));
	const auto viewProjection = CreateViewMatrix() * CreateProjectionMatrix();
	for (const auto &decal : m_decals.Items()) {

		const auto &resource = FindRuntimeMaterial(decal.materialId);
		const auto &material = resource.material;
		if (!material.visible || decal.opacity == 0 || (decal.layers & layers) == 0) {

			continue;

		}
		const auto scissor = m_decals.Scissor(decal, viewProjection, m_viewport);
		if (scissor.left >= scissor.right || scissor.top >= scissor.bottom) {

			continue;

		}
		m_commandList->RSSetScissorRects(1, &scissor);
		m_commandList->SetPipelineState(resource.customShader
		                                    ? ResolveFullscreenPipelineState(resource, true, hdrTarget).Get()
		                                    : m_decals.Pipeline(material.blendMode, hdrTarget));
		auto texture = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		texture.ptr +=
		    static_cast<UINT64>(material.baseTextureIndex == InvalidTextureIndex ? 0 : material.baseTextureIndex) *
		    m_srvDescriptorSize;
		m_commandList->SetGraphicsRootDescriptorTable(1, texture);
		const auto constants = m_decals.Constants(decal, viewProjection, material);
		m_materialConstants.BindData(m_commandList.Get(), &constants, sizeof(constants), 11);
		if (resource.customShader) {

			m_materialConstants.Bind(m_commandList.Get(), material.constants);

		}
		DrawFullscreenQuad(&scissor);

	}
	m_commandList->RSSetScissorRects(1, &m_scissorRect);
	m_commandList->OMSetRenderTargets(0, nullptr, FALSE, nullptr);
	TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
	                   D3D12_RESOURCE_STATE_DEPTH_WRITE);
	const auto depth = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
	m_commandList->OMSetRenderTargets(1, &target, FALSE, &depth);
	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
	m_commandList->IASetIndexBuffer(&m_indexBufferView);

}

/// <summary>
/// Effekseer EffectをScene Color・Scene Depthへ描画する。Bloomの前なので発光はBloomに乗る。
/// </summary>
void D3D12Renderer::DrawEffekseerPass() {

	const DirectX::XMFLOAT3 forward = {m_camera.target.x - m_camera.eye.x, m_camera.target.y - m_camera.eye.y,
	                                   m_camera.target.z - m_camera.eye.z};
	CoreCameraData camera{};
	camera.position[0] = m_camera.eye.x;
	camera.position[1] = m_camera.eye.y;
	camera.position[2] = m_camera.eye.z;
	camera.forward[0] = forward.x;
	camera.forward[1] = forward.y;
	camera.forward[2] = forward.z;
	camera.up[0] = m_camera.up.x;
	camera.up[1] = m_camera.up.y;
	camera.up[2] = m_camera.up.z;
	camera.fovYDegrees = m_camera.fovY;
	camera.nearZ = m_camera.nearZ;
	camera.farZ = m_camera.farZ;
	if (m_effekseer.Draw(m_commandList.Get(), camera, m_clientWidth, m_clientHeight, m_frameIndex)) {

		// EffekseerはDescriptor Heap・Root Signature・Vertex Bufferを差し替えるため、Engineの共通状態へ戻す。
		SetCommonGraphicsState();

	}

}

/// <summary>
/// 粒をTextureと合成方法の組ごとにまとめて描く。
/// </summary>
void D3D12Renderer::DrawParticlePass() {

	if (m_particleVertices.Batches().empty()) {

		return;

	}

	m_commandList->SetGraphicsRootConstantBufferView(
	    0, m_particleConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());
	m_commandList->IASetVertexBuffers(0, 1, &m_particleVertexBufferViews[m_frameIndex]);
	m_commandList->IASetIndexBuffer(nullptr);
	m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);

	// 加算の粒をすべて描いてから、アルファ合成の粒を重ねる。黒い粒が、内側や奥の光を隠せる。
	for (const bool alpha : {false, true}) {

		m_commandList->SetPipelineState(alpha ? m_pipelineStateManager.GetParticleAlphaPipelineState()
		                                      : m_pipelineStateManager.GetParticlePipelineState());
		for (const ParticleDrawBatch &batch : m_particleVertices.Batches()) {

			if (batch.alpha != alpha || batch.textureIndex == InvalidTextureIndex || batch.vertexCount == 0) {

				continue;

			}

			m_commandList->SetGraphicsRootDescriptorTable(1, m_textureSlots.Srv(batch.textureIndex));
			m_commandList->DrawInstanced(batch.vertexCount, 1, batch.startVertex, 0);

		}

	}

}

/// <summary>
/// 物理の形とRaycastの線を描く。
/// </summary>
void D3D12Renderer::DrawPhysicsDebugPass() {

	if (!m_physicsDebugDrawEnabled || m_physicsDebugVertexCount == 0 ||
	    m_whiteTextureIndex == InvalidTextureIndex) {

		return;

	}

	m_commandList->SetPipelineState(m_pipelineStateManager.GetPhysicsDebugPipelineState());
	m_commandList->SetGraphicsRootConstantBufferView(
	    0, m_particleConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());
	m_commandList->SetGraphicsRootDescriptorTable(1, m_textureSlots.Srv(m_whiteTextureIndex));
	m_commandList->IASetVertexBuffers(0, 1, &m_particleVertexBufferViews[m_frameIndex]);
	m_commandList->IASetIndexBuffer(nullptr);
	m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_LINELIST);
	m_commandList->DrawInstanced(m_physicsDebugVertexCount, 1, m_physicsDebugStartVertex, 0);

}
