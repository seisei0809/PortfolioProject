#include "pch.h"

#include "PipelineStateManager.h"

namespace {

/// <summary>
/// Info Queue Messagesを取得する。
/// </summary>
/// <param name="device">Resource生成または出力に使用するDevice</param>
/// <returns>取得したInfo Queue Messagesを返す。</returns>
std::string GetInfoQueueMessages(ID3D12Device *device) {

	ComPtr<ID3D12InfoQueue> infoQueue;
	if (device == nullptr || FAILED(device->QueryInterface(IID_PPV_ARGS(&infoQueue)))) {

		return {};

	}

	std::stringstream stream;
	const UINT64 messageCount = infoQueue->GetNumStoredMessages();
	for (UINT64 messageIndex = 0; messageIndex < messageCount; ++messageIndex) {

		SIZE_T messageLength = 0;
		if (FAILED(infoQueue->GetMessage(messageIndex, nullptr, &messageLength))) {

			continue;

		}

		std::vector<std::uint8_t> messageData(messageLength);
		D3D12_MESSAGE *message = reinterpret_cast<D3D12_MESSAGE *>(messageData.data());
		if (SUCCEEDED(infoQueue->GetMessage(messageIndex, message, &messageLength))) {

			stream << message->pDescription << '\n';

		}

	}

	return stream.str();

}

/// <summary>
/// HRESULTの失敗を検出し、DirectX処理の例外へ変換する。
/// </summary>
/// <param name="result">API呼出しの成功・失敗結果</param>
/// <param name="message">失敗時に例外へ含める処理名</param>
void CheckHResult(HRESULT result, const char *message) {

	if (FAILED(result)) {

		std::stringstream stream;
		stream << message << "が失敗しました。HRESULT: 0x" << std::hex << std::uppercase << static_cast<unsigned long>(result);

		throw std::runtime_error(stream.str());

	}

}

} // namespace

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
/// <param name="device">Resource生成または出力に使用するDevice</param>
/// <param name="settings">Initializeへ適用する設定Data</param>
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
/// Pipeline Stateを取得する。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <returns>取得したPipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetPipelineState(RenderMode renderMode, BlendMode blendMode) const {

	return m_pipelineStates[static_cast<size_t>(renderMode)][static_cast<size_t>(blendMode)].Get();

}

/// <summary>
/// Instanced Pipeline Stateを取得する。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <returns>取得したInstanced Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetInstancedPipelineState(RenderMode renderMode, BlendMode blendMode) const {

	return m_instancedPipelineStates[static_cast<size_t>(renderMode)][static_cast<size_t>(blendMode)].Get();

}

/// <summary>
/// Skinned Pipeline Stateを取得する。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <returns>取得したSkinned Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetSkinnedPipelineState(RenderMode renderMode, BlendMode blendMode) const {

	return m_skinnedPipelineStates[static_cast<size_t>(renderMode)][static_cast<size_t>(blendMode)].Get();

}

/// <summary>
/// Skinned Instanced Pipeline Stateを取得する。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <returns>取得したSkinned Instanced Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetSkinnedInstancedPipelineState(RenderMode renderMode,
                                                                            BlendMode blendMode) const {

	return m_skinnedInstancedPipelineStates[static_cast<size_t>(renderMode)][static_cast<size_t>(blendMode)].Get();

}

/// <summary>
/// Shadow Pipeline Stateを取得する。
/// </summary>
/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
/// <returns>取得したShadow Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetShadowPipelineState(bool alphaCutout) const {

	return alphaCutout ? m_shadowPipelineState.Get() : m_opaqueShadowPipelineState.Get();

}

/// <summary>
/// Skinned Shadow Pipeline Stateを取得する。
/// </summary>
/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
/// <returns>取得したSkinned Shadow Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetSkinnedShadowPipelineState(bool alphaCutout) const {

	return alphaCutout ? m_skinnedShadowPipelineState.Get() : m_opaqueSkinnedShadowPipelineState.Get();

}

/// <summary>
/// Skinned Instanced Shadow Pipeline Stateを取得する。
/// </summary>
/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
/// <returns>取得したSkinned Instanced Shadow Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetSkinnedInstancedShadowPipelineState(bool alphaCutout) const {

	return alphaCutout ? m_skinnedInstancedShadowPipelineState.Get()
	                   : m_opaqueSkinnedInstancedShadowPipelineState.Get();

}

/// <summary>
/// Instanced Shadow Pipeline Stateを取得する。
/// </summary>
/// <param name="alphaCutout">Alpha切り抜きを使うか</param>
/// <returns>取得したInstanced Shadow Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetInstancedShadowPipelineState(bool alphaCutout) const {

	return alphaCutout ? m_instancedShadowPipelineState.Get() : m_opaqueInstancedShadowPipelineState.Get();

}

