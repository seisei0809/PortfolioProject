#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

namespace {

/// <summary>
/// Materialで描ける頂点の種類かを返す。頂点シェーダーを差し替えたMaterialは、指定した種類の頂点だけを描く。
/// </summary>
/// <param name="material">描くMaterial</param>
/// <param name="useSkinning">骨で変形する頂点か</param>
/// <param name="useInstancing">Instancingの頂点か</param>
/// <returns>描けるならtrue</returns>
bool DrawsVertexKind(const Material &material, bool useSkinning, bool useInstancing) {

	const bool replaced = std::any_of(material.vertexShaderPaths.begin(), material.vertexShaderPaths.end(),
	                                  [](const std::filesystem::path &path) { return !path.empty(); });
	return !replaced || !material.vertexShaderPaths[(useSkinning ? 1u : 0u) + (useInstancing ? 2u : 0u)].empty();

}

/// <summary>
/// ModelのMorphの名前を、このSub Meshの中のTargetとして探し、重みと一緒に定数の空き枠へ加える。
/// </summary>
/// <param name="morphConstants">加える先の定数</param>
/// <param name="subMesh">Targetを探すSub Mesh</param>
/// <param name="morphTargetNames">ModelのMorphの名前の一覧</param>
/// <param name="sourceIndex">加えるMorphの、Modelの一覧での番号</param>
/// <param name="weight">Morphの重み</param>
void AppendMorphTarget(MorphConstants &morphConstants, const SubMesh &subMesh,
                       const std::vector<std::string> &morphTargetNames, size_t sourceIndex, float weight) {

	if (sourceIndex >= morphTargetNames.size()) {

		return;

	}
	const auto found =
	    std::find(subMesh.morphTargetNames.begin(), subMesh.morphTargetNames.end(), morphTargetNames[sourceIndex]);
	if (found == subMesh.morphTargetNames.end()) {

		return;

	}
	const UINT targetIndex = static_cast<UINT>(std::distance(subMesh.morphTargetNames.begin(), found));
	const UINT slot = morphConstants.activeTargetCount++;
	morphConstants.targetDataOffsets[slot] = subMesh.morphTargetDataOffset + targetIndex * subMesh.morphVertexCount;
	morphConstants.weights[slot] = weight;

}

/// <summary>
/// Sub Meshを描く時のMorphの定数を作る。各Morphを独立した重みで重ねる指定ならその一覧を、
/// そうでなければ口・目などの分類ごとの再生状態を、空き枠の数まで加える。
/// </summary>
/// <param name="subMesh">描くSub Mesh</param>
/// <param name="morphTargetNames">ModelのMorphの名前の一覧</param>
/// <param name="morphPlayback">Morphの再生状態</param>
/// <returns>Shaderへ渡すMorphの定数。Morphが無ければ空</returns>
MorphConstants BuildMorphConstants(const SubMesh &subMesh, const std::vector<std::string> &morphTargetNames,
                                   const MorphPlaybackState &morphPlayback) {

	MorphConstants morphConstants{};
	if (subMesh.morphVertexCount == 0) {

		return morphConstants;

	}
	if (morphPlayback.independent) {

		for (UINT i = 0; i < morphPlayback.independentCount; ++i) {

			AppendMorphTarget(morphConstants, subMesh, morphTargetNames, morphPlayback.independentIndices[i],
			                  morphPlayback.independentWeights[i]);

		}
		morphConstants.vertexOffset = subMesh.morphVertexOffset;
		morphConstants.vertexCount = subMesh.morphVertexCount;
		return morphConstants;

	}
	for (const MorphCategoryPlaybackState &categoryState : morphPlayback.categories) {

		for (UINT categoryTargetIndex = 0;
		     categoryTargetIndex < categoryState.targetCount && morphConstants.activeTargetCount < MorphTargetSlotCount;
		     ++categoryTargetIndex) {

			AppendMorphTarget(morphConstants, subMesh, morphTargetNames,
			                  categoryState.targetIndices[categoryTargetIndex], categoryState.weight);

		}

	}
	if (morphConstants.activeTargetCount > 0) {

		morphConstants.vertexOffset = subMesh.morphVertexOffset;
		morphConstants.vertexCount = subMesh.morphVertexCount;

	}
	return morphConstants;

}

} // namespace

