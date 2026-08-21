#include "pch.h"

#include "JsonHelpers.h"
#include "ModelLoader.h"

using Json = nlohmann::json;

namespace{

constexpr float NormalizedModelMaxExtent = 1.5f;
constexpr double DefaultAnimationTicksPerSecond = 25.0;

std::string ToLowerString(std::string text){

	for (char& character : text){

		character = static_cast<char>(std::tolower(static_cast<unsigned char>(character)));

	}

	return text;

}

std::filesystem::path PathFromUtf8(const std::string& text){

	std::u8string utf8Text;
	utf8Text.reserve(text.size());
	for (const unsigned char character : text){

		utf8Text.push_back(static_cast<char8_t>(character));

	}

	return std::filesystem::path(utf8Text);

}

std::string PathToUtf8String(const std::filesystem::path& path){

	const std::u8string utf8Path = path.u8string();
	return std::string(utf8Path.begin(), utf8Path.end());

}

std::filesystem::path FindTextureFile(
	const std::filesystem::path& modelDirectory,
	const std::filesystem::path& texturePath){

	if (texturePath.empty()){

		return {};

	}

	const std::filesystem::path directPath = texturePath.is_absolute()
		? texturePath
		: modelDirectory / texturePath;
	if (std::filesystem::exists(directPath)){

		return directPath;

	}

	const std::string targetName = ToLowerString(texturePath.filename().string());
	for (const std::filesystem::directory_entry& entry : std::filesystem::recursive_directory_iterator(modelDirectory)){

		if (!entry.is_regular_file()){

			continue;

		}

		const std::string entryName = ToLowerString(entry.path().filename().string());
		if (entryName == targetName){

			return entry.path();

		}

	}

	return {};

}

void StoreColor(float destination[4], const aiColor4D& color){

	destination[0] = color.r;
	destination[1] = color.g;
	destination[2] = color.b;
	destination[3] = color.a;

}

std::string GetAssimpMaterialName(const aiMaterial* material){

	aiString name;
	if (AI_SUCCESS == material->Get(AI_MATKEY_NAME, name)){

		return name.C_Str();

	}

	return {};

}

std::string GetMorphTargetName(
	const aiMesh* mesh,
	const aiAnimMesh* animMesh,
	unsigned int morphIndex){

	std::string name = animMesh->mName.C_Str();
	if (name.empty()){

		name = std::string(mesh->mName.C_Str()) + "_Morph_" + std::to_string(morphIndex);

	}

	const size_t separatorPosition = name.find('.');
	if (separatorPosition != std::string::npos &&
		name.substr(0, separatorPosition) == name.substr(separatorPosition + 1)){

		name.erase(separatorPosition);

	}

	return name;

}

bool TryReadBlendMode(const Json& json, const char* key, BlendMode& destination){

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_string()){

		return false;

	}

	const std::string blendMode = ToLowerString(iterator->get<std::string>());
	if (blendMode == "opaque"){

		destination = BlendMode::Opaque;
		return true;

	}

	if (blendMode == "transparent"){

		destination = BlendMode::Transparent;
		return true;

	}

	throw std::runtime_error("Unknown blendMode: " + iterator->get<std::string>());

}

DefaultModelType ParseDefaultModelType(const std::string& value){

	const std::string defaultModel = ToLowerString(value);
	if (defaultModel == "cube"){

		return DefaultModelType::Cube;

	}

	if (defaultModel == "capsule"){

		return DefaultModelType::Capsule;

	}

	throw std::runtime_error("Unknown defaultModel: " + value);

}

PhysicsBodyType ParsePhysicsBodyType(const std::string& value){

	const std::string bodyType = ToLowerString(value);
	if (bodyType == "none"){

		return PhysicsBodyType::None;

	}

	if (bodyType == "static"){

		return PhysicsBodyType::Static;

	}

	if (bodyType == "dynamic"){

		return PhysicsBodyType::Dynamic;

	}

	if (bodyType == "kinematic"){

		return PhysicsBodyType::Kinematic;

	}

	throw std::runtime_error("Unknown physics bodyType: " + value);

}

PhysicsShapeType ParsePhysicsShapeType(const std::string& value){

	const std::string shapeType = ToLowerString(value);
	if (shapeType == "box"){

		return PhysicsShapeType::Box;

	}

	if (shapeType == "capsule"){

		return PhysicsShapeType::Capsule;

	}

	throw std::runtime_error("Unknown physics shape: " + value);

}

SwayColliderGroup ParseSwayColliderGroup(const std::string& value){

	const std::string group = ToLowerString(value);
	if (group == "head"){

		return SwayColliderGroup::Head;

	}

	if (group == "body"){

		return SwayColliderGroup::Body;

	}

	throw std::runtime_error("Unknown sway collider group: " + value);

}

void ReadPhysicsSettings(const Json& modelJson, PhysicsSettings& settings){

	const auto physics = modelJson.find("physics");
	if (physics == modelJson.end()){

		return;

	}

	if (!physics->is_object()){

		throw std::runtime_error("Model physics must be an object.");

	}

	std::string bodyType;
	if (JsonHelpers::TryReadString(*physics, "bodyType", bodyType)){

		settings.bodyType = ParsePhysicsBodyType(bodyType);

	}

	JsonHelpers::TryReadFloat(*physics, "density", settings.density);
	JsonHelpers::TryReadFloat3(*physics, "size", settings.size);
	std::string shapeType;
	if (JsonHelpers::TryReadString(*physics, "shape", shapeType)){

		settings.shapeType = ParsePhysicsShapeType(shapeType);

	}

	JsonHelpers::TryReadBool(*physics, "trigger", settings.isTrigger);
	JsonHelpers::TryReadBool(*physics, "debugDraw", settings.debugDraw);
	JsonHelpers::TryReadBool(*physics, "disableGravity", settings.disableGravity);
	JsonHelpers::TryReadBool(*physics, "disableCollision", settings.disableCollision);

}

void ReadSwayChains(const Json& modelJson, std::vector<SwayChainSettings>& swayChains){

	const auto swayChainsJson = modelJson.find("swayChains");
	if (swayChainsJson == modelJson.end()){

		return;

	}

	if (!swayChainsJson->is_array()){

		throw std::runtime_error("Model swayChains must be an array.");

	}
	swayChains.clear();

	for (const Json& chainJson : *swayChainsJson){

		if (!chainJson.is_object()){

			throw std::runtime_error("Each swayChains entry must be an object.");

		}

		SwayChainSettings settings;
		if (!JsonHelpers::TryReadString(chainJson, "attachBone", settings.attachBoneName) ||
			settings.attachBoneName.empty()){

			throw std::runtime_error("swayChains entry needs attachBone.");

		}

		const auto bonesJson = chainJson.find("bones");
		if (bonesJson == chainJson.end() || !bonesJson->is_array() || bonesJson->empty()){

			throw std::runtime_error("swayChains entry needs a non-empty bones array.");

		}

		for (const Json& boneJson : *bonesJson){

			SwayBoneSettings boneSettings;
			if (boneJson.is_string()){

				boneSettings.boneName = boneJson.get<std::string>();

			}
			else if (boneJson.is_object()){

				if (!JsonHelpers::TryReadString(
					boneJson,
					"name",
					boneSettings.boneName) ||
					boneSettings.boneName.empty()){

					throw std::runtime_error("swayChains bone object needs name.");

				}

				const auto ignoreCollidersJson = boneJson.find("ignoreColliders");
				if (ignoreCollidersJson != boneJson.end()){

					if (!ignoreCollidersJson->is_array()){

						throw std::runtime_error(
							"swayChains bone ignoreColliders must be an array.");

					}

					for (const Json& colliderJson : *ignoreCollidersJson){

						if (!colliderJson.is_string()){

							throw std::runtime_error(
								"swayChains bone ignoreColliders entries must be strings.");

						}

						boneSettings.ignoredColliderNames.push_back(
							colliderJson.get<std::string>());

					}

				}

			}
			else{

				throw std::runtime_error(
					"swayChains bones entries must be strings or objects.");

			}

			if (boneSettings.boneName.empty()){

				throw std::runtime_error("swayChains bone name must not be empty.");

			}

			settings.bones.push_back(std::move(boneSettings));

		}

		std::string shapeType;
		if (JsonHelpers::TryReadString(chainJson, "shape", shapeType)){

			settings.shapeType = ParsePhysicsShapeType(shapeType);

		}

		JsonHelpers::TryReadFloat3(chainJson, "size", settings.size);
		JsonHelpers::TryReadFloat(chainJson, "density", settings.density);
		JsonHelpers::TryReadFloat(chainJson, "driveStiffness", settings.driveStiffness);
		JsonHelpers::TryReadFloat(chainJson, "driveDamping", settings.driveDamping);
		JsonHelpers::TryReadFloat(chainJson, "linearDamping", settings.linearDamping);
		JsonHelpers::TryReadFloat(chainJson, "angularDamping", settings.angularDamping);
		JsonHelpers::TryReadFloat(chainJson, "gravityScale", settings.gravityScale);
		JsonHelpers::TryReadFloat(chainJson, "twistLimit", settings.twistLimit);
		JsonHelpers::TryReadFloat(chainJson, "swingLimit", settings.swingLimit);
		JsonHelpers::TryReadBool(
			chainJson,
			"collideWithHeadCollider",
			settings.collideWithHeadCollider);
		JsonHelpers::TryReadBool(
			chainJson,
			"collideWithBodyCollider",
			settings.collideWithBodyCollider);
		JsonHelpers::TryReadBool(chainJson, "debugDraw", settings.debugDraw);
		if (settings.size.x <= 0.0f ||
			settings.size.y <= 0.0f ||
			settings.size.z <= 0.0f ||
			settings.density <= 0.0f ||
			settings.driveStiffness < 0.0f ||
			settings.driveDamping < 0.0f ||
			settings.linearDamping < 0.0f ||
			settings.angularDamping < 0.0f ||
			settings.gravityScale < 0.0f ||
			settings.twistLimit <= 0.0f ||
			settings.twistLimit >= DirectX::XM_PI ||
			settings.swingLimit <= 0.0f ||
			settings.swingLimit >= DirectX::XM_PI){

			throw std::runtime_error("swayChains contains an invalid physical value.");

		}
		swayChains.push_back(std::move(settings));

	}

}

