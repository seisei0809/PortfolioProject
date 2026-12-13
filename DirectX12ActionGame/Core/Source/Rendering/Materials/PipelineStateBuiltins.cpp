#include "pch.h"

#include "PipelineStateManager.h"
#include "CoreUtilities.h"

/// <summary>
/// Modelを描くPipeline Stateを、RenderMode・頂点の種類・Materialの合成のすべての組み合わせで作る。
/// </summary>
void PipelineStateManager::CreatePipelineStates() {

	// 合成ごとの設定。不透明だけが深度を書き、半透明と加算は後ろの物を深度で隠さない。
	struct BlendVariant {

		// 格納先の番号に使う合成方法を保持する。
		BlendMode blendMode;
		// 色の合成を保持する。
		D3D12_BLEND_DESC blend;
		// 深度を書くかを保持する。
		D3D12_DEPTH_WRITE_MASK depthWrite;
		// エラーへ表示する名前を保持する。
		const char *name;

	};
	const std::array<BlendVariant, 3> blendVariants = {{
	    {BlendMode::Opaque, CreateOpaqueBlendDesc(), D3D12_DEPTH_WRITE_MASK_ALL, "Opaque"},
	    {BlendMode::Transparent, CreateTransparentBlendDesc(), D3D12_DEPTH_WRITE_MASK_ZERO, "Transparent"},
	    {BlendMode::Additive, CreateAdditiveBlendDesc(), D3D12_DEPTH_WRITE_MASK_ZERO, "Additive"},
	}};

	// 頂点の種類ごとの基本設定と、作ったPipeline Stateの格納先。
	struct VertexVariant {

		// 合成以外を設定済みのDescを保持する。
		D3D12_GRAPHICS_PIPELINE_STATE_DESC desc;
		// 作ったPipeline Stateの格納先を保持する。
		PipelineStateTable *table;
		// エラーへ表示する名前の前置きを保持する。
		const char *name;

	};
	for (size_t renderModeIndex = 0; renderModeIndex < m_pipelineStates.size(); ++renderModeIndex) {

		const RenderMode renderMode = static_cast<RenderMode>(renderModeIndex);
		std::array<VertexVariant, 4> vertexVariants = {{
		    {CreateBasePipelineStateDesc(renderMode), &m_pipelineStates, ""},
		    {CreateInstancedBasePipelineStateDesc(renderMode), &m_instancedPipelineStates, "Instanced "},
		    {CreateSkinnedBasePipelineStateDesc(renderMode), &m_skinnedPipelineStates, "Skinned "},
		    {CreateSkinnedInstancedBasePipelineStateDesc(renderMode), &m_skinnedInstancedPipelineStates,
		     "Skinned Instanced "},
		}};
		for (const BlendVariant &blendVariant : blendVariants) {

			for (VertexVariant &vertexVariant : vertexVariants) {

				vertexVariant.desc.BlendState = blendVariant.blend;
				vertexVariant.desc.DepthStencilState.DepthWriteMask = blendVariant.depthWrite;
				ComPtr<ID3D12PipelineState> &target =
				    (*vertexVariant.table)[renderModeIndex][static_cast<size_t>(blendVariant.blendMode)];
				const std::string label =
				    std::string("CreateGraphicsPipelineState ") + vertexVariant.name + blendVariant.name;
				CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&vertexVariant.desc, IID_PPV_ARGS(&target)),
				             label.c_str());

			}

		}

	}

}

/// <summary>
/// 上書きで描く合成の設定を作る。
/// </summary>
/// <returns>不透明のBlend設定</returns>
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
/// Alphaで重ねる合成の設定を作る。
/// </summary>
/// <returns>半透明のBlend設定</returns>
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
/// 色を足して光らせる合成の設定を作る。
/// </summary>
/// <returns>加算合成のBlend設定</returns>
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
/// 通常のModelのPipeline Stateの共通の設定を作る。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <returns>共通部分を埋めたPipeline Stateの設定</returns>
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
/// InstancingのModelのPipeline Stateの共通の設定を作る。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <returns>Instancing用の共通部分を埋めたPipeline Stateの設定</returns>
D3D12_GRAPHICS_PIPELINE_STATE_DESC PipelineStateManager::CreateInstancedBasePipelineStateDesc(
    RenderMode renderMode) const {

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc = CreateBasePipelineStateDesc(renderMode);
	pipelineStateDesc.VS = {m_settings.instancedVertexShaderData, m_settings.instancedVertexShaderSize};
	pipelineStateDesc.InputLayout = {m_settings.instancedInputElements, m_settings.instancedInputElementCount};

	return pipelineStateDesc;

}

