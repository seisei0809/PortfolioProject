#include "pch.h"

#include "PipelineStateManager.h"
#include "CoreUtilities.h"

/// <summary>
/// Custom Shaderの全画面効果のPipeline Stateを作る。
/// </summary>
/// <param name="pixelShaderData">Pixel ShaderのCSOのByte列</param>
/// <param name="pixelShaderSize">pixelShaderのSize</param>
/// <param name="hdrTarget">HDR SceneColorへ出力する場合はtrue</param>
/// <param name="blendMode">出力先との合成方法</param>
/// <returns>作ったPipeline State</returns>
Microsoft::WRL::ComPtr<ID3D12PipelineState>
PipelineStateManager::CreateCustomFullscreenPipelineState(const std::uint8_t *pixelShaderData, size_t pixelShaderSize,
                                                          bool hdrTarget, BlendMode blendMode) const {

	if (pixelShaderData == nullptr || pixelShaderSize == 0) {

		throw std::invalid_argument("独自の全画面用PixelShaderのバイトコードが空です。");

	}
	return CreateFullscreenPipelineState(pixelShaderData, pixelShaderSize,
	                                     hdrTarget ? m_settings.sceneColorFormat : m_settings.colorBufferFormat,
	                                     "CreateGraphicsPipelineState Custom Fullscreen", blendMode);

}

/// <summary>
/// 影の深度だけを書く、Custom Pixel Shaderの影用Pipeline Stateを生成する。
/// </summary>
/// <param name="pixelShaderData">影用Pixel ShaderのByte列</param>
/// <param name="pixelShaderSize">影用Pixel ShaderのByte数</param>
/// <param name="useSkinning">Skinningする場合はtrue</param>
/// <param name="useInstancing">Instancingする場合はtrue</param>
/// <returns>生成したPipeline State</returns>
Microsoft::WRL::ComPtr<ID3D12PipelineState>
PipelineStateManager::CreateCustomShadowPipelineState(const std::uint8_t *pixelShaderData, size_t pixelShaderSize,
                                                      bool useSkinning, bool useInstancing) const {

	if (pixelShaderData == nullptr || pixelShaderSize == 0) {

		throw std::invalid_argument("影用の独自PixelShaderのバイトコードが空です。");

	}

	// 既定の影と同じ深度の偏りと面の向きを使い、Pixel Shaderだけを差し替える。
	D3D12_RASTERIZER_DESC rasterizerDesc{};
	rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
	rasterizerDesc.CullMode = useSkinning ? D3D12_CULL_MODE_NONE : D3D12_CULL_MODE_BACK;
	rasterizerDesc.DepthBias = 1000;
	rasterizerDesc.SlopeScaledDepthBias = 1.0f;
	rasterizerDesc.DepthClipEnable = TRUE;

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_settings.rootSignature;
	if (useSkinning) {

		pipelineStateDesc.VS = useInstancing ? D3D12_SHADER_BYTECODE{m_settings.skinnedInstancedShadowVertexShaderData,
		                                                              m_settings.skinnedInstancedShadowVertexShaderSize}
		                                     : D3D12_SHADER_BYTECODE{m_settings.skinnedShadowVertexShaderData,
		                                                              m_settings.skinnedShadowVertexShaderSize};
		pipelineStateDesc.InputLayout =
		    useInstancing ? D3D12_INPUT_LAYOUT_DESC{m_settings.skinnedInstancedInputElements,
		                                            m_settings.skinnedInstancedInputElementCount}
		                  : D3D12_INPUT_LAYOUT_DESC{m_settings.skinnedInputElements, m_settings.skinnedInputElementCount};

	} else {

		pipelineStateDesc.VS = useInstancing ? D3D12_SHADER_BYTECODE{m_settings.instancedShadowVertexShaderData,
		                                                              m_settings.instancedShadowVertexShaderSize}
		                                     : D3D12_SHADER_BYTECODE{m_settings.shadowVertexShaderData,
		                                                              m_settings.shadowVertexShaderSize};
		pipelineStateDesc.InputLayout =
		    useInstancing ? D3D12_INPUT_LAYOUT_DESC{m_settings.instancedInputElements, m_settings.instancedInputElementCount}
		                  : D3D12_INPUT_LAYOUT_DESC{m_settings.inputElements, m_settings.inputElementCount};

	}
	pipelineStateDesc.PS = {pixelShaderData, pixelShaderSize};
	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState = rasterizerDesc;
	pipelineStateDesc.DepthStencilState.DepthEnable = TRUE;
	pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ALL;
	pipelineStateDesc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.BlendState = CreateOpaqueBlendDesc();
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	pipelineStateDesc.NumRenderTargets = 0;
	pipelineStateDesc.DSVFormat = m_settings.shadowDepthFormat;
	pipelineStateDesc.SampleDesc.Count = 1;

	Microsoft::WRL::ComPtr<ID3D12PipelineState> pipelineState;
	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&pipelineState)),
	             "CreateGraphicsPipelineState Custom Shadow");
	return pipelineState;

}

