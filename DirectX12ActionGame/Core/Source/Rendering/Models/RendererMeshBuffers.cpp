#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

namespace {

/// <summary>
/// Fileの識別名が同じ設定を除き、最初に出てきた設定だけを順に並べる。
/// </summary>
/// <param name="modelSettings">読み込むModelの設定</param>
/// <returns>Fileの識別名ごとに1つの設定</returns>
std::vector<const ModelLoadSettings *> CollectUniqueModelSettings(const std::vector<ModelLoadSettings> &modelSettings) {

	std::unordered_set<std::string> modelKeys;
	modelKeys.reserve(modelSettings.size());
	std::vector<const ModelLoadSettings *> uniqueModelSettings;
	uniqueModelSettings.reserve(modelSettings.size());
	for (const ModelLoadSettings &setting : modelSettings) {

		if (modelKeys.insert(setting.modelKey).second) {

			uniqueModelSettings.push_back(&setting);

		}

	}
	return uniqueModelSettings;

}

} // namespace

/// <summary>
/// Modelの定義から、頂点・Index・Morphの共有Buffer、Material、Sub Mesh、描画する個体を作り直す。
/// 読み込み→Texture→Modelごとの頂点の追加と個体の生成→GPUへの転送の順に進める。
/// </summary>
/// <param name="runtimeDefinitions">Runtime Model IDごとの状態定義Map</param>
void D3D12Renderer::CreateMeshBuffers(const std::vector<RuntimeModelDefinition> &runtimeDefinitions) {

	std::vector<ModelLoadSettings> modelSettings;
	modelSettings.reserve(runtimeDefinitions.size());
	for (const RuntimeModelDefinition &definition : runtimeDefinitions) {

		modelSettings.push_back(definition.settings);

	}

	std::unordered_map<std::wstring, UINT> textureCache;
	std::unordered_map<std::string, MeshData> importedModels = ImportModels(modelSettings, textureCache);
	EnsureFallbackTextures();
	MeshGeometry geometry = ReserveMeshGeometry(importedModels);
	m_modelInstances.clear();
	m_instancedModelGroups.clear();

	CreateModelTextureCache(CollectModelTexturePaths(modelSettings, importedModels), textureCache);
	m_modelTextureCacheKeys.clear();
	for (const auto &textureEntry : textureCache) {

		m_modelTextureCacheKeys.insert(textureEntry.first);

	}
	for (RuntimeMaterialResource &runtimeMaterial : m_runtimeMaterials) {

		AssignMaterialTextures(runtimeMaterial.material, textureCache);

	}

	// 同じFileのModelは頂点を一度だけ追加し、個体ごとに同じ範囲を参照する。
	std::unordered_map<std::string, LoadedModelInfo> loadedModels;
	loadedModels.reserve(importedModels.size());
	for (const ModelLoadSettings &setting : modelSettings) {

		ValidateModelPhysics(setting);
		auto loadedModelIterator = loadedModels.find(setting.modelKey);
		if (loadedModelIterator == loadedModels.end()) {

			LoadedModelInfo loadedModel =
			    AppendModelGeometry(setting, std::move(importedModels.at(setting.modelKey)), textureCache, geometry);
			loadedModelIterator = loadedModels.emplace(setting.modelKey, std::move(loadedModel)).first;

		}
		const LoadedModelInfo &loadedModel = loadedModelIterator->second;
		const auto runtimeDefinitionIterator =
		    std::find_if(runtimeDefinitions.begin(), runtimeDefinitions.end(),
		                 [&setting](const RuntimeModelDefinition &definition) { return definition.id == setting.runtimeId; });
		const RuntimeModelDefinition *runtimeDefinition =
		    runtimeDefinitionIterator != runtimeDefinitions.end() ? &*runtimeDefinitionIterator : nullptr;
		ModelInstance model = CreateModelInstance(setting, loadedModel, runtimeDefinition);
		if (setting.useInstancing) {

			if (setting.useSway) {

				throw std::runtime_error("揺れ物のボーン列とコライダーには、インスタンシングを使わないスキニングモデルが必要です。");

			}
			if (model.enabled || CanRetainDisabledInstance(model, loadedModel.localBounds)) {

				AddInstancedModelInstance(setting, model, loadedModel.localBounds);

			}

		} else {

			m_modelInstances.push_back(std::move(model));

		}

	}
	UploadMeshGeometry(std::move(geometry));

}

/// <summary>
/// 1つのModelを読む。Worker Threadで準備済みならその写しを使う。別Threadから呼んでよい。
/// </summary>
/// <param name="setting">読むModelの設定</param>
/// <returns>読み込み結果</returns>
MeshData D3D12Renderer::ImportModel(const ModelLoadSettings &setting) const {

	if (const std::shared_ptr<const MeshData> preparedModel =
	        m_preparedAssets == nullptr ? nullptr : m_preparedAssets->FindModel(setting.modelKey)) {

		return *preparedModel;

	}
	return ModelLoader::LoadModel(setting);

}