/// <summary>
/// Fullscreen Pipeline Stateを取得する。
/// </summary>
/// <returns>取得したFullscreen Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetFullscreenPipelineState() const {

	return m_fullscreenPipelineState.Get();

}

/// <summary>
/// Bloom Extract Pipeline Stateを取得する。
/// </summary>
/// <returns>取得したBloom Extract Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetBloomExtractPipelineState() const {

	return m_bloomExtractPipelineState.Get();

}

/// <summary>
/// Bloom Blur Pipeline Stateを取得する。
/// </summary>
/// <returns>取得したBloom Blur Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetBloomBlurPipelineState() const {

	return m_bloomBlurPipelineState.Get();

}

/// <summary>
/// Bloom Composite Pipeline Stateを取得する。
/// </summary>
/// <returns>取得したBloom Composite Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetBloomCompositePipelineState() const {

	return m_bloomCompositePipelineState.Get();

}

/// <summary>
/// Particle Pipeline Stateを取得する。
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
/// Physics Debug Pipeline Stateを取得する。
/// </summary>
/// <returns>取得したPhysics Debug Pipeline Stateを返す。</returns>
ID3D12PipelineState *PipelineStateManager::GetPhysicsDebugPipelineState() const {

	return m_physicsDebugPipelineState.Get();

}

Microsoft::WRL::ComPtr<ID3D12PipelineState>
/// <summary>
/// Custom Fullscreen Pipeline Stateを生成する。
/// </summary>
/// <param name="pixelShaderData">pixelShaderへ適用するData</param>
/// <param name="pixelShaderSize">pixelShaderのSize</param>
/// <param name="hdrTarget">HDR SceneColorへ出力する場合はtrue</param>
/// <param name="blendMode">出力先との合成方法</param>
/// <returns>生成したPipeline Stateを返す。</returns>
PipelineStateManager::CreateCustomFullscreenPipelineState(const std::uint8_t *pixelShaderData, size_t pixelShaderSize,
                                                          bool hdrTarget, BlendMode blendMode) const {

	if (pixelShaderData == nullptr || pixelShaderSize == 0) {

		throw std::invalid_argument("独自の全画面用PixelShaderのバイトコードが空です。");

	}
	return CreateFullscreenPipelineState(pixelShaderData, pixelShaderSize,
	                                     hdrTarget ? m_settings.sceneColorFormat : m_settings.colorBufferFormat,
	                                     "CreateGraphicsPipelineState Custom Fullscreen", blendMode);

}

Microsoft::WRL::ComPtr<ID3D12PipelineState>
/// <summary>
/// Custom Model Pipeline Stateを生成する。
/// </summary>
/// <param name="pixelShaderData">pixelShaderへ適用するData</param>
/// <param name="pixelShaderSize">pixelShaderのSize</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <returns>生成したPipeline Stateを返す。</returns>
PipelineStateManager::CreateCustomModelPipelineState(const std::uint8_t *pixelShaderData, size_t pixelShaderSize,
                                                     bool useSkinning, bool useInstancing, BlendMode blendMode) const {

	if (pixelShaderData == nullptr || pixelShaderSize == 0) {

		throw std::invalid_argument("独自のモデル用PixelShaderのバイトコードが空です。");

	}

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	if (useSkinning && useInstancing) {

		pipelineStateDesc = CreateSkinnedInstancedBasePipelineStateDesc(RenderMode::Phong);

	} else if (useSkinning) {

		pipelineStateDesc = CreateSkinnedBasePipelineStateDesc(RenderMode::Phong);

	} else if (useInstancing) {

		pipelineStateDesc = CreateInstancedBasePipelineStateDesc(RenderMode::Phong);

	} else {

		pipelineStateDesc = CreateBasePipelineStateDesc(RenderMode::Phong);

	}
	pipelineStateDesc.PS = {pixelShaderData, pixelShaderSize};
	if (blendMode == BlendMode::Transparent) {

		pipelineStateDesc.BlendState = CreateTransparentBlendDesc();
		pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;

	} else if (blendMode == BlendMode::Additive) {

		pipelineStateDesc.BlendState = CreateAdditiveBlendDesc();
		pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;

	} else {

		pipelineStateDesc.BlendState = CreateOpaqueBlendDesc();
		pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ALL;

	}

	Microsoft::WRL::ComPtr<ID3D12PipelineState> pipelineState;
	CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&pipelineState)),
	             "CreateGraphicsPipelineState Custom Model");
	return pipelineState;

}

