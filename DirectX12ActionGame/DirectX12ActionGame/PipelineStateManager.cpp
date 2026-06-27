#include "pch.h"

#include "PipelineStateManager.h"

namespace{

void CheckHResult(HRESULT result, const char* message){

	if (FAILED(result)){

		std::stringstream stream;
		stream << message << ": HRESULT = 0x"
			<< std::hex << std::uppercase << static_cast<unsigned long>(result);

		throw std::runtime_error(stream.str());

	}

}

}

void PipelineStateManager::Initialize(ID3D12Device* device, const BuildSettings& settings){

	m_device = device;
	m_settings = settings;

	if (m_settings.inputElements != nullptr && m_settings.inputElementCount > 0){

		m_inputElements.assign(
			m_settings.inputElements,
			m_settings.inputElements + m_settings.inputElementCount);
		m_settings.inputElements = m_inputElements.data();
		m_settings.inputElementCount = static_cast<UINT>(m_inputElements.size());

	}

	CreatePipelineStates();
	CreateShadowPipelineState();
	CreateFullscreenPipelineState();

}

ID3D12PipelineState* PipelineStateManager::GetPipelineState(RenderMode renderMode, BlendMode blendMode) const{

	return m_pipelineStates[static_cast<size_t>(renderMode)][static_cast<size_t>(blendMode)].Get();

}

ID3D12PipelineState* PipelineStateManager::GetShadowPipelineState() const{

	return m_shadowPipelineState.Get();

}

ID3D12PipelineState* PipelineStateManager::GetFullscreenPipelineState() const{

	return m_fullscreenPipelineState.Get();

}

D3D12_BLEND_DESC PipelineStateManager::CreateOpaqueBlendDesc() const{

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

D3D12_BLEND_DESC PipelineStateManager::CreateTransparentBlendDesc() const{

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

D3D12_GRAPHICS_PIPELINE_STATE_DESC PipelineStateManager::CreateBasePipelineStateDesc(RenderMode renderMode) const{

	D3D12_RASTERIZER_DESC rasterizerDesc{};
	rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
	rasterizerDesc.CullMode = D3D12_CULL_MODE_NONE;
	rasterizerDesc.DepthClipEnable = TRUE;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_settings.rootSignature;
	pipelineStateDesc.VS = { m_settings.vertexShaderData, m_settings.vertexShaderSize };
	if (renderMode == RenderMode::Normal){

		pipelineStateDesc.PS = { m_settings.normalPixelShaderData, m_settings.normalPixelShaderSize };

	}
	else{

		pipelineStateDesc.PS = { m_settings.pixelShaderData, m_settings.pixelShaderSize };

	}
	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState = rasterizerDesc;
	pipelineStateDesc.DepthStencilState.DepthEnable = TRUE;
	pipelineStateDesc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.InputLayout = { m_settings.inputElements, m_settings.inputElementCount };
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	pipelineStateDesc.NumRenderTargets = 1;
	pipelineStateDesc.RTVFormats[0] = m_settings.colorBufferFormat;
	pipelineStateDesc.DSVFormat = m_settings.depthBufferFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	return pipelineStateDesc;

}

void PipelineStateManager::CreateShadowPipelineState(){

	D3D12_RASTERIZER_DESC rasterizerDesc{};
	rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
	rasterizerDesc.CullMode = D3D12_CULL_MODE_NONE;
	rasterizerDesc.DepthBias = 1000;
	rasterizerDesc.SlopeScaledDepthBias = 1.0f;
	rasterizerDesc.DepthClipEnable = TRUE;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_settings.rootSignature;
	pipelineStateDesc.VS = { m_settings.shadowVertexShaderData, m_settings.shadowVertexShaderSize };
	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState = rasterizerDesc;
	pipelineStateDesc.DepthStencilState.DepthEnable = TRUE;
	pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ALL;
	pipelineStateDesc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.BlendState = CreateOpaqueBlendDesc();
	pipelineStateDesc.InputLayout = { m_settings.inputElements, m_settings.inputElementCount };
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	pipelineStateDesc.NumRenderTargets = 0;
	pipelineStateDesc.DSVFormat = m_settings.depthBufferFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	CheckHResult(
		m_device->CreateGraphicsPipelineState(
			&pipelineStateDesc,
			IID_PPV_ARGS(&m_shadowPipelineState)),
		"CreateGraphicsPipelineState Shadow");

}

void PipelineStateManager::CreateFullscreenPipelineState(){

	D3D12_RASTERIZER_DESC rasterizerDesc{};
	rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
	rasterizerDesc.CullMode = D3D12_CULL_MODE_NONE;
	rasterizerDesc.DepthClipEnable = TRUE;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_settings.rootSignature;
	pipelineStateDesc.VS = { m_settings.fullscreenVertexShaderData, m_settings.fullscreenVertexShaderSize };
	pipelineStateDesc.PS = { m_settings.fullscreenPixelShaderData, m_settings.fullscreenPixelShaderSize };
	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState = rasterizerDesc;
	pipelineStateDesc.DepthStencilState.DepthEnable = FALSE;
	pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.BlendState = CreateOpaqueBlendDesc();
	pipelineStateDesc.InputLayout = { nullptr, 0 };
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	pipelineStateDesc.NumRenderTargets = 1;
	pipelineStateDesc.RTVFormats[0] = m_settings.colorBufferFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	CheckHResult(
		m_device->CreateGraphicsPipelineState(
			&pipelineStateDesc,
			IID_PPV_ARGS(&m_fullscreenPipelineState)),
		"CreateGraphicsPipelineState Fullscreen");

}

void PipelineStateManager::CreatePipelineStates(){

	for (size_t renderModeIndex = 0; renderModeIndex < m_pipelineStates.size(); ++renderModeIndex){

		const RenderMode renderMode = static_cast<RenderMode>(renderModeIndex);
		D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc = CreateBasePipelineStateDesc(renderMode);

		// 不透明Material用。
		// Blendは無効、DepthWriteは有効にする。
		pipelineStateDesc.BlendState = CreateOpaqueBlendDesc();
		pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ALL;
		CheckHResult(
			m_device->CreateGraphicsPipelineState(
				&pipelineStateDesc,
				IID_PPV_ARGS(&m_pipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Opaque)])),
			"CreateGraphicsPipelineState Opaque");

		// 半透明Material用。
		// Alpha Blendを有効にし、DepthWriteは無効にする。
		pipelineStateDesc.BlendState = CreateTransparentBlendDesc();
		pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;
		CheckHResult(
			m_device->CreateGraphicsPipelineState(
				&pipelineStateDesc,
				IID_PPV_ARGS(&m_pipelineStates[renderModeIndex][static_cast<size_t>(BlendMode::Transparent)])),
			"CreateGraphicsPipelineState Transparent");

	}

}


