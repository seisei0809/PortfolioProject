#include "pch.h"

#include "ModelLoader.h"
#include "AssetPack.h"
#include "CoreUtilities.h"
#include "ModelMaterialOverrides.h"

namespace {

// 単位の指定が無いModelを揃える時の、一番長い辺の長さ（m）。
constexpr float NormalizedModelMaxExtent = 1.5f;
// Model Fileに1秒あたりのTick数が無い時に使う値。
constexpr double DefaultAnimationTicksPerSecond = 25.0;

/// <summary>
/// 外部FBX内の元画像名を、実行用素材のlower_snake_caseへ変換する。
/// </summary>
/// <param name="fileName">元画像のFile名</param>
/// <returns>BoneやMaterial名を変更せず、File名だけを正規化したPath</returns>
std::filesystem::path CanonicalTextureFileName(const std::filesystem::path &fileName) {

	const std::string stem = CoreUtilities::PathToUtf8(fileName.stem());
	std::string result;
	for (size_t index = 0; index < stem.size(); ++index) {

		const unsigned char letter = static_cast<unsigned char>(stem[index]);
		const bool upper = letter >= 'A' && letter <= 'Z';
		if (letter == '_' || letter == '-' || letter == ' ') {

			if (!result.empty() && result.back() != '_') {

				result.push_back('_');

			}
			continue;

		}
		const bool previousLowerOrDigit = index > 0 && ((stem[index - 1] >= 'a' && stem[index - 1] <= 'z') ||
		                                                (stem[index - 1] >= '0' && stem[index - 1] <= '9'));
		const bool acronymBoundary = index > 0 && stem[index - 1] >= 'A' && stem[index - 1] <= 'Z' &&
		                             index + 1 < stem.size() && stem[index + 1] >= 'a' && stem[index + 1] <= 'z';
		if (upper && (previousLowerOrDigit || acronymBoundary) && !result.empty() && result.back() != '_') {

			result.push_back('_');

		}
		result.push_back(upper ? static_cast<char>(letter + ('a' - 'A')) : static_cast<char>(letter));

	}
	return CoreUtilities::PathFromUtf8(result + CoreUtilities::ToLowerAscii(CoreUtilities::PathToUtf8(fileName.extension())));

}

/// <summary>
/// Texture Fileを検索する。
/// </summary>
/// <param name="modelDirectory">Model Assetの基準Directory</param>
/// <param name="texturePath">Texture AssetのPath</param>
/// <returns>検索したTexture Fileを返す。</returns>
std::filesystem::path FindTextureFile(const std::filesystem::path &modelDirectory,
                                      const std::filesystem::path &texturePath) {

	if (texturePath.empty()) {

		return {};

	}

	const std::filesystem::path directPath = texturePath.is_absolute() ? texturePath : modelDirectory / texturePath;
	if (AssetStore::Contains(directPath)) {

		return directPath;

	}

	const std::optional<std::filesystem::path> foundPath = AssetStore::FindFile(modelDirectory, texturePath.filename());
	if (foundPath.has_value()) {

		return *foundPath;

	}
	// FBX内の元File名は保持し、JSONの明示指定がない画像だけ正式名で探索し直す。
	return AssetStore::FindFile(modelDirectory, CanonicalTextureFileName(texturePath.filename()))
	    .value_or(std::filesystem::path{});

}

/// <summary>
/// Assimp ColorをEngine Vertex Color配列へ格納する。
/// </summary>
/// <param name="destination">読込結果を書き込む領域</param>
/// <param name="color">RGBA Color 4成分</param>
void StoreColor(float destination[4], const aiColor4D &color) {

	destination[0] = color.r;
	destination[1] = color.g;
	destination[2] = color.b;
	destination[3] = color.a;

}

/// <summary>
/// AssimpのMaterialの名前を返す。名前が無ければ番号から作る。
/// </summary>
/// <param name="material">Assimpが読んだMaterial</param>
/// <returns>取得したAssimp Material Nameを返す。</returns>
std::string GetAssimpMaterialName(const aiMaterial *material) {

	aiString name;
	if (AI_SUCCESS == material->Get(AI_MATKEY_NAME, name)) {

		return name.C_Str();

	}

	return {};

}

/// <summary>
/// AssimpのMorphの名前を返す。名前が無ければ番号から作る。
/// </summary>
/// <param name="mesh">変換対象のAssimp Mesh</param>
/// <param name="animMesh">Morph差分を持つAssimp Animation Mesh</param>
/// <param name="morphIndex">Morphの番号</param>
/// <returns>取得したMorph Target Nameを返す。</returns>
std::string GetMorphTargetName(const aiMesh *mesh, const aiAnimMesh *animMesh, unsigned int morphIndex) {

	std::string name = animMesh->mName.C_Str();
	if (name.empty()) {

		name = std::string(mesh->mName.C_Str()) + "_Morph_" + std::to_string(morphIndex);

	}

	const size_t separatorPosition = name.find('.');
	if (separatorPosition != std::string::npos &&
	    name.substr(0, separatorPosition) == name.substr(separatorPosition + 1)) {

		name.erase(separatorPosition);

	}

	return name;

}

/// <summary>
/// Assimp Matrixを変換する。
/// </summary>
/// <param name="matrix">Assimpの行列</param>
/// <returns>DirectXMathの並びの行列</returns>
DirectX::XMFLOAT4X4 ConvertAssimpMatrix(const aiMatrix4x4 &matrix) {

	return {matrix.a1, matrix.b1, matrix.c1, matrix.d1, matrix.a2, matrix.b2, matrix.c2, matrix.d2,
	        matrix.a3, matrix.b3, matrix.c3, matrix.d3, matrix.a4, matrix.b4, matrix.c4, matrix.d4};

}

/// <summary>
/// 骨の親子関係を、根から順に一覧へ集める。
/// </summary>
/// <param name="node">変換対象のAssimp / Skeleton Node</param>
/// <param name="parentIndex">親のNodeの番号</param>
/// <param name="skeletonNodes">Skeleton階層を構成するNode一覧</param>
/// <param name="nodeIndices">対象Node Index一覧</param>
/// <param name="nodePointerIndices">Assimp Node PointerからSkeleton Indexへの対応表</param>
/// <param name="meshNodeIndices">Mesh IndexごとのSkeleton Node Index一覧</param>
void CollectSkeletonNodes(const aiNode *node, int parentIndex, std::vector<SkeletonNode> &skeletonNodes,
                          std::unordered_map<std::string, int> &nodeIndices,
                          std::unordered_map<const aiNode *, int> &nodePointerIndices,
                          std::vector<int> &meshNodeIndices) {

	if (node == nullptr) {

		return;

	}

	SkeletonNode skeletonNode;
	skeletonNode.name = node->mName.C_Str();
	skeletonNode.parentIndex = parentIndex;
	skeletonNode.localTransform = ConvertAssimpMatrix(node->mTransformation);

	const int nodeIndex = static_cast<int>(skeletonNodes.size());
	skeletonNodes.push_back(skeletonNode);
	nodeIndices.emplace(skeletonNode.name, nodeIndex);
	nodePointerIndices.emplace(node, nodeIndex);

	for (unsigned int meshIndex = 0; meshIndex < node->mNumMeshes; ++meshIndex) {

		const unsigned int targetMeshIndex = node->mMeshes[meshIndex];
		if (targetMeshIndex < meshNodeIndices.size()) {

			meshNodeIndices[targetMeshIndex] = nodeIndex;

		}

	}

	for (unsigned int childIndex = 0; childIndex < node->mNumChildren; ++childIndex) {

		CollectSkeletonNodes(node->mChildren[childIndex], nodeIndex, skeletonNodes, nodeIndices, nodePointerIndices,
		                     meshNodeIndices);

	}

}

/// <summary>
/// Assimpの位置・拡大率のキーを、時刻と値のキーへ変える。
/// </summary>
/// <param name="key">検索するJSON Key</param>
/// <returns>時刻と値のキー</returns>
AnimationVectorKey ConvertAnimationVectorKey(const aiVectorKey &key) {

	AnimationVectorKey convertedKey;
	convertedKey.time = key.mTime;
	convertedKey.value = {key.mValue.x, key.mValue.y, key.mValue.z};
	return convertedKey;

}

/// <summary>
/// Assimpの回転のキーを、時刻と値のキーへ変える。
/// </summary>
/// <param name="key">検索するJSON Key</param>
/// <returns>変換したAnimation Quaternion Keyを返す。</returns>
AnimationQuaternionKey ConvertAnimationQuaternionKey(const aiQuatKey &key) {

	AnimationQuaternionKey convertedKey;
	convertedKey.time = key.mTime;
	convertedKey.value = {key.mValue.x, key.mValue.y, key.mValue.z, key.mValue.w};
	return convertedKey;

}

/// <summary>
/// Modelに含まれるAnimationを、骨ごとの位置・回転・拡大の時系列として読む。
/// </summary>
/// <param name="scene">操作対象Scene</param>
/// <param name="nodeIndices">対象Node Index一覧</param>
/// <param name="meshData">Clipを足すMesh Data</param>
void LoadAnimationClips(const aiScene *scene, const std::unordered_map<std::string, int> &nodeIndices,
                        MeshData &meshData) {

	for (unsigned int animationIndex = 0; animationIndex < scene->mNumAnimations; ++animationIndex) {

		const aiAnimation *animation = scene->mAnimations[animationIndex];
		if (animation == nullptr || animation->mDuration <= 0.0) {

			continue;

		}

		AnimationClip clip;
		clip.name = animation->mName.C_Str();
		clip.durationTicks = animation->mDuration;
		clip.ticksPerSecond =
		    animation->mTicksPerSecond > 0.0 ? animation->mTicksPerSecond : DefaultAnimationTicksPerSecond;

		for (unsigned int channelIndex = 0; channelIndex < animation->mNumChannels; ++channelIndex) {

			const aiNodeAnim *sourceChannel = animation->mChannels[channelIndex];
			if (sourceChannel == nullptr) {

				continue;

			}

			const auto nodeIterator = nodeIndices.find(sourceChannel->mNodeName.C_Str());
			if (nodeIterator == nodeIndices.end()) {

				continue;

			}

			AnimationNodeChannel channel;
			channel.nodeIndex = nodeIterator->second;
			channel.positionKeys.reserve(sourceChannel->mNumPositionKeys);
			channel.rotationKeys.reserve(sourceChannel->mNumRotationKeys);
			channel.scalingKeys.reserve(sourceChannel->mNumScalingKeys);

			for (unsigned int keyIndex = 0; keyIndex < sourceChannel->mNumPositionKeys; ++keyIndex) {

				channel.positionKeys.push_back(ConvertAnimationVectorKey(sourceChannel->mPositionKeys[keyIndex]));

			}

			for (unsigned int keyIndex = 0; keyIndex < sourceChannel->mNumRotationKeys; ++keyIndex) {

				channel.rotationKeys.push_back(ConvertAnimationQuaternionKey(sourceChannel->mRotationKeys[keyIndex]));

			}

			for (unsigned int keyIndex = 0; keyIndex < sourceChannel->mNumScalingKeys; ++keyIndex) {

				channel.scalingKeys.push_back(ConvertAnimationVectorKey(sourceChannel->mScalingKeys[keyIndex]));

			}

			clip.channels.push_back(std::move(channel));

		}

		if (!clip.channels.empty()) {

			meshData.animationClips.push_back(std::move(clip));

		}

	}

}

/// <summary>
/// 骨を持たないMeshを、1本の骨に固定して動かせるようにする。
/// </summary>
/// <param name="meshData">骨を足すMesh Data</param>
/// <returns>追加した骨の番号</returns>
UINT CreateRigidBone(MeshData &meshData) {

	if (meshData.bones.size() >= MaxSkinBoneCount) {

		throw std::runtime_error("スキニングモデルのボーン数が多すぎます。");

	}

	BoneInfo boneInfo;
	boneInfo.name = "RigidMesh";
	boneInfo.nodeIndex = -1;
	DirectX::XMStoreFloat4x4(&boneInfo.offsetMatrix, DirectX::XMMatrixIdentity());

	const UINT boneIndex = static_cast<UINT>(meshData.bones.size());
	meshData.bones.push_back(boneInfo);
	return boneIndex;

}

/// <summary>
/// 骨の名前の番号を返す。まだ無ければ新しく番号を振る。
/// </summary>
/// <param name="meshData">骨を足すMesh Data</param>
/// <param name="boneIndices">頂点へ影響するBone Index一覧</param>
/// <param name="bone">変換対象のAssimp Bone</param>
/// <param name="boneNodeIndex">骨に対応するNodeの番号</param>
/// <param name="meshModelTransform">Mesh NodeからModel Spaceへ変換するTransform</param>
/// <returns>取得または生成したBone Indexを返す。</returns>
UINT GetOrCreateBoneIndex(MeshData &meshData, std::unordered_map<std::string, std::vector<UINT>> &boneIndices,
                          const aiBone *bone, int boneNodeIndex, const DirectX::XMMATRIX &meshModelTransform) {

	const std::string boneName = bone->mName.C_Str();
	const DirectX::XMFLOAT4X4 convertedOffsetMatrix = ConvertAssimpMatrix(bone->mOffsetMatrix);
	const DirectX::XMMATRIX offsetMatrix =
	    DirectX::XMMatrixInverse(nullptr, meshModelTransform) * DirectX::XMLoadFloat4x4(&convertedOffsetMatrix);
	DirectX::XMFLOAT4X4 storedOffsetMatrix;
	DirectX::XMStoreFloat4x4(&storedOffsetMatrix, offsetMatrix);

	constexpr float MatrixComparisonEpsilon = 0.0001f;
	const auto iterator = boneIndices.find(boneName);
	if (iterator != boneIndices.end()) {

		const float *candidateValues = &storedOffsetMatrix._11;
		for (UINT existingBoneIndex : iterator->second) {

			if (meshData.bones[existingBoneIndex].nodeIndex != boneNodeIndex) {

				continue;

			}
			const float *existingValues = &meshData.bones[existingBoneIndex].offsetMatrix._11;
			bool matricesMatch = true;
			for (UINT valueIndex = 0; valueIndex < 16; ++valueIndex) {

				if (std::abs(candidateValues[valueIndex] - existingValues[valueIndex]) > MatrixComparisonEpsilon) {

					matricesMatch = false;
					break;

				}

			}

			if (matricesMatch) {

				return existingBoneIndex;

			}

		}

	}

	if (meshData.bones.size() >= MaxSkinBoneCount) {

		throw std::runtime_error("スキニングモデルのボーン数が多すぎます。");

	}

	BoneInfo boneInfo;
	boneInfo.name = boneName;
	boneInfo.nodeIndex = boneNodeIndex;
	boneInfo.offsetMatrix = storedOffsetMatrix;

	const UINT boneIndex = static_cast<UINT>(meshData.bones.size());
	meshData.bones.push_back(boneInfo);
	boneIndices[boneName].push_back(boneIndex);

	return boneIndex;

}

/// <summary>
/// 頂点へ骨の影響を加える。枠が埋まっていれば一番弱い影響と入れ替える。
/// </summary>
/// <param name="vertex">骨の重みを足す頂点</param>
/// <param name="boneIndex">骨の番号</param>
/// <param name="weight">骨の重み</param>
void AddVertexWeight(Vertex &vertex, UINT boneIndex, float weight) {

	if (weight <= 0.0f) {

		return;

	}

	for (UINT influenceIndex = 0; influenceIndex < MaxSkinInfluenceCount; ++influenceIndex) {

		if (vertex.boneWeights[influenceIndex] == 0.0f) {

			vertex.boneIndices[influenceIndex] = boneIndex;
			vertex.boneWeights[influenceIndex] = weight;
			return;

		}

	}

	UINT lightestIndex = 0;
	for (UINT influenceIndex = 1; influenceIndex < MaxSkinInfluenceCount; ++influenceIndex) {

		if (vertex.boneWeights[influenceIndex] < vertex.boneWeights[lightestIndex]) {

			lightestIndex = influenceIndex;

		}

	}

	if (weight > vertex.boneWeights[lightestIndex]) {

		vertex.boneIndices[lightestIndex] = boneIndex;
		vertex.boneWeights[lightestIndex] = weight;

	}

}

/// <summary>
/// 頂点の骨の重みを、合計が1になるよう割り直す。
/// </summary>
/// <param name="vertex">骨の重みを合計1にする頂点</param>
void NormalizeVertexWeights(Vertex &vertex) {

	float totalWeight = 0.0f;
	for (float weight : vertex.boneWeights) {

		totalWeight += weight;

	}

	if (totalWeight <= 0.0f) {

		vertex.boneIndices[0] = 0;
		vertex.boneWeights[0] = 1.0f;
		return;

	}

	for (float &weight : vertex.boneWeights) {

		weight /= totalWeight;

	}

}

/// <summary>
/// Assimpの階層をたどり、各骨の親の骨の番号を決める。
/// </summary>
/// <param name="node">変換対象のAssimp / Skeleton Node</param>
/// <param name="parentBoneIndex">親の骨の番号。根なら無効な番号</param>
/// <param name="boneIndices">頂点へ影響するBone Index一覧</param>
/// <param name="meshData">親を決める骨を持つMesh Data</param>
void ResolveBoneParents(const aiNode *node, int parentBoneIndex,
                        const std::unordered_map<std::string, UINT> &boneIndices, MeshData &meshData) {

	if (node == nullptr) {

		return;

	}

	int currentBoneIndex = parentBoneIndex;
	const auto boneIterator = boneIndices.find(node->mName.C_Str());
	if (boneIterator != boneIndices.end()) {

		currentBoneIndex = static_cast<int>(boneIterator->second);
		meshData.bones[currentBoneIndex].parentIndex = parentBoneIndex;

	}

	for (unsigned int childIndex = 0; childIndex < node->mNumChildren; ++childIndex) {

		ResolveBoneParents(node->mChildren[childIndex], currentBoneIndex, boneIndices, meshData);

	}

}

/// <summary>
/// 1つのModel Fileを読む間だけ使う、Skeleton Nodeの対応表とBoneの割り当て状況。
/// </summary>
struct SkinningLookup {

