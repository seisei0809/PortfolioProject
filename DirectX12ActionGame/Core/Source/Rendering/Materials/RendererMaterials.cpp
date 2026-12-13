#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

/// <summary>
/// 実行時Materialを作り、実行時IDを返す。
/// </summary>
/// <returns>作ったMaterialのID</returns>
std::uint64_t D3D12Renderer::CreateMaterial() {

	RuntimeMaterialResource material;
	material.id = m_nextRuntimeResourceId++;
	m_runtimeMaterials.push_back(std::move(material));
	return m_runtimeMaterials.back().id;

}

/// <summary>
/// Materialを破棄する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void D3D12Renderer::DestroyMaterial(std::uint64_t materialId) {

	const auto iterator = FindRuntimeEntry(m_runtimeMaterials, materialId, "マテリアル");
	bool modelReferenceRemoved = false;
	for (RuntimeModelDefinition &definition : m_runtimeModelDefinitions) {

		for (ModelPassState &pass : definition.visual.passes) {

			if (pass.allSlotsMaterialId == materialId) {

				pass.allSlotsMaterialId = 0;
				modelReferenceRemoved = true;

			}

		}
		for (std::uint64_t &materialOverride : definition.materialOverrides) {

			if (materialOverride == materialId) {

				materialOverride = 0;
				modelReferenceRemoved = true;

			}

		}

	}
	m_runtimeMaterials.erase(iterator);
	m_decals.RemoveMaterial(materialId);
	if (modelReferenceRemoved) {

		m_modelResourcesDirty = true;

	}

}

/// <summary>
/// Materialで使う組み込みのShaderを選ぶ。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderName">組み込みShaderの名前</param>
void D3D12Renderer::SetMaterialBuiltinShader(std::uint64_t materialId, std::string_view shaderName) {

	if (shaderName.empty()) {

		throw std::invalid_argument("組み込みシェーダー名は空にできません。");

	}
	const std::string normalizedShaderName = CoreUtilities::ToLowerAscii(std::string(shaderName));
	if (normalizedShaderName != "phong" && normalizedShaderName != "fullscreen" &&
	    normalizedShaderName != "decal") {

		throw std::invalid_argument(
		    "組み込みのマテリアル用シェーダーにはPhong、Fullscreen、Decalを指定してください。Spriteは専用APIを使います。");

	}
	RuntimeMaterialResource &material = FindRuntimeMaterial(materialId);
	material.builtinShader = normalizedShaderName == "phong"   ? "Phong"
	                         : normalizedShaderName == "decal" ? "Decal"
	                                                           : "Fullscreen";
	material.customShader = false;
	material.customShaderPath.clear();
	material.material.customShaderPath.clear();
	material.customPixelShader.clear();
	// Model PSO CacheはShader PathをKeyにしており、旧PSOを保持しても描画選択へ影響しない。
	// GPU使用中PSOの早期Releaseを避けるため、Runtime Shader切替ではCacheを破棄しない。

}

/// <summary>
/// Materialの影を描く時のCustom Pixel Shaderを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderAssetPath">影用shaderAssetのLogical Path</param>
void D3D12Renderer::SetMaterialCustomShadowShader(std::uint64_t materialId, std::string_view shaderAssetPath) {

	if (shaderAssetPath.empty()) {

		throw std::invalid_argument("影用の独自シェーダーのアセットパスは空にできません。");

	}
	// 存在とバイトコードを先に確かめ、影用PSOは用途ごとに描画時またはPrepareで作ってCacheする。
	RuntimeMaterialResource &material = FindRuntimeMaterial(materialId);
	const std::filesystem::path path = CoreUtilities::PathFromUtf8(shaderAssetPath);
	if (FileLoader::LoadBinaryFile(path).empty()) {

		throw std::invalid_argument("影用の独自シェーダーが空です: " + std::string(shaderAssetPath));

	}
	material.material.customShadowShaderPath = path;

}