/// <summary>
/// 同じFileのModelを一度だけ、別Threadで並列に読む。準備済みのModelがあればそれを使う。
/// 読み込みの間に、設定Fileで決まるTextureを先に準備する。どれかが失敗した場合は、全Threadの終了を待ってから例外を投げ直す。
/// </summary>
/// <param name="modelSettings">読み込むModelの設定。Fileの識別名が同じ物は一度だけ読む</param>
/// <param name="textureCache">先に準備したTextureを書き込む先</param>
/// <returns>Fileの識別名ごとの読み込み結果</returns>
std::unordered_map<std::string, MeshData>
D3D12Renderer::ImportModels(const std::vector<ModelLoadSettings> &modelSettings,
                            std::unordered_map<std::wstring, UINT> &textureCache) {

	const std::vector<const ModelLoadSettings *> uniqueModelSettings = CollectUniqueModelSettings(modelSettings);
	std::vector<MeshData> importedModelData(uniqueModelSettings.size());
	std::vector<float> modelImportTimes(uniqueModelSettings.size(), 0.0f);
	std::vector<std::exception_ptr> modelImportExceptions(uniqueModelSettings.size());
	std::vector<std::thread> modelImportThreads;
	modelImportThreads.reserve(uniqueModelSettings.size());
	const auto joinAll = [&modelImportThreads]() {

		for (std::thread &modelImportThread : modelImportThreads) {

			modelImportThread.join();

		}

	};
	// Modelごとに独立したAssimp::Importerを使うLoadModelを並列実行する。
	try {

		for (size_t modelIndex = 0; modelIndex < uniqueModelSettings.size(); ++modelIndex) {

			modelImportThreads.emplace_back([&, modelIndex]() {

				const auto modelImportStartTime = std::chrono::steady_clock::now();
				try {

					importedModelData[modelIndex] = ImportModel(*uniqueModelSettings[modelIndex]);

				} catch (...) {

					modelImportExceptions[modelIndex] = std::current_exception();

				}
				modelImportTimes[modelIndex] = std::chrono::duration<float, std::milli>(
				                                   std::chrono::steady_clock::now() - modelImportStartTime)
				                                   .count();

			});

		}
		// JSONから確定するTextureを、Assimpの読み込みと同時に準備する。
		CreateModelTextureCache(CollectOverrideTexturePaths(modelSettings), textureCache);

	} catch (...) {

		joinAll();
		throw;

	}
	joinAll();
	for (const std::exception_ptr &modelImportException : modelImportExceptions) {

		if (modelImportException) {

			std::rethrow_exception(modelImportException);

		}

	}
	m_modelImportTimeMilliseconds =
	    modelImportTimes.empty() ? 0.0f : *std::max_element(modelImportTimes.begin(), modelImportTimes.end());

	std::unordered_map<std::string, MeshData> importedModels;
	importedModels.reserve(uniqueModelSettings.size());
	for (size_t modelIndex = 0; modelIndex < uniqueModelSettings.size(); ++modelIndex) {

		importedModels.emplace(uniqueModelSettings[modelIndex]->modelKey, std::move(importedModelData[modelIndex]));

	}
	return importedModels;

}

/// <summary>
/// 全Modelの頂点・Index・Morphの合計数から領域を確保し、MaterialとSub Meshの一覧を空にして確保する。
/// </summary>
/// <param name="importedModels">読み込んだModel</param>
/// <returns>領域を確保した、空の共有の頂点・Index・Morph</returns>
MeshGeometry D3D12Renderer::ReserveMeshGeometry(const std::unordered_map<std::string, MeshData> &importedModels) {

	size_t totalVertexCount = 0;
	size_t totalIndexCount = 0;
	size_t totalMaterialCount = 0;
	size_t totalSubMeshCount = 0;
	size_t totalMorphVertexCount = 0;
	for (const auto &[modelKey, meshData] : importedModels) {

		(void)modelKey;
		totalVertexCount += meshData.vertices.size();
		totalIndexCount += meshData.indices.size();
		totalMaterialCount += meshData.materials.size();
		totalSubMeshCount += meshData.subMeshes.size();
		for (const MorphTargetSet &morphTargetSet : meshData.morphTargetSets) {

			for (const MorphTarget &morphTarget : morphTargetSet.targets) {

				totalMorphVertexCount += morphTarget.vertexDeltas.size();

			}

		}

	}
	MeshGeometry geometry;
	geometry.vertices.reserve(totalVertexCount);
	geometry.indices.reserve(totalIndexCount);
	geometry.morphVertexDeltas.reserve(totalMorphVertexCount);
	m_subMeshes.clear();
	m_subMeshes.reserve(totalSubMeshCount);
	m_materials.clear();
	m_materials.reserve(totalMaterialCount);
	return geometry;

}