/// <summary>
/// Opaque Blend Descを生成する。
/// </summary>
/// <returns>生成したOpaque Blend Descを返す。</returns>
D3D12_BLEND_DESC PipelineStateManager::CreateOpaqueBlendDesc() const {

	D3D12_BLEND_DESC blendDesc{};
	blendDesc.AlphaToCoverageEnable = FALSE;
	blendDesc.IndependentBlendEnable = FALSE;
	blendDesc.RenderTarget[0].BlendEnable = FALSE;
	blendDesc.RenderTarget[0].LogicOpEnable = FALSE;
	blendDesc.RenderTarget[0].SrcBlend = D3D12_BLEND_ONE;
	blendDesc.RenderTarget[0].DestBlend = D3D12_BLEND_ZERO;
	blendDesc.RenderTarget[0].BlendOp = D3D12_BLEND_OP_ADD;
	blendDesc.RenderTarget[0].SrcBlendAlpha = D3D12_BLEND_ONE;
	blendDesc.RenderTarget[0].DestBlendAlpha = D3D12_BLEND_ZERO;
	blendDesc.RenderTarget[0].BlendOpAlpha = D3D12_BLEND_OP_ADD;
	blendDesc.RenderTarget[0].LogicOp = D3D12_LOGIC_OP_NOOP;
	blendDesc.RenderTarget[0].RenderTargetWriteMask = D3D12_COLOR_WRITE_ENABLE_ALL;

	return blendDesc;

}

/// <summary>
/// Transparent Blend Descを生成する。
/// </summary>
/// <returns>生成したTransparent Blend Descを返す。</returns>
D3D12_BLEND_DESC PipelineStateManager::CreateTransparentBlendDesc() const {

	D3D12_BLEND_DESC blendDesc = CreateOpaqueBlendDesc();
	blendDesc.RenderTarget[0].BlendEnable = TRUE;
	blendDesc.RenderTarget[0].SrcBlend = D3D12_BLEND_SRC_ALPHA;
	blendDesc.RenderTarget[0].DestBlend = D3D12_BLEND_INV_SRC_ALPHA;
	blendDesc.RenderTarget[0].BlendOp = D3D12_BLEND_OP_ADD;
	blendDesc.RenderTarget[0].SrcBlendAlpha = D3D12_BLEND_ONE;
	blendDesc.RenderTarget[0].DestBlendAlpha = D3D12_BLEND_INV_SRC_ALPHA;
	blendDesc.RenderTarget[0].BlendOpAlpha = D3D12_BLEND_OP_ADD;

	return blendDesc;

}

/// <summary>
/// Additive Blend Descを生成する。
/// </summary>
/// <returns>生成したAdditive Blend Descを返す。</returns>
D3D12_BLEND_DESC PipelineStateManager::CreateAdditiveBlendDesc() const {

	D3D12_BLEND_DESC blendDesc = CreateOpaqueBlendDesc();
	blendDesc.RenderTarget[0].BlendEnable = TRUE;
	blendDesc.RenderTarget[0].SrcBlend = D3D12_BLEND_SRC_ALPHA;
	blendDesc.RenderTarget[0].DestBlend = D3D12_BLEND_ONE;
	blendDesc.RenderTarget[0].BlendOp = D3D12_BLEND_OP_ADD;
	blendDesc.RenderTarget[0].SrcBlendAlpha = D3D12_BLEND_ONE;
	blendDesc.RenderTarget[0].DestBlendAlpha = D3D12_BLEND_ONE;
	blendDesc.RenderTarget[0].BlendOpAlpha = D3D12_BLEND_OP_ADD;

	return blendDesc;

}

/// <summary>
/// Base Pipeline State Descを生成する。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <returns>生成したBase Pipeline State Descを返す。</returns>
D3D12_GRAPHICS_PIPELINE_STATE_DESC PipelineStateManager::CreateBasePipelineStateDesc(RenderMode renderMode) const {

	D3D12_RASTERIZER_DESC rasterizerDesc{};
	rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
	rasterizerDesc.CullMode = D3D12_CULL_MODE_BACK;
	rasterizerDesc.DepthClipEnable = TRUE;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_settings.rootSignature;
	pipelineStateDesc.VS = {m_settings.vertexShaderData, m_settings.vertexShaderSize};
	if (renderMode == RenderMode::Normal) {

		pipelineStateDesc.PS = {m_settings.normalPixelShaderData, m_settings.normalPixelShaderSize};

	} else {

		pipelineStateDesc.PS = {m_settings.pixelShaderData, m_settings.pixelShaderSize};

	}
	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState = rasterizerDesc;
	pipelineStateDesc.DepthStencilState.DepthEnable = TRUE;
	pipelineStateDesc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.InputLayout = {m_settings.inputElements, m_settings.inputElementCount};
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	pipelineStateDesc.NumRenderTargets = 1;
	pipelineStateDesc.RTVFormats[0] = m_settings.sceneColorFormat;
	pipelineStateDesc.DSVFormat = m_settings.depthBufferFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	return pipelineStateDesc;

}