/// <summary>
/// MaterialでCustom ShaderのCSOを使う。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderAssetPath">差し替えるPixel ShaderのCSOのPack内のPath</param>
void D3D12Renderer::SetMaterialCustomShader(std::uint64_t materialId, std::string_view shaderAssetPath) {

	if (shaderAssetPath.empty()) {

		throw std::invalid_argument("独自シェーダーのアセットパスは空にできません。");

	}
	RuntimeMaterialResource &material = FindRuntimeMaterial(materialId);
	material.customShader = true;
	material.customShaderPath = CoreUtilities::PathFromUtf8(shaderAssetPath);
	material.material.customShaderPath = material.customShaderPath;
	material.customPixelShader = FileLoader::LoadBinaryFile(material.customShaderPath);
	// Custom Model PSOはPath + Skinning + Instancing + BlendMode単位でCacheする。
	// Cacheを維持し、GPU実行中のPSOをFence待機なしで早期解放しない。

}

/// <summary>
/// Materialの名前付きの数値を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="parameterName">Material Parameter名</param>
/// <param name="value">設定する値</param>
void D3D12Renderer::SetMaterialFloat(std::uint64_t materialId, std::string_view parameterName, float value) {

	if (!std::isfinite(value)) {

		throw std::invalid_argument("マテリアルのfloatパラメーターには有限値を指定してください。");

	}
	RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	const std::string name = CoreUtilities::ToLowerAscii(std::string(parameterName));
	if (name == "shininess") {

		resource.material.constants.options[0] = value;

	} else if (name == "shadowthreshold") {

		resource.material.constants.options[1] = value;

	} else if (name == "shadowsmoothness") {

		resource.material.constants.options[2] = value;

	} else if (name == "specularstrength") {

		resource.material.constants.options[3] = value;

	} else if (name == "normalstrength") {

		resource.material.constants.normalStrength = value;

	} else if (name == "alphacutoff") {

		if (value < 0 || value > 1) {

			throw std::invalid_argument("AlphaCutoffは0から1の範囲で指定してください。");

		}
		resource.material.constants.alphaCutoff = value;

	} else if (name == "strength") {

		resource.material.constants.customParameters[0] = value;

	} else if (name.starts_with("customfloat")) {

		const std::string indexText = name.substr(std::string("customfloat").size());
		// 0から15までの10進数だけを受け付け、先頭の0付き表記は別名として扱わない。
		constexpr int CustomFloatCount = static_cast<int>(std::size(MaterialConstants{}.customParameters));
		int index = -1;
		if (!indexText.empty() && indexText.size() <= 2 &&
		    std::all_of(indexText.begin(), indexText.end(), [](char c) { return c >= '0' && c <= '9'; }) &&
		    (indexText.size() == 1 || indexText[0] != '0')) {

			index = std::stoi(indexText);

		}
		if (index < 0 || index >= CustomFloatCount) {

			throw std::invalid_argument("独自マテリアルのfloatパラメーターにはCustomFloat0からCustomFloat15を指定してください。");

		}
		resource.material.constants.customParameters[index] = value;

	} else {

		throw std::invalid_argument("未定義のマテリアルのfloatパラメーターです: " + std::string(parameterName));

	}

}

/// <summary>
/// Material Vector4を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="parameterName">Material Parameter名</param>
/// <param name="value">設定する4成分の値</param>
void D3D12Renderer::SetMaterialVector4(std::uint64_t materialId, std::string_view parameterName,
                        const std::array<float, 4> &value) {

	for (float component : value) {

		if (!std::isfinite(component)) {

			throw std::invalid_argument("マテリアルのベクトルパラメーターには有限値を指定してください。");

		}

	}
	RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	float *destination = nullptr;
	const std::string name = CoreUtilities::ToLowerAscii(std::string(parameterName));
	if (name == "diffusecolor") {

		destination = resource.material.constants.diffuseColor;

	} else if (name == "ambientcolor") {

		destination = resource.material.constants.ambientColor;

	} else if (name == "specularcolor") {

		destination = resource.material.constants.specularColor;

	} else if (name == "emissivecolor") {

		destination = resource.material.constants.emissiveColor;

	} else if (name == "shadecolor") {

		destination = resource.material.constants.shadeColor;

	} else if (name == "tint") {

		destination = resource.material.constants.customParameters + 4;

	} else if (name == "customvector0") {

		destination = resource.material.constants.customParameters;

	} else if (name == "customvector1") {

		destination = resource.material.constants.customParameters + 4;

	} else if (name == "customvector2") {

		destination = resource.material.constants.customParameters + 8;

	} else if (name == "customvector3") {

		destination = resource.material.constants.customParameters + 12;

	} else {

		throw std::invalid_argument("未定義のマテリアルのベクトルパラメーターです: " + std::string(parameterName));

	}
	std::copy(value.begin(), value.end(), destination);

}