/// <summary>
/// 読み込んだModelのMaterialと、実行時に作ったMaterialが使うTextureのPathを、重複を除いて集める。
/// </summary>
/// <param name="modelSettings">描画するModelの設定</param>
/// <param name="importedModels">読み込んだModel</param>
/// <returns>読み込む順のTextureのPath</returns>
std::vector<std::filesystem::path>
D3D12Renderer::CollectModelTexturePaths(const std::vector<ModelLoadSettings> &modelSettings,
                                        const std::unordered_map<std::string, MeshData> &importedModels) const {

	std::vector<std::filesystem::path> modelTexturePaths;
	std::unordered_set<std::wstring> collectedPaths;
	const auto appendMaterial = [&modelTexturePaths, &collectedPaths](const Material &material) {

		for (const std::filesystem::path *texturePath :
		     {&material.baseTexturePath, &material.shadowTexturePath, &material.specularTexturePath,
		      &material.emissionTexturePath, &material.normalTexturePath}) {

			if (!texturePath->empty() && collectedPaths.insert(NormalizeTextureCacheKey(*texturePath)).second) {

				modelTexturePaths.push_back(*texturePath);

			}

		}
		for (const MaterialCustomTexture &slot : material.customTextures) {

			if (!slot.path.empty() && collectedPaths.insert(NormalizeTextureCacheKey(slot.path)).second) {

				modelTexturePaths.push_back(slot.path);

			}

		}

	};
	std::unordered_set<std::string> collectedModels;
	for (const ModelLoadSettings &setting : modelSettings) {

		if (collectedModels.insert(setting.modelKey).second) {

			for (const Material &material : importedModels.at(setting.modelKey).materials) {

				appendMaterial(material);

			}

		}

	}
	for (const RuntimeMaterialResource &runtimeMaterial : m_runtimeMaterials) {

		appendMaterial(runtimeMaterial.material);

	}
	return modelTexturePaths;

}

/// <summary>
/// TextureのPathから準備済みのTextureの番号を返す。Pathが空ならfallbackを返す。
/// </summary>
/// <param name="textureCache">準備済みのTexture</param>
/// <param name="texturePath">MaterialのTextureのPath</param>
/// <param name="fallbackTextureIndex">Pathが空の時の番号</param>
/// <returns>描画に使うTextureの番号</returns>
UINT D3D12Renderer::ResolveModelTexture(const std::unordered_map<std::wstring, UINT> &textureCache,
                                        const std::filesystem::path &texturePath, UINT fallbackTextureIndex) {

	if (texturePath.empty()) {

		return fallbackTextureIndex;

	}
	const auto iterator = textureCache.find(NormalizeTextureCacheKey(texturePath));
	if (iterator == textureCache.end()) {

		throw std::runtime_error("事前復号済みのモデルテクスチャが見つかりません。");

	}
	return iterator->second;

}

/// <summary>
/// MaterialのTextureの番号を決める。影のTextureが無ければ基本のTextureを使い、他は白・黒・平らな法線で補う。
/// </summary>
/// <param name="material">番号を書き込むMaterial</param>
/// <param name="textureCache">準備済みのTexture</param>
void D3D12Renderer::AssignMaterialTextures(Material &material,
                                           const std::unordered_map<std::wstring, UINT> &textureCache) const {

	material.baseTextureIndex = ResolveModelTexture(textureCache, material.baseTexturePath, m_whiteTextureIndex);
	material.shadowTextureIndex = ResolveModelTexture(textureCache, material.shadowTexturePath, material.baseTextureIndex);
	material.specularTextureIndex = ResolveModelTexture(textureCache, material.specularTexturePath, m_whiteTextureIndex);
	material.emissionTextureIndex = ResolveModelTexture(textureCache, material.emissionTexturePath, m_blackTextureIndex);
	material.normalTextureIndex = ResolveModelTexture(textureCache, material.normalTexturePath, m_flatNormalTextureIndex);
	for (MaterialCustomTexture &slot : material.customTextures) {

		slot.textureIndex = ResolveModelTexture(textureCache, slot.path, m_whiteTextureIndex);

	}

}

/// <summary>
/// 物理の形が、描画する標準形状と合っているかを確かめる。箱は立方体、カプセルは標準のカプセルだけに付けられ、物体はInstancingできない。
/// </summary>
/// <param name="setting">確かめるModelの設定</param>
void D3D12Renderer::ValidateModelPhysics(const ModelLoadSettings &setting) {

	if (setting.physics.bodyType == PhysicsBodyType::None) {

		return;

	}
	if (setting.useInstancing) {

		throw std::runtime_error("PhysXの物体にはインスタンシングを使えません。");

	}
	if (setting.physics.shapeType == PhysicsShapeType::Box && setting.defaultModel != DefaultModelType::Cube) {

		throw std::runtime_error("PhysXの箱形の物体には標準の立方体が必要です。");

	}
	if (setting.physics.shapeType == PhysicsShapeType::Capsule && setting.defaultModel != DefaultModelType::Capsule) {

		throw std::runtime_error("PhysXのカプセル形の物体には標準のカプセルが必要です。");

	}

}