/// <summary>
/// Instanced Base Pipeline State Descを生成する。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <returns>生成したInstanced Base Pipeline State Descを返す。</returns>
D3D12_GRAPHICS_PIPELINE_STATE_DESC PipelineStateManager::CreateInstancedBasePipelineStateDesc(
    RenderMode renderMode) const {

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc = CreateBasePipelineStateDesc(renderMode);
	pipelineStateDesc.VS = {m_settings.instancedVertexShaderData, m_settings.instancedVertexShaderSize};
	pipelineStateDesc.InputLayout = {m_settings.instancedInputElements, m_settings.instancedInputElementCount};

	return pipelineStateDesc;

}

/// <summary>
/// Skinned Base Pipeline State Descを生成する。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <returns>生成したSkinned Base Pipeline State Descを返す。</returns>
D3D12_GRAPHICS_PIPELINE_STATE_DESC PipelineStateManager::CreateSkinnedBasePipelineStateDesc(
    RenderMode renderMode) const {

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc = CreateBasePipelineStateDesc(renderMode);
	pipelineStateDesc.VS = {m_settings.skinnedVertexShaderData, m_settings.skinnedVertexShaderSize};
	pipelineStateDesc.InputLayout = {m_settings.skinnedInputElements, m_settings.skinnedInputElementCount};

	return pipelineStateDesc;

}

/// <summary>
/// Skinned Instanced Base Pipeline State Descを生成する。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <returns>生成したSkinned Instanced Base Pipeline State Descを返す。</returns>
D3D12_GRAPHICS_PIPELINE_STATE_DESC PipelineStateManager::CreateSkinnedInstancedBasePipelineStateDesc(
    RenderMode renderMode) const {

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc = CreateBasePipelineStateDesc(renderMode);
	pipelineStateDesc.VS = {m_settings.skinnedInstancedVertexShaderData, m_settings.skinnedInstancedVertexShaderSize};
	pipelineStateDesc.InputLayout = {m_settings.skinnedInstancedInputElements,
	                                 m_settings.skinnedInstancedInputElementCount};

	return pipelineStateDesc;

}

/// <summary>
/// Shadow Pipeline Stateを生成する。
/// </summary>
void PipelineStateManager::CreateShadowPipelineState() {

	D3D12_RASTERIZER_DESC rasterizerDesc{};
	rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
	rasterizerDesc.CullMode = D3D12_CULL_MODE_BACK;
	rasterizerDesc.DepthBias = 1000;
	rasterizerDesc.SlopeScaledDepthBias = 1.0f;
	rasterizerDesc.DepthClipEnable = TRUE;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_settings.rootSignature;
	pipelineStateDesc.VS = {m_settings.shadowVertexShaderData, m_settings.shadowVertexShaderSize};
	pipelineStateDesc.PS = {m_settings.shadowPixelShaderData, m_settings.shadowPixelShaderSize};
	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState = rasterizerDesc;
	pipelineStateDesc.DepthStencilState.DepthEnable = TRUE;
	pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ALL;
	pipelineStateDesc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.BlendState = CreateOpaqueBlendDesc();
	pipelineStateDesc.InputLayout = {m_settings.inputElements, m_settings.inputElementCount};
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	pipelineStateDesc.NumRenderTargets = 0;
	pipelineStateDesc.DSVFormat = m_settings.depthBufferFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_shadowPipelineState)),
	             "CreateGraphicsPipelineState Shadow");
	// 不透明Meshの影はPixel Shader自体が不要。葉だけ上の切り抜きPSOを使う。
	pipelineStateDesc.RasterizerState.CullMode = D3D12_CULL_MODE_BACK;
	pipelineStateDesc.PS = {};
	CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_opaqueShadowPipelineState)),
	             "CreateGraphicsPipelineState Opaque Shadow");

}

