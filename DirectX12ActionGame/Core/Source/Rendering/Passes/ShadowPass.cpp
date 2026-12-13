#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

/// <summary>
/// 平行光から見た深度を、影の3段のMapへ描く。
/// </summary>
void D3D12Renderer::DrawShadowMapPass() {

	const auto staticCasters = m_gpuInstancingEnabled ? StaticShadowCasterKey() : std::vector<std::uint8_t>{};
	m_staticShadowActive = !staticCasters.empty();
	m_staticShadowActive = m_staticShadowActive && m_cascadedShadowMap.CanCacheStatic(m_shadowFrame.projections);
	if (m_staticShadowActive) {

		const auto updates = m_cascadedShadowMap.StaticUpdates(m_shadowFrame.projections, staticCasters);
		if (std::any_of(updates.begin(), updates.end(), [](bool update) { return update; })) {

			m_cascadedShadowMap.BeginStaticUpdate(m_commandList.Get());
			for (m_shadowCascadeIndex = 0; m_shadowCascadeIndex < DirectionalShadowCascadeCount;
			     ++m_shadowCascadeIndex) {

				if (updates[m_shadowCascadeIndex]) {

					m_cascadedShadowMap.SelectStatic(m_commandList.Get(), m_shadowCascadeIndex);
					DrawInstancedShadowPass(true);

				}

			}
			m_cascadedShadowMap.EndStaticUpdate(m_commandList.Get());

		}

	}
	m_cascadedShadowMap.Begin(m_commandList.Get(), m_staticShadowActive);
	for (m_shadowCascadeIndex = 0; m_shadowCascadeIndex < DirectionalShadowCascadeCount; ++m_shadowCascadeIndex) {

		m_cascadedShadowMap.Select(m_commandList.Get(), m_shadowCascadeIndex);
		for (const ModelSubMeshDrawItem &drawItem : m_shadowModelDrawItems) {

			const ModelInstance &model = m_modelInstances[drawItem.modelIndex];
			if (!model.enabled || (PassLayers(model, 0) & m_shadowLayers) == 0 || !model.visual.castsShadows) {

				continue;

			}
			ID3D12PipelineState *pipelineState = model.useSkinning
			                                         ? m_pipelineStateManager.GetSkinnedShadowPipelineState()
			                                         : m_pipelineStateManager.GetShadowPipelineState();
			m_commandList->SetPipelineState(pipelineState);
			m_commandList->SetGraphicsRootConstantBufferView(
			    0, model.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
			if (model.useSkinning) {

				m_commandList->SetGraphicsRootConstantBufferView(
				    8, model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
			if (model.useSkinning) {

				SetMorphTargetConstants(subMesh, model.morphTargetNames, model.morphPlayback);

			}
			BindShadowMaterial(ResolveMaterial(model, 0, subMesh), model.useSkinning, false);
			m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

		}

		DrawInstancedShadowPass();

	}
	m_cascadedShadowMap.End(m_commandList.Get());

}

/// <summary>
/// 固定Bufferへ収録した非変形の不透明配置かを判定する。
/// </summary>
/// <param name="group">描画する配置群</param>
/// <returns>静止影へ分けられる場合はtrue</returns>
bool D3D12Renderer::IsStaticShadowCaster(const InstancedModelGroup &group) const {

	return group.visibility.IsPrepared() && !group.useSkinning && !group.useMorphTargets &&
	       group.animationClips.empty() && !group.hasNonOpaqueSubMeshes;

}

/// <summary>
/// 固定配置のGeometryと影の切り抜きに使う値を比較用Dataへまとめる。
/// </summary>
/// <returns>Hash衝突のない正確な前回比較用Data</returns>
std::vector<std::uint8_t> D3D12Renderer::StaticShadowCasterKey() const {

	std::vector<std::uint8_t> key;
	key.reserve(m_shadowInstancedDrawItems.size() * 32);
	const auto append = [&key](const auto &value) {

		const auto *bytes = reinterpret_cast<const std::uint8_t *>(&value);
		key.insert(key.end(), bytes, bytes + sizeof(value));

	};
	for (const InstancedSubMeshDrawItem &item : m_shadowInstancedDrawItems) {

		const InstancedModelGroup &group = m_instancedModelGroups[item.groupIndex];
		if (!group.castsShadows || !IsStaticShadowCaster(group)) {

			continue;

		}
		const Material &material = ResolveMaterial(group, m_subMeshes[item.subMeshIndex]);
		append(item.groupIndex);
		append(item.subMeshIndex);
		append(group.instanceBufferView.BufferLocation);
		append(group.instanceBufferView.SizeInBytes);
		append(material.baseTextureIndex);
		append(material.constants.alphaCutoff);
		append(material.constants.diffuseColor[3]);

	}
	return key;

}

/// <summary>
/// 固定配置の影、または当Frameで動く配置の影を描画する。
/// </summary>
/// <param name="staticCasters">固定GPU Bufferの非変形配置だけを描くか</param>
void D3D12Renderer::DrawInstancedShadowPass(bool staticCasters) {

	if (m_instancedModelGroups.empty()) {

		return;

	}

	if (!m_gpuInstancingEnabled) {

		DrawNonInstancedShadowPass();
		return;

	}

	for (UINT groupIndex : VisibleInstanceGroups(true)) {

		const InstancedModelGroup &group = m_instancedModelGroups[groupIndex];
		if (group.instances.empty() || !group.castsShadows ||
		    (m_staticShadowActive && IsStaticShadowCaster(group) != staticCasters)) {

			continue;

		}

		D3D12_VERTEX_BUFFER_VIEW vertexBufferViews[] = {

		    m_vertexBufferView,
		    group.hasNonOpaqueSubMeshes ? group.instanceBufferViews[m_frameIndex] : group.instanceBufferView};

		ID3D12PipelineState *pipelineState = group.useSkinning
		                                         ? m_pipelineStateManager.GetSkinnedInstancedShadowPipelineState()
		                                         : m_pipelineStateManager.GetInstancedShadowPipelineState();
		m_commandList->SetPipelineState(pipelineState);
		m_commandList->SetGraphicsRootConstantBufferView(
		    0, group.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
		if (group.useSkinning) {

			m_commandList->SetGraphicsRootConstantBufferView(
			    8, group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

		}
		m_commandList->IASetVertexBuffers(0, _countof(vertexBufferViews), vertexBufferViews);

		for (const InstancedSubMeshDrawItem &drawItem : m_shadowInstancedDrawItems) {

			if (drawItem.groupIndex != groupIndex) {

				continue;

			}

			const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
			BindShadowMaterial(ResolveMaterial(group, subMesh), group.useSkinning, true);
			if (group.useSkinning) {

				SetMorphTargetConstants(subMesh, group.morphTargetNames, group.morphPlayback);

			}
			DrawVisibleInstances(group, subMesh, true);

		}

	}

	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

}

/// <summary>
/// 通常描画と同じAlpha閾値とTextureを影の切り抜きへ渡す。
/// </summary>
/// <param name="material">解決済みの描画Material</param>
/// <param name="skinning">骨変形を使うか</param>
/// <param name="instancing">Instance用の頂点入力を使うか</param>
void D3D12Renderer::BindShadowMaterial(const DrawMaterial &material, bool skinning, bool instancing) {

	// 固定Meshは通常描画と同じ前面だけを使い、葉だけAlphaを切り抜く。
	const bool alphaCutout = material.constants.alphaCutoff > 0;
	ID3D12PipelineState *pipeline =
	    !material.source->customShadowShaderPath.empty() ? ResolveCustomShadowPipelineState(*material.source, skinning, instancing)
	    : skinning ? (instancing ? m_pipelineStateManager.GetSkinnedInstancedShadowPipelineState(alphaCutout)
	                             : m_pipelineStateManager.GetSkinnedShadowPipelineState(alphaCutout))
	               : (instancing ? m_pipelineStateManager.GetInstancedShadowPipelineState(alphaCutout)
	                             : m_pipelineStateManager.GetShadowPipelineState(alphaCutout));
	m_commandList->SetPipelineState(pipeline);

	m_commandList->SetGraphicsRootDescriptorTable(1, m_textureSlots.Srv(material.baseTextureIndex));
	m_materialConstants.Bind(m_commandList.Get(), material.constants);

}

/// <summary>
/// Instancingしない影を落とすModelを、影のMapへ描く。
/// </summary>
void D3D12Renderer::DrawNonInstancedShadowPass() {

	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

	for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex) {

		const InstancedModelGroup &group = m_instancedModelGroups[groupIndex];
		if (!group.castsShadows) {

			continue;

		}
		ID3D12PipelineState *pipelineState = group.useSkinning
		                                         ? m_pipelineStateManager.GetSkinnedShadowPipelineState()
		                                         : m_pipelineStateManager.GetShadowPipelineState();
		m_commandList->SetPipelineState(pipelineState);

		for (size_t instanceIndex = 0; instanceIndex < group.instances.size(); ++instanceIndex) {

			if (!group.visibility.Contains(instanceIndex, true, m_shadowCascadeIndex)) {

				continue;

			}

			m_commandList->SetGraphicsRootConstantBufferView(
			    0, group.nonInstancedConstantBuffers[instanceIndex][m_frameIndex]->GetGPUVirtualAddress());
			if (group.useSkinning) {

				m_commandList->SetGraphicsRootConstantBufferView(
				    8, group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}

			for (const InstancedSubMeshDrawItem &drawItem : m_shadowInstancedDrawItems) {

				if (drawItem.groupIndex != groupIndex) {

					continue;

				}

				const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
				BindShadowMaterial(ResolveMaterial(group, subMesh), group.useSkinning, false);
				if (group.useSkinning) {

					SetMorphTargetConstants(subMesh, group.morphTargetNames, group.morphPlayback);

				}

				m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

			}

		}

	}

}