/// <summary>
/// 1つのModelの頂点・Index・Morphを共有の領域の末尾へ足し、MaterialとSub Meshを全体の一覧へ追加する。
/// Sub MeshのIndex・Material・Morphの位置は、共有の領域の中の位置へ直す。
/// </summary>
/// <param name="setting">Modelの設定</param>
/// <param name="meshData">読み込んだModel。所有を受け取る</param>
/// <param name="textureCache">準備済みのTexture</param>
/// <param name="geometry">追加する先の共有の領域</param>
/// <returns>個体が参照するSub Mesh・Material・Bone・Animationの範囲</returns>
LoadedModelInfo D3D12Renderer::AppendModelGeometry(const ModelLoadSettings &setting, MeshData &&meshData,
                                                   const std::unordered_map<std::wstring, UINT> &textureCache,
                                                   MeshGeometry &geometry) {

	const uint32_t baseVertex = static_cast<uint32_t>(geometry.vertices.size());
	const UINT baseIndex = static_cast<UINT>(geometry.indices.size());
	const UINT materialBase = static_cast<UINT>(m_materials.size());
	const UINT subMeshStart = static_cast<UINT>(m_subMeshes.size());
	geometry.vertices.insert(geometry.vertices.end(), meshData.vertices.begin(), meshData.vertices.end());
	for (const uint32_t index : meshData.indices) {

		geometry.indices.push_back(baseVertex + index);

	}
	for (Material &material : meshData.materials) {

		AssignMaterialTextures(material, textureCache);
		m_materials.push_back(std::move(material));

	}

	std::vector<UINT> morphTargetDataOffsets(meshData.morphTargetSets.size(), 0);
	for (size_t morphTargetSetIndex = 0; morphTargetSetIndex < meshData.morphTargetSets.size(); ++morphTargetSetIndex) {

		morphTargetDataOffsets[morphTargetSetIndex] = static_cast<UINT>(geometry.morphVertexDeltas.size());
		for (const MorphTarget &morphTarget : meshData.morphTargetSets[morphTargetSetIndex].targets) {

			geometry.morphVertexDeltas.insert(geometry.morphVertexDeltas.end(), morphTarget.vertexDeltas.begin(),
			                                  morphTarget.vertexDeltas.end());

		}

	}
	for (SubMesh subMesh : meshData.subMeshes) {

		subMesh.startIndex += baseIndex;
		subMesh.materialIndex += materialBase;
		if (subMesh.morphTargetSetIndex >= 0) {

			const size_t morphTargetSetIndex = static_cast<size_t>(subMesh.morphTargetSetIndex);
			const MorphTargetSet &morphTargetSet = meshData.morphTargetSets[morphTargetSetIndex];
			subMesh.morphTargetDataOffset = morphTargetDataOffsets[morphTargetSetIndex];
			subMesh.morphVertexOffset = baseVertex + morphTargetSet.vertexOffset;
			subMesh.morphVertexCount = morphTargetSet.vertexCount;
			for (const MorphTarget &morphTarget : morphTargetSet.targets) {

				subMesh.morphTargetNames.push_back(morphTarget.name);

			}

		}
		m_subMeshes.push_back(subMesh);

	}

	LoadedModelInfo loadedModel{};
	loadedModel.localBounds = InstanceVisibility::Measure(meshData.vertices);
	loadedModel.subMeshStart = subMeshStart;
	loadedModel.subMeshCount = static_cast<UINT>(m_subMeshes.size()) - subMeshStart;
	loadedModel.materialStart = materialBase;
	loadedModel.materialCount = static_cast<UINT>(meshData.materials.size());
	loadedModel.boneCount = static_cast<UINT>(meshData.bones.size());
	loadedModel.boundsMinY = meshData.boundsMinY;
	loadedModel.defaultModel = setting.defaultModel;
	loadedModel.useSkinning = setting.useSkinning;
	loadedModel.useMorphTargets = setting.useMorphTargets;
	loadedModel.bones = std::move(meshData.bones);
	loadedModel.skeletonNodes = std::move(meshData.skeletonNodes);
	loadedModel.animationClips = AnimationClipList(std::move(meshData.animationClips));
	loadedModel.morphTargetNames = std::move(meshData.morphTargetNames);
	loadedModel.rootInverseTransform = meshData.rootInverseTransform;
	loadedModel.normalizationTransform = meshData.normalizationTransform;
	return loadedModel;

}