	// Bone名から、その名前で作ったBone番号の一覧を保持する。
	std::unordered_map<std::string, std::vector<UINT>> boneIndices;
	// Node名からSkeleton Nodeの番号を保持する。
	std::unordered_map<std::string, int> nodeIndices;
	// AssimpのNodeからSkeleton Nodeの番号を保持する。
	std::unordered_map<const aiNode *, int> nodePointerIndices;
	// Meshごとに、そのMeshを持つSkeleton Nodeの番号を保持する。見つからなければ-1。
	std::vector<int> meshNodeIndices;
	// Skeleton NodeごとのBind Poseでの全体Transformを保持する。
	std::vector<DirectX::XMMATRIX> bindGlobalTransforms;
	// Weightの無い頂点へ割り当てる固定Boneの番号を保持する。未作成ならInvalidTextureIndex。
	UINT rigidBoneIndex = InvalidTextureIndex;

};

/// <summary>
/// Assimpの読み込みFlagを返す。Skinningしない場合は、NodeのTransformを頂点へ焼き込む。
/// </summary>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <returns>ReadFileFromMemoryへ渡すFlag</returns>
unsigned int GetModelImportFlags(bool useSkinning) {

	unsigned int importFlags = aiProcess_Triangulate | aiProcess_JoinIdenticalVertices | aiProcess_GenSmoothNormals |
	                           aiProcess_CalcTangentSpace | aiProcess_ConvertToLeftHanded;
	if (useSkinning) {

		importFlags |= aiProcess_PopulateArmatureData;

	} else {

		importFlags |= aiProcess_PreTransformVertices;

	}
	return importFlags;

}

/// <summary>
/// Pack内のModel FileをAssimpで読む。読めない、またはMeshが無ければ例外にする。
/// </summary>
/// <param name="importer">読み込んだSceneを所有するImporter。Sceneを使い終わるまで生かす</param>
/// <param name="path">Pack内のModel FileのPath</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <returns>importerが所有するScene</returns>
const aiScene *ReadAssimpScene(Assimp::Importer &importer, const std::filesystem::path &path, bool useSkinning) {

	const AssetView modelAsset = AssetStore::Read(path);
	std::string extension = path.extension().string();
	if (!extension.empty() && extension.front() == '.') {

		extension.erase(extension.begin());

	}
	const aiScene *scene = importer.ReadFileFromMemory(modelAsset.data, modelAsset.size,
	                                                   GetModelImportFlags(useSkinning), extension.c_str());
	if (scene == nullptr || scene->mNumMeshes == 0) {

		const std::u8string utf8Path = path.u8string();
		std::stringstream stream;
		stream << "Assimpでモデルの読み込みに失敗しました: " << std::string(utf8Path.begin(), utf8Path.end()) << " : "
		       << importer.GetErrorString();

		throw std::runtime_error(stream.str());

	}
	return scene;

}

/// <summary>
/// AssimpのMaterialから色・光沢・Textureを読み、同じSlot名のOverrideを重ねる。
/// OverrideでTextureを指定していないSlotだけ、Model File側のTextureを探す。
/// </summary>
/// <param name="assimpMaterial">読み込むMaterial</param>
/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
/// <param name="modelDirectory">Textureを探す基準のFolder</param>
/// <returns>描画に使うMaterial</returns>
Material ReadAssimpMaterial(const aiMaterial *assimpMaterial,
                            const std::unordered_map<std::string, MaterialOverride> &materialOverrides,
                            const std::filesystem::path &modelDirectory) {

	Material material;
	const std::string materialName = GetAssimpMaterialName(assimpMaterial);
	material.sourceSlotName = CoreUtilities::ToLowerAscii(materialName);

	aiColor4D diffuseColor(1.0f, 1.0f, 1.0f, 1.0f);
	if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_DIFFUSE, &diffuseColor)) {

		StoreColor(material.constants.diffuseColor, diffuseColor);

	}
	aiColor4D ambientColor(0.25f, 0.25f, 0.25f, 1.0f);
	if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_AMBIENT, &ambientColor)) {

		StoreColor(material.constants.ambientColor, ambientColor);

	}
	aiColor4D specularColor(0.0f, 0.0f, 0.0f, 1.0f);
	if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_SPECULAR, &specularColor)) {

		StoreColor(material.constants.specularColor, specularColor);

	}
	aiColor4D emissiveColor(0.0f, 0.0f, 0.0f, 1.0f);
	if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_EMISSIVE, &emissiveColor)) {

		StoreColor(material.constants.emissiveColor, emissiveColor);

	}
	float shininess = DefaultShininess;
	if (AI_SUCCESS == aiGetMaterialFloat(assimpMaterial, AI_MATKEY_SHININESS, &shininess) && shininess > 0.0f) {

		material.constants.options[0] = shininess;

	}

	const auto materialOverride = materialOverrides.find(CoreUtilities::ToLowerAscii(materialName));
	if (materialOverride != materialOverrides.end()) {

		ModelMaterialOverrides::ApplyMaterialOverride(materialOverride->second, material);

	}

	if (material.baseTexturePath.empty()) {

		aiString texturePath;
		assimpMaterial->GetTexture(aiTextureType_DIFFUSE, 0, &texturePath);
		if (texturePath.length > 0) {

			material.baseTexturePath = FindTextureFile(modelDirectory, std::filesystem::path(texturePath.C_Str()));

		}

	}

	// 法線Mapは、Exporterによって高さMapの欄へ入るため両方を見る。
	if (material.normalTexturePath.empty()) {

		aiString normalTexturePath;
		assimpMaterial->GetTexture(aiTextureType_NORMALS, 0, &normalTexturePath);
		if (normalTexturePath.length == 0) {

			assimpMaterial->GetTexture(aiTextureType_HEIGHT, 0, &normalTexturePath);

		}
		if (normalTexturePath.length > 0) {

			material.normalTexturePath =
			    FindTextureFile(modelDirectory, std::filesystem::path(normalTexturePath.C_Str()));

		}

	}
	return material;

}