/// <summary>
/// モデル単体の深度を読む画面処理のPipeline Stateを作る。場面の深度と比べ、深度は書かない。
/// </summary>
/// <param name="pixelShaderData">画面処理のPixel ShaderのByte列</param>
/// <param name="pixelShaderSize">画面処理のPixel ShaderのByte数</param>
/// <param name="hdrTarget">HDRの場面へ描く場合はtrue</param>
/// <param name="blendMode">合成方法</param>
/// <returns>生成したPipeline State</returns>
Microsoft::WRL::ComPtr<ID3D12PipelineState>
PipelineStateManager::CreateModelScreenPipelineState(const std::uint8_t *pixelShaderData, size_t pixelShaderSize,
                                                 bool hdrTarget, BlendMode blendMode) const {

	if (pixelShaderData == nullptr || pixelShaderSize == 0) {

		throw std::invalid_argument("画面処理のPixelShaderのバイトコードが空です。");

	}
	D3D12_GRAPHICS_PIPELINE_STATE_DESC desc{};
	desc.pRootSignature = m_settings.rootSignature;
	desc.VS = {m_settings.fullscreenVertexShaderData, m_settings.fullscreenVertexShaderSize};
	desc.PS = {pixelShaderData, pixelShaderSize};
	desc.SampleMask = UINT_MAX;
	desc.RasterizerState.FillMode = D3D12_FILL_MODE_SOLID;
	desc.RasterizerState.CullMode = D3D12_CULL_MODE_NONE;
	desc.RasterizerState.DepthClipEnable = TRUE;
	desc.DepthStencilState.DepthEnable = TRUE;
	desc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;
	desc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	desc.BlendState = blendMode == BlendMode::Transparent ? CreateTransparentBlendDesc()
	                  : blendMode == BlendMode::Additive  ? CreateAdditiveBlendDesc()
	                                                      : CreateOpaqueBlendDesc();
	desc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	desc.NumRenderTargets = 1;
	desc.RTVFormats[0] = hdrTarget ? m_settings.sceneColorFormat : m_settings.colorBufferFormat;
	desc.DSVFormat = m_settings.depthBufferFormat;
	desc.SampleDesc.Count = 1;
	Microsoft::WRL::ComPtr<ID3D12PipelineState> pipeline;
	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&desc, IID_PPV_ARGS(&pipeline)),
	                            "CreateGraphicsPipelineState Model Screen");
	return pipeline;

}

/// <summary>
/// Custom ShaderのModelのPipeline Stateを作る。
/// </summary>
/// <param name="pixelShaderData">Pixel ShaderのCSOのByte列</param>
/// <param name="pixelShaderSize">pixelShaderのSize</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <param name="depthTest">深度テストをするならtrue。falseなら手前の物に隠れた所にも描き、深度も書かない</param>
/// <returns>作ったPipeline State</returns>
Microsoft::WRL::ComPtr<ID3D12PipelineState>
PipelineStateManager::CreateCustomModelPipelineState(const std::uint8_t *pixelShaderData, size_t pixelShaderSize,
                                                     bool useSkinning, bool useInstancing, BlendMode blendMode,
                                                     bool depthTest) const {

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
	// 隠れた所にも描くMaterialは深度テストも深度の書き込みもしない（どこに描くかはShaderが決める）。
	if (!depthTest) {

		pipelineStateDesc.DepthStencilState.DepthEnable = FALSE;
		pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;

	}

	Microsoft::WRL::ComPtr<ID3D12PipelineState> pipelineState;
	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&pipelineState)),
	             "CreateGraphicsPipelineState Custom Model");
	return pipelineState;

}

/// <summary>
/// モデル単体の深度だけを書くPipeline Stateを作る。
/// </summary>
/// <param name="useSkinning">Skinningする場合はtrue</param>
/// <returns>生成したPipeline State</returns>
Microsoft::WRL::ComPtr<ID3D12PipelineState> PipelineStateManager::CreateIsolatedDepthPipelineState(bool useSkinning) const {

	D3D12_GRAPHICS_PIPELINE_STATE_DESC desc = useSkinning ? CreateSkinnedBasePipelineStateDesc(RenderMode::Phong)
	                                                      : CreateBasePipelineStateDesc(RenderMode::Phong);
	desc.PS = {};
	desc.BlendState = CreateOpaqueBlendDesc();
	desc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ALL;
	desc.NumRenderTargets = 0;
	desc.RTVFormats[0] = DXGI_FORMAT_UNKNOWN;
	Microsoft::WRL::ComPtr<ID3D12PipelineState> pipeline;
	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&desc, IID_PPV_ARGS(&pipeline)),
	                            "CreateGraphicsPipelineState Isolated Depth");
	return pipeline;

}