/// <summary>
/// Materialの名前付きのTextureを差し替える。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="textureName">MaterialのTexture枠の名前</param>
/// <param name="texturePath">Texture AssetのPath</param>
void D3D12Renderer::SetMaterialTexture(std::uint64_t materialId, std::string_view textureName,
                        const std::filesystem::path &texturePath) {

	RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	const std::string name = CoreUtilities::ToLowerAscii(std::string(textureName));
	if (name == "base") {

		resource.material.baseTexturePath = texturePath;

	} else if (name == "shadow") {

		resource.material.shadowTexturePath = texturePath;

	} else if (name == "specular") {

		resource.material.specularTexturePath = texturePath;

	} else if (name == "emission") {

		resource.material.emissionTexturePath = texturePath;

	} else if (name == "normal") {

		resource.material.normalTexturePath = texturePath;

	} else {

		MaterialCustomTexture &slot = FindOrAddCustomTexture(resource.material, name);
		slot.path = texturePath;
		slot.renderTextureId = 0;

	}
	m_modelResourcesDirty = true;

}

/// <summary>
/// 任意名のTexture枠を名前で探し、無ければ末尾へ足す。枠の番号は登録順。
/// </summary>
/// <param name="material">枠を持つMaterial</param>
/// <param name="name">小文字にした枠の名前</param>
/// <returns>見つけたか足した枠</returns>
MaterialCustomTexture &D3D12Renderer::FindOrAddCustomTexture(Material &material, const std::string &name) {

	for (MaterialCustomTexture &slot : material.customTextures) {

		if (slot.name == name) {

			return slot;

		}

	}
	if (material.customTextures.size() >= MaterialCustomTextureCount) {

		throw std::invalid_argument("マテリアルの任意名のテクスチャは" + std::to_string(MaterialCustomTextureCount) +
		                            "個までです: " + name);

	}
	MaterialCustomTexture &slot = material.customTextures.emplace_back();
	slot.name = name;
	return slot;

}

/// <summary>
/// MaterialのTexture枠へ、ゲーム側の描画先を割り当てる。描画先は描く時に引くので、Modelの作り直しは要らない。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="textureName">枠の名前</param>
/// <param name="renderTextureId">読む描画先の実行時ID</param>
void D3D12Renderer::SetMaterialRenderTexture(std::uint64_t materialId, std::string_view textureName,
                                             std::uint64_t renderTextureId) {

	if (FindRenderTexture(renderTextureId) == nullptr) {

		throw std::invalid_argument("マテリアルへ割り当てる描画先が見つかりません。");

	}
	RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	MaterialCustomTexture &slot =
	    FindOrAddCustomTexture(resource.material, CoreUtilities::ToLowerAscii(std::string(textureName)));
	slot.path.clear();
	slot.renderTextureId = renderTextureId;
	slot.textureIndex = InvalidTextureIndex;

}

/// <summary>
/// Runtime Materialを探す。無ければnullptrを返す（パスの並びに残ったMaterialが先に破棄された時に使う）。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <returns>見つかったMaterial、またはnullptr</returns>
const RuntimeMaterialResource *D3D12Renderer::TryFindRuntimeMaterial(std::uint64_t materialId) const {

	const auto iterator = std::find_if(m_runtimeMaterials.begin(), m_runtimeMaterials.end(),
	                                   [materialId](const RuntimeMaterialResource &resource) { return resource.id == materialId; });
	return iterator == m_runtimeMaterials.end() ? nullptr : &*iterator;

}

/// <summary>
/// Materialを使う面を描くかを切り替える。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="visible">描画対象にする場合はtrue</param>
void D3D12Renderer::SetMaterialVisible(std::uint64_t materialId, bool visible) {

	RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	resource.material.visible = visible;
	if (!m_modelResourcesDirty) {

		CreateDrawItemLists();

	}

}