/// <summary>
/// SkinningのModelのPipeline Stateの共通の設定を作る。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <returns>Skinning用の共通部分を埋めたPipeline Stateの設定</returns>
D3D12_GRAPHICS_PIPELINE_STATE_DESC PipelineStateManager::CreateSkinnedBasePipelineStateDesc(
    RenderMode renderMode) const {

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc = CreateBasePipelineStateDesc(renderMode);
	pipelineStateDesc.VS = {m_settings.skinnedVertexShaderData, m_settings.skinnedVertexShaderSize};
	pipelineStateDesc.InputLayout = {m_settings.skinnedInputElements, m_settings.skinnedInputElementCount};

	return pipelineStateDesc;

}

/// <summary>
/// SkinningとInstancingのModelのPipeline Stateの共通の設定を作る。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <returns>SkinningとInstancing用の共通部分を埋めたPipeline Stateの設定</returns>
D3D12_GRAPHICS_PIPELINE_STATE_DESC PipelineStateManager::CreateSkinnedInstancedBasePipelineStateDesc(
    RenderMode renderMode) const {

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc = CreateBasePipelineStateDesc(renderMode);
	pipelineStateDesc.VS = {m_settings.skinnedInstancedVertexShaderData, m_settings.skinnedInstancedVertexShaderSize};
	pipelineStateDesc.InputLayout = {m_settings.skinnedInstancedInputElements,
	                                 m_settings.skinnedInstancedInputElementCount};

	return pipelineStateDesc;

}

/// <summary>
/// 影のPipeline Stateを作る。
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
	pipelineStateDesc.DSVFormat = m_settings.shadowDepthFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_shadowPipelineState)),
	             "CreateGraphicsPipelineState Shadow");
	// 不透明Meshの影はPixel Shader自体が不要。葉だけ上の切り抜きPSOを使う。
	pipelineStateDesc.RasterizerState.CullMode = D3D12_CULL_MODE_BACK;
	pipelineStateDesc.PS = {};
	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_opaqueShadowPipelineState)),
	             "CreateGraphicsPipelineState Opaque Shadow");

}

/// <summary>
/// Instancingの影のPipeline Stateを作る。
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
	pipelineStateDesc.DSVFormat = m_settings.shadowDepthFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	CoreUtilities::CheckHResult(
	    m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_instancedShadowPipelineState)),
	    "CreateGraphicsPipelineState Instanced Shadow");
	pipelineStateDesc.RasterizerState.CullMode = D3D12_CULL_MODE_BACK;
	pipelineStateDesc.PS = {};
	CoreUtilities::CheckHResult(
	    m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_opaqueInstancedShadowPipelineState)),
	    "CreateGraphicsPipelineState Opaque Instanced Shadow");

}

/// <summary>
/// Skinningの影のPipeline Stateを作る。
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
	pipelineStateDesc.DSVFormat = m_settings.shadowDepthFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_skinnedShadowPipelineState)),
	             "CreateGraphicsPipelineState Skinned Shadow");
	pipelineStateDesc.PS = {};
	CoreUtilities::CheckHResult(
	    m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_opaqueSkinnedShadowPipelineState)),
	    "CreateGraphicsPipelineState Opaque Skinned Shadow");

}

/// <summary>
/// SkinningとInstancingの影のPipeline Stateを作る。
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
	pipelineStateDesc.DSVFormat = m_settings.shadowDepthFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	CoreUtilities::CheckHResult(
	    m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_skinnedInstancedShadowPipelineState)),
	    "CreateGraphicsPipelineState Skinned Instanced Shadow");
	pipelineStateDesc.PS = {};
	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc,
	                                                   IID_PPV_ARGS(&m_opaqueSkinnedInstancedShadowPipelineState)),
	             "CreateGraphicsPipelineState Opaque Skinned Instanced Shadow");

}

/// <summary>
/// 画面へ写すPipeline Stateを作る。
/// </summary>
void PipelineStateManager::CreateFullscreenPipelineState() {

	m_fullscreenPipelineState =
	    CreateFullscreenPipelineState(m_settings.fullscreenPixelShaderData, m_settings.fullscreenPixelShaderSize,
	                                  m_settings.colorBufferFormat, "CreateGraphicsPipelineState Fullscreen");

}

/// <summary>
/// Bloomの抜き出し・ぼかし・合成のPipeline Stateを作る。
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
/// 粒の合成方法ごとのPipeline Stateを作る。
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

	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_particlePipelineState)),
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
	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_particleAlphaPipelineState)),
	             "CreateGraphicsPipelineState Particle Alpha");

}

/// <summary>
/// 物理のDebug線のPipeline Stateを作る。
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

	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_physicsDebugPipelineState)),
	             "CreateGraphicsPipelineState Physics Debug");

}

/// <summary>
/// 画面へ写すPipeline Stateを作る。
/// </summary>
/// <param name="pixelShaderData">Pixel ShaderのCSOのByte列</param>
/// <param name="pixelShaderSize">pixelShaderのSize</param>
/// <param name="renderTargetFormat">Render TargetのDXGI_FORMAT</param>
/// <param name="label">診断表示に使う項目名</param>
/// <param name="blendMode">出力先との合成方法</param>
/// <returns>作ったPipeline State</returns>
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
	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&pipelineState)), label);

	return pipelineState;

}