/// <summary>
/// Pipeline Stateの設定へ、描画先の形・ステンシル・頂点シェーダーを当てる。深度の無い描画先では深度とステンシルを使わない。
/// </summary>
/// <param name="desc">当てる先の設定</param>
/// <param name="variant">当てる内容</param>
void PipelineStateManager::ApplyVariant(D3D12_GRAPHICS_PIPELINE_STATE_DESC &desc, const PipelineVariant &variant) {

	const RenderTargetLayout &target = variant.target;
	desc.NumRenderTargets = target.colorCount;
	for (UINT index = 0; index < 8; ++index) {

		desc.RTVFormats[index] = index < target.colorCount ? target.colorFormats[index] : DXGI_FORMAT_UNKNOWN;

	}
	desc.DSVFormat = target.depthFormat;
	if (target.depthFormat == DXGI_FORMAT_UNKNOWN) {

		desc.DepthStencilState.DepthEnable = FALSE;
		desc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;
		desc.DepthStencilState.StencilEnable = FALSE;

	} else if (variant.stencil.enabled) {

		// 表と裏で同じ比較と書き換えを使う。参照値は描く時にOMSetStencilRefで渡す。
		const StencilSettings &stencil = variant.stencil;
		D3D12_DEPTH_STENCILOP_DESC face{};
		face.StencilFunc = stencil.compare;
		face.StencilPassOp = stencil.pass;
		face.StencilFailOp = stencil.fail;
		face.StencilDepthFailOp = stencil.depthFail;
		desc.DepthStencilState.StencilEnable = TRUE;
		desc.DepthStencilState.StencilReadMask = stencil.readMask;
		desc.DepthStencilState.StencilWriteMask = stencil.writeMask;
		desc.DepthStencilState.FrontFace = face;
		desc.DepthStencilState.BackFace = face;

	}
	if (variant.vertexShaderData != nullptr) {

		desc.VS = {variant.vertexShaderData, variant.vertexShaderSize};

	}

}

/// <summary>
/// Modelを、描画先の形・ステンシル・頂点シェーダーを変えて描くPipeline Stateを作る。
/// </summary>
/// <param name="renderMode">Debug表示に使用するRenderer Mode</param>
/// <param name="useSkinning">Skinningする場合はtrue</param>
/// <param name="useInstancing">Instancingする場合はtrue</param>
/// <param name="blendMode">合成方法</param>
/// <param name="pixelShaderData">独自のPixel Shader。nullなら標準</param>
/// <param name="pixelShaderSize">独自のPixel Shaderのバイト数</param>
/// <param name="depthTest">深度テストをするならtrue</param>
/// <param name="variant">描画先の形・ステンシル・頂点シェーダー</param>
/// <returns>生成したPipeline State</returns>
Microsoft::WRL::ComPtr<ID3D12PipelineState> PipelineStateManager::CreateModelVariantPipelineState(
    RenderMode renderMode, bool useSkinning, bool useInstancing, BlendMode blendMode, const std::uint8_t *pixelShaderData,
    size_t pixelShaderSize, bool depthTest, const PipelineVariant &variant) const {

	// 独自のPixel Shaderは照明の計算を自分で持つので、通常の表示の設定から始める。
	const RenderMode baseMode = pixelShaderData != nullptr ? RenderMode::Phong : renderMode;
	D3D12_GRAPHICS_PIPELINE_STATE_DESC desc = useSkinning && useInstancing ? CreateSkinnedInstancedBasePipelineStateDesc(baseMode)
	                                          : useSkinning                ? CreateSkinnedBasePipelineStateDesc(baseMode)
	                                          : useInstancing              ? CreateInstancedBasePipelineStateDesc(baseMode)
	                                                                       : CreateBasePipelineStateDesc(baseMode);
	if (pixelShaderData != nullptr) {

		desc.PS = {pixelShaderData, pixelShaderSize};

	}
	desc.BlendState = blendMode == BlendMode::Transparent ? CreateTransparentBlendDesc()
	                  : blendMode == BlendMode::Additive  ? CreateAdditiveBlendDesc()
	                                                      : CreateOpaqueBlendDesc();
	desc.DepthStencilState.DepthWriteMask =
	    blendMode == BlendMode::Opaque ? D3D12_DEPTH_WRITE_MASK_ALL : D3D12_DEPTH_WRITE_MASK_ZERO;
	if (!depthTest) {

		desc.DepthStencilState.DepthEnable = FALSE;
		desc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;

	}
	ApplyVariant(desc, variant);
	Microsoft::WRL::ComPtr<ID3D12PipelineState> pipeline;
	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&desc, IID_PPV_ARGS(&pipeline)),
	                            "CreateGraphicsPipelineState Model Variant");
	return pipeline;

}