/// <summary>
/// SceneのMaterialをすべて読む。Materialが無いFileには既定のMaterialを1つ置く。
/// </summary>
/// <param name="scene">読み込んだScene</param>
/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
/// <param name="modelDirectory">Textureを探す基準のFolder</param>
/// <param name="meshData">Materialを書き込む先</param>
void ReadAssimpMaterials(const aiScene *scene, const std::unordered_map<std::string, MaterialOverride> &materialOverrides,
                         const std::filesystem::path &modelDirectory, MeshData &meshData) {

	meshData.materials.resize(scene->mNumMaterials);
	for (unsigned int materialIndex = 0; materialIndex < scene->mNumMaterials; ++materialIndex) {

		meshData.materials[materialIndex] =
		    ReadAssimpMaterial(scene->mMaterials[materialIndex], materialOverrides, modelDirectory);

	}
	if (meshData.materials.empty()) {

		meshData.materials.push_back(Material{});

	}

}

/// <summary>
/// 全Meshの頂点数と面数から、頂点とIndexの領域を先に確保する。
/// </summary>
/// <param name="scene">読み込んだScene</param>
/// <param name="meshData">確保する先</param>
void ReserveMeshGeometry(const aiScene *scene, MeshData &meshData) {

	size_t totalVertexCount = 0;
	size_t totalFaceCount = 0;
	for (unsigned int meshIndex = 0; meshIndex < scene->mNumMeshes; ++meshIndex) {

		totalVertexCount += scene->mMeshes[meshIndex]->mNumVertices;
		totalFaceCount += scene->mMeshes[meshIndex]->mNumFaces;

	}
	meshData.vertices.reserve(totalVertexCount);
	meshData.indices.reserve(totalFaceCount * 3);

}

