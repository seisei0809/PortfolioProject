#include "pch.h"

#include "SpriteRenderer.h"

#include "FileLoader.h"
#include "CoreUtilities.h"

namespace {

// Spriteの頂点ShaderのCSOのPack内のPath。
constexpr wchar_t SpriteVertexShaderPath[] = L"Shaders/SpriteVertexShader.cso";
// SpriteのPixel ShaderのCSOのPack内のPath。
constexpr wchar_t SpritePixelShaderPath[] = L"Shaders/SpritePixelShader.cso";
// 1つのSpriteの頂点の数（三角形2つ）。
constexpr UINT SpriteVertexCount = 6;

} // namespace

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
/// <param name="device">Resourceを作るDevice</param>
/// <param name="renderTargetFormat">Render TargetのDXGI_FORMAT</param>
/// <param name="frameCount">frameの要素数</param>
/// <param name="maximumSpriteCount">maximumSpriteの要素数</param>
void SpriteRenderer::Initialize(ID3D12Device *device, DXGI_FORMAT renderTargetFormat, UINT frameCount,
                                UINT maximumSpriteCount) {

	if (device == nullptr || frameCount == 0 || maximumSpriteCount == 0) {

		throw std::runtime_error("SpriteRendererの初期化設定が不正です。");

	}

	m_maximumSpriteCount = maximumSpriteCount;
	m_commands.reserve(maximumSpriteCount);
	m_vertices.reserve(static_cast<size_t>(maximumSpriteCount) * SpriteVertexCount);
	m_batches.reserve(maximumSpriteCount);

	CreateRootSignature(device);
	m_device = device;
	m_renderTargetFormat = renderTargetFormat;
	m_pipelineState = CreatePipelineState(device, renderTargetFormat, SpritePixelShaderPath);
	CreateVertexBuffers(device, frameCount, maximumSpriteCount);

}

/// <summary>
/// 今のFrameに描くSpriteと文字の一覧を空にする。
/// </summary>
/// <param name="viewportWidth">Viewportの幅（pixel）</param>
/// <param name="viewportHeight">Viewportの高さ（pixel）</param>
void SpriteRenderer::BeginFrame(float viewportWidth, float viewportHeight) {

	if (viewportWidth <= 0.0f || viewportHeight <= 0.0f) {

		throw std::runtime_error("SpriteRendererのビューポートの大きさが不正です。");

	}

	m_viewportWidth = viewportWidth;
	m_viewportHeight = viewportHeight;
	m_commands.clear();
	m_vertices.clear();
	m_batches.clear();

}

/// <summary>
/// Spriteを描く一覧へ加える。
/// </summary>
/// <param name="drawData">描くSpriteの位置・大きさ・色・Texture</param>
void SpriteRenderer::DrawSprite(const SpriteDrawData &drawData) {

	if (drawData.textureIndex == InvalidTextureIndex || drawData.size.x <= 0.0f || drawData.size.y <= 0.0f) {

		return;

	}
	if (drawData.sliced) {

		DrawSlicedSprite(drawData);
		return;

	}
	if (m_commands.size() >= m_maximumSpriteCount) {

		throw std::runtime_error("Spriteの描画命令数が設定された上限を超えました。");

	}

	m_commands.push_back({drawData});

}