void ReadSwayColliders(
	const Json& modelJson,
	std::vector<SwayColliderSettings>& swayColliders){

	const auto swayCollidersJson = modelJson.find("swayColliders");
	if (swayCollidersJson == modelJson.end()){

		return;

	}

	if (!swayCollidersJson->is_array()){

		throw std::runtime_error("Model swayColliders must be an array.");

	}
	swayColliders.clear();

	for (const Json& colliderJson : *swayCollidersJson){

		if (!colliderJson.is_object()){

			throw std::runtime_error("Each swayColliders entry must be an object.");

		}

		SwayColliderSettings settings;
		if (!JsonHelpers::TryReadString(colliderJson, "bone", settings.boneName) ||
			settings.boneName.empty()){

			throw std::runtime_error("swayColliders entry needs bone.");

		}
		if (!JsonHelpers::TryReadString(colliderJson, "name", settings.name)){

			settings.name = settings.boneName;

		}
		if (settings.name.empty()){

			throw std::runtime_error("swayColliders entry contains an empty name.");

		}

		std::string group;
		if (JsonHelpers::TryReadString(colliderJson, "group", group)){

			settings.group = ParseSwayColliderGroup(group);

		}

		std::string shapeType;
		if (JsonHelpers::TryReadString(colliderJson, "shape", shapeType)){

			settings.shapeType = ParsePhysicsShapeType(shapeType);

		}

		JsonHelpers::TryReadFloat3(colliderJson, "localPosition", settings.localPosition);
		JsonHelpers::TryReadFloat3(colliderJson, "size", settings.size);
		JsonHelpers::TryReadBool(colliderJson, "debugDraw", settings.debugDraw);
		if (settings.size.x <= 0.0f ||
			settings.size.y <= 0.0f ||
			settings.size.z <= 0.0f){

			throw std::runtime_error("swayColliders contains an invalid size.");

		}
		swayColliders.push_back(std::move(settings));

	}

}

Vertex CreateCubeVertex(
	float x,
	float y,
	float z,
	float normalX,
	float normalY,
	float normalZ,
	float tangentX,
	float tangentY,
	float tangentZ,
	float u,
	float v){

	Vertex vertex{};
	vertex.position[0] = x;
	vertex.position[1] = y;
	vertex.position[2] = z;
	vertex.color[0] = 1.0f;
	vertex.color[1] = 1.0f;
	vertex.color[2] = 1.0f;
	vertex.color[3] = 1.0f;
	vertex.normal[0] = normalX;
	vertex.normal[1] = normalY;
	vertex.normal[2] = normalZ;
	vertex.tangent[0] = tangentX;
	vertex.tangent[1] = tangentY;
	vertex.tangent[2] = tangentZ;
	vertex.texcoord[0] = u;
	vertex.texcoord[1] = v;
	vertex.boneIndices[0] = 0;
	vertex.boneWeights[0] = 1.0f;

	return vertex;

}

Vertex CreateCapsuleVertex(
	float x,
	float y,
	float z,
	float normalX,
	float normalY,
	float normalZ,
	float tangentX,
	float tangentZ,
	float u,
	float v){

	Vertex vertex{};
	vertex.position[0] = x;
	vertex.position[1] = y;
	vertex.position[2] = z;
	vertex.color[0] = 1.0f;
	vertex.color[1] = 1.0f;
	vertex.color[2] = 1.0f;
	vertex.color[3] = 1.0f;
	vertex.normal[0] = normalX;
	vertex.normal[1] = normalY;
	vertex.normal[2] = normalZ;
	vertex.tangent[0] = tangentX;
	vertex.tangent[1] = 0.0f;
	vertex.tangent[2] = tangentZ;
	vertex.texcoord[0] = u;
	vertex.texcoord[1] = v;
	vertex.boneIndices[0] = 0;
	vertex.boneWeights[0] = 1.0f;

	return vertex;

}

DirectX::XMFLOAT4X4 ConvertAssimpMatrix(const aiMatrix4x4& matrix){

	return {
		matrix.a1, matrix.b1, matrix.c1, matrix.d1,
		matrix.a2, matrix.b2, matrix.c2, matrix.d2,
		matrix.a3, matrix.b3, matrix.c3, matrix.d3,
		matrix.a4, matrix.b4, matrix.c4, matrix.d4
	};

}