/// <summary>
/// 合成方法と、不透明面を描く段が同じModelを描く。
/// </summary>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <param name="stage">不透明Passで描く段の番号。-1なら全ての段の後に描く面</param>
void D3D12Renderer::DrawModelPass(BlendMode blendMode, int stage, std::uint32_t layers) {

	if (blendMode == BlendMode::Transparent) {

		// 順番を指定した半透明のパスは不透明の段の中で描いたので、ここでは順番0だけを描く。
		DrawNonOpaqueModelPass(layers, 0, true);
		return;

	}

	// 描く順番（パスのdrawOrder）の小さい順に、不透明面と、順番を指定した半透明のパスを描く。
	// 順番0が通常の不透明面。順番を指定した半透明は、ここで深度を書かずに重ね、後の順番の面で覆える。
	for (const std::int32_t order : CollectDrawOrders(stage, layers)) {

		DrawOpaqueModels(stage, order, layers);
		if (order == 0) {

			DrawInstancedModelPass(stage, layers);

		}
		else if (stage < 0) {

			DrawNonOpaqueModelPass(layers, order, false);

		}

	}

}

/// <summary>
/// 不透明のModelを描く。描く段と、パスの描く順番で対象を選ぶ。
/// </summary>
/// <param name="stage">描く段の番号。-1なら全ての段の後に描く面。nulloptなら段を問わない</param>
/// <param name="order">パスの描く順番。nulloptなら全ての順番</param>
/// <param name="layers">描くレイヤー</param>
void D3D12Renderer::DrawOpaqueModels(std::optional<int> stage, std::optional<std::int32_t> order, std::uint32_t layers) {

	for (const ModelSubMeshDrawItem &drawItem : m_opaqueModelDrawItems) {

		// 頂点シェーダーで使う行列用ConstantBufferをモデルとパスごとに切り替える。
		const ModelInstance &model = m_modelInstances[drawItem.modelIndex];
		const ModelPassState &pass = model.visual.passes[drawItem.passIndex];
		const std::uint32_t passLayers = PassLayers(model, drawItem.passIndex);
		if (!IsPassDrawn(model, drawItem.passIndex) || (passLayers & layers) == 0 ||
		    (stage.has_value() && LayerDepthStage(passLayers) != *stage) || (order.has_value() && pass.drawOrder != *order)) {

			continue;

		}
		BindModelConstants(model, drawItem.passIndex);
		if (model.useSkinning) {

			m_commandList->SetGraphicsRootConstantBufferView(
			    8, model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

		}
		const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
		DrawSubMesh(subMesh, ResolveMaterial(model, drawItem.passIndex, subMesh), model.useSkinning, false,
		            model.morphTargetNames, model.morphPlayback);

	}

}

/// <summary>
/// 段で描く不透明面と、順番を指定した半透明のパスの、描く順番を小さい順に集める。順番0（通常）は必ず含める。
/// </summary>
/// <param name="stage">描く段の番号。-1なら全ての段の後</param>
/// <param name="layers">描くレイヤー</param>
/// <returns>描く順番の一覧（小さい順）</returns>
std::vector<std::int32_t> D3D12Renderer::CollectDrawOrders(int stage, std::uint32_t layers) const {

	std::vector<std::int32_t> orders = {0};
	auto add = [&orders](std::int32_t order) {

		if (std::find(orders.begin(), orders.end(), order) == orders.end()) {

			orders.push_back(order);

		}

	};
	for (const ModelSubMeshDrawItem &drawItem : m_opaqueModelDrawItems) {

		const ModelInstance &model = m_modelInstances[drawItem.modelIndex];
		const std::uint32_t passLayers = PassLayers(model, drawItem.passIndex);
		if (IsPassDrawn(model, drawItem.passIndex) && (passLayers & layers) != 0 && LayerDepthStage(passLayers) == stage) {

			add(model.visual.passes[drawItem.passIndex].drawOrder);

		}

	}
	if (stage < 0) {

		for (const ModelSubMeshDrawItem &drawItem : m_nonOpaqueModelDrawItems) {

			const ModelInstance &model = m_modelInstances[drawItem.modelIndex];
			const ModelPassState &pass = model.visual.passes[drawItem.passIndex];
			if (IsPassDrawn(model, drawItem.passIndex) && (PassLayers(model, drawItem.passIndex) & layers) != 0 &&
			    pass.drawOrder != 0) {

				add(pass.drawOrder);

			}

		}

	}
	std::sort(orders.begin(), orders.end());
	return orders;

}

/// <summary>
/// Modelのパスを描くかを返す。本体（番号0）はModelの有効・無効、重ねるパスはパスの有効・無効にも従う。
/// </summary>
/// <param name="model">対象Model</param>
/// <param name="passIndex">パスの番号</param>
/// <returns>描くならtrue</returns>
bool D3D12Renderer::IsPassDrawn(const ModelInstance &model, UINT passIndex) const {

	return model.enabled && passIndex < model.visual.passes.size() &&
	       (passIndex == 0 || model.visual.passes[passIndex].enabled);

}

/// <summary>
/// 半透明の描く項目が、このレイヤー・順番で描くパスかを返す。
/// </summary>
/// <param name="drawItem">半透明の描く項目</param>
/// <param name="layers">描くレイヤー</param>
/// <param name="order">描くパスの順番。nulloptなら全ての順番</param>
/// <returns>描くならtrue</returns>
bool D3D12Renderer::IsNonOpaqueItemInPass(const ModelSubMeshDrawItem &drawItem, std::uint32_t layers,
                                          std::optional<std::int32_t> order) const {

	const ModelInstance &model = m_modelInstances[drawItem.modelIndex];
	if (!IsPassDrawn(model, drawItem.passIndex) || (PassLayers(model, drawItem.passIndex) & layers) == 0) {

		return false;

	}
	return !order.has_value() || model.visual.passes[drawItem.passIndex].drawOrder == *order;

}

/// <summary>
/// パスが属するレイヤーを返す。パスの指定が0ならModelのレイヤー。
/// </summary>
/// <param name="model">対象Model</param>
/// <param name="passIndex">パスの番号</param>
/// <returns>レイヤーのビットの組</returns>
std::uint32_t D3D12Renderer::PassLayers(const ModelInstance &model, UINT passIndex) noexcept {

	const std::uint32_t passLayers = passIndex < model.visual.passes.size() ? model.visual.passes[passIndex].layers : 0;
	return passLayers != 0 ? passLayers : model.visual.layers;

}

/// <summary>
/// パスの場面の定数のGPU位置を返す。Modelの定数Bufferの中に、パスの番号の順に256バイトずつ並べてある。
/// </summary>
/// <param name="model">対象Model</param>
/// <param name="passIndex">パスの番号</param>
/// <returns>定数のGPU位置</returns>
D3D12_GPU_VIRTUAL_ADDRESS D3D12Renderer::PassConstantBufferAddress(const ModelInstance &model, UINT passIndex) const {

	return model.constantBuffers[m_frameIndex]->GetGPUVirtualAddress() +
	       static_cast<D3D12_GPU_VIRTUAL_ADDRESS>(passIndex) * SceneConstantBufferStride;

}

/// <summary>
/// 半透明と加算のSub Meshを、Cameraから遠い順に並べる。同じ距離ならModelの登録順、
/// 画面効果の後に描く層ではOpaqueの本体を先にし、その上へ元の透明・加算のSlotを重ねる。
/// 描くレイヤーと順番に合う物だけを集めてから並べる。
/// </summary>
/// <param name="layers">描くレイヤー</param>
/// <param name="order">描くパスの順番。nulloptなら全ての順番</param>
/// <param name="eye">距離を測るCameraの位置</param>
void D3D12Renderer::SortNonOpaqueModelDrawItems(std::uint32_t layers, std::optional<std::int32_t> order,
                                                const DirectX::XMFLOAT3 &eye) {

	const DirectX::XMVECTOR cameraPosition = DirectX::XMLoadFloat3(&eye);

	m_sortedNonOpaqueItems.clear();
	for (ModelSubMeshDrawItem drawItem : m_nonOpaqueModelDrawItems) {

		const ModelInstance &model = m_modelInstances[drawItem.modelIndex];
		if (!IsNonOpaqueItemInPass(drawItem, layers, order)) {

			continue;

		}
		const DirectX::XMVECTOR modelPosition = DirectX::XMLoadFloat3(&model.transform.position);
		const DirectX::XMVECTOR offset = DirectX::XMVectorSubtract(modelPosition, cameraPosition);
		DirectX::XMStoreFloat(&drawItem.distanceSquared, DirectX::XMVector3LengthSq(offset));
		m_sortedNonOpaqueItems.push_back(drawItem);

	}

	std::sort(m_sortedNonOpaqueItems.begin(), m_sortedNonOpaqueItems.end(),
	          [this](const ModelSubMeshDrawItem &left, const ModelSubMeshDrawItem &right) {

		          // 描く順番（パスのdrawOrder）の小さい物を先に描く。深度を書かないパスでも、重ねる順を順番で決められる。
		          const std::int32_t leftOrder =
		              m_modelInstances[left.modelIndex].visual.passes[left.passIndex].drawOrder;
		          const std::int32_t rightOrder =
		              m_modelInstances[right.modelIndex].visual.passes[right.passIndex].drawOrder;
		          if (leftOrder != rightOrder) {

			          return leftOrder < rightOrder;

		          }
		          if (left.distanceSquared != right.distanceSquared) {

			          return left.distanceSquared > right.distanceSquared;

		          }
		          // 同じ位置の元の姿とOverlayを、Modelの登録順で安定して描く。
		          if (left.modelIndex != right.modelIndex) {

			          return left.modelIndex < right.modelIndex;

		          }
		          // 後描画でもOpaqueの本体を先に描き、元の透明・加算Slotをその上へ残す。
		          // 同じModelは本体のパスを先に、重ねるパスを番号の順に描く。
		          if (left.passIndex != right.passIndex) {

			          return left.passIndex < right.passIndex;

		          }
		          const ModelInstance &model = m_modelInstances[left.modelIndex];
		          if (!model.visual.passes[left.passIndex].writesDepth) {

			          const BlendMode leftSource =
			              ResolveMaterial<ModelInstance>(model, m_subMeshes[left.subMeshIndex]).blendMode;
			          const BlendMode rightSource =
			              ResolveMaterial<ModelInstance>(model, m_subMeshes[right.subMeshIndex]).blendMode;
			          if ((leftSource == BlendMode::Opaque) != (rightSource == BlendMode::Opaque)) {

				          return leftSource == BlendMode::Opaque;

			          }

		          }
		          return left.subMeshIndex < right.subMeshIndex;

	          });

}

/// <summary>
/// 半透明と加算のModelを、奥から順に描く。
/// </summary>
/// <param name="layers">描くレイヤー</param>
/// <param name="order">描くパスの順番。nulloptなら全ての順番</param>
/// <param name="instanced">Instancingの半透明の群も描くならtrue</param>
void D3D12Renderer::DrawNonOpaqueModelPass(std::uint32_t layers, std::optional<std::int32_t> order, bool instanced) {

	if (!m_nonOpaqueModelDrawItems.empty()) {

		SortNonOpaqueModelDrawItems(layers, order, m_drawCamera.has_value() ? m_drawCamera->eye : m_camera.eye);

		for (size_t index = 0; index < m_sortedNonOpaqueItems.size(); ++index) {

			const ModelSubMeshDrawItem &drawItem = m_sortedNonOpaqueItems[index];
			const ModelInstance &model = m_modelInstances[drawItem.modelIndex];
			if (model.visual.passes[drawItem.passIndex].screenMarginPixels > 0.0f) {

				// 体だけの深度は場面のCameraで作るので、場面以外のCameraでは画面処理のパスを描かない。
				index = (m_drawCamera.has_value() ? index + 1 : DrawModelScreenPass(index)) - 1;
				continue;

			}
			BindModelConstants(model, drawItem.passIndex);
			if (model.useSkinning) {

				m_commandList->SetGraphicsRootConstantBufferView(
				    8, model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
			DrawSubMesh(subMesh, ResolveMaterial(model, drawItem.passIndex, subMesh), model.useSkinning, false,
			            model.morphTargetNames, model.morphPlayback);

		}

	}

	if (instanced) {

		DrawNonOpaqueInstancedModelPass(layers);

	}

}

/// <summary>
/// Sub MeshのMorphの重みを、Shaderへ渡す定数にする。
/// </summary>
/// <param name="subMesh">Material解決対象SubMesh</param>
/// <param name="morphTargetNames">Modelが保持するMorph Target名一覧</param>
/// <param name="morphPlayback">保持・復元するMorph Playback状態</param>
void D3D12Renderer::SetMorphTargetConstants(const SubMesh &subMesh, const std::vector<std::string> &morphTargetNames,
                             const MorphPlaybackState &morphPlayback) {

	const MorphConstants morphConstants = BuildMorphConstants(subMesh, morphTargetNames, morphPlayback);
	m_commandList->SetGraphicsRoot32BitConstants(10, static_cast<UINT>(sizeof(MorphConstants) / sizeof(UINT)),
	                                             &morphConstants, 0);

}

/// <summary>
/// Sub Meshを1つ、そのMaterialで描く。
/// </summary>
/// <param name="subMesh">Material解決対象SubMesh</param>
/// <param name="material">描くSub MeshのMaterial</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
/// <param name="morphTargetNames">Modelが保持するMorph Target名一覧</param>
/// <param name="morphPlayback">保持・復元するMorph Playback状態</param>
void D3D12Renderer::DrawSubMesh(const SubMesh &subMesh, const DrawMaterial &sourceMaterial, bool useSkinning, bool useInstancing,
                 const std::vector<std::string> &morphTargetNames, const MorphPlaybackState &morphPlayback) {

	// DrawRenderersがMaterialを差し替えている間は、形を切り抜くTextureは元のまま、ShaderとShaderへ渡す値を差し替える。
	DrawMaterial material = sourceMaterial;
	if (m_overrideMaterial != nullptr) {

		material.source = &m_overrideMaterial->material;
		material.constants = m_overrideMaterial->material.constants;
		material.blendMode =
		    sourceMaterial.blendMode == BlendMode::Opaque ? BlendMode::Opaque : m_overrideMaterial->material.blendMode;

	}

	// 差し替えた頂点シェーダーが合わない種類の頂点は、このMaterialでは描かない。
	if (!DrawsVertexKind(*material.source, useSkinning, useInstancing)) {

		return;

	}
	const BlendMode drawBlendMode = m_renderMode == RenderMode::Normal ? BlendMode::Opaque : material.blendMode;
	ID3D12PipelineState *pipelineState =
	    ResolveModelPipelineState(*material.source, useSkinning, useInstancing, drawBlendMode);
	m_commandList->SetPipelineState(pipelineState);
	if (material.source->stencil.enabled) {

		m_commandList->OMSetStencilRef(material.source->stencil.reference);

	}
	m_commandList->SetGraphicsRootDescriptorTable(1, m_textureSlots.Srv(material.baseTextureIndex));
	m_commandList->SetGraphicsRootDescriptorTable(2, m_textureSlots.Srv(material.shadowTextureIndex));
	m_commandList->SetGraphicsRootDescriptorTable(3, m_textureSlots.Srv(material.specularTextureIndex));
	m_commandList->SetGraphicsRootDescriptorTable(4, m_textureSlots.Srv(material.emissionTextureIndex));
	m_commandList->SetGraphicsRootDescriptorTable(5, m_textureSlots.Srv(material.normalTextureIndex));
	m_commandList->SetGraphicsRootDescriptorTable(6, m_shadowMapSrvGpuHandle);
	BindCustomTextures(*material.source);
	m_materialConstants.Bind(m_commandList.Get(), material.constants);
	if (useSkinning) {

		SetMorphTargetConstants(subMesh, morphTargetNames, morphPlayback);

	}

	m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

}

/// <summary>
/// 固定MeshのGroupをPassの近い側から並べ、画面外だけのGroupを外す。
/// </summary>
/// <param name="shadow">Lightの範囲を使うか</param>
/// <returns>描くGroupのIndex一覧</returns>
std::vector<UINT> D3D12Renderer::VisibleInstanceGroups(bool shadow) const {

	std::vector<UINT> result;
	for (UINT index = 0; index < m_instancedModelGroups.size(); ++index) {

		const auto &group = m_instancedModelGroups[index];
		if (!group.instances.empty() &&
		    (!group.visibility.IsPrepared() || !group.visibility.Ranges(shadow, m_shadowCascadeIndex).empty())) {

			result.push_back(index);

		}

	}
	const auto depth = [&](UINT index) {

		const auto &visibility = m_instancedModelGroups[index].visibility;
		return visibility.IsPrepared() ? visibility.Ranges(shadow, m_shadowCascadeIndex).front().depth
		                               : -std::numeric_limits<float>::max();

	};
	std::sort(result.begin(), result.end(), [&](UINT left, UINT right) {

		return depth(left) != depth(right) ? depth(left) < depth(right) : left < right;

	});
	return result;

}

/// <summary>
/// 可視個体の連続範囲だけを固定Instance Bufferから描く。
/// </summary>
/// <param name="group">描画条件と可視範囲</param>
/// <param name="subMesh">描くMesh</param>
/// <param name="shadow">Lightの可視範囲を使うか</param>
void D3D12Renderer::DrawVisibleInstances(const InstancedModelGroup &group, const SubMesh &subMesh, bool shadow) {

	if (!group.visibility.IsPrepared()) {

		m_commandList->DrawIndexedInstanced(subMesh.indexCount, static_cast<UINT>(group.instances.size()),
		                                    subMesh.startIndex, 0, 0);
		return;

	}
	for (const auto &range : group.visibility.Ranges(shadow, m_shadowCascadeIndex)) {

		m_commandList->DrawIndexedInstanced(subMesh.indexCount, range.count, subMesh.startIndex, 0, range.first);

	}

}

/// <summary>
/// 不透明のInstancingの群を、見えている個体だけ描く。
/// </summary>
/// <param name="stage">描く段の番号。-1なら全ての段の後に描く配置群。nulloptなら段を問わない</param>
/// <param name="layers">描くレイヤー</param>
void D3D12Renderer::DrawInstancedModelPass(std::optional<int> stage, std::uint32_t layers) {

	if (m_instancedModelGroups.empty()) {

		return;

	}

	if (!m_gpuInstancingEnabled) {

		DrawNonInstancedModelPass(BlendMode::Opaque, stage, layers);
		return;

	}

	for (UINT groupIndex : VisibleInstanceGroups(false)) {

		const InstancedModelGroup &group = m_instancedModelGroups[groupIndex];
		if (group.instances.empty() || (group.layers & layers) == 0 ||
		    (stage.has_value() && LayerDepthStage(group.layers) != *stage)) {

			continue;

		}

		D3D12_VERTEX_BUFFER_VIEW vertexBufferViews[] = {

		    m_vertexBufferView,
		    group.hasNonOpaqueSubMeshes ? group.instanceBufferViews[m_frameIndex] : group.instanceBufferView};

		BindGroupConstants(group);
		if (group.useSkinning) {

			m_commandList->SetGraphicsRootConstantBufferView(
			    8, group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

		}
		m_commandList->IASetVertexBuffers(0, _countof(vertexBufferViews), vertexBufferViews);

		for (const InstancedSubMeshDrawItem &drawItem : m_opaqueInstancedDrawItems) {

			if (drawItem.groupIndex != groupIndex) {

				continue;

			}

			const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
			const Material &material = ResolveMaterial(group, subMesh);
			// DrawRenderersがMaterialを差し替えている間は、Textureは元のまま、ShaderとShaderへ渡す値を差し替える。
			const Material &shading = m_overrideMaterial != nullptr ? m_overrideMaterial->material : material;
			if (!DrawsVertexKind(shading, group.useSkinning, true)) {

				continue;

			}
			const BlendMode drawBlendMode =
			    m_renderMode == RenderMode::Normal ? BlendMode::Opaque : material.blendMode;
			ID3D12PipelineState *pipelineState =
			    ResolveModelPipelineState(shading, group.useSkinning, true, drawBlendMode);
			m_commandList->SetPipelineState(pipelineState);
			if (shading.stencil.enabled) {

				m_commandList->OMSetStencilRef(shading.stencil.reference);

			}
			m_commandList->SetGraphicsRootDescriptorTable(1, m_textureSlots.Srv(material.baseTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(2, m_textureSlots.Srv(material.shadowTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(3,
			                                              m_textureSlots.Srv(material.specularTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(4,
			                                              m_textureSlots.Srv(material.emissionTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(5, m_textureSlots.Srv(material.normalTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(6, m_shadowMapSrvGpuHandle);
			BindCustomTextures(shading);
			m_materialConstants.Bind(m_commandList.Get(), shading.constants);
			if (group.useSkinning) {

				SetMorphTargetConstants(subMesh, group.morphTargetNames, group.morphPlayback);

			}
			if (m_drawCamera.has_value()) {

				// 見える個体の範囲は場面のCameraで選んだ物なので、場面以外のCameraでは全ての個体を描く。
				m_commandList->DrawIndexedInstanced(subMesh.indexCount, static_cast<UINT>(group.instances.size()),
				                                    subMesh.startIndex, 0, 0);

			} else {

				DrawVisibleInstances(group, subMesh, false);

			}

		}

	}

	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

}

/// <summary>
/// 半透明と加算のInstancingの群を描く。
/// </summary>
/// <param name="layers">描くレイヤー</param>
void D3D12Renderer::DrawNonOpaqueInstancedModelPass(std::uint32_t layers) {

	if (m_nonOpaqueInstancedDrawItems.empty()) {

		return;

	}

	if (!m_gpuInstancingEnabled) {

		DrawNonInstancedModelPass(BlendMode::Transparent, std::nullopt, layers);
		return;

	}

	for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex) {

		const InstancedModelGroup &group = m_instancedModelGroups[groupIndex];
		if (group.instances.empty() || !group.hasNonOpaqueSubMeshes || (group.layers & layers) == 0) {

			continue;

		}

		D3D12_VERTEX_BUFFER_VIEW vertexBufferViews[] = {m_vertexBufferView,
		                                                group.instanceBufferViews[m_frameIndex]};

		BindGroupConstants(group);
		if (group.useSkinning) {

			m_commandList->SetGraphicsRootConstantBufferView(
			    8, group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

		}
		m_commandList->IASetVertexBuffers(0, _countof(vertexBufferViews), vertexBufferViews);

		for (const InstancedSubMeshDrawItem &drawItem : m_nonOpaqueInstancedDrawItems) {

			if (drawItem.groupIndex != groupIndex) {

				continue;

			}

			const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
			const Material &material = ResolveMaterial(group, subMesh);
			// DrawRenderersがMaterialを差し替えている間は、Textureは元のまま、ShaderとShaderへ渡す値を差し替える。
			const Material &shading = m_overrideMaterial != nullptr ? m_overrideMaterial->material : material;
			if (!DrawsVertexKind(shading, group.useSkinning, true)) {

				continue;

			}
			const BlendMode drawBlendMode =
			    m_renderMode == RenderMode::Normal ? BlendMode::Opaque : material.blendMode;
			ID3D12PipelineState *pipelineState =
			    ResolveModelPipelineState(shading, group.useSkinning, true, drawBlendMode);
			m_commandList->SetPipelineState(pipelineState);
			if (shading.stencil.enabled) {

				m_commandList->OMSetStencilRef(shading.stencil.reference);

			}
			m_commandList->SetGraphicsRootDescriptorTable(1, m_textureSlots.Srv(material.baseTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(2, m_textureSlots.Srv(material.shadowTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(3,
			                                              m_textureSlots.Srv(material.specularTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(4,
			                                              m_textureSlots.Srv(material.emissionTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(5, m_textureSlots.Srv(material.normalTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(6, m_shadowMapSrvGpuHandle);
			BindCustomTextures(shading);
			m_materialConstants.Bind(m_commandList.Get(), shading.constants);
			if (group.useSkinning) {

				SetMorphTargetConstants(subMesh, group.morphTargetNames, group.morphPlayback);

			}
			m_commandList->DrawIndexedInstanced(subMesh.indexCount, static_cast<UINT>(group.instances.size()),
			                                    subMesh.startIndex, 0, 0);

		}

	}

	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

}

/// <summary>
/// Instancingしない、合成方法と描く段が同じModelを描く。
/// </summary>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <param name="stage">描く段の番号。-1なら全ての段の後に描く面。nulloptなら段を問わない。透過面では使わない</param>
/// <param name="layers">描くレイヤー</param>
void D3D12Renderer::DrawNonInstancedModelPass(BlendMode blendMode, std::optional<int> stage, std::uint32_t layers) {

	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
	const std::vector<InstancedSubMeshDrawItem> &drawItems =
	    blendMode == BlendMode::Opaque ? m_opaqueInstancedDrawItems : m_nonOpaqueInstancedDrawItems;

	for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex) {

		const InstancedModelGroup &group = m_instancedModelGroups[groupIndex];
		if ((group.layers & layers) == 0 ||
		    (blendMode == BlendMode::Opaque && stage.has_value() && LayerDepthStage(group.layers) != *stage)) {

			continue;

		}

		for (size_t instanceIndex = 0; instanceIndex < group.instances.size(); ++instanceIndex) {

			if (!m_drawCamera.has_value() && !group.visibility.Contains(instanceIndex, false)) {

				continue;

			}

			if (m_drawCamera.has_value()) {

				// 場面以外のCameraでは、個体のWorld行列からそのCameraの定数を作る。
				const std::vector<InstanceData> &instances = group.hasNonOpaqueSubMeshes ? group.drawInstances : group.instances;
				const SceneConstantBuffer constants =
				    CreateSceneConstants(DirectX::XMLoadFloat4x4(&instances[instanceIndex].world),
				                         DirectX::XMLoadFloat4x4(&m_drawCamera->view),
				                         DirectX::XMLoadFloat4x4(&m_drawCamera->projection), &m_drawCamera->eye);
				m_commandList->SetGraphicsRootConstantBufferView(0, m_materialConstants.Upload(&constants, sizeof(constants)));

			} else {

				m_commandList->SetGraphicsRootConstantBufferView(
				    0, group.nonInstancedConstantBuffers[instanceIndex][m_frameIndex]->GetGPUVirtualAddress());

			}
			if (group.useSkinning) {

				m_commandList->SetGraphicsRootConstantBufferView(
				    8, group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}

			for (const InstancedSubMeshDrawItem &drawItem : drawItems) {

				if (drawItem.groupIndex != groupIndex) {

					continue;

				}

				const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];

				DrawSubMesh(subMesh, ResolveMaterial(group, subMesh), group.useSkinning, true,
				            group.morphTargetNames, group.morphPlayback);

			}

		}

	}

}

/// <summary>
/// 並べた半透明の項目から同じModel・同じパスの続きを集め、体だけの深度を作ってから、その周りの画面へMaterialを掛ける。
/// </summary>
/// <param name="first">パスの最初の項目の位置</param>
/// <returns>パスの次の項目の位置</returns>
size_t D3D12Renderer::DrawModelScreenPass(size_t first) {

	const ModelSubMeshDrawItem start = m_sortedNonOpaqueItems[first];
	const ModelInstance &model = m_modelInstances[start.modelIndex];
	const ModelPassState &pass = model.visual.passes[start.passIndex];
	const auto sceneDepth = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
	auto isolatedDepth = sceneDepth;
	isolatedDepth.ptr += m_graphics.Device()->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_DSV);

	// 体を1回だけ、色を出さずに専用の深度へ描く。
	TransitionResource(m_isolatedDepth.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, D3D12_RESOURCE_STATE_DEPTH_WRITE);
	m_commandList->OMSetRenderTargets(0, nullptr, FALSE, &isolatedDepth);
	m_commandList->RSSetViewports(1, &m_viewport);
	m_commandList->RSSetScissorRects(1, &m_scissorRect);
	m_commandList->ClearDepthStencilView(isolatedDepth, D3D12_CLEAR_FLAG_DEPTH, 1.0f, 0, 0, nullptr);
	m_commandList->SetPipelineState(ResolveIsolatedDepthPipelineState(model.useSkinning));
	BindModelConstants(model, start.passIndex);
	if (model.useSkinning) {

		m_commandList->SetGraphicsRootConstantBufferView(8, model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

	}
	size_t next = first;
	for (; next < m_sortedNonOpaqueItems.size() && m_sortedNonOpaqueItems[next].modelIndex == start.modelIndex &&
	       m_sortedNonOpaqueItems[next].passIndex == start.passIndex;
	     ++next) {

		const SubMesh &subMesh = m_subMeshes[m_sortedNonOpaqueItems[next].subMeshIndex];
		if (model.useSkinning) {

			SetMorphTargetConstants(subMesh, model.morphTargetNames, model.morphPlayback);

		}
		m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

	}
	TransitionResource(m_isolatedDepth.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

	// 体の周りの範囲だけへMaterialを掛ける。何を塗るか（縁・発光など）はMaterialのShaderが決め、手前の物には今の描画先の深度で隠れる。
	BindCurrentRenderTarget();
	const RuntimeMaterialResource &material = FindRuntimeMaterial(pass.allSlotsMaterialId);
	m_commandList->SetPipelineState(ResolveModelScreenPipelineState(material, m_boundTarget.layout));
	m_commandList->SetGraphicsRootDescriptorTable(2, m_isolatedDepthSrvGpuHandle);
	m_materialConstants.Bind(m_commandList.Get(), material.material.constants);
	// 体の範囲は画面の大きさで求めた物なので、画面と同じ大きさの描画先でだけ絞る。
	const bool screenSized = m_boundTarget.viewport.Width == m_viewport.Width && m_boundTarget.viewport.Height == m_viewport.Height;
	DrawFullscreenQuad(model.useSkinning && screenSized ? &model.screenPassArea : nullptr, &m_boundTarget.viewport);
	m_commandList->RSSetScissorRects(1, &m_boundTarget.scissor);
	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
	m_commandList->IASetIndexBuffer(&m_indexBufferView);
	return next;

}