/// <summary>
/// 固定した端と伸縮する中央を別の矩形へ分け、既存のBatch描画へ渡す。
/// </summary>
/// <param name="drawData">画像寸法と固定領域を含む描画設定</param>
void SpriteRenderer::DrawSlicedSprite(const SpriteDrawData &drawData) {

	const auto &border = drawData.sliceBorders;
	const auto &texture = drawData.textureSize;
	if (drawData.usesRadialFill || drawData.usesSignedDistanceField || !std::isfinite(texture.x) ||
	    !std::isfinite(texture.y) || texture.x <= 0 || texture.y <= 0 || !std::isfinite(border.x) ||
	    !std::isfinite(border.y) || !std::isfinite(border.z) || !std::isfinite(border.w) || border.x < 0 ||
	    border.y < 0 || border.z < 0 || border.w < 0 || border.x + border.z >= texture.x ||
	    border.y + border.w >= texture.y || !std::isfinite(drawData.sliceScale.x) ||
	    !std::isfinite(drawData.sliceScale.y) || drawData.sliceScale.x <= 0 || drawData.sliceScale.y <= 0) {

		throw std::invalid_argument("Spriteのスライス配置が不正です。");

	}
	// 端の合計より小さい表示に限り、両端を同じ割合で縮めて重なりを防ぐ。
	const double fixedWidth = (static_cast<double>(border.x) + border.z) * drawData.sliceScale.x;
	const double fixedHeight = (static_cast<double>(border.y) + border.w) * drawData.sliceScale.y;
	const double scaleX = std::min(1.0, fixedWidth > 0 ? drawData.size.x / fixedWidth : 1.0) * drawData.sliceScale.x;
	const double scaleY = std::min(1.0, fixedHeight > 0 ? drawData.size.y / fixedHeight : 1.0) * drawData.sliceScale.y;
	const float left = static_cast<float>(border.x * scaleX);
	const float top = static_cast<float>(border.y * scaleY);
	const float x[4] = {0, left, std::max(left, drawData.size.x - static_cast<float>(border.z * scaleX)),
	                    drawData.size.x};
	const float y[4] = {0, top, std::max(top, drawData.size.y - static_cast<float>(border.w * scaleY)),
	                    drawData.size.y};
	const auto &uv = drawData.uvRect;
	const float u[4] = {uv.x, uv.x + (uv.z - uv.x) * border.x / texture.x, uv.z - (uv.z - uv.x) * border.z / texture.x,
	                    uv.z};
	const float v[4] = {uv.y, uv.y + (uv.w - uv.y) * border.y / texture.y, uv.w - (uv.w - uv.y) * border.w / texture.y,
	                    uv.w};
	// 全矩形を確保できることを先に確認し、一部だけQueueへ残さない。
	size_t count = 0;
	for (int row = 0; row < 3; ++row) {

		for (int column = 0; column < 3; ++column) {

			if (x[column + 1] > x[column] && y[row + 1] > y[row]) {

				++count;

			}

		}

	}
	if (m_commands.size() + count > m_maximumSpriteCount) {

		throw std::runtime_error("スライスSpriteの描画命令数が設定された上限を超えました。");

	}
	const float cosine = std::cos(drawData.rotation);
	const float sine = std::sin(drawData.rotation);
	for (int row = 0; row < 3; ++row) {

		for (int column = 0; column < 3; ++column) {

			if (x[column + 1] <= x[column] || y[row + 1] <= y[row]) {

				continue;

			}
			SpriteDrawData patch = drawData;
			patch.sliced = false;
			patch.origin = {0, 0};
			const float offsetX = x[column] - drawData.origin.x * drawData.size.x;
			const float offsetY = y[row] - drawData.origin.y * drawData.size.y;
			patch.position = {drawData.position.x + offsetX * cosine - offsetY * sine,
			                  drawData.position.y + offsetX * sine + offsetY * cosine};
			patch.size = {x[column + 1] - x[column], y[row + 1] - y[row]};
			patch.uvRect = {u[column], v[row], u[column + 1], v[row + 1]};
			m_commands.push_back({patch});

		}

	}

}