/// <summary>
/// 元Slotの質感をどこまで引き継ぐかを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="inheritance">引き継ぐ範囲</param>
void D3D12Renderer::SetMaterialSurfaceInheritance(std::uint64_t materialId, CoreSurfaceInheritance inheritance) {

	Material &material = FindRuntimeMaterial(materialId).material;
	material.inheritSurface = inheritance != CoreSurfaceInheritance_None;
	material.inheritLighting = inheritance == CoreSurfaceInheritance_Lighting;

}

/// <summary>
/// 深度テストをするかを設定する。独自PixelShaderのMaterialだけに効く。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="enabled">深度テストをするならtrue</param>
void D3D12Renderer::SetMaterialDepthTest(std::uint64_t materialId, bool enabled) {

	FindRuntimeMaterial(materialId).material.depthTest = enabled;

}

/// <summary>
/// Materialが読むレイヤーの深度を設定する。読むMaterialで描くModelがあるFrameはその段の深度を写す。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="stages">読む段の番号のビットの組（段0がt7）</param>
void D3D12Renderer::SetMaterialLayerDepthReads(std::uint64_t materialId, std::uint32_t stages) {

	FindRuntimeMaterial(materialId).material.layerDepthReads = stages;

}

/// <summary>
/// 元の合成方法とSlot名で演出の描画対象を制限する。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="opaqueOnly">元SlotがOpaqueの時だけ表示するか</param>
/// <param name="excludedSlots">除外する元Slot名</param>
void D3D12Renderer::SetMaterialSurfaceSelection(std::uint64_t materialId, bool opaqueOnly,
                                 const std::vector<std::string> &excludedSlots) {

	Material &material = FindRuntimeMaterial(materialId).material;
	material.opaqueSurfaceOnly = opaqueOnly;
	material.excludedSourceSlots.clear();
	for (const std::string &slot : excludedSlots) {

		material.excludedSourceSlots.insert(CoreUtilities::ToLowerAscii(slot));

	}
	if (!m_modelResourcesDirty) {

		CreateDrawItemLists();

	}

}

/// <summary>
/// 再生前にModelまたはFullscreenのPSOをCacheへ用意する。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="useSkinning">Skinningを使用するか</param>
/// <param name="usage">Model・Fullscreen・Decalの準備用途</param>
void D3D12Renderer::PrepareMaterial(std::uint64_t materialId, bool useSkinning, CoreMaterialUsage usage) {

	const RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	if (usage == CoreMaterialUsage_Decal) {

		if (!resource.customShader && resource.builtinShader != "Decal") {

			throw std::invalid_argument("デカールの準備にはDecalまたは独自のデカール用PixelShaderが必要です。");

		}
		m_decals.Prepare(m_pipelineStateManager);
		m_decals.Pipeline(resource.material.blendMode);
		if (resource.customShader) {

			// 共有Materialは両層で使えるため、両出力形式をロード中に準備する。
			ResolveFullscreenPipelineState(resource, true, true);
			ResolveFullscreenPipelineState(resource, true, false);

		}
		return;

	}
	if (usage == CoreMaterialUsage_ModelScreen) {

		ResolveModelScreenPipelineState(resource, SceneTargetLayout());
		ResolveModelScreenPipelineState(resource, ScreenTargetLayout());
		ResolveIsolatedDepthPipelineState(true);
		ResolveIsolatedDepthPipelineState(false);
		return;

	}
	if (usage == CoreMaterialUsage_Fullscreen) {

		// 全画面のMaterialは、画面と同じ8bitの描画先と場面と同じHDRの描画先のどちらへ掛けても止まらないよう、両方を作る。
		RenderTargetLayout screen = ScreenTargetLayout();
		screen.depthFormat = DXGI_FORMAT_UNKNOWN;
		RenderTargetLayout scene = SceneTargetLayout();
		scene.depthFormat = DXGI_FORMAT_UNKNOWN;
		ResolveBlitPipelineState(resource, screen, resource.material.blendMode);
		ResolveBlitPipelineState(resource, scene, resource.material.blendMode);

	} else {

		ResolveModelPipelineState(resource.material, useSkinning, false, resource.material.blendMode);
		if (!resource.material.customShadowShaderPath.empty()) {

			ResolveCustomShadowPipelineState(resource.material, useSkinning, false);

		}

	}

}