/// <summary>
/// Instanced Shadow Pipeline Stateを生成する。
/// </summary>
void PipelineStateManager::CreateInstancedShadowPipelineState() {

	D3D12_RASTERIZER_DESC rasterizerDesc{};
	rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
	rasterizerDesc.CullMode = D3D12_CULL_MODE_BACK;
	rasterizerDesc.DepthBias = 1000;
	rasterizerDesc.SlopeScaledDepthBias = 1.0f;
	rasterizerDesc.DepthClipEnable = TRUE;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_settings.rootSignature;
	pipelineStateDesc.VS = {m_settings.instancedShadowVertexShaderData, m_settings.instancedShadowVertexShaderSize};
	pipelineStateDesc.PS = {m_settings.shadowPixelShaderData, m_settings.shadowPixelShaderSize};
	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState = rasterizerDesc;
	pipelineStateDesc.DepthStencilState.DepthEnable = TRUE;
	pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ALL;
	pipelineStateDesc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.BlendState = CreateOpaqueBlendDesc();
	pipelineStateDesc.InputLayout = {m_settings.instancedInputElements, m_settings.instancedInputElementCount};
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	pipelineStateDesc.NumRenderTargets = 0;
	pipelineStateDesc.DSVFormat = m_settings.depthBufferFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	CheckHResult(
	    m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_instancedShadowPipelineState)),
	    "CreateGraphicsPipelineState Instanced Shadow");
	pipelineStateDesc.RasterizerState.CullMode = D3D12_CULL_MODE_BACK;
	pipelineStateDesc.PS = {};
	CheckHResult(
	    m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_opaqueInstancedShadowPipelineState)),
	    "CreateGraphicsPipelineState Opaque Instanced Shadow");

}

/// <summary>
/// Skinned Shadow Pipeline Stateを生成する。
/// </summary>
void PipelineStateManager::CreateSkinnedShadowPipelineState() {

	D3D12_RASTERIZER_DESC rasterizerDesc{};
	rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
	rasterizerDesc.CullMode = D3D12_CULL_MODE_NONE;
	rasterizerDesc.DepthBias = 1000;
	rasterizerDesc.SlopeScaledDepthBias = 1.0f;
	rasterizerDesc.DepthClipEnable = TRUE;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_settings.rootSignature;
	pipelineStateDesc.VS = {m_settings.skinnedShadowVertexShaderData, m_settings.skinnedShadowVertexShaderSize};
	pipelineStateDesc.PS = {m_settings.shadowPixelShaderData, m_settings.shadowPixelShaderSize};
	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState = rasterizerDesc;
	pipelineStateDesc.DepthStencilState.DepthEnable = TRUE;
	pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ALL;
	pipelineStateDesc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.BlendState = CreateOpaqueBlendDesc();
	pipelineStateDesc.InputLayout = {m_settings.skinnedInputElements, m_settings.skinnedInputElementCount};
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	pipelineStateDesc.NumRenderTargets = 0;
	pipelineStateDesc.DSVFormat = m_settings.depthBufferFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_skinnedShadowPipelineState)),
	             "CreateGraphicsPipelineState Skinned Shadow");
	pipelineStateDesc.PS = {};
	CheckHResult(
	    m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_opaqueSkinnedShadowPipelineState)),
	    "CreateGraphicsPipelineState Opaque Skinned Shadow");

}

/// <summary>
/// Skinned Instanced Shadow Pipeline Stateを生成する。
/// </summary>
void PipelineStateManager::CreateSkinnedInstancedShadowPipelineState() {

	D3D12_RASTERIZER_DESC rasterizerDesc{};
	rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
	rasterizerDesc.CullMode = D3D12_CULL_MODE_NONE;
	rasterizerDesc.DepthBias = 1000;
	rasterizerDesc.SlopeScaledDepthBias = 1.0f;
	rasterizerDesc.DepthClipEnable = TRUE;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_settings.rootSignature;
	pipelineStateDesc.VS = {m_settings.skinnedInstancedShadowVertexShaderData,
	                        m_settings.skinnedInstancedShadowVertexShaderSize};
	pipelineStateDesc.PS = {m_settings.shadowPixelShaderData, m_settings.shadowPixelShaderSize};
	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState = rasterizerDesc;
	pipelineStateDesc.DepthStencilState.DepthEnable = TRUE;
	pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ALL;
	pipelineStateDesc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.BlendState = CreateOpaqueBlendDesc();
	pipelineStateDesc.InputLayout = {m_settings.skinnedInstancedInputElements,
	                                 m_settings.skinnedInstancedInputElementCount};
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	pipelineStateDesc.NumRenderTargets = 0;
	pipelineStateDesc.DSVFormat = m_settings.depthBufferFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	CheckHResult(
	    m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_skinnedInstancedShadowPipelineState)),
	    "CreateGraphicsPipelineState Skinned Instanced Shadow");
	pipelineStateDesc.PS = {};
	CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc,
	                                                   IID_PPV_ARGS(&m_opaqueSkinnedInstancedShadowPipelineState)),
	             "CreateGraphicsPipelineState Opaque Skinned Instanced Shadow");

}