/// <summary>
/// SceneのNodeをSkeletonとして集め、Rootの逆行列と、NodeごとのBind Poseでの全体Transformを作る。
/// </summary>
/// <param name="scene">読み込んだScene</param>
/// <param name="meshData">Skeletonを書き込む先</param>
/// <param name="lookup">Nodeの対応表を書き込む先</param>
void CollectSkeleton(const aiScene *scene, MeshData &meshData, SkinningLookup &lookup) {

	CollectSkeletonNodes(scene->mRootNode, -1, meshData.skeletonNodes, lookup.nodeIndices, lookup.nodePointerIndices,
	                     lookup.meshNodeIndices);

	const DirectX::XMMATRIX rootTransform = DirectX::XMLoadFloat4x4(&meshData.skeletonNodes.front().localTransform);
	DirectX::XMStoreFloat4x4(&meshData.rootInverseTransform, DirectX::XMMatrixInverse(nullptr, rootTransform));

	// 親は子より先に並んでいるので、前から順に親の全体Transformを掛ければよい。
	lookup.bindGlobalTransforms.resize(meshData.skeletonNodes.size());
	for (size_t nodeIndex = 0; nodeIndex < meshData.skeletonNodes.size(); ++nodeIndex) {

		const SkeletonNode &node = meshData.skeletonNodes[nodeIndex];
		lookup.bindGlobalTransforms[nodeIndex] = DirectX::XMLoadFloat4x4(&node.localTransform);
		if (node.parentIndex >= 0) {

			lookup.bindGlobalTransforms[nodeIndex] *= lookup.bindGlobalTransforms[node.parentIndex];

		}

	}

}