/// <summary>
/// 文字列を、1文字ずつのSpriteとして描く一覧へ加える。
/// </summary>
/// <param name="font">Textが参照する共有Font Resource</param>
/// <param name="fontTextureIndex">FontのAtlasのTextureの番号</param>
/// <param name="drawData">描く文字列と位置・大きさ・色</param>
void SpriteRenderer::DrawText(const SdfFont &font, UINT fontTextureIndex, const TextDrawData &drawData) {

	if (drawData.text.empty() || drawData.fontSize <= 0.0f || font.sourcePixelHeight <= 0.0f) {

		return;

	}

	const float textScale = drawData.fontSize / font.sourcePixelHeight;
	const std::u32string codePoints = DecodeUtf8String(drawData.text);
	size_t lineStartIndex = 0;
	float baselineY = drawData.position.y + font.ascent * textScale;

	while (lineStartIndex <= codePoints.size()) {

		size_t lineEndIndex = lineStartIndex;
		while (lineEndIndex < codePoints.size() && codePoints[lineEndIndex] != U'\n') {

			++lineEndIndex;

		}

		const float lineWidth = MeasureLineWidth(font, codePoints, lineStartIndex, lineEndIndex, textScale);
		float penX = drawData.position.x;
		if (drawData.alignment == TextHorizontalAlignment::Center) {

			penX -= lineWidth * 0.5f;

		} else if (drawData.alignment == TextHorizontalAlignment::Right) {

			penX -= lineWidth;

		}

		std::uint32_t previousCodePoint = 0;
		for (size_t characterIndex = lineStartIndex; characterIndex < lineEndIndex; ++characterIndex) {

			const std::uint32_t codePoint = static_cast<std::uint32_t>(codePoints[characterIndex]);
			if (codePoint == U'\r') {

				continue;

			}
			if (previousCodePoint != 0) {

				penX += font.GetKerning(previousCodePoint, codePoint) * textScale;

			}

			const SdfGlyph *glyph = font.FindGlyph(codePoint);
			if (glyph != nullptr) {

				SpriteDrawData glyphDrawData;
				glyphDrawData.textureIndex = fontTextureIndex;
				glyphDrawData.position = {penX + glyph->offsetX * textScale, baselineY + glyph->offsetY * textScale};
				glyphDrawData.size = {glyph->width * textScale, glyph->height * textScale};
				glyphDrawData.uvRect = {glyph->uvLeft, glyph->uvTop, glyph->uvRight, glyph->uvBottom};
				glyphDrawData.color = drawData.color;
				glyphDrawData.layer = drawData.layer;
				glyphDrawData.usesSignedDistanceField = true;
				DrawSprite(glyphDrawData);
				penX += glyph->advanceX * textScale;

			}
			previousCodePoint = codePoint;

		}

		if (lineEndIndex == codePoints.size()) {

			break;

		}

		lineStartIndex = lineEndIndex + 1;
		baselineY += font.lineHeight * textScale;

	}

}

/// <summary>
/// Textを計測する。
/// </summary>
/// <param name="font">Textが参照する共有Font Resource</param>
/// <param name="text">幅を測る文字列（UTF-8）</param>
/// <param name="fontSize">fontのSize</param>
/// <returns>計測したTextを返す。</returns>
DirectX::XMFLOAT2 SpriteRenderer::MeasureText(const SdfFont &font, const std::string &text, float fontSize) const {

	if (text.empty() || fontSize <= 0.0f || font.sourcePixelHeight <= 0.0f) {

		return {0.0f, 0.0f};

	}

	const float textScale = fontSize / font.sourcePixelHeight;
	const std::u32string codePoints = DecodeUtf8String(text);
	float maximumLineWidth = 0.0f;
	UINT lineCount = 0;
	size_t lineStartIndex = 0;
	while (lineStartIndex <= codePoints.size()) {

		size_t lineEndIndex = lineStartIndex;
		while (lineEndIndex < codePoints.size() && codePoints[lineEndIndex] != U'\n') {

			++lineEndIndex;

		}

		maximumLineWidth =
		    std::max(maximumLineWidth, MeasureLineWidth(font, codePoints, lineStartIndex, lineEndIndex, textScale));
		++lineCount;
		if (lineEndIndex == codePoints.size()) {

			break;

		}

		lineStartIndex = lineEndIndex + 1;

	}

	return {maximumLineWidth, font.lineHeight * static_cast<float>(lineCount) * textScale};

}

/// <summary>
/// 対象をGPUへ転送する。
/// </summary>
/// <param name="frameIndex">今のBack Bufferの番号</param>
void SpriteRenderer::Upload(UINT frameIndex) {

	if (frameIndex >= m_mappedVertices.size()) {

		throw std::runtime_error("SpriteRendererのフレーム番号が範囲外です。");

	}

	BuildVertices();
	if (!m_vertices.empty()) {

		std::memcpy(m_mappedVertices[frameIndex], m_vertices.data(), m_vertices.size() * sizeof(SpriteVertex));

	}

}