/// <summary>
/// 設定と共有の範囲から、描画する個体を作る。実行時の状態（表示・Material・Animation・Morph）があれば、作り直す前の状態を引き継ぐ。
/// </summary>
/// <param name="setting">Modelの設定</param>
/// <param name="loadedModel">共有の範囲</param>
/// <param name="runtimeDefinition">実行時の状態。無ければnullptr</param>
/// <returns>描画する個体</returns>
ModelInstance D3D12Renderer::CreateModelInstance(const ModelLoadSettings &setting, const LoadedModelInfo &loadedModel,
                                                 const RuntimeModelDefinition *runtimeDefinition) {

	ModelInstance model;
	model.runtimeId = setting.runtimeId;
	model.name = setting.name;
	model.transform = setting.transform;
	model.physics = setting.physics;
	if (setting.useSway) {

		model.swayChainSettings = setting.swayChains;
		model.swayColliderSettings = setting.swayColliders;
		model.swayResetAnimations = setting.swayResetAnimations;

	}
	// File由来のModelは、最下点が置き場所に来るよう持ち上げる。
	if (loadedModel.defaultModel == DefaultModelType::None) {

		model.transform.position.y -= loadedModel.boundsMinY * setting.transform.scale.y;

	}
	model.subMeshStart = loadedModel.subMeshStart;
	model.subMeshCount = loadedModel.subMeshCount;
	model.materialStart = loadedModel.materialStart;
	model.materialCount = loadedModel.materialCount;
	if (runtimeDefinition != nullptr) {

		model.enabled = runtimeDefinition->enabled;
		model.visual = runtimeDefinition->visual;
		model.materialOverrides = runtimeDefinition->materialOverrides;
		for (size_t materialSlot = model.materialCount; materialSlot < model.materialOverrides.size(); ++materialSlot) {

			if (model.materialOverrides[materialSlot] != 0) {

				throw std::invalid_argument("モデルのマテリアルスロットが範囲外です: " + std::to_string(materialSlot));

			}

		}

	}
	model.boneCount = loadedModel.boneCount;
	model.useSkinning = loadedModel.useSkinning;
	model.useMorphTargets = loadedModel.useMorphTargets;
	model.bones = loadedModel.bones;
	model.skeletonNodes = loadedModel.skeletonNodes;
	model.animationClips = loadedModel.animationClips;
	ValidateSwayResetAnimations(model);
	if (runtimeDefinition != nullptr) {

		// Animationの再生時間・Loop・SpeedはRuntime IDに紐付く状態として、GPU Model Instance再生成後も引き継ぐ。
		model.animationPlayback = runtimeDefinition->animationPlayback;

	}
	if (!setting.initialAnimationName.empty()) {

		model.animationPlayback.activeClipIndex = FindAnimationClipIndex(model, setting.initialAnimationName);

	}
	model.morphTargetNames = loadedModel.morphTargetNames;
	if (runtimeDefinition != nullptr) {

		// MorphはTarget Indexではなく要求時の名前で保存しているため、Importし直したModelのTarget一覧へ再解決して同じ状態を復元する。
		for (const auto &request : runtimeDefinition->morphRequests) {

			ApplyMorphTargetRequest(model, request.first, request.second);

		}
		if (runtimeDefinition->independentMorphs) {

			ApplyIndependentMorphs(model, runtimeDefinition->morphRequests);

		}

	}
	model.rootInverseTransform = loadedModel.rootInverseTransform;
	model.normalizationTransform = loadedModel.normalizationTransform;
	return model;

}

/// <summary>
/// swayResetAnimationsの名前が、Modelに収録されたAnimationにあるかを確かめる。名前違いは再同期されないだけで気付きにくいため、読み込み時に検出する。
/// </summary>
/// <param name="model">確かめる個体</param>
void D3D12Renderer::ValidateSwayResetAnimations(const ModelInstance &model) {

	for (const std::string &resetAnimationName : model.swayResetAnimations) {

		const bool clipExists = std::any_of(
		    model.animationClips.begin(), model.animationClips.end(),
		    [&resetAnimationName](const AnimationClip &clip) { return MatchesAnimationClipName(clip.name, resetAnimationName); });
		if (!clipExists) {

			throw std::runtime_error("swayResetAnimationsに未登録のアニメーションがあります: " + resetAnimationName);

		}

	}

}

/// <summary>
/// 共有の頂点・IndexをGPUの静的Bufferへ送り、描画に使うViewを作る。Morphの差分も専用のBufferへ送る。
/// Modelが1つも無い時も描画の準備が成り立つよう、空の頂点を1つ置く。
/// </summary>
/// <param name="geometry">送る頂点・Index・Morph。所有を受け取る</param>
void D3D12Renderer::UploadMeshGeometry(MeshGeometry &&geometry) {

	if (geometry.vertices.empty()) {

		geometry.vertices.push_back(Vertex{});
		geometry.indices.push_back(0);

	}
	m_indexCount = static_cast<UINT>(geometry.indices.size());
	const UINT vertexBufferSize = static_cast<UINT>(geometry.vertices.size() * sizeof(Vertex));
	const UINT indexBufferSize = static_cast<UINT>(geometry.indices.size() * sizeof(uint32_t));

	CreateStaticBuffer(geometry.vertices.data(), vertexBufferSize, D3D12_RESOURCE_STATE_VERTEX_AND_CONSTANT_BUFFER,
	                   m_vertexBuffer, "VertexBuffer");
	m_vertexBufferView.BufferLocation = m_vertexBuffer->GetGPUVirtualAddress();
	m_vertexBufferView.SizeInBytes = vertexBufferSize;
	m_vertexBufferView.StrideInBytes = sizeof(Vertex);

	// Assimpから読み込むIndexに合わせて、uint32_tのIndexBufferにする。
	CreateStaticBuffer(geometry.indices.data(), indexBufferSize, D3D12_RESOURCE_STATE_INDEX_BUFFER, m_indexBuffer,
	                   "IndexBuffer");
	m_indexBufferView.BufferLocation = m_indexBuffer->GetGPUVirtualAddress();
	m_indexBufferView.SizeInBytes = indexBufferSize;
	m_indexBufferView.Format = DXGI_FORMAT_R32_UINT;
	CreateMorphTargetBuffer(std::move(geometry.morphVertexDeltas));

}