/// <summary>
/// Meshの頂点をModel空間（Rootを原点とする空間）へ移す行列を返す。
/// SkinningしないMeshは読み込み時にTransformを焼き込み済みなので単位行列を返す。
/// </summary>
/// <param name="meshIndex">SceneでのMeshの番号</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="meshData">Rootの逆行列を持つMeshData</param>
/// <param name="lookup">Nodeの対応表</param>
/// <returns>Model空間へ移す行列</returns>
DirectX::XMMATRIX GetMeshModelTransform(unsigned int meshIndex, bool useSkinning, const MeshData &meshData,
                                        const SkinningLookup &lookup) {

	if (!useSkinning) {

		return DirectX::XMMatrixIdentity();

	}
	if (lookup.meshNodeIndices[meshIndex] < 0) {

		throw std::runtime_error("スキニングメッシュのノードが見つかりません。");

	}
	return lookup.bindGlobalTransforms[lookup.meshNodeIndices[meshIndex]] *
	       DirectX::XMLoadFloat4x4(&meshData.rootInverseTransform);

}

/// <summary>
/// 頂点の位置・法線・接線を、Mesh固有の空間からModel空間へ移す。法線と接線は長さを1へ戻す。
/// </summary>
/// <param name="vertex">移す頂点</param>
/// <param name="meshModelTransform">Model空間へ移す行列</param>
void TransformVertexToModelSpace(Vertex &vertex, const DirectX::XMMATRIX &meshModelTransform) {

	DirectX::XMFLOAT3 sourcePosition = {vertex.position[0], vertex.position[1], vertex.position[2]};
	DirectX::XMFLOAT3 sourceNormal = {vertex.normal[0], vertex.normal[1], vertex.normal[2]};
	DirectX::XMFLOAT3 sourceTangent = {vertex.tangent[0], vertex.tangent[1], vertex.tangent[2]};
	DirectX::XMFLOAT3 transformedVector{};

	DirectX::XMStoreFloat3(&transformedVector, DirectX::XMVector3TransformCoord(
	                                               DirectX::XMLoadFloat3(&sourcePosition), meshModelTransform));
	vertex.position[0] = transformedVector.x;
	vertex.position[1] = transformedVector.y;
	vertex.position[2] = transformedVector.z;

	DirectX::XMStoreFloat3(&transformedVector, DirectX::XMVector3Normalize(DirectX::XMVector3TransformNormal(
	                                               DirectX::XMLoadFloat3(&sourceNormal), meshModelTransform)));
	vertex.normal[0] = transformedVector.x;
	vertex.normal[1] = transformedVector.y;
	vertex.normal[2] = transformedVector.z;

	DirectX::XMStoreFloat3(&transformedVector, DirectX::XMVector3Normalize(DirectX::XMVector3TransformNormal(
	                                               DirectX::XMLoadFloat3(&sourceTangent), meshModelTransform)));
	vertex.tangent[0] = transformedVector.x;
	vertex.tangent[1] = transformedVector.y;
	vertex.tangent[2] = transformedVector.z;


}

/// <summary>
/// Meshの1頂点の位置・法線・接線・色・UVを読む。無い要素は既定値のまま残す。
/// Skinningする場合は、位置・法線・接線をModel空間へ移す。
/// </summary>
/// <param name="mesh">読み込むMesh</param>
/// <param name="vertexIndex">Mesh内の頂点番号</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="meshModelTransform">Model空間へ移す行列</param>
/// <returns>読み込んだ頂点</returns>
Vertex ReadMeshVertex(const aiMesh *mesh, unsigned int vertexIndex, bool useSkinning,
                      const DirectX::XMMATRIX &meshModelTransform) {

	const aiVector3D &position = mesh->mVertices[vertexIndex];
	Vertex vertex{};
	vertex.position[0] = position.x;
	vertex.position[1] = position.y;
	vertex.position[2] = position.z;
	vertex.normal[0] = 0.0f;
	vertex.normal[1] = 1.0f;
	vertex.normal[2] = 0.0f;
	vertex.tangent[0] = 1.0f;
	vertex.tangent[1] = 0.0f;
	vertex.tangent[2] = 0.0f;
	vertex.tangent[3] = 1.0f;
	vertex.color[0] = 1.0f;
	vertex.color[1] = 1.0f;
	vertex.color[2] = 1.0f;
	vertex.color[3] = 1.0f;
	vertex.boneIndices[0] = 0;
	vertex.boneWeights[0] = useSkinning ? 0.0f : 1.0f;

	if (mesh->HasNormals()) {

		const aiVector3D &normal = mesh->mNormals[vertexIndex];
		vertex.normal[0] = normal.x;
		vertex.normal[1] = normal.y;
		vertex.normal[2] = normal.z;

	}
	// 接線の4要素目は、法線×接線と従接線の向きが揃うかで、UVの裏返りを表す符号にする。
	if (mesh->HasTangentsAndBitangents()) {

		const aiVector3D &tangent = mesh->mTangents[vertexIndex];
		const aiVector3D &bitangent = mesh->mBitangents[vertexIndex];
		vertex.tangent[0] = tangent.x;
		vertex.tangent[1] = tangent.y;
		vertex.tangent[2] = tangent.z;
		const aiVector3D sourceNormal = mesh->HasNormals() ? mesh->mNormals[vertexIndex] : aiVector3D(0.0f, 1.0f, 0.0f);
		const float tangentHandedness = (sourceNormal ^ tangent) * bitangent;
		vertex.tangent[3] = tangentHandedness < 0.0f ? -1.0f : 1.0f;

	}
	if (mesh->HasVertexColors(0)) {

		const aiColor4D &vertexColor = mesh->mColors[0][vertexIndex];
		vertex.color[0] = vertexColor.r;
		vertex.color[1] = vertexColor.g;
		vertex.color[2] = vertexColor.b;
		vertex.color[3] = vertexColor.a;

	}
	if (mesh->HasTextureCoords(0)) {

		const aiVector3D &texcoord = mesh->mTextureCoords[0][vertexIndex];
		vertex.texcoord[0] = texcoord.x;
		vertex.texcoord[1] = texcoord.y;

	}

	if (useSkinning) {

		TransformVertexToModelSpace(vertex, meshModelTransform);

	}
	return vertex;

}

