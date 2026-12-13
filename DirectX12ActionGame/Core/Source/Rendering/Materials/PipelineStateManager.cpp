#include "pch.h"

#include "PipelineStateManager.h"
#include "CoreUtilities.h"

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
/// <param name="device">Resourceを作るDevice</param>
/// <param name="settings">Back Bufferの形式などの起動設定</param>
void PipelineStateManager::Initialize(ID3D12Device *device, const BuildSettings &settings) {

	m_device = device;
	m_settings = settings;

	if (m_settings.inputElements != nullptr && m_settings.inputElementCount > 0) {

		m_inputElements.assign(m_settings.inputElements, m_settings.inputElements + m_settings.inputElementCount);
		m_settings.inputElements = m_inputElements.data();
		m_settings.inputElementCount = static_cast<UINT>(m_inputElements.size());

	}

	if (m_settings.instancedInputElements != nullptr && m_settings.instancedInputElementCount > 0) {

		m_instancedInputElements.assign(m_settings.instancedInputElements,
		                                m_settings.instancedInputElements + m_settings.instancedInputElementCount);
		m_settings.instancedInputElements = m_instancedInputElements.data();
		m_settings.instancedInputElementCount = static_cast<UINT>(m_instancedInputElements.size());

	}

	if (m_settings.skinnedInputElements != nullptr && m_settings.skinnedInputElementCount > 0) {

		m_skinnedInputElements.assign(m_settings.skinnedInputElements,
		                              m_settings.skinnedInputElements + m_settings.skinnedInputElementCount);
		m_settings.skinnedInputElements = m_skinnedInputElements.data();
		m_settings.skinnedInputElementCount = static_cast<UINT>(m_skinnedInputElements.size());

	}

	if (m_settings.skinnedInstancedInputElements != nullptr && m_settings.skinnedInstancedInputElementCount > 0) {

		m_skinnedInstancedInputElements.assign(m_settings.skinnedInstancedInputElements,
		                                       m_settings.skinnedInstancedInputElements +
		                                           m_settings.skinnedInstancedInputElementCount);
		m_settings.skinnedInstancedInputElements = m_skinnedInstancedInputElements.data();
		m_settings.skinnedInstancedInputElementCount = static_cast<UINT>(m_skinnedInstancedInputElements.size());

	}

	if (m_settings.particleInputElements != nullptr && m_settings.particleInputElementCount > 0) {

		m_particleInputElements.assign(m_settings.particleInputElements,
		                               m_settings.particleInputElements + m_settings.particleInputElementCount);
		m_settings.particleInputElements = m_particleInputElements.data();
		m_settings.particleInputElementCount = static_cast<UINT>(m_particleInputElements.size());

	}

	CreatePipelineStates();
	CreateShadowPipelineState();
	CreateInstancedShadowPipelineState();
	CreateSkinnedShadowPipelineState();
	CreateSkinnedInstancedShadowPipelineState();
	CreateFullscreenPipelineState();
	CreateBloomPipelineStates();
	CreateParticlePipelineState();
	CreatePhysicsDebugPipelineState();

}

/// <summary>
/// 合成方法に合う、Modelの通常のPipeline Stateを返す。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <returns>取得したPipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetPipelineState(RenderMode renderMode, BlendMode blendMode) const {

	return m_pipelineStates[static_cast<size_t>(renderMode)][static_cast<size_t>(blendMode)].Get();

}

/// <summary>
/// 合成方法に合う、InstancingのPipeline Stateを返す。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <returns>取得したInstanced Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetInstancedPipelineState(RenderMode renderMode, BlendMode blendMode) const {

	return m_instancedPipelineStates[static_cast<size_t>(renderMode)][static_cast<size_t>(blendMode)].Get();

}

/// <summary>
/// 合成方法に合う、SkinningのPipeline Stateを返す。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <returns>取得したSkinned Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetSkinnedPipelineState(RenderMode renderMode, BlendMode blendMode) const {

	return m_skinnedPipelineStates[static_cast<size_t>(renderMode)][static_cast<size_t>(blendMode)].Get();

}

/// <summary>
/// 合成方法に合う、SkinningとInstancingのPipeline Stateを返す。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <returns>取得したSkinned Instanced Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetSkinnedInstancedPipelineState(RenderMode renderMode,
                                                                            BlendMode blendMode) const {

	return m_skinnedInstancedPipelineStates[static_cast<size_t>(renderMode)][static_cast<size_t>(blendMode)].Get();

}

/// <summary>
/// 影のPipeline Stateを返す。
/// </summary>
/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
/// <returns>取得したShadow Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetShadowPipelineState(bool alphaCutout) const {

	return alphaCutout ? m_shadowPipelineState.Get() : m_opaqueShadowPipelineState.Get();

}

/// <summary>
/// Skinningの影のPipeline Stateを返す。
/// </summary>
/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
/// <returns>取得したSkinned Shadow Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetSkinnedShadowPipelineState(bool alphaCutout) const {

	return alphaCutout ? m_skinnedShadowPipelineState.Get() : m_opaqueSkinnedShadowPipelineState.Get();

}

/// <summary>
/// SkinningとInstancingの影のPipeline Stateを返す。
/// </summary>
/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
/// <returns>取得したSkinned Instanced Shadow Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetSkinnedInstancedShadowPipelineState(bool alphaCutout) const {

	return alphaCutout ? m_skinnedInstancedShadowPipelineState.Get()
	                   : m_opaqueSkinnedInstancedShadowPipelineState.Get();

}

/// <summary>
/// Instancingの影のPipeline Stateを返す。
/// </summary>
/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
/// <returns>取得したInstanced Shadow Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetInstancedShadowPipelineState(bool alphaCutout) const {

	return alphaCutout ? m_instancedShadowPipelineState.Get() : m_opaqueInstancedShadowPipelineState.Get();

}

/// <summary>
/// 画面へ写すPipeline Stateを返す。
/// </summary>
/// <returns>取得したFullscreen Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetFullscreenPipelineState() const {

	return m_fullscreenPipelineState.Get();

}

/// <summary>
/// Bloomで明るい所を抜き出すPipeline Stateを返す。
/// </summary>
/// <returns>取得したBloom Extract Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetBloomExtractPipelineState() const {

	return m_bloomExtractPipelineState.Get();

}

/// <summary>
/// Bloomのぼかしの、Pipeline Stateを返す。
/// </summary>
/// <returns>取得したBloom Blur Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetBloomBlurPipelineState() const {

	return m_bloomBlurPipelineState.Get();

}

/// <summary>
/// Bloomを場面へ足すPipeline Stateを返す。
/// </summary>
/// <returns>取得したBloom Composite Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetBloomCompositePipelineState() const {

	return m_bloomCompositePipelineState.Get();

}

/// <summary>
/// 合成方法に合う、粒のPipeline Stateを返す。
/// </summary>
/// <returns>取得したParticle Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetParticlePipelineState() const {

	return m_particlePipelineState.Get();

}

/// <summary>
/// アルファ合成のParticle Pipeline Stateを取得する。
/// </summary>
/// <returns>取得したアルファ合成のParticle Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetParticleAlphaPipelineState() const {

	return m_particleAlphaPipelineState.Get();

}

/// <summary>
/// 物理のDebug線のPipeline Stateを返す。
/// </summary>
/// <returns>取得したPhysics Debug Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetPhysicsDebugPipelineState() const {

	return m_physicsDebugPipelineState.Get();

}