void CollectSkeletonNodes(
	const aiNode* node,
	int parentIndex,
	std::vector<SkeletonNode>& skeletonNodes,
	std::unordered_map<std::string, int>& nodeIndices,
	std::unordered_map<const aiNode*, int>& nodePointerIndices,
	std::vector<int>& meshNodeIndices){

	if (node == nullptr){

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

	for (unsigned int meshIndex = 0; meshIndex < node->mNumMeshes; ++meshIndex){

		const unsigned int targetMeshIndex = node->mMeshes[meshIndex];
		if (targetMeshIndex < meshNodeIndices.size()){

			meshNodeIndices[targetMeshIndex] = nodeIndex;

		}

	}

	for (unsigned int childIndex = 0; childIndex < node->mNumChildren; ++childIndex){

		CollectSkeletonNodes(
			node->mChildren[childIndex],
			nodeIndex,
			skeletonNodes,
			nodeIndices,
			nodePointerIndices,
			meshNodeIndices);

	}

}

AnimationVectorKey ConvertAnimationVectorKey(const aiVectorKey& key){

	AnimationVectorKey convertedKey;
	convertedKey.time = key.mTime;
	convertedKey.value = { key.mValue.x, key.mValue.y, key.mValue.z };
	return convertedKey;

}

AnimationQuaternionKey ConvertAnimationQuaternionKey(const aiQuatKey& key){

	AnimationQuaternionKey convertedKey;
	convertedKey.time = key.mTime;
	convertedKey.value = {
		key.mValue.x,
		key.mValue.y,
		key.mValue.z,
		key.mValue.w
	};
	return convertedKey;

}

void LoadAnimationClips(
	const aiScene* scene,
	const std::unordered_map<std::string, int>& nodeIndices,
	MeshData& meshData){

	for (unsigned int animationIndex = 0;
		animationIndex < scene->mNumAnimations;
		++animationIndex){

		const aiAnimation* animation = scene->mAnimations[animationIndex];
		if (animation == nullptr || animation->mDuration <= 0.0){

			continue;

		}

		AnimationClip clip;
		clip.name = animation->mName.C_Str();
		clip.durationTicks = animation->mDuration;
		clip.ticksPerSecond = animation->mTicksPerSecond > 0.0
			? animation->mTicksPerSecond
			: DefaultAnimationTicksPerSecond;

		for (unsigned int channelIndex = 0;
			channelIndex < animation->mNumChannels;
			++channelIndex){

			const aiNodeAnim* sourceChannel = animation->mChannels[channelIndex];
			if (sourceChannel == nullptr){

				continue;

			}

			const auto nodeIterator = nodeIndices.find(sourceChannel->mNodeName.C_Str());
			if (nodeIterator == nodeIndices.end()){

				continue;

			}

			AnimationNodeChannel channel;
			channel.nodeIndex = nodeIterator->second;
			channel.positionKeys.reserve(sourceChannel->mNumPositionKeys);
			channel.rotationKeys.reserve(sourceChannel->mNumRotationKeys);
			channel.scalingKeys.reserve(sourceChannel->mNumScalingKeys);

			for (unsigned int keyIndex = 0;
				keyIndex < sourceChannel->mNumPositionKeys;
				++keyIndex){

				channel.positionKeys.push_back(
					ConvertAnimationVectorKey(sourceChannel->mPositionKeys[keyIndex]));

			}

			for (unsigned int keyIndex = 0;
				keyIndex < sourceChannel->mNumRotationKeys;
				++keyIndex){

				channel.rotationKeys.push_back(
					ConvertAnimationQuaternionKey(sourceChannel->mRotationKeys[keyIndex]));

			}

			for (unsigned int keyIndex = 0;
				keyIndex < sourceChannel->mNumScalingKeys;
				++keyIndex){

				channel.scalingKeys.push_back(
					ConvertAnimationVectorKey(sourceChannel->mScalingKeys[keyIndex]));

			}

			clip.channels.push_back(std::move(channel));

		}

		if (!clip.channels.empty()){

			meshData.animationClips.push_back(std::move(clip));

		}

	}

}

UINT CreateRigidBone(MeshData& meshData){

	if (meshData.bones.size() >= MaxSkinBoneCount){

		throw std::runtime_error("Skinned model has too many bones.");

	}

	BoneInfo boneInfo;
	boneInfo.name = "RigidMesh";
	boneInfo.nodeIndex = -1;
	DirectX::XMStoreFloat4x4(&boneInfo.offsetMatrix, DirectX::XMMatrixIdentity());

	const UINT boneIndex = static_cast<UINT>(meshData.bones.size());
	meshData.bones.push_back(boneInfo);
	return boneIndex;

}

UINT GetOrCreateBoneIndex(
	MeshData& meshData,
	std::unordered_map<std::string, std::vector<UINT>>& boneIndices,
	const aiBone* bone,
	int boneNodeIndex,
	const DirectX::XMMATRIX& meshModelTransform){

	const std::string boneName = bone->mName.C_Str();
	const DirectX::XMFLOAT4X4 convertedOffsetMatrix = ConvertAssimpMatrix(bone->mOffsetMatrix);
	const DirectX::XMMATRIX offsetMatrix =
		DirectX::XMMatrixInverse(nullptr, meshModelTransform) *
		DirectX::XMLoadFloat4x4(&convertedOffsetMatrix);
	DirectX::XMFLOAT4X4 storedOffsetMatrix;
	DirectX::XMStoreFloat4x4(&storedOffsetMatrix, offsetMatrix);

	constexpr float MatrixComparisonEpsilon = 0.0001f;
	const auto iterator = boneIndices.find(boneName);
	if (iterator != boneIndices.end()){

		const float* candidateValues = &storedOffsetMatrix._11;
		for (UINT existingBoneIndex : iterator->second){

			if (meshData.bones[existingBoneIndex].nodeIndex != boneNodeIndex){

				continue;

			}
			const float* existingValues = &meshData.bones[existingBoneIndex].offsetMatrix._11;
			bool matricesMatch = true;
			for (UINT valueIndex = 0; valueIndex < 16; ++valueIndex){

				if (std::abs(candidateValues[valueIndex] - existingValues[valueIndex]) >
					MatrixComparisonEpsilon){

					matricesMatch = false;
					break;

				}

			}

			if (matricesMatch){

				return existingBoneIndex;

			}

		}

	}

	if (meshData.bones.size() >= MaxSkinBoneCount){

		throw std::runtime_error("Skinned model has too many bones.");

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

void AddVertexWeight(Vertex& vertex, UINT boneIndex, float weight){

	if (weight <= 0.0f){

		return;

	}

	for (UINT influenceIndex = 0; influenceIndex < MaxSkinInfluenceCount; ++influenceIndex){

		if (vertex.boneWeights[influenceIndex] == 0.0f){

			vertex.boneIndices[influenceIndex] = boneIndex;
			vertex.boneWeights[influenceIndex] = weight;
			return;

		}

	}

	UINT lightestIndex = 0;
	for (UINT influenceIndex = 1; influenceIndex < MaxSkinInfluenceCount; ++influenceIndex){

		if (vertex.boneWeights[influenceIndex] < vertex.boneWeights[lightestIndex]){

			lightestIndex = influenceIndex;

		}

	}

	if (weight > vertex.boneWeights[lightestIndex]){

		vertex.boneIndices[lightestIndex] = boneIndex;
		vertex.boneWeights[lightestIndex] = weight;

	}

}

void NormalizeVertexWeights(Vertex& vertex){

	float totalWeight = 0.0f;
	for (float weight : vertex.boneWeights){

		totalWeight += weight;

	}

	if (totalWeight <= 0.0f){

		vertex.boneIndices[0] = 0;
		vertex.boneWeights[0] = 1.0f;
		return;

	}

	for (float& weight : vertex.boneWeights){

		weight /= totalWeight;

	}

}

void ResolveBoneParents(
	const aiNode* node,
	int parentBoneIndex,
	const std::unordered_map<std::string, UINT>& boneIndices,
	MeshData& meshData){

	if (node == nullptr){

		return;

	}

	int currentBoneIndex = parentBoneIndex;
	const auto boneIterator = boneIndices.find(node->mName.C_Str());
	if (boneIterator != boneIndices.end()){

		currentBoneIndex = static_cast<int>(boneIterator->second);
		meshData.bones[currentBoneIndex].parentIndex = parentBoneIndex;

	}

	for (unsigned int childIndex = 0; childIndex < node->mNumChildren; ++childIndex){

		ResolveBoneParents(node->mChildren[childIndex], currentBoneIndex, boneIndices, meshData);

	}

}

MeshData CreateCubeMeshData(){

	MeshData meshData;
	meshData.vertices = {
		CreateCubeVertex(-0.5f, 0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
		CreateCubeVertex(0.5f, 0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f),
		CreateCubeVertex(0.5f, -0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 1.0f, 1.0f),
		CreateCubeVertex(-0.5f, -0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 0.0f, 1.0f),

		CreateCubeVertex(0.5f, 0.5f, 0.5f, 0.0f, 0.0f, 1.0f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
		CreateCubeVertex(-0.5f, 0.5f, 0.5f, 0.0f, 0.0f, 1.0f, -1.0f, 0.0f, 0.0f, 1.0f, 0.0f),
		CreateCubeVertex(-0.5f, -0.5f, 0.5f, 0.0f, 0.0f, 1.0f, -1.0f, 0.0f, 0.0f, 1.0f, 1.0f),
		CreateCubeVertex(0.5f, -0.5f, 0.5f, 0.0f, 0.0f, 1.0f, -1.0f, 0.0f, 0.0f, 0.0f, 1.0f),

		CreateCubeVertex(-0.5f, 0.5f, 0.5f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, -1.0f, 0.0f, 0.0f),
		CreateCubeVertex(-0.5f, 0.5f, -0.5f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f),
		CreateCubeVertex(-0.5f, -0.5f, -0.5f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, -1.0f, 1.0f, 1.0f),
		CreateCubeVertex(-0.5f, -0.5f, 0.5f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, -1.0f, 0.0f, 1.0f),

		CreateCubeVertex(0.5f, 0.5f, -0.5f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.0f),
		CreateCubeVertex(0.5f, 0.5f, 0.5f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 1.0f, 0.0f),
		CreateCubeVertex(0.5f, -0.5f, 0.5f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 1.0f, 1.0f),
		CreateCubeVertex(0.5f, -0.5f, -0.5f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 1.0f),

		CreateCubeVertex(-0.5f, 0.5f, 0.5f, 0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
		CreateCubeVertex(0.5f, 0.5f, 0.5f, 0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f),
		CreateCubeVertex(0.5f, 0.5f, -0.5f, 0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 1.0f, 1.0f),
		CreateCubeVertex(-0.5f, 0.5f, -0.5f, 0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 1.0f),

		CreateCubeVertex(-0.5f, -0.5f, -0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
		CreateCubeVertex(0.5f, -0.5f, -0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f),
		CreateCubeVertex(0.5f, -0.5f, 0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 1.0f, 1.0f),
		CreateCubeVertex(-0.5f, -0.5f, 0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 1.0f)
	};
	meshData.indices = {
		0, 1, 2,
		0, 2, 3,
		4, 5, 6,
		4, 6, 7,
		8, 9, 10,
		8, 10, 11,
		12, 13, 14,
		12, 14, 15,
		16, 17, 18,
		16, 18, 19,
		20, 21, 22,
		20, 22, 23
	};

	Material material;
	material.constants.diffuseColor[0] = 1.0f;
	material.constants.diffuseColor[1] = 1.0f;
	material.constants.diffuseColor[2] = 1.0f;
	material.constants.diffuseColor[3] = 1.0f;
	material.constants.ambientColor[0] = 0.25f;
	material.constants.ambientColor[1] = 0.25f;
	material.constants.ambientColor[2] = 0.25f;
	material.constants.ambientColor[3] = 1.0f;
	meshData.materials.push_back(material);

	SubMesh subMesh{};
	subMesh.startIndex = 0;
	subMesh.indexCount = static_cast<UINT>(meshData.indices.size());
	subMesh.materialIndex = 0;
	meshData.subMeshes.push_back(subMesh);
	meshData.boundsMinY = -0.5f;

	return meshData;

}

MeshData CreateCapsuleMeshData(){

	constexpr UINT CapsuleSliceCount = 24;
	constexpr UINT CapsuleHemisphereStackCount = 8;
	constexpr float CapsuleRadius = 0.5f;
	constexpr float CapsuleHalfHeight = 0.5f;
	constexpr UINT CapsuleRingCount = (CapsuleHemisphereStackCount + 1) * 2;

	MeshData meshData;
	meshData.vertices.reserve(
		static_cast<size_t>(CapsuleRingCount) *
		static_cast<size_t>(CapsuleSliceCount + 1));

	const auto appendRing = [&](float angle, float centerY, UINT ringIndex){

		const float ringRadius = std::sin(angle) * CapsuleRadius;
		const float normalY = std::cos(angle);
		const float y = centerY + normalY * CapsuleRadius;
		const float v = static_cast<float>(ringIndex) /
			static_cast<float>(CapsuleRingCount - 1);

		for (UINT sliceIndex = 0; sliceIndex <= CapsuleSliceCount; ++sliceIndex){

			const float u = static_cast<float>(sliceIndex) /
				static_cast<float>(CapsuleSliceCount);
			const float azimuth = u * DirectX::XM_2PI;
			const float azimuthCos = std::cos(azimuth);
			const float azimuthSin = std::sin(azimuth);
			const float normalRadius = std::sin(angle);

			meshData.vertices.push_back(CreateCapsuleVertex(
				azimuthCos * ringRadius,
				y,
				azimuthSin * ringRadius,
				azimuthCos * normalRadius,
				normalY,
				azimuthSin * normalRadius,
				-azimuthSin,
				azimuthCos,
				u,
				v));

		}

	};

	UINT ringIndex = 0;
	for (UINT stackIndex = 0;
		stackIndex <= CapsuleHemisphereStackCount;
		++stackIndex){

		const float stackT = static_cast<float>(stackIndex) /
			static_cast<float>(CapsuleHemisphereStackCount);
		appendRing(
			DirectX::XM_PIDIV2 * stackT,
			CapsuleHalfHeight,
			ringIndex);
		++ringIndex;

	}

	for (UINT stackIndex = 0;
		stackIndex <= CapsuleHemisphereStackCount;
		++stackIndex){

		const float stackT = static_cast<float>(stackIndex) /
			static_cast<float>(CapsuleHemisphereStackCount);
		appendRing(
			DirectX::XM_PIDIV2 + DirectX::XM_PIDIV2 * stackT,
			-CapsuleHalfHeight,
			ringIndex);
		++ringIndex;

	}

	for (UINT currentRing = 0; currentRing + 1 < CapsuleRingCount; ++currentRing){

		const UINT currentRingStart = currentRing * (CapsuleSliceCount + 1);
		const UINT nextRingStart = (currentRing + 1) * (CapsuleSliceCount + 1);
		for (UINT sliceIndex = 0; sliceIndex < CapsuleSliceCount; ++sliceIndex){

			const uint32_t topLeft = currentRingStart + sliceIndex;
			const uint32_t topRight = topLeft + 1;
			const uint32_t bottomLeft = nextRingStart + sliceIndex;
			const uint32_t bottomRight = bottomLeft + 1;

			meshData.indices.insert(
				meshData.indices.end(),
				{
					topLeft,
					topRight,
					bottomRight,
					topLeft,
					bottomRight,
					bottomLeft
				});

		}

	}

	Material material;
	meshData.materials.push_back(material);

	SubMesh subMesh{};
	subMesh.startIndex = 0;
	subMesh.indexCount = static_cast<UINT>(meshData.indices.size());
	subMesh.materialIndex = 0;
	meshData.subMeshes.push_back(subMesh);
	meshData.boundsMinY = -1.0f;

	return meshData;

}

std::filesystem::path ResolveModelRelativePath(
	const std::filesystem::path& modelDirectory,
	const std::filesystem::path& configuredPath){

	if (configuredPath.empty()){

		return {};

	}

	if (configuredPath.is_absolute()){

		return configuredPath;

	}

	if (std::filesystem::exists(configuredPath)){

		return configuredPath;

	}

	return modelDirectory / configuredPath;

}

MaterialOverride ReadMaterialOverride(
	const std::filesystem::path& modelDirectory,
	const Json& json){

	MaterialOverride materialOverride;
	materialOverride.hasDiffuseColor = JsonHelpers::TryReadFloatArray(json, "diffuseColor", materialOverride.diffuseColor, 4);
	materialOverride.hasAmbientColor = JsonHelpers::TryReadFloatArray(json, "ambientColor", materialOverride.ambientColor, 4);
	materialOverride.hasSpecularColor = JsonHelpers::TryReadFloatArray(json, "specularColor", materialOverride.specularColor, 4);
	materialOverride.hasEmissiveColor = JsonHelpers::TryReadFloatArray(json, "emissiveColor", materialOverride.emissiveColor, 4);
	materialOverride.hasShadeColor = JsonHelpers::TryReadFloatArray(json, "shadeColor", materialOverride.shadeColor, 4);
	materialOverride.hasShininess = JsonHelpers::TryReadFloat(json, "shininess", materialOverride.shininess);
	materialOverride.hasShadowThreshold = JsonHelpers::TryReadFloat(json, "shadowThreshold", materialOverride.shadowThreshold);
	materialOverride.hasShadowSmoothness = JsonHelpers::TryReadFloat(json, "shadowSmoothness", materialOverride.shadowSmoothness);
	materialOverride.hasSpecularStrength = JsonHelpers::TryReadFloat(json, "specularStrength", materialOverride.specularStrength);
	materialOverride.hasVisible = JsonHelpers::TryReadBool(json, "visible", materialOverride.visible);
	materialOverride.hasBlendMode = TryReadBlendMode(json, "blendMode", materialOverride.blendMode);

	const auto textures = json.find("textures");
	if (textures != json.end() && textures->is_object()){

		const auto readTexturePath = [&](const char* key){

			const auto iterator = textures->find(key);
			if (iterator == textures->end() || !iterator->is_string()){

				return std::filesystem::path{};

			}

			return ResolveModelRelativePath(modelDirectory, PathFromUtf8(iterator->get<std::string>()));

		};

		materialOverride.baseTexturePath = readTexturePath("base");
		materialOverride.shadowTexturePath = readTexturePath("shadow");
		materialOverride.specularTexturePath = readTexturePath("specular");
		materialOverride.emissionTexturePath = readTexturePath("emission");
		materialOverride.normalTexturePath = readTexturePath("normal");

	}

	return materialOverride;

}

void ApplyMaterialOverride(const MaterialOverride& materialOverride, Material& material){

	if (materialOverride.hasDiffuseColor){

		std::memcpy(material.constants.diffuseColor, materialOverride.diffuseColor, sizeof(material.constants.diffuseColor));

	}

	if (materialOverride.hasAmbientColor){

		std::memcpy(material.constants.ambientColor, materialOverride.ambientColor, sizeof(material.constants.ambientColor));

	}

	if (materialOverride.hasSpecularColor){

		std::memcpy(material.constants.specularColor, materialOverride.specularColor, sizeof(material.constants.specularColor));

	}

	if (materialOverride.hasEmissiveColor){

		std::memcpy(material.constants.emissiveColor, materialOverride.emissiveColor, sizeof(material.constants.emissiveColor));

	}

	if (materialOverride.hasShadeColor){

		std::memcpy(material.constants.shadeColor, materialOverride.shadeColor, sizeof(material.constants.shadeColor));

	}

	if (materialOverride.hasShininess){

		material.constants.options[0] = materialOverride.shininess;

	}

	if (materialOverride.hasShadowThreshold){

		material.constants.options[1] = materialOverride.shadowThreshold;

	}

	if (materialOverride.hasShadowSmoothness){

		material.constants.options[2] = materialOverride.shadowSmoothness;

	}

	if (materialOverride.hasSpecularStrength){

		material.constants.options[3] = materialOverride.specularStrength;

	}

	if (materialOverride.hasVisible){

		material.visible = materialOverride.visible;

	}

	if (materialOverride.hasBlendMode){

		material.blendMode = materialOverride.blendMode;

	}

	if (!materialOverride.baseTexturePath.empty()){

		material.baseTexturePath = materialOverride.baseTexturePath;

	}

	if (!materialOverride.shadowTexturePath.empty()){

		material.shadowTexturePath = materialOverride.shadowTexturePath;

	}

	if (!materialOverride.specularTexturePath.empty()){

		material.specularTexturePath = materialOverride.specularTexturePath;

	}

	if (!materialOverride.emissionTexturePath.empty()){

		material.emissionTexturePath = materialOverride.emissionTexturePath;

	}

	if (!materialOverride.normalTexturePath.empty()){

		material.normalTexturePath = materialOverride.normalTexturePath;

	}

}

void ApplyDefaultMaterialOverrides(
	Material& material,
	const std::unordered_map<std::string, MaterialOverride>& materialOverrides){

	const auto iterator = materialOverrides.find("default");
	if (iterator != materialOverrides.end()){

		ApplyMaterialOverride(iterator->second, material);

	}

}

Transform ReadTransform(const Json& json){

	Transform transform;
	const auto readFloat3 = [&](const char* key, DirectX::XMFLOAT3& destination){

		const auto iterator = json.find(key);
		if (iterator == json.end() || !iterator->is_array() || iterator->size() < 3){

			return;

		}

		destination.x = iterator->at(0).get<float>();
		destination.y = iterator->at(1).get<float>();
		destination.z = iterator->at(2).get<float>();

	};

	readFloat3("position", transform.position);
	readFloat3("rotation", transform.rotation);
	readFloat3("scale", transform.scale);

	return transform;

}

ModelLoadSettings ReadModelLoadSettings(
	const Json& modelJson,
	const std::filesystem::path& configDirectory){

	const auto config = modelJson.find("config");
	if (config != modelJson.end() && config->is_string()){

		const std::filesystem::path configPath = ResolveModelRelativePath(
			configDirectory,
			PathFromUtf8(config->get<std::string>()));
		std::ifstream file(configPath);
		if (!file){

			throw std::runtime_error("Failed to open model config: " + configPath.string());

		}

		const Json root = Json::parse(file);
		ModelLoadSettings setting = ReadModelLoadSettings(root, configPath.parent_path());
		setting.transform = ReadTransform(modelJson);
		setting.modelKey = PathToUtf8String(configPath);
		JsonHelpers::TryReadString(modelJson, "name", setting.name);
		JsonHelpers::TryReadBool(modelJson, "instancing", setting.useInstancing);
		JsonHelpers::TryReadBool(modelJson, "skinning", setting.useSkinning);
		JsonHelpers::TryReadBool(modelJson, "morphTargets", setting.useMorphTargets);
		JsonHelpers::TryReadBool(modelJson, "sway", setting.useSway);
		ReadPhysicsSettings(modelJson, setting.physics);
		if (setting.useSkinning){

			setting.modelKey += ":skinning";

		}
		if (setting.useMorphTargets){

			setting.modelKey += ":morphTargets";

		}
		return setting;

	}

	ModelLoadSettings setting;
	setting.transform = ReadTransform(modelJson);
	JsonHelpers::TryReadString(modelJson, "name", setting.name);
	JsonHelpers::TryReadBool(modelJson, "instancing", setting.useInstancing);
	JsonHelpers::TryReadBool(modelJson, "skinning", setting.useSkinning);
	JsonHelpers::TryReadBool(modelJson, "morphTargets", setting.useMorphTargets);
	JsonHelpers::TryReadBool(modelJson, "sway", setting.useSway);
	ReadPhysicsSettings(modelJson, setting.physics);
	ReadSwayChains(modelJson, setting.swayChains);
	ReadSwayColliders(modelJson, setting.swayColliders);

	const auto pathIterator = modelJson.find("path");
	const auto defaultModelIterator = modelJson.find("defaultModel");
	if (pathIterator != modelJson.end() && pathIterator->is_string()){

		setting.modelPath = PathFromUtf8(pathIterator->get<std::string>());
		setting.modelKey = PathToUtf8String(ResolveModelRelativePath(configDirectory, setting.modelPath));
		if (setting.useSkinning){

			setting.modelKey += ":skinning";

		}
		if (setting.useMorphTargets){

			setting.modelKey += ":morphTargets";

		}

	}
	else if (defaultModelIterator != modelJson.end() && defaultModelIterator->is_string()){

		setting.defaultModel = ParseDefaultModelType(defaultModelIterator->get<std::string>());
		setting.modelKey = "default:" + ToLowerString(defaultModelIterator->get<std::string>());
		if (setting.useSkinning){

			setting.modelKey += ":skinning";

		}
		if (setting.useMorphTargets){

			setting.modelKey += ":morphTargets";

		}

	}
	else{

		throw std::runtime_error("Model config needs path or defaultModel.");

	}

	const std::filesystem::path modelDirectory = setting.modelPath.empty()
		? configDirectory
		: setting.modelPath.parent_path();
	const auto materials = modelJson.find("materials");
	if (materials != modelJson.end() && materials->is_object()){

		for (const auto& materialItem : materials->items()){

			setting.materialOverrides.emplace(
				ToLowerString(materialItem.key()),
				ReadMaterialOverride(modelDirectory, materialItem.value()));

		}

	}

	return setting;

}

void AppendModelLoadSettings(
	std::vector<ModelLoadSettings>& settings,
	const Json& modelJson,
	const std::filesystem::path& configDirectory){

	const auto instances = modelJson.find("instances");
	if (instances == modelJson.end()){

		settings.push_back(ReadModelLoadSettings(modelJson, configDirectory));
		return;

	}

	if (!instances->is_array()){

		throw std::runtime_error("Model instances must be an array.");

	}

	ModelLoadSettings baseSetting = ReadModelLoadSettings(modelJson, configDirectory);
	for (const Json& instanceJson : *instances){

		ModelLoadSettings instanceSetting = baseSetting;
		instanceSetting.transform = ReadTransform(instanceJson);
		JsonHelpers::TryReadString(instanceJson, "name", instanceSetting.name);
		JsonHelpers::TryReadBool(instanceJson, "instancing", instanceSetting.useInstancing);
		JsonHelpers::TryReadBool(instanceJson, "skinning", instanceSetting.useSkinning);
		JsonHelpers::TryReadBool(instanceJson, "morphTargets", instanceSetting.useMorphTargets);
		JsonHelpers::TryReadBool(instanceJson, "sway", instanceSetting.useSway);
		ReadPhysicsSettings(instanceJson, instanceSetting.physics);
		settings.push_back(instanceSetting);

	}

}

}

std::vector<ModelLoadSettings> ModelLoader::LoadSceneConfig(const std::filesystem::path& path){

	std::ifstream file(path);
	if (!file){

		throw std::runtime_error("Failed to open scene config: " + path.string());

	}

	const Json root = Json::parse(file);
	const auto models = root.find("models");
	if (models == root.end() || !models->is_array()){

		throw std::runtime_error("Scene config needs models array: " + path.string());

	}

	const std::filesystem::path configDirectory = path.parent_path();
	std::vector<ModelLoadSettings> settings;
	for (const Json& modelJson : *models){

		AppendModelLoadSettings(settings, modelJson, configDirectory);

	}

	return settings;

}

MeshData ModelLoader::LoadModel(const ModelLoadSettings& settings){

	if (settings.defaultModel != DefaultModelType::None){

		return LoadDefaultModel(settings.defaultModel, settings.materialOverrides);

	}

	if (settings.modelPath.empty()){

		throw std::runtime_error("Model config has no path or defaultModel.");

	}

	return LoadModelFile(
		settings.modelPath,
		settings.materialOverrides,
		settings.useSkinning,
		settings.useMorphTargets);

}

MeshData ModelLoader::LoadDefaultModel(
	DefaultModelType defaultModel,
	const std::unordered_map<std::string, MaterialOverride>& materialOverrides){

	if (defaultModel == DefaultModelType::Cube){

		MeshData meshData = CreateCubeMeshData();
		ApplyDefaultMaterialOverrides(meshData.materials.front(), materialOverrides);

		return meshData;

	}

	if (defaultModel == DefaultModelType::Capsule){

		MeshData meshData = CreateCapsuleMeshData();
		ApplyDefaultMaterialOverrides(meshData.materials.front(), materialOverrides);

		return meshData;

	}

	throw std::runtime_error("Unknown default model type.");

}

MeshData ModelLoader::LoadModelFile(
	const std::filesystem::path& path,
	const std::unordered_map<std::string, MaterialOverride>& materialOverrides,
	bool useSkinning,
	bool useMorphTargets){

	if (useMorphTargets && !useSkinning){

		throw std::runtime_error("Morph Targets require skinning in the current mesh pipeline.");

	}

	Assimp::Importer importer;
	unsigned int importFlags =
		aiProcess_Triangulate |
		aiProcess_JoinIdenticalVertices |
		aiProcess_GenSmoothNormals |
		aiProcess_CalcTangentSpace |
		aiProcess_ConvertToLeftHanded;
	if (useSkinning){

		importFlags |= aiProcess_PopulateArmatureData;

	}
	else{

		importFlags |= aiProcess_PreTransformVertices;

	}

	const std::u8string utf8Path = path.u8string();
	const std::string pathString(utf8Path.begin(), utf8Path.end());

	const aiScene* scene = importer.ReadFile(pathString, importFlags);
	if (scene == nullptr || scene->mNumMeshes == 0){

		std::stringstream stream;
		stream << "Assimp LoadModelFile failed: " << pathString
			<< " : " << importer.GetErrorString();

		throw std::runtime_error(stream.str());

	}

	MeshData meshData;
	size_t totalVertexCount = 0;
	size_t totalFaceCount = 0;
	const std::filesystem::path modelDirectory = path.parent_path();

	meshData.materials.resize(scene->mNumMaterials);
	for (unsigned int materialIndex = 0; materialIndex < scene->mNumMaterials; ++materialIndex){

		const aiMaterial* assimpMaterial = scene->mMaterials[materialIndex];
		Material material;
		const std::string materialName = GetAssimpMaterialName(assimpMaterial);

		aiColor4D diffuseColor(1.0f, 1.0f, 1.0f, 1.0f);
		if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_DIFFUSE, &diffuseColor)){

			StoreColor(material.constants.diffuseColor, diffuseColor);

		}

		aiColor4D ambientColor(0.25f, 0.25f, 0.25f, 1.0f);
		if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_AMBIENT, &ambientColor)){

			StoreColor(material.constants.ambientColor, ambientColor);

		}

		aiColor4D specularColor(0.0f, 0.0f, 0.0f, 1.0f);
		if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_SPECULAR, &specularColor)){

			StoreColor(material.constants.specularColor, specularColor);

		}

		aiColor4D emissiveColor(0.0f, 0.0f, 0.0f, 1.0f);
		if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_EMISSIVE, &emissiveColor)){

			StoreColor(material.constants.emissiveColor, emissiveColor);

		}

		float shininess = DefaultShininess;
		if (AI_SUCCESS == aiGetMaterialFloat(assimpMaterial, AI_MATKEY_SHININESS, &shininess) &&
			shininess > 0.0f){

			material.constants.options[0] = shininess;

		}

		const auto materialOverride = materialOverrides.find(ToLowerString(materialName));
		if (materialOverride != materialOverrides.end()){

			ApplyMaterialOverride(materialOverride->second, material);

		}

		if (material.baseTexturePath.empty()){

			aiString texturePath;
			assimpMaterial->GetTexture(aiTextureType_DIFFUSE, 0, &texturePath);
			if (texturePath.length > 0){

				const std::filesystem::path materialTexturePath = texturePath.C_Str();

				material.baseTexturePath = FindTextureFile(modelDirectory, materialTexturePath);

			}

		}

		if (material.normalTexturePath.empty()){

			aiString normalTexturePath;
			assimpMaterial->GetTexture(aiTextureType_NORMALS, 0, &normalTexturePath);
			if (normalTexturePath.length == 0){

				assimpMaterial->GetTexture(aiTextureType_HEIGHT, 0, &normalTexturePath);

			}

			if (normalTexturePath.length > 0){

				const std::filesystem::path materialNormalTexturePath = normalTexturePath.C_Str();
				material.normalTexturePath = FindTextureFile(modelDirectory, materialNormalTexturePath);

			}

		}

		meshData.materials[materialIndex] = material;

	}

	if (meshData.materials.empty()){

		meshData.materials.push_back(Material{});

	}

	for (unsigned int meshIndex = 0; meshIndex < scene->mNumMeshes; ++meshIndex){

		const aiMesh* mesh = scene->mMeshes[meshIndex];
		totalVertexCount += mesh->mNumVertices;
		totalFaceCount += mesh->mNumFaces;

	}

	meshData.vertices.reserve(totalVertexCount);
	meshData.indices.reserve(totalFaceCount * 3);
	std::unordered_map<std::string, std::vector<UINT>> boneIndices;
	std::unordered_map<std::string, int> nodeIndices;
	std::unordered_map<const aiNode*, int> nodePointerIndices;
	std::vector<int> meshNodeIndices(scene->mNumMeshes, -1);
	std::vector<DirectX::XMMATRIX> bindGlobalTransforms;
	UINT rigidBoneIndex = InvalidTextureIndex;
	if (useSkinning){

		CollectSkeletonNodes(
			scene->mRootNode,
			-1,
			meshData.skeletonNodes,
			nodeIndices,
			nodePointerIndices,
			meshNodeIndices);

		const DirectX::XMMATRIX rootTransform = DirectX::XMLoadFloat4x4(
			&meshData.skeletonNodes.front().localTransform);
		DirectX::XMStoreFloat4x4(
			&meshData.rootInverseTransform,
			DirectX::XMMatrixInverse(nullptr, rootTransform));

		bindGlobalTransforms.resize(meshData.skeletonNodes.size());
		for (size_t nodeIndex = 0; nodeIndex < meshData.skeletonNodes.size(); ++nodeIndex){

			const SkeletonNode& node = meshData.skeletonNodes[nodeIndex];
			bindGlobalTransforms[nodeIndex] = DirectX::XMLoadFloat4x4(&node.localTransform);
			if (node.parentIndex >= 0){

				bindGlobalTransforms[nodeIndex] *= bindGlobalTransforms[node.parentIndex];

			}

		}

	}

	for (unsigned int meshIndex = 0; meshIndex < scene->mNumMeshes; ++meshIndex){

		const aiMesh* mesh = scene->mMeshes[meshIndex];
		DirectX::XMMATRIX meshModelTransform = DirectX::XMMatrixIdentity();
		if (useSkinning){

			if (meshNodeIndices[meshIndex] < 0){

				throw std::runtime_error("Skinned mesh node was not found.");

			}

			meshModelTransform =
				bindGlobalTransforms[meshNodeIndices[meshIndex]] *
				DirectX::XMLoadFloat4x4(&meshData.rootInverseTransform);

		}
		const std::uint32_t baseVertex = static_cast<std::uint32_t>(meshData.vertices.size());
		const UINT materialIndex = mesh->mMaterialIndex < meshData.materials.size()
			? mesh->mMaterialIndex
			: 0;
		for (unsigned int i = 0; i < mesh->mNumVertices; ++i){

			const aiVector3D& position = mesh->mVertices[i];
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
			vertex.color[0] = 1.0f;
			vertex.color[1] = 1.0f;
			vertex.color[2] = 1.0f;
			vertex.color[3] = 1.0f;
			vertex.boneIndices[0] = 0;
			vertex.boneWeights[0] = useSkinning ? 0.0f : 1.0f;

			if (mesh->HasNormals()){

				const aiVector3D& normal = mesh->mNormals[i];
				vertex.normal[0] = normal.x;
				vertex.normal[1] = normal.y;
				vertex.normal[2] = normal.z;

			}

			if (mesh->HasTangentsAndBitangents()){

				const aiVector3D& tangent = mesh->mTangents[i];
				vertex.tangent[0] = tangent.x;
				vertex.tangent[1] = tangent.y;
				vertex.tangent[2] = tangent.z;

			}

			if (mesh->HasVertexColors(0)){

				const aiColor4D& vertexColor = mesh->mColors[0][i];
				vertex.color[0] = vertexColor.r;
				vertex.color[1] = vertexColor.g;
				vertex.color[2] = vertexColor.b;
				vertex.color[3] = vertexColor.a;

			}

			if (mesh->HasTextureCoords(0)){

				const aiVector3D& texcoord = mesh->mTextureCoords[0][i];
				vertex.texcoord[0] = texcoord.x;
				vertex.texcoord[1] = texcoord.y;

			}

			if (useSkinning){

				DirectX::XMFLOAT3 sourcePosition = {
					vertex.position[0], vertex.position[1], vertex.position[2]
				};
				DirectX::XMFLOAT3 sourceNormal = {
					vertex.normal[0], vertex.normal[1], vertex.normal[2]
				};
				DirectX::XMFLOAT3 sourceTangent = {
					vertex.tangent[0], vertex.tangent[1], vertex.tangent[2]
				};
				DirectX::XMFLOAT3 transformedVector{};

				DirectX::XMStoreFloat3(
					&transformedVector,
					DirectX::XMVector3TransformCoord(
						DirectX::XMLoadFloat3(&sourcePosition),
						meshModelTransform));
				vertex.position[0] = transformedVector.x;
				vertex.position[1] = transformedVector.y;
				vertex.position[2] = transformedVector.z;

				DirectX::XMStoreFloat3(
					&transformedVector,
					DirectX::XMVector3Normalize(DirectX::XMVector3TransformNormal(
						DirectX::XMLoadFloat3(&sourceNormal),
						meshModelTransform)));
				vertex.normal[0] = transformedVector.x;
				vertex.normal[1] = transformedVector.y;
				vertex.normal[2] = transformedVector.z;

				DirectX::XMStoreFloat3(
					&transformedVector,
					DirectX::XMVector3Normalize(DirectX::XMVector3TransformNormal(
						DirectX::XMLoadFloat3(&sourceTangent),
						meshModelTransform)));
				vertex.tangent[0] = transformedVector.x;
				vertex.tangent[1] = transformedVector.y;
				vertex.tangent[2] = transformedVector.z;

			}

			meshData.vertices.push_back(vertex);

		}

		int morphTargetSetIndex = -1;
		if (useMorphTargets && mesh->mNumAnimMeshes > 0){

			MorphTargetSet morphTargetSet;
			morphTargetSet.vertexOffset = baseVertex;
			morphTargetSet.vertexCount = mesh->mNumVertices;
			morphTargetSet.targets.reserve(mesh->mNumAnimMeshes);

			for (unsigned int morphIndex = 0; morphIndex < mesh->mNumAnimMeshes; ++morphIndex){

				const aiAnimMesh* animMesh = mesh->mAnimMeshes[morphIndex];
				if (animMesh == nullptr || animMesh->mNumVertices != mesh->mNumVertices){

					throw std::runtime_error("Morph Target vertex count does not match its mesh.");

				}

				MorphTarget morphTarget;
				morphTarget.name = GetMorphTargetName(mesh, animMesh, morphIndex);
				morphTarget.vertexDeltas.resize(mesh->mNumVertices);

				for (unsigned int vertexIndex = 0; vertexIndex < mesh->mNumVertices; ++vertexIndex){

					const Vertex& baseVertexData = meshData.vertices[baseVertex + vertexIndex];
					DirectX::XMFLOAT3 targetPosition = {
						baseVertexData.position[0],
						baseVertexData.position[1],
						baseVertexData.position[2]
					};
					DirectX::XMFLOAT3 targetNormal = {
						baseVertexData.normal[0],
						baseVertexData.normal[1],
						baseVertexData.normal[2]
					};

					if (animMesh->mVertices != nullptr){

						targetPosition = {
							animMesh->mVertices[vertexIndex].x,
							animMesh->mVertices[vertexIndex].y,
							animMesh->mVertices[vertexIndex].z
						};
						if (useSkinning){

							DirectX::XMStoreFloat3(
								&targetPosition,
								DirectX::XMVector3TransformCoord(
									DirectX::XMLoadFloat3(&targetPosition),
									meshModelTransform));

						}

					}

					if (animMesh->mNormals != nullptr){

						targetNormal = {
							animMesh->mNormals[vertexIndex].x,
							animMesh->mNormals[vertexIndex].y,
							animMesh->mNormals[vertexIndex].z
						};
						if (useSkinning){

							DirectX::XMStoreFloat3(
								&targetNormal,
								DirectX::XMVector3Normalize(DirectX::XMVector3TransformNormal(
									DirectX::XMLoadFloat3(&targetNormal),
									meshModelTransform)));

						}

					}

					MorphVertexDelta& vertexDelta = morphTarget.vertexDeltas[vertexIndex];
					vertexDelta.position = {
						targetPosition.x - baseVertexData.position[0],
						targetPosition.y - baseVertexData.position[1],
						targetPosition.z - baseVertexData.position[2]
					};
					vertexDelta.normal = {
						targetNormal.x - baseVertexData.normal[0],
						targetNormal.y - baseVertexData.normal[1],
						targetNormal.z - baseVertexData.normal[2]
					};

				}

				if (std::find(
					meshData.morphTargetNames.begin(),
					meshData.morphTargetNames.end(),
					morphTarget.name) == meshData.morphTargetNames.end()){

					meshData.morphTargetNames.push_back(morphTarget.name);

				}
				morphTargetSet.targets.push_back(std::move(morphTarget));

			}

			morphTargetSetIndex = static_cast<int>(meshData.morphTargetSets.size());
			meshData.morphTargetSets.push_back(std::move(morphTargetSet));

		}

		if (useSkinning){

			for (unsigned int boneIndex = 0; boneIndex < mesh->mNumBones; ++boneIndex){

				const aiBone* bone = mesh->mBones[boneIndex];
				int boneNodeIndex = -1;
				if (bone->mNode != nullptr){

					const auto nodePointerIterator = nodePointerIndices.find(bone->mNode);
					if (nodePointerIterator != nodePointerIndices.end()){

						boneNodeIndex = nodePointerIterator->second;

					}

				}
				if (boneNodeIndex < 0){

					const auto nodeIterator = nodeIndices.find(bone->mName.C_Str());
					if (nodeIterator == nodeIndices.end()){

						throw std::runtime_error("Bone node was not found: " + std::string(bone->mName.C_Str()));

					}
					boneNodeIndex = nodeIterator->second;

				}
				const UINT targetBoneIndex = GetOrCreateBoneIndex(
					meshData,
					boneIndices,
					bone,
					boneNodeIndex,
					meshModelTransform);

				for (unsigned int weightIndex = 0; weightIndex < bone->mNumWeights; ++weightIndex){

					const aiVertexWeight& vertexWeight = bone->mWeights[weightIndex];
					const std::uint32_t targetVertexIndex =
						baseVertex + static_cast<std::uint32_t>(vertexWeight.mVertexId);
					if (targetVertexIndex >= meshData.vertices.size()){

						continue;

					}

					AddVertexWeight(
						meshData.vertices[targetVertexIndex],
						targetBoneIndex,
						vertexWeight.mWeight);

				}

			}

			bool needsRigidBone = false;
			for (std::uint32_t vertexIndex = baseVertex;
				vertexIndex < meshData.vertices.size();
				++vertexIndex){

				Vertex& vertex = meshData.vertices[vertexIndex];
				float totalWeight = 0.0f;
				for (float weight : vertex.boneWeights){

					totalWeight += weight;

				}

				if (totalWeight <= 0.0f){

					needsRigidBone = true;
					break;

				}

			}

			if (needsRigidBone){

				if (rigidBoneIndex == InvalidTextureIndex){

					rigidBoneIndex = CreateRigidBone(meshData);

				}
				for (std::uint32_t vertexIndex = baseVertex;
					vertexIndex < meshData.vertices.size();
					++vertexIndex){

					Vertex& vertex = meshData.vertices[vertexIndex];
					float totalWeight = 0.0f;
					for (float weight : vertex.boneWeights){

						totalWeight += weight;

					}

					if (totalWeight <= 0.0f){

						vertex.boneIndices[0] = rigidBoneIndex;
						vertex.boneWeights[0] = 1.0f;

					}

				}

			}

		}

		SubMesh subMesh;
		subMesh.startIndex = static_cast<UINT>(meshData.indices.size());
		subMesh.materialIndex = materialIndex;
		subMesh.morphTargetSetIndex = morphTargetSetIndex;

		for (unsigned int faceIndex = 0; faceIndex < mesh->mNumFaces; ++faceIndex){

			const aiFace& face = mesh->mFaces[faceIndex];
			if (face.mNumIndices != 3){

				throw std::runtime_error("Assimp imported a non-triangle face.");

			}

			for (unsigned int index = 0; index < face.mNumIndices; ++index){

				meshData.indices.push_back(baseVertex + static_cast<std::uint32_t>(face.mIndices[index]));

			}

		}

		subMesh.indexCount = static_cast<UINT>(meshData.indices.size()) - subMesh.startIndex;
		if (subMesh.indexCount > 0){

			meshData.subMeshes.push_back(subMesh);

		}

	}

	if (meshData.vertices.empty() || meshData.indices.empty()){

		throw std::runtime_error("Assimp loaded an empty mesh.");

	}

	if (useSkinning){

		for (BoneInfo& bone : meshData.bones){

			if (bone.name == "RigidMesh"){

				continue;

			}

			if (bone.nodeIndex >= 0){

				continue;

			}

			const auto nodeIterator = nodeIndices.find(bone.name);
			if (nodeIterator == nodeIndices.end()){

				throw std::runtime_error("Bone node was not found: " + bone.name);

			}

			bone.nodeIndex = nodeIterator->second;

		}

		for (Vertex& vertex : meshData.vertices){

			NormalizeVertexWeights(vertex);

		}

		if (meshData.bones.empty()){

			BoneInfo boneInfo;
			boneInfo.name = "Root";
			DirectX::XMStoreFloat4x4(&boneInfo.offsetMatrix, DirectX::XMMatrixIdentity());
			meshData.bones.push_back(boneInfo);

		}

		std::unordered_map<std::string, UINT> firstBoneIndices;
		for (UINT boneIndex = 0; boneIndex < meshData.bones.size(); ++boneIndex){

			const BoneInfo& bone = meshData.bones[boneIndex];
			if (bone.nodeIndex >= 0){

				firstBoneIndices.emplace(bone.name, boneIndex);

			}

		}
		ResolveBoneParents(scene->mRootNode, -1, firstBoneIndices, meshData);
		LoadAnimationClips(scene, nodeIndices, meshData);

	}

	DirectX::XMFLOAT3 minPosition = {
		std::numeric_limits<float>::max(),
		std::numeric_limits<float>::max(),
		std::numeric_limits<float>::max()
	};
	DirectX::XMFLOAT3 maxPosition = {
		std::numeric_limits<float>::lowest(),
		std::numeric_limits<float>::lowest(),
		std::numeric_limits<float>::lowest()
	};

	for (const Vertex& vertex : meshData.vertices){

		minPosition.x = std::min(minPosition.x, vertex.position[0]);
		minPosition.y = std::min(minPosition.y, vertex.position[1]);
		minPosition.z = std::min(minPosition.z, vertex.position[2]);
		maxPosition.x = std::max(maxPosition.x, vertex.position[0]);
		maxPosition.y = std::max(maxPosition.y, vertex.position[1]);
		maxPosition.z = std::max(maxPosition.z, vertex.position[2]);

	}

	const DirectX::XMFLOAT3 center = {
		(minPosition.x + maxPosition.x) * 0.5f,
		(minPosition.y + maxPosition.y) * 0.5f,
		(minPosition.z + maxPosition.z) * 0.5f
	};
	const float extentX = maxPosition.x - minPosition.x;
	const float extentY = maxPosition.y - minPosition.y;
	const float extentZ = maxPosition.z - minPosition.z;
	const float maxExtent = std::max({ extentX, extentY, extentZ });
	const float scale =
		maxExtent > 0.0f ? NormalizedModelMaxExtent / maxExtent : 1.0f;
	const float boundsMinY = (minPosition.y - center.y) * scale;
	const DirectX::XMMATRIX normalizationTransform =
		DirectX::XMMatrixTranslation(-center.x, -center.y, -center.z) *
		DirectX::XMMatrixScaling(scale, scale, scale);
	DirectX::XMStoreFloat4x4(
		&meshData.normalizationTransform,
		normalizationTransform);

	if (useSkinning){

		const DirectX::XMMATRIX inverseNormalizationTransform =
			DirectX::XMMatrixInverse(nullptr, normalizationTransform);
		for (BoneInfo& bone : meshData.bones){

			if (bone.nodeIndex < 0){

				continue;

			}

			DirectX::XMStoreFloat4x4(
				&bone.offsetMatrix,
				inverseNormalizationTransform *
				DirectX::XMLoadFloat4x4(&bone.offsetMatrix));

		}

	}

	for (Vertex& vertex : meshData.vertices){

		vertex.position[0] = (vertex.position[0] - center.x) * scale;
		vertex.position[1] = (vertex.position[1] - center.y) * scale;
		vertex.position[2] = (vertex.position[2] - center.z) * scale;

	}

	for (MorphTargetSet& morphTargetSet : meshData.morphTargetSets){

		for (MorphTarget& morphTarget : morphTargetSet.targets){

			for (MorphVertexDelta& vertexDelta : morphTarget.vertexDeltas){

				vertexDelta.position.x *= scale;
				vertexDelta.position.y *= scale;
				vertexDelta.position.z *= scale;

			}

		}

	}

	meshData.boundsMinY = boundsMinY;

	return meshData;

}