/// <summary>
/// 全ModelのMorphの差分を、Shaderが読むBufferへ送る。
/// </summary>
/// <param name="morphVertexDeltas">Morph Targetごとの頂点Position差分</param>
void D3D12Renderer::CreateMorphTargetBuffer(std::vector<MorphVertexDelta> morphVertexDeltas) {

	if (morphVertexDeltas.empty()) {

		morphVertexDeltas.push_back(MorphVertexDelta{});

	}

	const size_t bufferSize = morphVertexDeltas.size() * sizeof(MorphVertexDelta);
	if (bufferSize > std::numeric_limits<UINT>::max()) {

		throw std::runtime_error("モーフの対象バッファが大きすぎます。");

	}

	CreateStaticBuffer(morphVertexDeltas.data(), static_cast<UINT>(bufferSize),
	                   D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE, m_morphTargetBuffer, "MorphTargetBuffer");

	D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
	srvDesc.Format = DXGI_FORMAT_UNKNOWN;
	srvDesc.ViewDimension = D3D12_SRV_DIMENSION_BUFFER;
	srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
	srvDesc.Buffer.FirstElement = 0;
	srvDesc.Buffer.NumElements = static_cast<UINT>(morphVertexDeltas.size());
	srvDesc.Buffer.StructureByteStride = sizeof(MorphVertexDelta);
	srvDesc.Buffer.Flags = D3D12_BUFFER_SRV_FLAG_NONE;

	D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	srvCpuHandle.ptr += static_cast<SIZE_T>(ReservedSrvIndex(MorphTargetSrvSlot)) * m_srvDescriptorSize;
	m_morphTargetSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	m_morphTargetSrvGpuHandle.ptr += static_cast<UINT64>(ReservedSrvIndex(MorphTargetSrvSlot)) * m_srvDescriptorSize;
	m_graphics.Device()->CreateShaderResourceView(m_morphTargetBuffer.Get(), &srvDesc, srvCpuHandle);

}

/// <summary>
/// Sub Meshを、影・不透明・半透明の描く一覧へ振り分ける。
/// </summary>
void D3D12Renderer::CreateDrawItemLists() {

	m_shadowModelDrawItems.clear();
	m_opaqueModelDrawItems.clear();
	m_nonOpaqueModelDrawItems.clear();
	m_shadowInstancedDrawItems.clear();
	m_opaqueInstancedDrawItems.clear();
	m_nonOpaqueInstancedDrawItems.clear();

	for (UINT modelIndex = 0; modelIndex < m_modelInstances.size(); ++modelIndex) {

		const ModelInstance &model = m_modelInstances[modelIndex];
		// 本体と重ねるパスの全てを一覧へ入れる。パスの有効・無効は描く時に見るので、点け消しで一覧を作り直さない。
		for (UINT passIndex = 0; passIndex < model.visual.passes.size(); ++passIndex) {

			for (UINT subMeshOffset = 0; subMeshOffset < model.subMeshCount; ++subMeshOffset) {

				const UINT subMeshIndex = model.subMeshStart + subMeshOffset;
				const SubMesh &subMesh = m_subMeshes[subMeshIndex];
				const DrawMaterial material = ResolveMaterial(model, passIndex, subMesh);
				if (!material.visible) {

					continue;

				}

				if (material.blendMode == BlendMode::Opaque) {

					// 影は本体のパスだけが落とす。
					if (passIndex == 0) {

						m_shadowModelDrawItems.push_back({modelIndex, subMeshIndex, 0.0f, 0});

					}
					m_opaqueModelDrawItems.push_back({modelIndex, subMeshIndex, 0.0f, passIndex});

				} else {

					m_nonOpaqueModelDrawItems.push_back({modelIndex, subMeshIndex, 0.0f, passIndex});

				}

			}

		}

	}

	for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex) {

		InstancedModelGroup &group = m_instancedModelGroups[groupIndex];
		group.hasNonOpaqueSubMeshes = false;
		for (UINT subMeshOffset = 0; subMeshOffset < group.subMeshCount; ++subMeshOffset) {

			const UINT subMeshIndex = group.subMeshStart + subMeshOffset;
			const SubMesh &subMesh = m_subMeshes[subMeshIndex];
			const Material &material = ResolveMaterial(group, subMesh);
			if (!material.visible) {

				continue;

			}

			if (material.blendMode == BlendMode::Opaque) {

				m_shadowInstancedDrawItems.push_back({groupIndex, subMeshIndex});
				m_opaqueInstancedDrawItems.push_back({groupIndex, subMeshIndex});

			} else {

				group.hasNonOpaqueSubMeshes = true;
				m_nonOpaqueInstancedDrawItems.push_back({groupIndex, subMeshIndex});

			}

		}

	}

}

