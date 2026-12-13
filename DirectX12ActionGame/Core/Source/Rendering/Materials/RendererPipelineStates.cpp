#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

namespace {

/// <summary>
/// Modelの頂点の入力（位置・色・法線・接線・UV）を作る。SkinningならBoneの番号とWeight、InstancingならWorld行列を後ろへ足す。
/// 並び順は頂点Shaderの入力の宣言と一致させる。
/// </summary>
/// <param name="skinned">Boneで変形する頂点ならtrue</param>
/// <param name="instanced">Instanceごとの行列を2本目のBufferから読むならtrue</param>
/// <returns>頂点の入力の並び</returns>
std::vector<D3D12_INPUT_ELEMENT_DESC> CreateModelInputElements(bool skinned, bool instanced) {

	std::vector<D3D12_INPUT_ELEMENT_DESC> elements = {
	    {"POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, position)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	    {"COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, color)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	    {"NORMAL", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, normal)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	    {"TANGENT", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, tangent)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	    {"TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, texcoord)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0}};
	if (skinned) {

		elements.push_back({"BONEINDICES", 0, DXGI_FORMAT_R32G32B32A32_UINT, 0,
		                    static_cast<UINT>(offsetof(Vertex, boneIndices)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA,
		                    0});
		elements.push_back({"BONEWEIGHTS", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0,
		                    static_cast<UINT>(offsetof(Vertex, boneWeights)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA,
		                    0});

	}
	// World行列は4行に分けて、Instanceごとに1つ進む入力として渡す。
	if (instanced) {

		for (UINT row = 0; row < 4; ++row) {

			elements.push_back({"INSTANCEWORLD", row, DXGI_FORMAT_R32G32B32A32_FLOAT, 1,
			                    static_cast<UINT>(offsetof(InstanceData, world) + sizeof(float) * 4 * row),
			                    D3D12_INPUT_CLASSIFICATION_PER_INSTANCE_DATA, 1});

		}

	}
	return elements;

}

/// <summary>
/// Particleの頂点の入力（位置・色・UV）を作る。
/// </summary>
/// <returns>頂点の入力の並び</returns>
std::vector<D3D12_INPUT_ELEMENT_DESC> CreateParticleInputElements() {

	return {{"POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(ParticleVertex, position)),
	         D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	        {"COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(ParticleVertex, color)),
	         D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	        {"TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(ParticleVertex, texcoord)),
	         D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0}};

}

/// <summary>
/// t0からt6のTextureを1つずつ、t7から段ごとのレイヤーの深度、space1のt0からt7へMaterialの任意名のTextureを受け取る範囲を作る。
/// </summary>
/// <returns>Shaderの番号順のTextureの範囲</returns>
std::array<D3D12_DESCRIPTOR_RANGE, ModelTextureRangeCount> CreateModelTextureRanges() {

	std::array<D3D12_DESCRIPTOR_RANGE, ModelTextureRangeCount> ranges{};
	for (UINT rangeIndex = 0; rangeIndex < ranges.size(); ++rangeIndex) {

		const bool custom = rangeIndex >= 8;
		ranges[rangeIndex].RangeType = D3D12_DESCRIPTOR_RANGE_TYPE_SRV;
		ranges[rangeIndex].NumDescriptors = 1;
		ranges[rangeIndex].BaseShaderRegister = custom ? rangeIndex - 8 : rangeIndex;
		ranges[rangeIndex].RegisterSpace = custom ? 1 : 0;
		ranges[rangeIndex].OffsetInDescriptorsFromTableStart = D3D12_DESCRIPTOR_RANGE_OFFSET_APPEND;

	}
	// t7から先は段ごとのレイヤーの深度を続けて受け取る。
	ranges[7].NumDescriptors = MaxLayerDepths;
	return ranges;

}

/// <summary>
/// Modelの描画でShaderへ渡す定数とTextureの受け口（b0からb6、t0からt8、space1のt0からt7）を作る。
/// </summary>
/// <param name="textureRanges">Textureの範囲。戻り値が指すので、Root Signatureを作り終えるまで生かす</param>
/// <returns>Root Parameterの番号順の受け口</returns>
std::array<D3D12_ROOT_PARAMETER, ModelRootParameterCount>
CreateModelRootParameters(const std::array<D3D12_DESCRIPTOR_RANGE, ModelTextureRangeCount> &textureRanges) {

	std::array<D3D12_ROOT_PARAMETER, ModelRootParameterCount> rootParameters{};
	rootParameters[0].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
	rootParameters[0].Descriptor.ShaderRegister = 0;
	rootParameters[0].Descriptor.RegisterSpace = 0;
	rootParameters[0].ShaderVisibility = D3D12_SHADER_VISIBILITY_ALL;

	// PixelShaderへBase Texture用のSRVを渡す。
	rootParameters[1].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[1].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[1].DescriptorTable.pDescriptorRanges = &textureRanges[0];
	rootParameters[1].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// PixelShaderへShadow Texture用のSRVを渡す。
	rootParameters[2].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[2].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[2].DescriptorTable.pDescriptorRanges = &textureRanges[1];
	rootParameters[2].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// PixelShaderへSpecular Texture用のSRVを渡す。
	rootParameters[3].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[3].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[3].DescriptorTable.pDescriptorRanges = &textureRanges[2];
	rootParameters[3].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// PixelShaderへEmission Texture用のSRVを渡す。
	rootParameters[4].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[4].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[4].DescriptorTable.pDescriptorRanges = &textureRanges[3];
	rootParameters[4].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// PixelShaderへNormal Texture用のSRVを渡す。
	rootParameters[5].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[5].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[5].DescriptorTable.pDescriptorRanges = &textureRanges[4];
	rootParameters[5].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// PixelShaderへShadowMap用のSRVを渡す。
	rootParameters[6].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[6].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[6].DescriptorTable.pDescriptorRanges = &textureRanges[5];
	rootParameters[6].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// Materialの色や光沢パラメータを渡す。Materialで差し替えた頂点シェーダーも読めるよう、全ての段から見えるようにする。
	rootParameters[7].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
	rootParameters[7].Descriptor.ShaderRegister = 1;
	rootParameters[7].Descriptor.RegisterSpace = 0;
	rootParameters[7].ShaderVisibility = D3D12_SHADER_VISIBILITY_ALL;

	// VertexShaderへSkinning用のBone Matrix Paletteを渡す。
	rootParameters[8].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
	rootParameters[8].Descriptor.ShaderRegister = 2;
	rootParameters[8].Descriptor.RegisterSpace = 0;
	rootParameters[8].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;

	// VertexShaderへMorph Targetの頂点差分を渡す。
	rootParameters[9].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[9].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[9].DescriptorTable.pDescriptorRanges = &textureRanges[6];
	rootParameters[9].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;

	// VertexShaderへ選択中のMorph TargetとWeightを渡す。
	rootParameters[10].ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS;
	rootParameters[10].Constants.ShaderRegister = 3;
	rootParameters[10].Constants.RegisterSpace = 0;
	rootParameters[10].Constants.Num32BitValues = static_cast<UINT>(sizeof(MorphConstants) / sizeof(UINT));
	rootParameters[10].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;
	// 投影とMaterialを同じPSで使えるよう、投影定数だけをb4へ分ける。
	rootParameters[11].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
	rootParameters[11].Descriptor.ShaderRegister = 4;
	rootParameters[11].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// 全Draw共通の投影はb5、影を描く段番号だけはVertex用b6へ渡す。
	rootParameters[12].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
	rootParameters[12].Descriptor.ShaderRegister = 5;
	rootParameters[12].ShaderVisibility = D3D12_SHADER_VISIBILITY_ALL;
	rootParameters[13].ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS;
	rootParameters[13].Constants.ShaderRegister = 6;
	rootParameters[13].Constants.Num32BitValues = 1;
	rootParameters[13].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;
	// PixelShaderへ、レイヤーの深度をt7で渡す。
	rootParameters[14].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[14].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[14].DescriptorTable.pDescriptorRanges = &textureRanges[7];
	rootParameters[14].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;
	// Materialの任意名のTextureを、枠ごとにspace1で渡す。
	for (UINT slot = 0; slot < MaterialCustomTextureCount; ++slot) {

		D3D12_ROOT_PARAMETER &parameter = rootParameters[CustomTextureRootIndex + slot];
		parameter.ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
		parameter.DescriptorTable.NumDescriptorRanges = 1;
		parameter.DescriptorTable.pDescriptorRanges = &textureRanges[8 + slot];
		parameter.ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	}
	return rootParameters;

}

/// <summary>
/// Modelの描画に使うSampler（s0：点・繰り返し、s1：点・端で止める、s2：線形・端で止める、s3：影の比較）を作る。
/// </summary>
/// <returns>Shaderの番号順のSampler</returns>
std::array<D3D12_STATIC_SAMPLER_DESC, 4> CreateModelSamplers() {

	std::array<D3D12_STATIC_SAMPLER_DESC, 4> samplerDescs{};
	samplerDescs[0].Filter = D3D12_FILTER_MIN_MAG_MIP_POINT;
	samplerDescs[0].AddressU = D3D12_TEXTURE_ADDRESS_MODE_WRAP;
	samplerDescs[0].AddressV = D3D12_TEXTURE_ADDRESS_MODE_WRAP;
	samplerDescs[0].AddressW = D3D12_TEXTURE_ADDRESS_MODE_WRAP;
	samplerDescs[0].MipLODBias = 0.0f;
	samplerDescs[0].MaxAnisotropy = 1;
	samplerDescs[0].ComparisonFunc = D3D12_COMPARISON_FUNC_ALWAYS;
	samplerDescs[0].BorderColor = D3D12_STATIC_BORDER_COLOR_OPAQUE_WHITE;
	samplerDescs[0].MinLOD = 0.0f;
	samplerDescs[0].MaxLOD = D3D12_FLOAT32_MAX;
	samplerDescs[0].ShaderRegister = 0;
	samplerDescs[0].RegisterSpace = 0;
	samplerDescs[0].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	samplerDescs[1] = samplerDescs[0];
	samplerDescs[1].AddressU = D3D12_TEXTURE_ADDRESS_MODE_CLAMP;
	samplerDescs[1].AddressV = D3D12_TEXTURE_ADDRESS_MODE_CLAMP;
	samplerDescs[1].AddressW = D3D12_TEXTURE_ADDRESS_MODE_CLAMP;
	samplerDescs[1].ShaderRegister = 1;

	samplerDescs[2] = samplerDescs[1];
	samplerDescs[2].Filter = D3D12_FILTER_MIN_MAG_MIP_LINEAR;
	samplerDescs[2].ShaderRegister = 2;
	samplerDescs[3] = samplerDescs[1];
	samplerDescs[3].Filter = D3D12_FILTER_COMPARISON_MIN_MAG_LINEAR_MIP_POINT;
	samplerDescs[3].ComparisonFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	samplerDescs[3].ShaderRegister = 3;
	return samplerDescs;

}

#ifdef _DEBUG
/// <summary>
/// Debug Layerが最後に記録したMessageを返す。記録が無ければ空文字を返す。
/// </summary>
/// <param name="device">Messageを記録したDevice</param>
/// <returns>最後のMessage</returns>
std::string GetLastInfoQueueMessage(ID3D12Device *device) {

	ComPtr<ID3D12InfoQueue> infoQueue;
	if (FAILED(device->QueryInterface(IID_PPV_ARGS(&infoQueue)))) {

		return {};

	}
	const UINT64 messageCount = infoQueue->GetNumStoredMessages();
	SIZE_T messageLength = 0;
	if (messageCount == 0 || FAILED(infoQueue->GetMessage(messageCount - 1, nullptr, &messageLength))) {

		return {};

	}
	std::vector<std::uint8_t> messageData(messageLength);
	D3D12_MESSAGE *message = reinterpret_cast<D3D12_MESSAGE *>(messageData.data());
	if (FAILED(infoQueue->GetMessage(messageCount - 1, message, &messageLength))) {

		return {};

	}
	return message->pDescription;

}
#endif

} // namespace

/// <summary>
/// Materialの影用Custom Pixel ShaderからPSOを作り、Path・Skinning・Instancingごとに再利用する。
/// </summary>
/// <param name="material">影用Shaderを指定したMaterial</param>
/// <param name="skinning">Skinningする場合はtrue</param>
/// <param name="instancing">Instancingする場合はtrue</param>
/// <returns>Cacheが所有するPSO</returns>
ID3D12PipelineState *D3D12Renderer::ResolveCustomShadowPipelineState(const Material &material, bool skinning, bool instancing) {

	const std::string cacheKey = CoreUtilities::PathToUtf8(material.customShadowShaderPath) + "|" +
	                             (skinning ? "S" : "N") + "|" + (instancing ? "I" : "N");
	const auto cached = m_customShadowPipelineStates.find(cacheKey);
	if (cached != m_customShadowPipelineStates.end()) {

		return cached->second.Get();

	}
	const std::vector<std::uint8_t> pixelShader = FileLoader::LoadBinaryFile(material.customShadowShaderPath);
	ComPtr<ID3D12PipelineState> pipelineState =
	    m_pipelineStateManager.CreateCustomShadowPipelineState(pixelShader.data(), pixelShader.size(), skinning, instancing);
	ID3D12PipelineState *result = pipelineState.Get();
	m_customShadowPipelineStates.emplace(cacheKey, std::move(pipelineState));
	return result;

}

/// <summary>
/// Materialと頂点の種類（Skinning・Instancing）と合成方法から、使うPipeline Stateを選ぶ。
/// </summary>
/// <param name="material">Pipeline Stateを選ぶMaterial</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <returns>使うPipeline State</returns>
ID3D12PipelineState *D3D12Renderer::ResolveModelPipelineState(const Material &material, bool useSkinning, bool useInstancing,
                                               BlendMode blendMode) {

	// 頂点シェーダーを差し替えたMaterialは、描く頂点の種類の物も指定している必要がある（描く側は合わない種類を飛ばす）。
	const size_t vertexKind = (useSkinning ? 1u : 0u) + (useInstancing ? 2u : 0u);
	const std::filesystem::path &vertexShaderPath = material.vertexShaderPaths[vertexKind];
	if (vertexShaderPath.empty() &&
	    std::any_of(material.vertexShaderPaths.begin(), material.vertexShaderPaths.end(),
	                [](const std::filesystem::path &path) { return !path.empty(); })) {

		throw std::invalid_argument("このMaterialは、描くModelの頂点の種類（骨・Instancingの有無）に合う頂点シェーダーを指定していません。");

	}
	// 場面へ標準の頂点シェーダーとステンシル無しで描く時は、作っておいた物か控えを使う。
	if (!(m_boundTarget.layout == SceneTargetLayout()) || material.stencil.enabled || !vertexShaderPath.empty()) {

		return ResolveModelVariantPipelineState(material, useSkinning, useInstancing, blendMode, vertexShaderPath);

	}
	if (material.customShaderPath.empty()) {

		if (useSkinning && useInstancing) {

			return m_pipelineStateManager.GetSkinnedInstancedPipelineState(m_renderMode, blendMode);

		}
		if (useSkinning) {

			return m_pipelineStateManager.GetSkinnedPipelineState(m_renderMode, blendMode);

		}
		if (useInstancing) {

			return m_pipelineStateManager.GetInstancedPipelineState(m_renderMode, blendMode);

		}
		return m_pipelineStateManager.GetPipelineState(m_renderMode, blendMode);

	}

	// 描画のたびに文字列のキーを作らないよう、Materialごとの控えを先に見る。ShaderのPathか深度テストが変わったら控え直す。
	CustomPipelineCache &cache = material.customPipelines;
	if (cache.shaderPath != material.customShaderPath || cache.depthTest != material.depthTest) {

		cache = {material.customShaderPath, material.depthTest, {}};

	}
	ID3D12PipelineState *&slot = cache.pipelines[(useSkinning ? 6 : 0) + (useInstancing ? 3 : 0) + static_cast<size_t>(blendMode)];
	if (slot != nullptr) {

		return slot;

	}
	const std::string cacheKey = CoreUtilities::PathToUtf8(material.customShaderPath) + "|" +
	                             (useSkinning ? "S" : "N") + "|" + (useInstancing ? "I" : "N") + "|" +
	                             std::to_string(static_cast<int>(blendMode)) + "|" + (material.depthTest ? "D" : "A");
	const auto cached = m_customModelPipelineStates.find(cacheKey);
	if (cached != m_customModelPipelineStates.end()) {

		slot = cached->second.Get();
		return slot;

	}

	const std::vector<std::uint8_t> pixelShader = FileLoader::LoadBinaryFile(material.customShaderPath);
	ComPtr<ID3D12PipelineState> pipelineState = m_pipelineStateManager.CreateCustomModelPipelineState(
	    pixelShader.data(), pixelShader.size(), useSkinning, useInstancing, blendMode, material.depthTest);
	slot = pipelineState.Get();
	m_customModelPipelineStates.emplace(cacheKey, std::move(pipelineState));
	return slot;

}

/// <summary>
/// FullscreenのPSOを初回だけ作り、以降はCacheから返す。
/// </summary>
/// <param name="material">対象Material</param>
/// <param name="decal">MaterialのAlpha / 加算合成で投影するか</param>
/// <param name="hdrTarget">投影のHDR / LDR出力形式</param>
/// <returns>Cacheが所有するPSO</returns>
ComPtr<ID3D12PipelineState> D3D12Renderer::ResolveFullscreenPipelineState(const RuntimeMaterialResource &material,
                                                           bool decal, bool hdrTarget) {

	if (!material.customShader) {

		if (CoreUtilities::ToLowerAscii(material.builtinShader) != "fullscreen") {

			throw std::invalid_argument("全画面効果の準備にはFullscreenまたは独自のPixelShaderが必要です。");

		}
		ComPtr<ID3D12PipelineState> pipeline;
		pipeline = m_pipelineStateManager.GetFullscreenPipelineState();
		return pipeline;

	}
	const std::string key = CoreUtilities::PathToUtf8(material.customShaderPath) +
	                        (decal ? ":decal:" + std::to_string(static_cast<int>(material.material.blendMode)) +
	                                     (hdrTarget ? ":hdr" : ":ldr")
	                               : ":opaque");
	const auto cached = m_customFullscreenPipelineStates.find(key);
	if (cached != m_customFullscreenPipelineStates.end()) {

		return cached->second;

	}
	ComPtr<ID3D12PipelineState> pipeline = m_pipelineStateManager.CreateCustomFullscreenPipelineState(
	    material.customPixelShader.data(), material.customPixelShader.size(), decal && hdrTarget,
	    decal ? material.material.blendMode : BlendMode::Opaque);
	m_customFullscreenPipelineStates.emplace(key, pipeline);
	return pipeline;

}

/// <summary>
/// モデル単体の深度を読む画面処理のPSOを初回だけ作り、以降はCacheから返す。
/// </summary>
/// <param name="material">画面処理のMaterial</param>
/// <param name="target">描画先の形</param>
/// <returns>Cacheが所有するPSO</returns>
ID3D12PipelineState *D3D12Renderer::ResolveModelScreenPipelineState(const RuntimeMaterialResource &material,
                                                                    const RenderTargetLayout &target) {

	if (!material.customShader) {

		throw std::invalid_argument("画面処理のパスには、独自のPixelShaderを使うマテリアルが必要です。");

	}
	ComPtr<ID3D12PipelineState> &pipeline =
	    m_modelScreenPipelineStates[CoreUtilities::PathToUtf8(material.customShaderPath) + ":" + target.Key() + ":" +
	                                std::to_string(static_cast<int>(material.material.blendMode))];
	if (pipeline == nullptr) {

		pipeline = m_pipelineStateManager.CreateModelScreenPipelineState(
		    material.customPixelShader.data(), material.customPixelShader.size(), material.material.blendMode, target);

	}
	return pipeline.Get();

}

/// <summary>
/// 描画先の形・ステンシル・頂点シェーダーを変えたModelのPSOを、鍵ごとに初回だけ作る。
/// </summary>
/// <param name="material">描くMaterial</param>
/// <param name="useSkinning">Skinningする場合はtrue</param>
/// <param name="useInstancing">Instancingする場合はtrue</param>
/// <param name="blendMode">合成方法</param>
/// <param name="vertexShaderPath">差し替える頂点シェーダー。空なら標準</param>
/// <returns>Cacheが所有するPSO</returns>
ID3D12PipelineState *D3D12Renderer::ResolveModelVariantPipelineState(const Material &material, bool useSkinning,
                                                                     bool useInstancing, BlendMode blendMode,
                                                                     const std::filesystem::path &vertexShaderPath) {

	const bool customPixel = !material.customShaderPath.empty();
	const std::string key = "model|" +
	                        (customPixel ? CoreUtilities::PathToUtf8(material.customShaderPath)
	                                     : std::string("builtin") + std::to_string(static_cast<int>(m_renderMode))) +
	                        "|" + (useSkinning ? "S" : "N") + (useInstancing ? "I" : "N") + "|" +
	                        std::to_string(static_cast<int>(blendMode)) + (material.depthTest ? "D" : "A") + "|" +
	                        m_boundTarget.layout.Key() + "|" + material.stencil.Key() + "|" +
	                        CoreUtilities::PathToUtf8(vertexShaderPath);
	ComPtr<ID3D12PipelineState> &pipeline = m_variantPipelineStates[key];
	if (pipeline != nullptr) {

		return pipeline.Get();

	}
	PipelineVariant variant{m_boundTarget.layout, material.stencil};
	if (!vertexShaderPath.empty()) {

		const std::vector<std::uint8_t> &vertexShader = LoadShaderBytecode(vertexShaderPath);
		variant.vertexShaderData = vertexShader.data();
		variant.vertexShaderSize = vertexShader.size();

	}
	const std::vector<std::uint8_t> *pixelShader = customPixel ? &LoadShaderBytecode(material.customShaderPath) : nullptr;
	pipeline = m_pipelineStateManager.CreateModelVariantPipelineState(
	    m_renderMode, useSkinning, useInstancing, blendMode, pixelShader != nullptr ? pixelShader->data() : nullptr,
	    pixelShader != nullptr ? pixelShader->size() : 0, material.depthTest, variant);
	return pipeline.Get();

}

/// <summary>
/// Pack内のShaderのバイト列を読み、Pathごとに使い回す。
/// </summary>
/// <param name="path">ShaderのPath</param>
/// <returns>バイト列</returns>
const std::vector<std::uint8_t> &D3D12Renderer::LoadShaderBytecode(const std::filesystem::path &path) {

	const std::string key = CoreUtilities::PathToUtf8(path);
	auto found = m_shaderBytecode.find(key);
	if (found == m_shaderBytecode.end()) {

		found = m_shaderBytecode.emplace(key, FileLoader::LoadBinaryFile(path)).first;

	}
	return found->second;

}

/// <summary>
/// 体の深度だけを書くPSOを初回だけ作り、以降はCacheから返す。
/// </summary>
/// <param name="useSkinning">Skinningする場合はtrue</param>
/// <returns>Cacheが所有するPSO</returns>
ID3D12PipelineState *D3D12Renderer::ResolveIsolatedDepthPipelineState(bool useSkinning) {

	ComPtr<ID3D12PipelineState> &pipeline = m_isolatedDepthPipelineStates[useSkinning ? 1 : 0];
	if (pipeline == nullptr) {

		pipeline = m_pipelineStateManager.CreateIsolatedDepthPipelineState(useSkinning);

	}
	return pipeline.Get();

}

/// <summary>
/// Modelを描く準備として、Shaderを読み、Root Signatureと全Pipeline Stateを作り、描画範囲を画面全体にする。
/// </summary>
void D3D12Renderer::CreateMeshPipeline() {

	LoadBuiltinShaders();
	CreateModelRootSignature();

	// Pipeline Stateの管理側が入力の並びを複製するので、Initializeの間だけ生かせばよい。
	const std::vector<D3D12_INPUT_ELEMENT_DESC> inputElements = CreateModelInputElements(false, false);
	const std::vector<D3D12_INPUT_ELEMENT_DESC> instancedInputElements = CreateModelInputElements(false, true);
	const std::vector<D3D12_INPUT_ELEMENT_DESC> skinnedInputElements = CreateModelInputElements(true, false);
	const std::vector<D3D12_INPUT_ELEMENT_DESC> skinnedInstancedInputElements = CreateModelInputElements(true, true);
	const std::vector<D3D12_INPUT_ELEMENT_DESC> particleInputElements = CreateParticleInputElements();
	PipelineStateManager::BuildSettings pipelineSettings = CreatePipelineBuildSettings();
	pipelineSettings.inputElements = inputElements.data();
	pipelineSettings.inputElementCount = static_cast<UINT>(inputElements.size());
	pipelineSettings.instancedInputElements = instancedInputElements.data();
	pipelineSettings.instancedInputElementCount = static_cast<UINT>(instancedInputElements.size());
	pipelineSettings.skinnedInputElements = skinnedInputElements.data();
	pipelineSettings.skinnedInputElementCount = static_cast<UINT>(skinnedInputElements.size());
	pipelineSettings.skinnedInstancedInputElements = skinnedInstancedInputElements.data();
	pipelineSettings.skinnedInstancedInputElementCount = static_cast<UINT>(skinnedInstancedInputElements.size());
	pipelineSettings.particleInputElements = particleInputElements.data();
	pipelineSettings.particleInputElementCount = static_cast<UINT>(particleInputElements.size());
	m_pipelineStateManager.Initialize(m_graphics.Device(), pipelineSettings);
	ResetViewportToClient();

}

/// <summary>
/// ビルド時に作ったBuiltin ShaderのCSOをPackから読む。
/// </summary>
void D3D12Renderer::LoadBuiltinShaders() {

	m_vertexShader = FileLoader::LoadBinaryFile(L"Shaders/VertexShader.cso");
	m_instancedVertexShader = FileLoader::LoadBinaryFile(L"Shaders/InstancedVertexShader.cso");
	m_skinnedVertexShader = FileLoader::LoadBinaryFile(L"Shaders/SkinnedVertexShader.cso");
	m_skinnedInstancedVertexShader = FileLoader::LoadBinaryFile(L"Shaders/SkinnedInstancedVertexShader.cso");
	m_shadowVertexShader = FileLoader::LoadBinaryFile(L"Shaders/ShadowVertexShader.cso");
	m_shadowPixelShader = FileLoader::LoadBinaryFile(L"Shaders/ShadowPixelShader.cso");
	m_instancedShadowVertexShader = FileLoader::LoadBinaryFile(L"Shaders/InstancedShadowVertexShader.cso");
	m_skinnedShadowVertexShader = FileLoader::LoadBinaryFile(L"Shaders/SkinnedShadowVertexShader.cso");
	m_skinnedInstancedShadowVertexShader =
	    FileLoader::LoadBinaryFile(L"Shaders/SkinnedInstancedShadowVertexShader.cso");
	m_fullscreenVertexShader = FileLoader::LoadBinaryFile(L"Shaders/FullscreenVertexShader.cso");
	m_phongPixelShader = FileLoader::LoadBinaryFile(L"Shaders/PhongPixelShader.cso");
	m_normalPixelShader = FileLoader::LoadBinaryFile(L"Shaders/NormalPixelShader.cso");
	m_fullscreenPixelShader = FileLoader::LoadBinaryFile(L"Shaders/FullscreenPixelShader.cso");
	m_particleVertexShader = FileLoader::LoadBinaryFile(L"Shaders/ParticleVertexShader.cso");
	m_particlePixelShader = FileLoader::LoadBinaryFile(L"Shaders/ParticlePixelShader.cso");
	m_bloomExtractPixelShader = FileLoader::LoadBinaryFile(L"Shaders/BloomExtractPixelShader.cso");
	m_bloomBlurPixelShader = FileLoader::LoadBinaryFile(L"Shaders/BloomBlurPixelShader.cso");
	m_bloomCompositePixelShader = FileLoader::LoadBinaryFile(L"Shaders/BloomCompositePixelShader.cso");

}

/// <summary>
/// Modelの描画に使うRoot Signatureを作る。シリアライズに失敗した場合はDirectXの説明文を例外にする。
/// </summary>
void D3D12Renderer::CreateModelRootSignature() {

	const std::array<D3D12_DESCRIPTOR_RANGE, ModelTextureRangeCount> textureRanges = CreateModelTextureRanges();
	const std::array<D3D12_ROOT_PARAMETER, ModelRootParameterCount> rootParameters = CreateModelRootParameters(textureRanges);
	const std::array<D3D12_STATIC_SAMPLER_DESC, 4> samplerDescs = CreateModelSamplers();
	D3D12_ROOT_SIGNATURE_DESC rootSignatureDesc{};
	rootSignatureDesc.NumParameters = static_cast<UINT>(rootParameters.size());
	rootSignatureDesc.pParameters = rootParameters.data();
	rootSignatureDesc.NumStaticSamplers = static_cast<UINT>(samplerDescs.size());
	rootSignatureDesc.pStaticSamplers = samplerDescs.data();
	rootSignatureDesc.Flags = D3D12_ROOT_SIGNATURE_FLAG_ALLOW_INPUT_ASSEMBLER_INPUT_LAYOUT;

	// Root SignatureはDescから直接作れないので、バイナリ形式へシリアライズしてから作る。
	ComPtr<ID3DBlob> rootSignatureBlob;
	ComPtr<ID3DBlob> errorBlob;
	const HRESULT serializeResult = D3D12SerializeRootSignature(&rootSignatureDesc, D3D_ROOT_SIGNATURE_VERSION_1,
	                                                            &rootSignatureBlob, &errorBlob);
	if (FAILED(serializeResult)) {

		if (errorBlob != nullptr) {

			throw std::runtime_error(static_cast<const char *>(errorBlob->GetBufferPointer()));

		}
		CoreUtilities::CheckHResult(serializeResult, "D3D12SerializeRootSignature");

	}

	const HRESULT createResult = m_graphics.Device()->CreateRootSignature(0, rootSignatureBlob->GetBufferPointer(),
	                                                           rootSignatureBlob->GetBufferSize(),
	                                                           IID_PPV_ARGS(&m_rootSignature));
	if (FAILED(createResult)) {

		std::stringstream errorStream;
		errorStream << "CreateRootSignatureに失敗しました。HRESULT: 0x" << std::hex << std::uppercase
		            << static_cast<unsigned long>(createResult);
#ifdef _DEBUG
		const std::string debugMessage = GetLastInfoQueueMessage(m_graphics.Device());
		if (!debugMessage.empty()) {

			errorStream << "\n" << debugMessage;

		}
#endif
		throw std::runtime_error(errorStream.str());

	}

}

/// <summary>
/// Pipeline Stateの管理へ渡す、Root Signature・Shader・Formatの設定を作る。頂点の入力は呼出し側で設定する。
/// </summary>
/// <returns>頂点の入力以外を設定した値</returns>
PipelineStateManager::BuildSettings D3D12Renderer::CreatePipelineBuildSettings() const {

	PipelineStateManager::BuildSettings settings{};
	settings.rootSignature = m_rootSignature.Get();
	settings.vertexShaderData = m_vertexShader.data();
	settings.vertexShaderSize = m_vertexShader.size();
	settings.instancedVertexShaderData = m_instancedVertexShader.data();
	settings.instancedVertexShaderSize = m_instancedVertexShader.size();
	settings.skinnedVertexShaderData = m_skinnedVertexShader.data();
	settings.skinnedVertexShaderSize = m_skinnedVertexShader.size();
	settings.skinnedInstancedVertexShaderData = m_skinnedInstancedVertexShader.data();
	settings.skinnedInstancedVertexShaderSize = m_skinnedInstancedVertexShader.size();
	settings.fullscreenVertexShaderData = m_fullscreenVertexShader.data();
	settings.fullscreenVertexShaderSize = m_fullscreenVertexShader.size();
	settings.shadowVertexShaderData = m_shadowVertexShader.data();
	settings.shadowPixelShaderData = m_shadowPixelShader.data();
	settings.shadowPixelShaderSize = m_shadowPixelShader.size();
	settings.shadowVertexShaderSize = m_shadowVertexShader.size();
	settings.instancedShadowVertexShaderData = m_instancedShadowVertexShader.data();
	settings.instancedShadowVertexShaderSize = m_instancedShadowVertexShader.size();
	settings.skinnedShadowVertexShaderData = m_skinnedShadowVertexShader.data();
	settings.skinnedShadowVertexShaderSize = m_skinnedShadowVertexShader.size();
	settings.skinnedInstancedShadowVertexShaderData = m_skinnedInstancedShadowVertexShader.data();
	settings.skinnedInstancedShadowVertexShaderSize = m_skinnedInstancedShadowVertexShader.size();
	settings.pixelShaderData = m_phongPixelShader.data();
	settings.pixelShaderSize = m_phongPixelShader.size();
	settings.normalPixelShaderData = m_normalPixelShader.data();
	settings.normalPixelShaderSize = m_normalPixelShader.size();
	settings.fullscreenPixelShaderData = m_fullscreenPixelShader.data();
	settings.fullscreenPixelShaderSize = m_fullscreenPixelShader.size();
	settings.particleVertexShaderData = m_particleVertexShader.data();
	settings.particleVertexShaderSize = m_particleVertexShader.size();
	settings.particlePixelShaderData = m_particlePixelShader.data();
	settings.particlePixelShaderSize = m_particlePixelShader.size();
	settings.bloomExtractPixelShaderData = m_bloomExtractPixelShader.data();
	settings.bloomExtractPixelShaderSize = m_bloomExtractPixelShader.size();
	settings.bloomBlurPixelShaderData = m_bloomBlurPixelShader.data();
	settings.bloomBlurPixelShaderSize = m_bloomBlurPixelShader.size();
	settings.bloomCompositePixelShaderData = m_bloomCompositePixelShader.data();
	settings.bloomCompositePixelShaderSize = m_bloomCompositePixelShader.size();
	settings.colorBufferFormat = ColorBufferFormat;
	settings.sceneColorFormat = SceneColorFormat;
	settings.depthBufferFormat = DepthBufferFormat;
	return settings;

}