/// <summary>
/// 全画面のPixel Shaderを、描画先の形とステンシルに合わせて描くPipeline Stateを作る。
/// </summary>
/// <param name="pixelShaderData">Pixel ShaderのByte列</param>
/// <param name="pixelShaderSize">Pixel ShaderのByte数</param>
/// <param name="blendMode">合成方法</param>
/// <param name="variant">描画先の形とステンシル（頂点シェーダーは使わない）</param>
/// <returns>生成したPipeline State</returns>
Microsoft::WRL::ComPtr<ID3D12PipelineState> PipelineStateManager::CreateFullscreenVariantPipelineState(
    const std::uint8_t *pixelShaderData, size_t pixelShaderSize, BlendMode blendMode, const PipelineVariant &variant) const {

	if (pixelShaderData == nullptr || pixelShaderSize == 0) {

		throw std::invalid_argument("全画面のPixelShaderのバイトコードが空です。");

	}
	D3D12_GRAPHICS_PIPELINE_STATE_DESC desc{};
	desc.pRootSignature = m_settings.rootSignature;
	desc.VS = {m_settings.fullscreenVertexShaderData, m_settings.fullscreenVertexShaderSize};
	desc.PS = {pixelShaderData, pixelShaderSize};
	desc.SampleMask = UINT_MAX;
	desc.RasterizerState.FillMode = D3D12_FILL_MODE_SOLID;
	desc.RasterizerState.CullMode = D3D12_CULL_MODE_NONE;
	desc.RasterizerState.DepthClipEnable = TRUE;
	desc.DepthStencilState.DepthEnable = FALSE;
	desc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;
	desc.BlendState = blendMode == BlendMode::Transparent ? CreateTransparentBlendDesc()
	                  : blendMode == BlendMode::Additive  ? CreateAdditiveBlendDesc()
	                                                      : CreateOpaqueBlendDesc();
	desc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	desc.SampleDesc.Count = 1;
	PipelineVariant fullscreen = variant;
	fullscreen.vertexShaderData = nullptr;
	ApplyVariant(desc, fullscreen);
	Microsoft::WRL::ComPtr<ID3D12PipelineState> pipeline;
	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&desc, IID_PPV_ARGS(&pipeline)),
	                            "CreateGraphicsPipelineState Fullscreen Variant");
	return pipeline;

}

/// <summary>
/// モデル単体の深度を読む画面処理のPipeline Stateを、描画先の形に合わせて作る。
/// </summary>
/// <param name="pixelShaderData">画面処理のPixel ShaderのByte列</param>
/// <param name="pixelShaderSize">画面処理のPixel ShaderのByte数</param>
/// <param name="blendMode">合成方法</param>
/// <param name="target">描画先の形</param>
/// <returns>生成したPipeline State</returns>
Microsoft::WRL::ComPtr<ID3D12PipelineState> PipelineStateManager::CreateModelScreenPipelineState(
    const std::uint8_t *pixelShaderData, size_t pixelShaderSize, BlendMode blendMode, const RenderTargetLayout &target) const {

	if (pixelShaderData == nullptr || pixelShaderSize == 0) {

		throw std::invalid_argument("画面処理のPixelShaderのバイトコードが空です。");

	}
	D3D12_GRAPHICS_PIPELINE_STATE_DESC desc{};
	desc.pRootSignature = m_settings.rootSignature;
	desc.VS = {m_settings.fullscreenVertexShaderData, m_settings.fullscreenVertexShaderSize};
	desc.PS = {pixelShaderData, pixelShaderSize};
	desc.SampleMask = UINT_MAX;
	desc.RasterizerState.FillMode = D3D12_FILL_MODE_SOLID;
	desc.RasterizerState.CullMode = D3D12_CULL_MODE_NONE;
	desc.RasterizerState.DepthClipEnable = TRUE;
	desc.DepthStencilState.DepthEnable = TRUE;
	desc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;
	desc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	desc.BlendState = blendMode == BlendMode::Transparent ? CreateTransparentBlendDesc()
	                  : blendMode == BlendMode::Additive  ? CreateAdditiveBlendDesc()
	                                                      : CreateOpaqueBlendDesc();
	desc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	desc.SampleDesc.Count = 1;
	ApplyVariant(desc, PipelineVariant{target});
	Microsoft::WRL::ComPtr<ID3D12PipelineState> pipeline;
	CoreUtilities::CheckHResult(m_device->CreateGraphicsPipelineState(&desc, IID_PPV_ARGS(&pipeline)),
	                            "CreateGraphicsPipelineState Model Screen Variant");
	return pipeline;

}