/// <summary>
/// Materialの合成方法を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="blendMode">合成方法</param>
void D3D12Renderer::SetMaterialBlendMode(std::uint64_t materialId, CoreBlendMode blendMode) {

	RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	switch (blendMode) {

	case CoreBlendMode_Opaque:
		resource.material.blendMode = BlendMode::Opaque;
		break;
	case CoreBlendMode_Transparent:
		resource.material.blendMode = BlendMode::Transparent;
		break;
	case CoreBlendMode_Additive:
		resource.material.blendMode = BlendMode::Additive;
		break;
	default:
		throw std::invalid_argument("対応していないMaterialのBlendModeです。");

	}
	if (!m_modelResourcesDirty) {

		CreateDrawItemLists();

	}

}

/// <summary>
/// Materialのステンシルの比較と書き込みを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="stencil">ステンシルの設定</param>
void D3D12Renderer::SetMaterialStencil(std::uint64_t materialId, const StencilSettings &stencil) {

	FindRuntimeMaterial(materialId).material.stencil = stencil;

}

/// <summary>
/// Materialの頂点シェーダーを、頂点の種類ごとに差し替える。空のPathで標準へ戻す。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="kind">頂点の種類（CoreVertexKindの番号）</param>
/// <param name="shaderPath">Pack内の頂点シェーダーのPath</param>
void D3D12Renderer::SetMaterialVertexShader(std::uint64_t materialId, UINT kind, std::string_view shaderPath) {

	Material &material = FindRuntimeMaterial(materialId).material;
	if (kind >= material.vertexShaderPaths.size()) {

		throw std::invalid_argument("頂点の種類が範囲外です。");

	}
	const std::filesystem::path path = CoreUtilities::PathFromUtf8(shaderPath);
	// 読めない頂点シェーダーは、描く時ではなく設定した時に誤りにする。
	if (!path.empty()) {

		LoadShaderBytecode(path);

	}
	material.vertexShaderPaths[kind] = path;

}

/// <summary>
/// Runtime Materialを検索する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <returns>検索したRuntime Materialを返す。</returns>
RuntimeMaterialResource &D3D12Renderer::FindRuntimeMaterial(std::uint64_t materialId) {

	const auto iterator = FindRuntimeEntry(m_runtimeMaterials, materialId, "マテリアル");
	return *iterator;

}

/// <summary>
/// Runtime Materialを検索する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <returns>検索したRuntime Materialを返す。</returns>
const RuntimeMaterialResource &D3D12Renderer::FindRuntimeMaterial(std::uint64_t materialId) const {

	const auto iterator = FindRuntimeEntry(m_runtimeMaterials, materialId, "マテリアル");
	return *iterator;

}

/// <summary>
/// 描く個体がSlotのMaterialを上書きしていればそれを、無ければModelのMaterialを返す。
/// </summary>
/// <param name="source">描く個体（Slotごとの上書きMaterialを持つ）</param>
/// <param name="subMesh">Material解決対象SubMesh</param>
/// <returns>解決したMaterialを返す。</returns>
template <typename RenderSource>
const Material &D3D12Renderer::ResolveMaterial(const RenderSource &source, const SubMesh &subMesh) const {

	if (subMesh.materialIndex < source.materialStart ||
	    subMesh.materialIndex >= source.materialStart + source.materialCount) {

		throw std::runtime_error("サブメッシュのマテリアルスロットが範囲外です。");

	}
	const UINT localMaterialSlot = subMesh.materialIndex - source.materialStart;
	if (localMaterialSlot < source.materialOverrides.size()) {

		const std::uint64_t materialId = source.materialOverrides[localMaterialSlot];
		if (materialId != 0) {

			return FindRuntimeMaterial(materialId).material;

		}

	}
	return m_materials[subMesh.materialIndex];

}

// 分けたファイルの描画処理から使う型で、Materialの解決を実体化しておく。
template const Material &D3D12Renderer::ResolveMaterial<InstancedModelGroup>(const InstancedModelGroup &source,
                                                                              const SubMesh &subMesh) const;