/// <summary>
/// 1つのMorph Targetを、読み込み済みの頂点からの位置と法線の差として読む。
/// Morph側に位置や法線が無い頂点は、差を0にする。
/// </summary>
/// <param name="mesh">Morph Targetを持つMesh</param>
/// <param name="animMesh">読み込むMorph Target</param>
/// <param name="morphIndex">Mesh内でのMorph Targetの番号</param>
/// <param name="baseVertex">このMeshの最初の頂点の、MeshData内での番号</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="meshModelTransform">Model空間へ移す行列</param>
/// <param name="meshData">読み込み済みの頂点を持つMeshData</param>
/// <returns>頂点ごとの差を持つMorph Target</returns>
MorphTarget ReadMorphTarget(const aiMesh *mesh, const aiAnimMesh *animMesh, unsigned int morphIndex,
                            std::uint32_t baseVertex, bool useSkinning, const DirectX::XMMATRIX &meshModelTransform,
                            const MeshData &meshData) {

	if (animMesh == nullptr || animMesh->mNumVertices != mesh->mNumVertices) {

		throw std::runtime_error("モーフの対象の頂点数がメッシュと一致しません。");

	}

	MorphTarget morphTarget;
	morphTarget.name = GetMorphTargetName(mesh, animMesh, morphIndex);
	morphTarget.vertexDeltas.resize(mesh->mNumVertices);
	for (unsigned int vertexIndex = 0; vertexIndex < mesh->mNumVertices; ++vertexIndex) {

		const Vertex &baseVertexData = meshData.vertices[baseVertex + vertexIndex];
		DirectX::XMFLOAT3 targetPosition = {baseVertexData.position[0], baseVertexData.position[1],
		                                    baseVertexData.position[2]};
		DirectX::XMFLOAT3 targetNormal = {baseVertexData.normal[0], baseVertexData.normal[1], baseVertexData.normal[2]};

		if (animMesh->mVertices != nullptr) {

			targetPosition = {animMesh->mVertices[vertexIndex].x, animMesh->mVertices[vertexIndex].y,
			                  animMesh->mVertices[vertexIndex].z};
			if (useSkinning) {

				DirectX::XMStoreFloat3(&targetPosition, DirectX::XMVector3TransformCoord(
				                                            DirectX::XMLoadFloat3(&targetPosition), meshModelTransform));

			}

		}
		if (animMesh->mNormals != nullptr) {

			targetNormal = {animMesh->mNormals[vertexIndex].x, animMesh->mNormals[vertexIndex].y,
			                animMesh->mNormals[vertexIndex].z};
			if (useSkinning) {

				DirectX::XMStoreFloat3(&targetNormal, DirectX::XMVector3Normalize(DirectX::XMVector3TransformNormal(
				                                          DirectX::XMLoadFloat3(&targetNormal), meshModelTransform)));

			}

		}

		MorphVertexDelta &vertexDelta = morphTarget.vertexDeltas[vertexIndex];
		vertexDelta.position = {targetPosition.x - baseVertexData.position[0],
		                        targetPosition.y - baseVertexData.position[1],
		                        targetPosition.z - baseVertexData.position[2]};
		vertexDelta.normal = {targetNormal.x - baseVertexData.normal[0], targetNormal.y - baseVertexData.normal[1],
		                      targetNormal.z - baseVertexData.normal[2]};

	}
	return morphTarget;

}

/// <summary>
/// MeshのMorph Targetをすべて読み、1つのSetとしてMeshDataへ追加する。名前の一覧には初出の名前だけを足す。
/// </summary>
/// <param name="mesh">Morph Targetを持つMesh</param>
/// <param name="baseVertex">このMeshの最初の頂点の、MeshData内での番号</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="meshModelTransform">Model空間へ移す行列</param>
/// <param name="meshData">追加する先</param>
/// <returns>追加したSetの番号</returns>
int ReadMorphTargetSet(const aiMesh *mesh, std::uint32_t baseVertex, bool useSkinning,
                       const DirectX::XMMATRIX &meshModelTransform, MeshData &meshData) {

	MorphTargetSet morphTargetSet;
	morphTargetSet.vertexOffset = baseVertex;
	morphTargetSet.vertexCount = mesh->mNumVertices;
	morphTargetSet.targets.reserve(mesh->mNumAnimMeshes);
	for (unsigned int morphIndex = 0; morphIndex < mesh->mNumAnimMeshes; ++morphIndex) {

		MorphTarget morphTarget = ReadMorphTarget(mesh, mesh->mAnimMeshes[morphIndex], morphIndex, baseVertex,
		                                          useSkinning, meshModelTransform, meshData);
		if (std::find(meshData.morphTargetNames.begin(), meshData.morphTargetNames.end(), morphTarget.name) ==
		    meshData.morphTargetNames.end()) {

			meshData.morphTargetNames.push_back(morphTarget.name);

		}
		morphTargetSet.targets.push_back(std::move(morphTarget));

	}

	const int morphTargetSetIndex = static_cast<int>(meshData.morphTargetSets.size());
	meshData.morphTargetSets.push_back(std::move(morphTargetSet));
	return morphTargetSetIndex;

}

/// <summary>
/// Boneが動かすSkeleton Nodeの番号を返す。AssimpのNodeで引けなければ、Bone名で引く。
/// </summary>
/// <param name="bone">対象のBone</param>
/// <param name="lookup">Nodeの対応表</param>
/// <returns>Skeleton Nodeの番号</returns>
int FindBoneNodeIndex(const aiBone *bone, const SkinningLookup &lookup) {

	if (bone->mNode != nullptr) {

		const auto nodePointerIterator = lookup.nodePointerIndices.find(bone->mNode);
		if (nodePointerIterator != lookup.nodePointerIndices.end()) {

			return nodePointerIterator->second;

		}

	}
	const auto nodeIterator = lookup.nodeIndices.find(bone->mName.C_Str());
	if (nodeIterator == lookup.nodeIndices.end()) {

		throw std::runtime_error("ボーンのノードが見つかりません: " + std::string(bone->mName.C_Str()));

	}
	return nodeIterator->second;

}

/// <summary>
/// MeshのBoneを登録し、各Boneの頂点Weightをこのメッシュの頂点へ足す。範囲外の頂点番号は無視する。
/// </summary>
/// <param name="mesh">Boneを持つMesh</param>
/// <param name="baseVertex">このMeshの最初の頂点の、MeshData内での番号</param>
/// <param name="meshModelTransform">Model空間へ移す行列</param>
/// <param name="meshData">BoneとWeightを書き込む先</param>
/// <param name="lookup">Nodeの対応表とBoneの割り当て状況</param>
void ReadBoneWeights(const aiMesh *mesh, std::uint32_t baseVertex, const DirectX::XMMATRIX &meshModelTransform,
                     MeshData &meshData, SkinningLookup &lookup) {

	for (unsigned int boneIndex = 0; boneIndex < mesh->mNumBones; ++boneIndex) {

		const aiBone *bone = mesh->mBones[boneIndex];
		const UINT targetBoneIndex = GetOrCreateBoneIndex(meshData, lookup.boneIndices, bone,
		                                                  FindBoneNodeIndex(bone, lookup), meshModelTransform);
		for (unsigned int weightIndex = 0; weightIndex < bone->mNumWeights; ++weightIndex) {

			const aiVertexWeight &vertexWeight = bone->mWeights[weightIndex];
			const std::uint32_t targetVertexIndex = baseVertex + static_cast<std::uint32_t>(vertexWeight.mVertexId);
			if (targetVertexIndex >= meshData.vertices.size()) {

				continue;

			}
			AddVertexWeight(meshData.vertices[targetVertexIndex], targetBoneIndex, vertexWeight.mWeight);

		}

	}

}