/// <summary>
/// 非表示でも固定Bufferへ残せる非変形の不透明個体かを判定する。
/// </summary>
/// <param name="model">生成対象の個体</param>
/// <param name="bounds">Import済みの固定境界</param>
/// <returns>可視範囲だけで表示を切り替えられる場合はtrue</returns>
bool D3D12Renderer::CanRetainDisabledInstance(const ModelInstance &model, const VisibilityBounds &bounds) const {

	if (!bounds.valid || model.useSkinning || model.useMorphTargets || !model.animationClips.empty()) {

		return false;

	}
	for (UINT offset = 0; offset < model.subMeshCount; ++offset) {

		const auto &material = ResolveMaterial<ModelInstance>(model, m_subMeshes[model.subMeshStart + offset]);
		if (material.visible && material.blendMode != BlendMode::Opaque) {

			return false;

		}

	}
	return true;

}

/// <summary>
/// Modelを、同じModel・Material・描き方の群へ加える。無ければ群を作る。
/// </summary>
/// <param name="setting">適用対象1件の設定値</param>
/// <param name="model">群へ加えるModel</param>
/// <param name="bounds">Import後のMesh境界</param>
void D3D12Renderer::AddInstancedModelInstance(const ModelLoadSettings &setting, const ModelInstance &model,
                               const VisibilityBounds &bounds) {

	if (model.subMeshCount == 0) {

		return;

	}

	InstancedModelGroup *targetGroup = nullptr;
	for (InstancedModelGroup &group : m_instancedModelGroups) {

		if (group.modelKey == setting.modelKey && group.useSkinning == model.useSkinning &&
		    group.layers == model.visual.layers && group.castsShadows == model.visual.castsShadows &&
		    group.materialOverrides == model.materialOverrides) {

			targetGroup = &group;
			break;

		}

	}

	if (targetGroup == nullptr) {

		InstancedModelGroup group;
		group.layers = model.visual.layers;
		group.castsShadows = model.visual.castsShadows;
		group.localBounds = bounds;
		group.modelKey = setting.modelKey;
		group.subMeshStart = model.subMeshStart;
		group.subMeshCount = model.subMeshCount;
		group.materialStart = model.materialStart;
		group.materialCount = model.materialCount;
		group.materialOverrides = model.materialOverrides;
		group.useSkinning = model.useSkinning;
		group.useMorphTargets = model.useMorphTargets;
		group.bones = model.bones;
		group.skeletonNodes = model.skeletonNodes;
		group.animationClips = model.animationClips;
		group.animationPlayback = model.animationPlayback;
		group.morphTargetNames = model.morphTargetNames;
		group.morphPlayback = model.morphPlayback;
		group.rootInverseTransform = model.rootInverseTransform;
		group.normalizationTransform = model.normalizationTransform;
		m_instancedModelGroups.push_back(std::move(group));
		targetGroup = &m_instancedModelGroups.back();

	}

	InstanceData instanceData{};
	DirectX::XMStoreFloat4x4(&instanceData.world, CreateWorldMatrix(model.transform));
	targetGroup->instances.push_back(instanceData);
	targetGroup->drawInstances.push_back(instanceData);
	targetGroup->instanceIds.push_back(model.runtimeId);
	targetGroup->instanceEnabled.push_back(model.enabled ? 1 : 0);

}

/// <summary>
/// 全Instancingの群の、個体の行列のBufferを作る。
/// </summary>
void D3D12Renderer::CreateInstanceBuffers() {

	for (InstancedModelGroup &group : m_instancedModelGroups) {

		CreateInstanceBuffer(group);

	}

}