template const Material &D3D12Renderer::ResolveMaterial<ModelInstance>(const ModelInstance &source,
                                                                        const SubMesh &subMesh) const;

/// <summary>
/// Instance固有の色・Alpha・合成を描画用のMaterialコピーへ適用する。
/// </summary>
/// <param name="model">描画対象Instance</param>
/// <param name="passIndex">描くパスの番号。0が本体</param>
/// <param name="subMesh">Material Slotを持つSubMesh</param>
/// <returns>共有Assetを変更しない描画用Material</returns>
DrawMaterial D3D12Renderer::ResolveMaterial(const ModelInstance &model, UINT passIndex, const SubMesh &subMesh) const {

	const ModelPassState &pass = model.visual.passes[passIndex];
	const Material &base = pass.allSlotsMaterialId != 0 ? FindRuntimeMaterial(pass.allSlotsMaterialId).material
	                                                    : ResolveMaterial<ModelInstance>(model, subMesh);
	DrawMaterial material(base);
	// 元のSlotを判定し、透明面や指定された発光・顔の部位へ演出を重ねない。
	const Material &surface =
	    pass.allSlotsMaterialId != 0 ? ResolveMaterial<ModelInstance>(model, subMesh) : m_materials[subMesh.materialIndex];
	if ((base.inheritSurface && !surface.visible) ||
	    (base.opaqueSurfaceOnly && surface.blendMode != BlendMode::Opaque) ||
	    base.excludedSourceSlots.contains(m_materials[subMesh.materialIndex].sourceSlotName) ||
	    pass.hiddenSourceSlots.contains(m_materials[subMesh.materialIndex].sourceSlotName)) {

		material.visible = false;

	}
	if (base.inheritSurface) {

		// 全Slotの演出は下位Slot指定を引き継ぎ、Slot単独の演出はImport値を引き継ぐ。
		const Material &source = pass.allSlotsMaterialId != 0 ? ResolveMaterial<ModelInstance>(model, subMesh)
		                                                      : m_materials[subMesh.materialIndex];
		material.baseTextureIndex = source.baseTextureIndex;
		for (UINT index = 0; index < 4; ++index) {

			material.constants.diffuseColor[index] *= source.constants.diffuseColor[index];

		}
		if (base.inheritLighting) {

			// 照明に使う残りのTextureと定数も元Slotから取り、演出の値はCustom Parameterだけで受け取る。
			// 目のハイライトなど透過・加算のSlotはその合成方法のまま非Opaqueの描画順で描く。
			material.blendMode = source.blendMode;
			material.shadowTextureIndex = source.shadowTextureIndex;
			material.specularTextureIndex = source.specularTextureIndex;
			material.emissionTextureIndex = source.emissionTextureIndex;
			material.normalTextureIndex = source.normalTextureIndex;
			std::copy_n(source.constants.ambientColor, 4, material.constants.ambientColor);
			std::copy_n(source.constants.specularColor, 4, material.constants.specularColor);
			std::copy_n(source.constants.emissiveColor, 4, material.constants.emissiveColor);
			std::copy_n(source.constants.shadeColor, 4, material.constants.shadeColor);
			std::copy_n(source.constants.options, 4, material.constants.options);
			material.constants.normalStrength = source.constants.normalStrength;
			material.constants.alphaCutoff = std::max(material.constants.alphaCutoff, source.constants.alphaCutoff);

		}

	}
	if (pass.tintEnabled) {

		const auto &tint = pass.tint;
		const float components[] = {tint.x, tint.y, tint.z};
		for (UINT index = 0; index < 3; ++index) {

			material.constants.diffuseColor[index] *= components[index];
			material.constants.shadeColor[index] *= components[index];
			material.constants.emissiveColor[index] *= components[index];

		}
		material.constants.diffuseColor[3] *= tint.w;
		material.blendMode = pass.blendMode;

	}
	// 深度を書かないパスは、不透明でも半透明の経路（奥から順、深度を書かない）で描く。
	if (!pass.writesDepth && material.blendMode == BlendMode::Opaque) {

		material.blendMode = BlendMode::Transparent;

	}
	return material;

}