/// <summary>
/// Fullscreen Pipeline Stateを生成する。
/// </summary>
void PipelineStateManager::CreateFullscreenPipelineState() {

	m_fullscreenPipelineState =
	    CreateFullscreenPipelineState(m_settings.fullscreenPixelShaderData, m_settings.fullscreenPixelShaderSize,
	                                  m_settings.colorBufferFormat, "CreateGraphicsPipelineState Fullscreen");

}

/// <summary>
/// Bloom Pipeline Statesを生成する。
/// </summary>
void PipelineStateManager::CreateBloomPipelineStates() {

	m_bloomExtractPipelineState =
	    CreateFullscreenPipelineState(m_settings.bloomExtractPixelShaderData, m_settings.bloomExtractPixelShaderSize,
	                                  m_settings.sceneColorFormat, "CreateGraphicsPipelineState Bloom Extract");

	m_bloomBlurPipelineState =
	    CreateFullscreenPipelineState(m_settings.bloomBlurPixelShaderData, m_settings.bloomBlurPixelShaderSize,
	                                  m_settings.sceneColorFormat, "CreateGraphicsPipelineState Bloom Blur");

	m_bloomCompositePipelineState = CreateFullscreenPipelineState(
	    m_settings.bloomCompositePixelShaderData, m_settings.bloomCompositePixelShaderSize,
	    m_settings.colorBufferFormat, "CreateGraphicsPipelineState Bloom Composite");

}

/// <summary>
/// Particle Pipeline Stateを生成する。
/// </summary>
void PipelineStateManager::CreateParticlePipelineState() {

	D3D12_RASTERIZER_DESC rasterizerDesc{};
	rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
	rasterizerDesc.CullMode = D3D12_CULL_MODE_NONE;
	rasterizerDesc.DepthClipEnable = TRUE;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_settings.rootSignature;
	pipelineStateDesc.VS = {m_settings.particleVertexShaderData, m_settings.particleVertexShaderSize};
	pipelineStateDesc.PS = {m_settings.particlePixelShaderData, m_settings.particlePixelShaderSize};
	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState = rasterizerDesc;
	pipelineStateDesc.DepthStencilState.DepthEnable = TRUE;
	pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;
	pipelineStateDesc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.BlendState = CreateAdditiveBlendDesc();
	pipelineStateDesc.InputLayout = {m_settings.particleInputElements, m_settings.particleInputElementCount};
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	pipelineStateDesc.NumRenderTargets = 1;
	pipelineStateDesc.RTVFormats[0] = m_settings.sceneColorFormat;
	pipelineStateDesc.DSVFormat = m_settings.depthBufferFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_particlePipelineState)),
	             "CreateGraphicsPipelineState Particle");

	// アルファ合成は、背景を (1 - srcAlpha) 倍して粒の色を重ねる。深度は加算と同じく比較だけで書き込まない。
	D3D12_BLEND_DESC alphaBlendDesc = CreateOpaqueBlendDesc();
	alphaBlendDesc.RenderTarget[0].BlendEnable = TRUE;
	alphaBlendDesc.RenderTarget[0].SrcBlend = D3D12_BLEND_SRC_ALPHA;
	alphaBlendDesc.RenderTarget[0].DestBlend = D3D12_BLEND_INV_SRC_ALPHA;
	alphaBlendDesc.RenderTarget[0].BlendOp = D3D12_BLEND_OP_ADD;
	alphaBlendDesc.RenderTarget[0].SrcBlendAlpha = D3D12_BLEND_ONE;
	alphaBlendDesc.RenderTarget[0].DestBlendAlpha = D3D12_BLEND_INV_SRC_ALPHA;
	alphaBlendDesc.RenderTarget[0].BlendOpAlpha = D3D12_BLEND_OP_ADD;
	pipelineStateDesc.BlendState = alphaBlendDesc;
	CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_particleAlphaPipelineState)),
	             "CreateGraphicsPipelineState Particle Alpha");

}

/// <summary>
/// Physics Debug Pipeline Stateを生成する。
/// </summary>
void PipelineStateManager::CreatePhysicsDebugPipelineState() {

	D3D12_RASTERIZER_DESC rasterizerDesc{};
	rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
	rasterizerDesc.CullMode = D3D12_CULL_MODE_NONE;
	rasterizerDesc.DepthClipEnable = TRUE;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_settings.rootSignature;
	pipelineStateDesc.VS = {m_settings.particleVertexShaderData, m_settings.particleVertexShaderSize};
	pipelineStateDesc.PS = {m_settings.particlePixelShaderData, m_settings.particlePixelShaderSize};
	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState = rasterizerDesc;
	pipelineStateDesc.DepthStencilState.DepthEnable = FALSE;
	pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.BlendState = CreateOpaqueBlendDesc();
	pipelineStateDesc.InputLayout = {m_settings.particleInputElements, m_settings.particleInputElementCount};
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_LINE;
	pipelineStateDesc.NumRenderTargets = 1;
	pipelineStateDesc.RTVFormats[0] = m_settings.colorBufferFormat;
	pipelineStateDesc.DSVFormat = DXGI_FORMAT_UNKNOWN;
	pipelineStateDesc.SampleDesc.Count = 1;

	CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_physicsDebugPipelineState)),
	             "CreateGraphicsPipelineState Physics Debug");

}