/// <summary>
/// 現在の描画状態をCommandへ反映する。
/// </summary>
/// <param name="commandList">Commandを記録するID3D12GraphicsCommandList</param>
/// <param name="frameIndex">今のBack Bufferの番号</param>
/// <param name="textureDescriptorHeap">シェーダーから参照するテクスチャ用のSRV記述子ヒープ</param>
/// <param name="textureHeapStart">Texture SRV領域のCPU/GPU Heap先頭Handle</param>
/// <param name="textureDescriptorSize">textureDescriptorのSize</param>
void SpriteRenderer::Render(ID3D12GraphicsCommandList *commandList, UINT frameIndex,
                            ID3D12DescriptorHeap *textureDescriptorHeap, D3D12_GPU_DESCRIPTOR_HANDLE textureHeapStart,
                            UINT textureDescriptorSize) {

	if (commandList == nullptr || textureDescriptorHeap == nullptr || m_batches.empty()) {

		return;

	}
	if (frameIndex >= m_vertexBufferViews.size()) {

		throw std::runtime_error("SpriteRendererのフレーム番号が範囲外です。");

	}

	ID3D12DescriptorHeap *descriptorHeaps[] = {textureDescriptorHeap};
	commandList->SetDescriptorHeaps(1, descriptorHeaps);
	commandList->SetGraphicsRootSignature(m_rootSignature.Get());
	commandList->SetPipelineState(m_pipelineState.Get());
	const float viewportSize[2] = {m_viewportWidth, m_viewportHeight};
	commandList->SetGraphicsRoot32BitConstants(0, 2, viewportSize, 0);
	commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
	commandList->IASetVertexBuffers(0, 1, &m_vertexBufferViews[frameIndex]);

	ID3D12PipelineState *boundPipeline = m_pipelineState.Get();
	for (const SpriteBatch &batch : m_batches) {

		ID3D12PipelineState *pipeline = batch.customPipeline != nullptr ? batch.customPipeline : m_pipelineState.Get();
		if (pipeline != boundPipeline) {

			commandList->SetPipelineState(pipeline);
			boundPipeline = pipeline;

		}
		if (batch.shaderParameters != nullptr) {

			commandList->SetGraphicsRoot32BitConstants(2, SpriteShaderVectorCount * 4, batch.shaderParameters->data(), 0);

		}
		D3D12_GPU_DESCRIPTOR_HANDLE textureHandle = textureHeapStart;
		textureHandle.ptr += static_cast<UINT64>(batch.textureIndex) * textureDescriptorSize;
		commandList->SetGraphicsRootDescriptorTable(1, textureHandle);
		commandList->DrawInstanced(batch.vertexCount, 1, batch.startVertex, 0);

	}

}

/// <summary>
/// 差し替えるPixel ShaderのPipeline Stateを用意する。同じPathは作り直さない。
/// </summary>
/// <param name="shaderPath">Pixel ShaderのCSOのPack内のPath</param>
/// <returns>Pipeline State</returns>
ID3D12PipelineState *SpriteRenderer::PrepareCustomPipeline(const std::wstring &shaderPath) {

	auto found = m_customPipelines.find(shaderPath);
	if (found == m_customPipelines.end()) {

		found = m_customPipelines.emplace(shaderPath, CreatePipelineState(m_device.Get(), m_renderTargetFormat, shaderPath)).first;

	}
	return found->second.Get();

}

/// <summary>
/// 所有するResourceを終了処理して解放する。
/// </summary>
void SpriteRenderer::Shutdown() {

	for (size_t frameIndex = 0; frameIndex < m_vertexBuffers.size(); ++frameIndex) {

		if (m_vertexBuffers[frameIndex] != nullptr && m_mappedVertices[frameIndex] != nullptr) {

			m_vertexBuffers[frameIndex]->Unmap(0, nullptr);
			m_mappedVertices[frameIndex] = nullptr;

		}

	}

	m_vertexBuffers.clear();
	m_vertexBufferViews.clear();
	m_mappedVertices.clear();
	m_customPipelines.clear();
	m_device.Reset();
	m_pipelineState.Reset();
	m_rootSignature.Reset();
	m_commands.clear();
	m_vertices.clear();
	m_batches.clear();

}