/// <summary>
/// 頂点のBone Weightの合計を返す。
/// </summary>
/// <param name="vertex">対象の頂点</param>
/// <returns>Weightの合計</returns>
float GetTotalBoneWeight(const Vertex &vertex) {

	float totalWeight = 0.0f;
	for (float weight : vertex.boneWeights) {

		totalWeight += weight;

	}
	return totalWeight;

}

/// <summary>
/// このMeshでWeightが1つも無い頂点を、固定Boneへ全量で割り当てる。固定Boneは最初に必要になった時に1つだけ作る。
/// </summary>
/// <param name="baseVertex">このMeshの最初の頂点の、MeshData内での番号</param>
/// <param name="meshData">頂点とBoneを持つMeshData</param>
/// <param name="lookup">固定Boneの番号を保持する対応表</param>
void AssignRigidBoneToUnweightedVertices(std::uint32_t baseVertex, MeshData &meshData, SkinningLookup &lookup) {

	const auto first = meshData.vertices.begin() + baseVertex;
	const bool needsRigidBone =
	    std::any_of(first, meshData.vertices.end(), [](const Vertex &vertex) { return GetTotalBoneWeight(vertex) <= 0.0f; });
	if (!needsRigidBone) {

		return;

	}
	if (lookup.rigidBoneIndex == InvalidTextureIndex) {

		lookup.rigidBoneIndex = CreateRigidBone(meshData);

	}
	for (std::uint32_t vertexIndex = baseVertex; vertexIndex < meshData.vertices.size(); ++vertexIndex) {

		Vertex &vertex = meshData.vertices[vertexIndex];
		if (GetTotalBoneWeight(vertex) <= 0.0f) {

			vertex.boneIndices[0] = lookup.rigidBoneIndex;
			vertex.boneWeights[0] = 1.0f;

		}

	}

}

/// <summary>
/// Meshの三角形をIndexへ追加し、空でなければSub Meshとして登録する。
/// </summary>
/// <param name="mesh">面を持つMesh</param>
/// <param name="baseVertex">このMeshの最初の頂点の、MeshData内での番号</param>
/// <param name="materialIndex">Sub Meshが使うMaterialの番号</param>
/// <param name="morphTargetSetIndex">Sub Meshが使うMorph Target Setの番号。無ければ-1</param>
/// <param name="meshData">追加する先</param>
void AppendMeshFaces(const aiMesh *mesh, std::uint32_t baseVertex, UINT materialIndex, int morphTargetSetIndex,
                     MeshData &meshData) {

	SubMesh subMesh;
	subMesh.startIndex = static_cast<UINT>(meshData.indices.size());
	subMesh.materialIndex = materialIndex;
	subMesh.morphTargetSetIndex = morphTargetSetIndex;
	for (unsigned int faceIndex = 0; faceIndex < mesh->mNumFaces; ++faceIndex) {

		const aiFace &face = mesh->mFaces[faceIndex];
		if (face.mNumIndices != 3) {

			throw std::runtime_error("Assimpが三角形以外の面を読み込みました。");

		}
		for (unsigned int index = 0; index < face.mNumIndices; ++index) {

			meshData.indices.push_back(baseVertex + static_cast<std::uint32_t>(face.mIndices[index]));

		}

	}
	subMesh.indexCount = static_cast<UINT>(meshData.indices.size()) - subMesh.startIndex;
	if (subMesh.indexCount > 0) {

		meshData.subMeshes.push_back(subMesh);

	}

}

/// <summary>
/// 1つのMeshの頂点・Morph Target・Bone Weight・面をMeshDataの末尾へ追加する。
/// </summary>
/// <param name="scene">読み込んだScene</param>
/// <param name="meshIndex">SceneでのMeshの番号</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useMorphTargets">Morph Target機能を有効にする場合はtrue</param>
/// <param name="meshData">追加する先</param>
/// <param name="lookup">Nodeの対応表とBoneの割り当て状況</param>
void AppendMesh(const aiScene *scene, unsigned int meshIndex, bool useSkinning, bool useMorphTargets,
                MeshData &meshData, SkinningLookup &lookup) {

	const aiMesh *mesh = scene->mMeshes[meshIndex];
	const DirectX::XMMATRIX meshModelTransform = GetMeshModelTransform(meshIndex, useSkinning, meshData, lookup);
	const std::uint32_t baseVertex = static_cast<std::uint32_t>(meshData.vertices.size());
	const UINT materialIndex = mesh->mMaterialIndex < meshData.materials.size() ? mesh->mMaterialIndex : 0;
	for (unsigned int vertexIndex = 0; vertexIndex < mesh->mNumVertices; ++vertexIndex) {

		meshData.vertices.push_back(ReadMeshVertex(mesh, vertexIndex, useSkinning, meshModelTransform));

	}

	int morphTargetSetIndex = -1;
	if (useMorphTargets && mesh->mNumAnimMeshes > 0) {

		morphTargetSetIndex = ReadMorphTargetSet(mesh, baseVertex, useSkinning, meshModelTransform, meshData);

	}
	if (useSkinning) {

		ReadBoneWeights(mesh, baseVertex, meshModelTransform, meshData, lookup);
		AssignRigidBoneToUnweightedVertices(baseVertex, meshData, lookup);

	}
	AppendMeshFaces(mesh, baseVertex, materialIndex, morphTargetSetIndex, meshData);

}

/// <summary>
/// 全Meshを読んだ後に、Boneの残りのNode番号・Weightの正規化・親Bone・Animation Clipを確定する。
/// Boneが1つも無いModelには、動かないRoot Boneを1つ置く。
/// </summary>
/// <param name="scene">読み込んだScene</param>
/// <param name="meshData">確定する先</param>
/// <param name="lookup">Nodeの対応表</param>
void FinishSkeleton(const aiScene *scene, MeshData &meshData, const SkinningLookup &lookup) {

	for (BoneInfo &bone : meshData.bones) {

		if (bone.name == "RigidMesh" || bone.nodeIndex >= 0) {

			continue;

		}
		const auto nodeIterator = lookup.nodeIndices.find(bone.name);
		if (nodeIterator == lookup.nodeIndices.end()) {

			throw std::runtime_error("ボーンのノードが見つかりません: " + bone.name);

		}
		bone.nodeIndex = nodeIterator->second;

	}
	for (Vertex &vertex : meshData.vertices) {

		NormalizeVertexWeights(vertex);

	}
	if (meshData.bones.empty()) {

		BoneInfo boneInfo;
		boneInfo.name = "Root";
		DirectX::XMStoreFloat4x4(&boneInfo.offsetMatrix, DirectX::XMMatrixIdentity());
		meshData.bones.push_back(boneInfo);

	}

	// 同じ名前のBoneが複数あるModelでは、最初に作ったBoneを親子関係の基準にする。
	std::unordered_map<std::string, UINT> firstBoneIndices;
	for (UINT boneIndex = 0; boneIndex < meshData.bones.size(); ++boneIndex) {

		const BoneInfo &bone = meshData.bones[boneIndex];
		if (bone.nodeIndex >= 0) {

			firstBoneIndices.emplace(bone.name, boneIndex);

		}

	}
	ResolveBoneParents(scene->mRootNode, -1, firstBoneIndices, meshData);
	LoadAnimationClips(scene, lookup.nodeIndices, meshData);

}