/// <summary>
/// Fullscreen Pipeline Stateを生成する。
/// </summary>
/// <param name="pixelShaderData">pixelShaderへ適用するData</param>
/// <param name="pixelShaderSize">pixelShaderのSize</param>
/// <param name="renderTargetFormat">Render TargetのDXGI_FORMAT</param>
/// <param name="label">診断表示に使う項目名</param>
/// <param name="blendMode">出力先との合成方法</param>
/// <returns>生成したPipeline Stateを返す。</returns>
Microsoft::WRL::ComPtr<ID3D12PipelineState> PipelineStateManager::CreateFullscreenPipelineState(
    const std::uint8_t *pixelShaderData, size_t pixelShaderSize, DXGI_FORMAT renderTargetFormat, const char *label,
    BlendMode blendMode) const {

	D3D12_RASTERIZER_DESC rasterizerDesc{};
	rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
	rasterizerDesc.CullMode = D3D12_CULL_MODE_NONE;
	rasterizerDesc.DepthClipEnable = TRUE;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_settings.rootSignature;
	pipelineStateDesc.VS = {m_settings.fullscreenVertexShaderData, m_settings.fullscreenVertexShaderSize};
	pipelineStateDesc.PS = {pixelShaderData, pixelShaderSize};
	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState = rasterizerDesc;
	pipelineStateDesc.DepthStencilState.DepthEnable = FALSE;
	pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.BlendState = blendMode == BlendMode::Transparent ? CreateTransparentBlendDesc()
	                               : blendMode == BlendMode::Additive  ? CreateAdditiveBlendDesc()
	                                                                   : CreateOpaqueBlendDesc();
	pipelineStateDesc.InputLayout = {nullptr, 0};
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	pipelineStateDesc.NumRenderTargets = 1;
	pipelineStateDesc.RTVFormats[0] = renderTargetFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	ComPtr<ID3D12PipelineState> pipelineState;
	CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&pipelineState)), label);

	return pipelineState;

}