/// <summary>
/// SpriteのRoot Signatureを作る。
/// </summary>
/// <param name="device">Root Signatureを作るDevice</param>
void SpriteRenderer::CreateRootSignature(ID3D12Device *device) {

	D3D12_DESCRIPTOR_RANGE textureRange{};
	textureRange.RangeType = D3D12_DESCRIPTOR_RANGE_TYPE_SRV;
	textureRange.NumDescriptors = 1;
	textureRange.BaseShaderRegister = 0;
	textureRange.RegisterSpace = 0;
	textureRange.OffsetInDescriptorsFromTableStart = D3D12_DESCRIPTOR_RANGE_OFFSET_APPEND;

	D3D12_ROOT_PARAMETER rootParameters[3]{};
	rootParameters[0].ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS;
	rootParameters[0].Constants.ShaderRegister = 0;
	rootParameters[0].Constants.RegisterSpace = 0;
	rootParameters[0].Constants.Num32BitValues = 2;
	rootParameters[0].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;

	rootParameters[1].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[1].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[1].DescriptorTable.pDescriptorRanges = &textureRange;
	rootParameters[1].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// 差し替えたPixel Shaderへ渡す値。標準のShaderは読まない。
	rootParameters[2].ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS;
	rootParameters[2].Constants.ShaderRegister = 1;
	rootParameters[2].Constants.RegisterSpace = 0;
	rootParameters[2].Constants.Num32BitValues = SpriteShaderVectorCount * 4;
	rootParameters[2].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	D3D12_STATIC_SAMPLER_DESC samplerDesc{};
	samplerDesc.Filter = D3D12_FILTER_MIN_MAG_MIP_LINEAR;
	samplerDesc.AddressU = D3D12_TEXTURE_ADDRESS_MODE_CLAMP;
	samplerDesc.AddressV = D3D12_TEXTURE_ADDRESS_MODE_CLAMP;
	samplerDesc.AddressW = D3D12_TEXTURE_ADDRESS_MODE_CLAMP;
	samplerDesc.MipLODBias = 0.0f;
	samplerDesc.MaxAnisotropy = 1;
	samplerDesc.ComparisonFunc = D3D12_COMPARISON_FUNC_ALWAYS;
	samplerDesc.BorderColor = D3D12_STATIC_BORDER_COLOR_TRANSPARENT_BLACK;
	samplerDesc.MinLOD = 0.0f;
	samplerDesc.MaxLOD = D3D12_FLOAT32_MAX;
	samplerDesc.ShaderRegister = 0;
	samplerDesc.RegisterSpace = 0;
	samplerDesc.ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	D3D12_ROOT_SIGNATURE_DESC rootSignatureDesc{};
	rootSignatureDesc.NumParameters = _countof(rootParameters);
	rootSignatureDesc.pParameters = rootParameters;
	rootSignatureDesc.NumStaticSamplers = 1;
	rootSignatureDesc.pStaticSamplers = &samplerDesc;
	rootSignatureDesc.Flags = D3D12_ROOT_SIGNATURE_FLAG_ALLOW_INPUT_ASSEMBLER_INPUT_LAYOUT;

	Microsoft::WRL::ComPtr<ID3DBlob> rootSignatureBlob;
	Microsoft::WRL::ComPtr<ID3DBlob> errorBlob;
	const HRESULT serializeResult =
	    D3D12SerializeRootSignature(&rootSignatureDesc, D3D_ROOT_SIGNATURE_VERSION_1, &rootSignatureBlob, &errorBlob);
	if (FAILED(serializeResult)) {

		if (errorBlob != nullptr) {

			throw std::runtime_error(static_cast<const char *>(errorBlob->GetBufferPointer()));

		}

		CoreUtilities::CheckHResult(serializeResult, "D3D12SerializeRootSignature Sprite");

	}

	CoreUtilities::CheckHResult(device->CreateRootSignature(0, rootSignatureBlob->GetBufferPointer(),
	                                         rootSignatureBlob->GetBufferSize(), IID_PPV_ARGS(&m_rootSignature)),
	             "CreateRootSignature Sprite");

}