/// <summary>
/// 全頂点を囲む箱の最小と最大を返す。
/// </summary>
/// <param name="meshData">対象のMeshData</param>
/// <param name="minPosition">最小の座標を書き込む先</param>
/// <param name="maxPosition">最大の座標を書き込む先</param>
void GetVertexBounds(const MeshData &meshData, DirectX::XMFLOAT3 &minPosition, DirectX::XMFLOAT3 &maxPosition) {

	minPosition = {std::numeric_limits<float>::max(), std::numeric_limits<float>::max(),
	               std::numeric_limits<float>::max()};
	maxPosition = {std::numeric_limits<float>::lowest(), std::numeric_limits<float>::lowest(),
	               std::numeric_limits<float>::lowest()};
	for (const Vertex &vertex : meshData.vertices) {

		minPosition.x = std::min(minPosition.x, vertex.position[0]);
		minPosition.y = std::min(minPosition.y, vertex.position[1]);
		minPosition.z = std::min(minPosition.z, vertex.position[2]);
		maxPosition.x = std::max(maxPosition.x, vertex.position[0]);
		maxPosition.y = std::max(maxPosition.y, vertex.position[1]);
		maxPosition.z = std::max(maxPosition.z, vertex.position[2]);

	}

}

/// <summary>
/// 頂点・Bone・Morphの差を、配置に使う空間へ揃える。
/// 単位の指定が無ければ、箱の中心を原点へ移して最大辺をNormalizedModelMaxExtentへ合わせる。
/// 指定があれば原点を保ち、その倍率だけ掛ける。
/// </summary>
/// <param name="meshData">揃える対象</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="sourceUnitScale">0なら頂点の範囲の中心を原点にして大きさを揃え、正の値なら原点を保ってこの倍率で単位を変換する</param>
void NormalizeModelSpace(MeshData &meshData, bool useSkinning, float sourceUnitScale) {

	DirectX::XMFLOAT3 minPosition{};
	DirectX::XMFLOAT3 maxPosition{};
	GetVertexBounds(meshData, minPosition, maxPosition);

	const DirectX::XMFLOAT3 center = sourceUnitScale > 0 ? DirectX::XMFLOAT3{}
	                                                     : DirectX::XMFLOAT3{(minPosition.x + maxPosition.x) * 0.5f,
	                                                                         (minPosition.y + maxPosition.y) * 0.5f,
	                                                                         (minPosition.z + maxPosition.z) * 0.5f};
	const float maxExtent =
	    std::max({maxPosition.x - minPosition.x, maxPosition.y - minPosition.y, maxPosition.z - minPosition.z});
	const float scale =
	    sourceUnitScale > 0 ? sourceUnitScale : (maxExtent > 0.0f ? NormalizedModelMaxExtent / maxExtent : 1.0f);
	const DirectX::XMMATRIX normalizationTransform =
	    DirectX::XMMatrixTranslation(-center.x, -center.y, -center.z) * DirectX::XMMatrixScaling(scale, scale, scale);
	DirectX::XMStoreFloat4x4(&meshData.normalizationTransform, normalizationTransform);

	// Boneの逆Bind行列は元の空間の頂点を受け取るので、揃えた空間からの逆変換を前に掛ける。
	if (useSkinning) {

		const DirectX::XMMATRIX inverseNormalizationTransform = DirectX::XMMatrixInverse(nullptr, normalizationTransform);
		for (BoneInfo &bone : meshData.bones) {

			if (bone.nodeIndex < 0) {

				continue;

			}
			DirectX::XMStoreFloat4x4(&bone.offsetMatrix,
			                         inverseNormalizationTransform * DirectX::XMLoadFloat4x4(&bone.offsetMatrix));

		}

	}
	for (Vertex &vertex : meshData.vertices) {

		vertex.position[0] = (vertex.position[0] - center.x) * scale;
		vertex.position[1] = (vertex.position[1] - center.y) * scale;
		vertex.position[2] = (vertex.position[2] - center.z) * scale;

	}
	for (MorphTargetSet &morphTargetSet : meshData.morphTargetSets) {

		for (MorphTarget &morphTarget : morphTargetSet.targets) {

			for (MorphVertexDelta &vertexDelta : morphTarget.vertexDeltas) {

				vertexDelta.position.x *= scale;
				vertexDelta.position.y *= scale;
				vertexDelta.position.z *= scale;

			}

		}

	}
	meshData.boundsMinY = (minPosition.y - center.y) * scale;

}

} // namespace

/// <summary>
/// Model FileをAssimpで読み、Material・頂点・Skeleton・Animation・Morphを持つMeshDataへ変換する。
/// </summary>
/// <param name="path">Pack内のModel FileのPath</param>
/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useMorphTargets">Morph Target機能を有効にする場合はtrue。Skinningも必要</param>
/// <param name="sourceUnitScale">0なら頂点の範囲の中心を原点にして大きさを揃え、正の値なら原点を保ってこの倍率で単位を変換する</param>
/// <returns>読み込んだModel</returns>
MeshData ModelLoader::LoadModelFile(const std::filesystem::path &path,
                                    const std::unordered_map<std::string, MaterialOverride> &materialOverrides,
                                    bool useSkinning, bool useMorphTargets, float sourceUnitScale) {

	if (useMorphTargets && !useSkinning) {

		throw std::runtime_error("現在のメッシュ描画経路ではモーフの対象を使うのにスキニングが必要です。");

	}

	Assimp::Importer importer;
	const aiScene *scene = ReadAssimpScene(importer, path, useSkinning);
	MeshData meshData;
	ReadAssimpMaterials(scene, materialOverrides, path.parent_path(), meshData);
	ReserveMeshGeometry(scene, meshData);

	SkinningLookup lookup;
	lookup.meshNodeIndices.assign(scene->mNumMeshes, -1);
	if (useSkinning) {

		CollectSkeleton(scene, meshData, lookup);

	}
	for (unsigned int meshIndex = 0; meshIndex < scene->mNumMeshes; ++meshIndex) {

		AppendMesh(scene, meshIndex, useSkinning, useMorphTargets, meshData, lookup);

	}
	if (meshData.vertices.empty() || meshData.indices.empty()) {

		throw std::runtime_error("Assimpが空のメッシュを読み込みました。");

	}
	if (useSkinning) {

		FinishSkeleton(scene, meshData, lookup);

	}
	NormalizeModelSpace(meshData, useSkinning, sourceUnitScale);
	return meshData;

}