/// <summary>
/// Pipeline Statesを生成する。
/// </summary>
void PipelineStateManager::CreatePipelineStates() {

	for (size_t renderModeIndex = 0; renderModeIndex < m_pipelineStates.size(); ++renderModeIndex) {

		const RenderMode renderMode = static_cast<RenderMode>(renderModeIndex);
		D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc = CreateBasePipelineStateDesc(renderMode);
		D3D12_GRAPHICS_PIPELINE_STATE_DESC instancedPipelineStateDesc =
		    CreateInstancedBasePipelineStateDesc(renderMode);
		D3D12_GRAPHICS_PIPELINE_STATE_DESC skinnedPipelineStateDesc = CreateSkinnedBasePipelineStateDesc(renderMode);
		D3D12_GRAPHICS_PIPELINE_STATE_DESC skinnedInstancedPipelineStateDesc =
		    CreateSkinnedInstancedBasePipelineStateDesc(renderMode);

		// 不透明Material用。
		// Blendは無効、DepthWriteは有効にする。
		pipelineStateDesc.BlendState = CreateOpaqueBlendDesc();
		pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ALL;
		instancedPipelineStateDesc.BlendState = pipelineStateDesc.BlendState;
		instancedPipelineStateDesc.DepthStencilState.DepthWriteMask =
		    pipelineStateDesc.DepthStencilState.DepthWriteMask;
		skinnedPipelineStateDesc.BlendState = pipelineStateDesc.BlendState;
		skinnedPipelineStateDesc.DepthStencilState.DepthWriteMask = pipelineStateDesc.DepthStencilState.DepthWriteMask;
		skinnedInstancedPipelineStateDesc.BlendState = pipelineStateDesc.BlendState;
		skinnedInstancedPipelineStateDesc.DepthStencilState.DepthWriteMask =
		    pipelineStateDesc.DepthStencilState.DepthWriteMask;
		CheckHResult(m_device->CreateGraphicsPipelineState(
		                 &pipelineStateDesc,
		                 IID_PPV_ARGS(&m_pipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Opaque)])),
		             "CreateGraphicsPipelineState Opaque");
		CheckHResult(
		    m_device->CreateGraphicsPipelineState(
		        &instancedPipelineStateDesc,
		        IID_PPV_ARGS(&m_instancedPipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Opaque)])),
		    "CreateGraphicsPipelineState Instanced Opaque");
		CheckHResult(
		    m_device->CreateGraphicsPipelineState(
		        &skinnedPipelineStateDesc,
		        IID_PPV_ARGS(&m_skinnedPipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Opaque)])),
		    "CreateGraphicsPipelineState Skinned Opaque");
		CheckHResult(
		    m_device->CreateGraphicsPipelineState(
		        &skinnedInstancedPipelineStateDesc,
		        IID_PPV_ARGS(
		            &m_skinnedInstancedPipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Opaque)])),
		    "CreateGraphicsPipelineState Skinned Instanced Opaque");

		// 半透明Material用。
		// Alpha Blendを有効にし、DepthWriteは無効にする。
		pipelineStateDesc.BlendState = CreateTransparentBlendDesc();
		pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;
		instancedPipelineStateDesc.BlendState = pipelineStateDesc.BlendState;
		instancedPipelineStateDesc.DepthStencilState.DepthWriteMask =
		    pipelineStateDesc.DepthStencilState.DepthWriteMask;
		skinnedPipelineStateDesc.BlendState = pipelineStateDesc.BlendState;
		skinnedPipelineStateDesc.DepthStencilState.DepthWriteMask = pipelineStateDesc.DepthStencilState.DepthWriteMask;
		skinnedInstancedPipelineStateDesc.BlendState = pipelineStateDesc.BlendState;
		skinnedInstancedPipelineStateDesc.DepthStencilState.DepthWriteMask =
		    pipelineStateDesc.DepthStencilState.DepthWriteMask;
		CheckHResult(m_device->CreateGraphicsPipelineState(
		                 &pipelineStateDesc,
		                 IID_PPV_ARGS(&m_pipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Transparent)])),
		             "CreateGraphicsPipelineState Transparent");
		CheckHResult(
		    m_device->CreateGraphicsPipelineState(
		        &instancedPipelineStateDesc,
		        IID_PPV_ARGS(&m_instancedPipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Transparent)])),
		    "CreateGraphicsPipelineState Instanced Transparent");
		CheckHResult(
		    m_device->CreateGraphicsPipelineState(
		        &skinnedPipelineStateDesc,
		        IID_PPV_ARGS(&m_skinnedPipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Transparent)])),
		    "CreateGraphicsPipelineState Skinned Transparent");
		CheckHResult(
		    m_device->CreateGraphicsPipelineState(
		        &skinnedInstancedPipelineStateDesc,
		        IID_PPV_ARGS(
		            &m_skinnedInstancedPipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Transparent)])),
		    "CreateGraphicsPipelineState Skinned Instanced Transparent");

		// 加算合成Material用。
		// SrcAlpha + Destinationで加算し、DepthWriteは無効にする。
		pipelineStateDesc.BlendState = CreateAdditiveBlendDesc();
		pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;
		instancedPipelineStateDesc.BlendState = pipelineStateDesc.BlendState;
		instancedPipelineStateDesc.DepthStencilState.DepthWriteMask =
		    pipelineStateDesc.DepthStencilState.DepthWriteMask;
		skinnedPipelineStateDesc.BlendState = pipelineStateDesc.BlendState;
		skinnedPipelineStateDesc.DepthStencilState.DepthWriteMask = pipelineStateDesc.DepthStencilState.DepthWriteMask;
		skinnedInstancedPipelineStateDesc.BlendState = pipelineStateDesc.BlendState;
		skinnedInstancedPipelineStateDesc.DepthStencilState.DepthWriteMask =
		    pipelineStateDesc.DepthStencilState.DepthWriteMask;
		CheckHResult(m_device->CreateGraphicsPipelineState(
		                 &pipelineStateDesc,
		                 IID_PPV_ARGS(&m_pipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Additive)])),
		             "CreateGraphicsPipelineState Additive");
		CheckHResult(
		    m_device->CreateGraphicsPipelineState(
		        &instancedPipelineStateDesc,
		        IID_PPV_ARGS(&m_instancedPipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Additive)])),
		    "CreateGraphicsPipelineState Instanced Additive");
		CheckHResult(
		    m_device->CreateGraphicsPipelineState(
		        &skinnedPipelineStateDesc,
		        IID_PPV_ARGS(&m_skinnedPipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Additive)])),
		    "CreateGraphicsPipelineState Skinned Additive");
		CheckHResult(
		    m_device->CreateGraphicsPipelineState(
		        &skinnedInstancedPipelineStateDesc,
		        IID_PPV_ARGS(
		            &m_skinnedInstancedPipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Additive)])),
		    "CreateGraphicsPipelineState Skinned Instanced Additive");

	}

}