/// <summary>
/// 1つの群の、個体の行列のBufferを作る。
/// </summary>
/// <param name="group">同一描画条件でまとめたModel Instance Group</param>
void D3D12Renderer::CreateInstanceBuffer(InstancedModelGroup &group) {

	const UINT instanceBufferSize = static_cast<UINT>(group.instances.size() * sizeof(InstanceData));
	if (!group.hasNonOpaqueSubMeshes) {

		// 頂点が変形するModelは静止Meshの境界で除外しない。
		if (!group.useSkinning && !group.useMorphTargets && group.animationClips.empty()) {

			group.visibility.Prepare(group.localBounds, group.instances, group.instanceEnabled);

		}

		CreateStaticBuffer(group.instances.data(), instanceBufferSize,
		                   D3D12_RESOURCE_STATE_VERTEX_AND_CONSTANT_BUFFER, group.instanceBuffer, "InstanceBuffer");

		group.instanceBufferView.BufferLocation = group.instanceBuffer->GetGPUVirtualAddress();
		group.instanceBufferView.SizeInBytes = instanceBufferSize;
		group.instanceBufferView.StrideInBytes = sizeof(InstanceData);
		return;

	}

	D3D12_HEAP_PROPERTIES heapProperties{};
	heapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
	heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	heapProperties.CreationNodeMask = 1;
	heapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC resourceDesc{};
	resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
	resourceDesc.Alignment = 0;
	resourceDesc.Width = instanceBufferSize;
	resourceDesc.Height = 1;
	resourceDesc.DepthOrArraySize = 1;
	resourceDesc.MipLevels = 1;
	resourceDesc.Format = DXGI_FORMAT_UNKNOWN;
	resourceDesc.SampleDesc.Count = 1;
	resourceDesc.SampleDesc.Quality = 0;
	resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
	resourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

	for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

		CoreUtilities::CheckHResult(
		    m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE, &resourceDesc,
		                                      D3D12_RESOURCE_STATE_GENERIC_READ, nullptr,
		                                      IID_PPV_ARGS(&group.instanceBuffers[frameIndex])),
		    "CreateCommittedResource InstanceBuffer");

		void *mappedData = nullptr;
		CoreUtilities::CheckHResult(group.instanceBuffers[frameIndex]->Map(0, nullptr, &mappedData),
		                            "InstanceBuffer Map");
		group.instanceBufferMappedData[frameIndex] = static_cast<uint8_t *>(mappedData);
		std::memcpy(mappedData, group.instances.data(), instanceBufferSize);

		group.instanceBufferViews[frameIndex].BufferLocation =
		    group.instanceBuffers[frameIndex]->GetGPUVirtualAddress();
		group.instanceBufferViews[frameIndex].SizeInBytes = instanceBufferSize;
		group.instanceBufferViews[frameIndex].StrideInBytes = sizeof(InstanceData);

	}

}

/// <summary>
/// 内容が変わらないBufferをGPUへ送り、指定の状態にする。
/// </summary>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
/// <param name="bufferSize">bufferのSize</param>
/// <param name="finalState">Upload完了後のD3D12 Resource State</param>
/// <param name="destinationBuffer">Copy先Buffer Resource</param>
/// <param name="debugName">対象を識別するdebug名</param>
void D3D12Renderer::CreateStaticBuffer(const void *sourceData, UINT bufferSize, D3D12_RESOURCE_STATES finalState,
                        ComPtr<ID3D12Resource> &destinationBuffer, const char *debugName) {

	if (bufferSize == 0) {

		return;

	}

	const bool finishUploadBatch = !m_uploader.IsBatchActive();
	if (finishUploadBatch) {

		m_uploader.BeginBatch();

	}

	D3D12_HEAP_PROPERTIES defaultHeapProperties{};
	defaultHeapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
	defaultHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	defaultHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	defaultHeapProperties.CreationNodeMask = 1;
	defaultHeapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC resourceDesc{};
	resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
	resourceDesc.Alignment = 0;
	resourceDesc.Width = bufferSize;
	resourceDesc.Height = 1;
	resourceDesc.DepthOrArraySize = 1;
	resourceDesc.MipLevels = 1;
	resourceDesc.Format = DXGI_FORMAT_UNKNOWN;
	resourceDesc.SampleDesc.Count = 1;
	resourceDesc.SampleDesc.Quality = 0;
	resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
	resourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&defaultHeapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &resourceDesc, D3D12_RESOURCE_STATE_COPY_DEST,
	                                                              nullptr, IID_PPV_ARGS(&destinationBuffer)),
	                            debugName);

	D3D12_HEAP_PROPERTIES uploadHeapProperties{};
	uploadHeapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
	uploadHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	uploadHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	uploadHeapProperties.CreationNodeMask = 1;
	uploadHeapProperties.VisibleNodeMask = 1;

	ComPtr<ID3D12Resource> uploadBuffer;
	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&uploadHeapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &resourceDesc, D3D12_RESOURCE_STATE_GENERIC_READ,
	                                                              nullptr, IID_PPV_ARGS(&uploadBuffer)),
	                            "CreateCommittedResource StaticBufferUpload");

	void *mappedData = nullptr;
	CoreUtilities::CheckHResult(uploadBuffer->Map(0, nullptr, &mappedData), "StaticBufferUpload Map");
	std::memcpy(mappedData, sourceData, bufferSize);
	uploadBuffer->Unmap(0, nullptr);

	ID3D12GraphicsCommandList *uploadCommandList = m_uploader.CommandList();
	uploadCommandList->CopyBufferRegion(destinationBuffer.Get(), 0, uploadBuffer.Get(), 0, bufferSize);

	D3D12_RESOURCE_BARRIER barrier{};
	barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
	barrier.Transition.pResource = destinationBuffer.Get();
	barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
	barrier.Transition.StateBefore = D3D12_RESOURCE_STATE_COPY_DEST;
	barrier.Transition.StateAfter = finalState;
	uploadCommandList->ResourceBarrier(1, &barrier);
	m_uploader.Keep(uploadBuffer);

	if (finishUploadBatch) {

		m_uploader.EndBatch();

	}

}