/// <summary>
/// SpriteのPipeline Stateを作る。
/// </summary>
/// <param name="device">Pipeline Stateを作るDevice</param>
/// <param name="renderTargetFormat">Render TargetのDXGI_FORMAT</param>
/// <param name="pixelShaderPath">Pixel ShaderのCSOのPack内のPath</param>
/// <returns>Pipeline State</returns>
Microsoft::WRL::ComPtr<ID3D12PipelineState> SpriteRenderer::CreatePipelineState(ID3D12Device *device,
                                                                              DXGI_FORMAT renderTargetFormat,
                                                                              const std::wstring &pixelShaderPath) const {

	const std::vector<std::uint8_t> vertexShader = FileLoader::LoadBinaryFile(SpriteVertexShaderPath);
	const std::vector<std::uint8_t> pixelShader = FileLoader::LoadBinaryFile(pixelShaderPath);

	D3D12_INPUT_ELEMENT_DESC inputElements[] = {

	    {"POSITION", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(SpriteVertex, position)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	    {"COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(SpriteVertex, color)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	    {"TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(SpriteVertex, texcoord)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	    {"SDF", 0, DXGI_FORMAT_R32_FLOAT, 0, static_cast<UINT>(offsetof(SpriteVertex, signedDistanceField)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	    {"RADIAL", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(SpriteVertex, radialFill)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0}

	};

	D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
	pipelineStateDesc.pRootSignature = m_rootSignature.Get();
	pipelineStateDesc.VS = {vertexShader.data(), vertexShader.size()};
	pipelineStateDesc.PS = {pixelShader.data(), pixelShader.size()};
	pipelineStateDesc.BlendState.AlphaToCoverageEnable = FALSE;
	pipelineStateDesc.BlendState.IndependentBlendEnable = FALSE;
	D3D12_RENDER_TARGET_BLEND_DESC &renderTargetBlend = pipelineStateDesc.BlendState.RenderTarget[0];
	renderTargetBlend.BlendEnable = TRUE;
	renderTargetBlend.LogicOpEnable = FALSE;
	renderTargetBlend.SrcBlend = D3D12_BLEND_SRC_ALPHA;
	renderTargetBlend.DestBlend = D3D12_BLEND_INV_SRC_ALPHA;
	renderTargetBlend.BlendOp = D3D12_BLEND_OP_ADD;
	renderTargetBlend.SrcBlendAlpha = D3D12_BLEND_ONE;
	renderTargetBlend.DestBlendAlpha = D3D12_BLEND_INV_SRC_ALPHA;
	renderTargetBlend.BlendOpAlpha = D3D12_BLEND_OP_ADD;
	renderTargetBlend.LogicOp = D3D12_LOGIC_OP_NOOP;
	renderTargetBlend.RenderTargetWriteMask = D3D12_COLOR_WRITE_ENABLE_ALL;

	pipelineStateDesc.SampleMask = UINT_MAX;
	pipelineStateDesc.RasterizerState.FillMode = D3D12_FILL_MODE_SOLID;
	pipelineStateDesc.RasterizerState.CullMode = D3D12_CULL_MODE_NONE;
	pipelineStateDesc.RasterizerState.FrontCounterClockwise = FALSE;
	pipelineStateDesc.RasterizerState.DepthBias = D3D12_DEFAULT_DEPTH_BIAS;
	pipelineStateDesc.RasterizerState.DepthBiasClamp = D3D12_DEFAULT_DEPTH_BIAS_CLAMP;
	pipelineStateDesc.RasterizerState.SlopeScaledDepthBias = D3D12_DEFAULT_SLOPE_SCALED_DEPTH_BIAS;
	pipelineStateDesc.RasterizerState.DepthClipEnable = TRUE;
	pipelineStateDesc.RasterizerState.MultisampleEnable = FALSE;
	pipelineStateDesc.RasterizerState.AntialiasedLineEnable = FALSE;
	pipelineStateDesc.RasterizerState.ForcedSampleCount = 0;
	pipelineStateDesc.RasterizerState.ConservativeRaster = D3D12_CONSERVATIVE_RASTERIZATION_MODE_OFF;

	pipelineStateDesc.DepthStencilState.DepthEnable = FALSE;
	pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ZERO;
	pipelineStateDesc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_ALWAYS;
	pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
	pipelineStateDesc.InputLayout = {inputElements, _countof(inputElements)};
	pipelineStateDesc.IBStripCutValue = D3D12_INDEX_BUFFER_STRIP_CUT_VALUE_DISABLED;
	pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
	pipelineStateDesc.NumRenderTargets = 1;
	pipelineStateDesc.RTVFormats[0] = renderTargetFormat;
	pipelineStateDesc.DSVFormat = DXGI_FORMAT_UNKNOWN;
	pipelineStateDesc.SampleDesc.Count = 1;
	pipelineStateDesc.SampleDesc.Quality = 0;

	Microsoft::WRL::ComPtr<ID3D12PipelineState> pipelineState;
	CoreUtilities::CheckHResult(device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&pipelineState)),
	             "CreateGraphicsPipelineState Sprite");
	return pipelineState;

}

/// <summary>
/// Back BufferごとのSpriteの頂点Bufferを作る。
/// </summary>
/// <param name="device">頂点Bufferを作るDevice</param>
/// <param name="frameCount">frameの要素数</param>
/// <param name="maximumSpriteCount">maximumSpriteの要素数</param>
void SpriteRenderer::CreateVertexBuffers(ID3D12Device *device, UINT frameCount, UINT maximumSpriteCount) {

	m_vertexBuffers.resize(frameCount);
	m_mappedVertices.resize(frameCount, nullptr);
	m_vertexBufferViews.resize(frameCount);

	const UINT64 vertexBufferSize = static_cast<UINT64>(maximumSpriteCount) * SpriteVertexCount * sizeof(SpriteVertex);

	D3D12_HEAP_PROPERTIES uploadHeapProperties{};
	uploadHeapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
	uploadHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	uploadHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	uploadHeapProperties.CreationNodeMask = 1;
	uploadHeapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC bufferDesc{};
	bufferDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
	bufferDesc.Alignment = 0;
	bufferDesc.Width = vertexBufferSize;
	bufferDesc.Height = 1;
	bufferDesc.DepthOrArraySize = 1;
	bufferDesc.MipLevels = 1;
	bufferDesc.Format = DXGI_FORMAT_UNKNOWN;
	bufferDesc.SampleDesc.Count = 1;
	bufferDesc.SampleDesc.Quality = 0;
	bufferDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
	bufferDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

	for (UINT frameIndex = 0; frameIndex < frameCount; ++frameIndex) {

		CoreUtilities::CheckHResult(device->CreateCommittedResource(&uploadHeapProperties, D3D12_HEAP_FLAG_NONE, &bufferDesc,
		                                             D3D12_RESOURCE_STATE_GENERIC_READ, nullptr,
		                                             IID_PPV_ARGS(&m_vertexBuffers[frameIndex])),
		             "CreateCommittedResource SpriteVertexBuffer");

		const D3D12_RANGE readRange{0, 0};
		CoreUtilities::CheckHResult(
		    m_vertexBuffers[frameIndex]->Map(0, &readRange, reinterpret_cast<void **>(&m_mappedVertices[frameIndex])),
		    "SpriteVertexBuffer Map");

		m_vertexBufferViews[frameIndex].BufferLocation = m_vertexBuffers[frameIndex]->GetGPUVirtualAddress();
		m_vertexBufferViews[frameIndex].SizeInBytes = static_cast<UINT>(vertexBufferSize);
		m_vertexBufferViews[frameIndex].StrideInBytes = sizeof(SpriteVertex);

	}

}

/// <summary>
/// 描く一覧を、Textureごとにまとめた頂点にする。
/// </summary>
void SpriteRenderer::BuildVertices() {

	std::stable_sort(m_commands.begin(), m_commands.end(), [](const SpriteCommand &left, const SpriteCommand &right) {

		return left.drawData.layer < right.drawData.layer;

	});

	m_vertices.clear();
	m_batches.clear();
	for (const SpriteCommand &command : m_commands) {

		if (m_batches.empty() || m_batches.back().textureIndex != command.drawData.textureIndex ||
		    m_batches.back().customPipeline != command.drawData.customPipeline ||
		    m_batches.back().shaderParameters != command.drawData.shaderParameters) {

			SpriteBatch batch;
			batch.textureIndex = command.drawData.textureIndex;
			batch.startVertex = static_cast<UINT>(m_vertices.size());
			batch.customPipeline = command.drawData.customPipeline;
			batch.shaderParameters = command.drawData.shaderParameters;
			m_batches.push_back(batch);

		}

		AppendSpriteVertices(command.drawData);
		m_batches.back().vertexCount += SpriteVertexCount;

	}

}

/// <summary>
/// Sprite1枚の四角形の頂点を加える。
/// </summary>
/// <param name="drawData">描くSpriteの位置・大きさ・色・Texture</param>
void SpriteRenderer::AppendSpriteVertices(const SpriteDrawData &drawData) {

	const float originX = drawData.origin.x * drawData.size.x;
	const float originY = drawData.origin.y * drawData.size.y;
	const float cosine = std::cos(drawData.rotation);
	const float sine = std::sin(drawData.rotation);

	const DirectX::XMFLOAT2 localCorners[4] = {

	    {-originX, -originY},
	    {drawData.size.x - originX, -originY},
	    {-originX, drawData.size.y - originY},
	    {drawData.size.x - originX, drawData.size.y - originY}

	};
	const DirectX::XMFLOAT2 texcoords[4] = {

	    {drawData.uvRect.x, drawData.uvRect.y},
	    {drawData.uvRect.z, drawData.uvRect.y},
	    {drawData.uvRect.x, drawData.uvRect.w},
	    {drawData.uvRect.z, drawData.uvRect.w}

	};
	constexpr UINT CornerIndices[SpriteVertexCount] = {0, 1, 2, 2, 1, 3};

	for (const UINT cornerIndex : CornerIndices) {

		const DirectX::XMFLOAT2 &localCorner = localCorners[cornerIndex];
		SpriteVertex vertex{};
		vertex.position[0] = drawData.position.x + localCorner.x * cosine - localCorner.y * sine;
		vertex.position[1] = drawData.position.y + localCorner.x * sine + localCorner.y * cosine;
		vertex.color[0] = drawData.color.x;
		vertex.color[1] = drawData.color.y;
		vertex.color[2] = drawData.color.z;
		vertex.color[3] = drawData.color.w;
		vertex.texcoord[0] = texcoords[cornerIndex].x;
		vertex.texcoord[1] = texcoords[cornerIndex].y;
		vertex.signedDistanceField = drawData.usesSignedDistanceField ? 1.0f : 0.0f;
		vertex.radialFill[0] = drawData.usesRadialFill ? 1.0f : 0.0f;
		vertex.radialFill[1] = drawData.radialFill;
		m_vertices.push_back(vertex);

	}

}

/// <summary>
/// Line Widthを計測する。
/// </summary>
/// <param name="font">Textが参照する共有Font Resource</param>
/// <param name="codePoints">SDF Atlasへ登録するUnicodeのコードポイント一覧</param>
/// <param name="startIndex">描く範囲の始めの番号</param>
/// <param name="endIndex">描く範囲の終わりの番号（含まない）</param>
/// <param name="scale">文字の大きさの倍率</param>
/// <returns>計測したLine Widthを返す。</returns>
float SpriteRenderer::MeasureLineWidth(const SdfFont &font, const std::u32string &codePoints, size_t startIndex,
                                       size_t endIndex, float scale) const {

	float width = 0.0f;
	std::uint32_t previousCodePoint = 0;
	for (size_t characterIndex = startIndex; characterIndex < endIndex; ++characterIndex) {

		const std::uint32_t codePoint = static_cast<std::uint32_t>(codePoints[characterIndex]);
		if (codePoint == U'\r') {

			continue;

		}
		if (previousCodePoint != 0) {

			width += font.GetKerning(previousCodePoint, codePoint) * scale;

		}

		const SdfGlyph *glyph = font.FindGlyph(codePoint);
		if (glyph != nullptr) {

			width += glyph->advanceX * scale;

		}
		previousCodePoint = codePoint;

	}

	return width;

}
