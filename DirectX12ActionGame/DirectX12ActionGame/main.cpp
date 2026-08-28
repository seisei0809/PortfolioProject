#include "pch.h"

#include "AudioSystem.h"
#include "SdfFont.h"
#include "DebugUi.h"
#include "FileLoader.h"
#include "FpsCounter.h"
#include "GameTypes.h"
#include "ImageLoader.h"
#include "InputManager.h"
#include "ModelLoader.h"
#include "ParticleEffectSystem.h"
#include "PhysicsSystem.h"
#include "PipelineStateManager.h"
#include "SceneLightManager.h"
#include "SpriteRenderer.h"
#include "TimeManager.h"

constexpr wchar_t WindowClassName[] = L"DirectX12ActionGameWindowClass";
constexpr wchar_t WindowTitle[] = L"DirectX12 Test";
constexpr wchar_t SceneConfigPath[] = L"asset/models.json";
constexpr wchar_t ParticleConfigPath[] = L"asset/particles.json";
constexpr wchar_t ScreenIconPath[] = L"asset/Textures/ScreenIcon.png";
constexpr wchar_t ScreenFontPath[] = L"asset/Fonts/SourceHanSerif-VF.ttf";
constexpr wchar_t BackgroundMusicPath[] = L"asset/Audio/BGM/昼下がり気分.mp3";
constexpr wchar_t AssetDirectory[] = L"asset";
constexpr char ScreenTitleText[] = "あいうえおアイウエオくぁｗせｄｒｆｔｇｙふじこｌｐ";
constexpr char ScreenHealthText[] = "HP 100 / 100";
constexpr char ScreenFontRegisteredCharacters[] =
	"あいうえおアイウエオくぁｗせｄｒｆｔｇｙふじこｌｐHP 0123456789/?";
constexpr int ClientWidth = 1280;
constexpr int ClientHeight = 720;
constexpr UINT FrameBufferCount = 2;
constexpr UINT ResourceUploadContextCount = 2;
constexpr UINT MaxTextureCount = 256;
constexpr UINT MaximumSpriteCount = 4096;
constexpr UINT FontAtlasWidth = 2048;
constexpr UINT FontAtlasHeight = 2048;
constexpr float SdfSourcePixelHeight = 128.0f;
constexpr UINT SdfGlyphPadding = 16;
// 8K Textureを同時に展開しすぎないよう、CPU Decodeは2枚ずつ進める。
constexpr size_t ModelTextureDecodeBatchSize = 2;
constexpr UINT MorphTargetSrvIndex = MaxTextureCount - 6;
constexpr UINT BloomExtractSrvIndex = MaxTextureCount - 5;
constexpr UINT BloomHorizontalBlurSrvIndex = MaxTextureCount - 4;
constexpr UINT BloomVerticalBlurSrvIndex = MaxTextureCount - 3;
constexpr UINT SceneColorSrvIndex = MaxTextureCount - 2;
constexpr UINT ShadowMapSrvIndex = MaxTextureCount - 1;
constexpr UINT SceneColorRtvIndex = FrameBufferCount;
constexpr UINT BloomExtractRtvIndex = FrameBufferCount + 1;
constexpr UINT BloomHorizontalBlurRtvIndex = FrameBufferCount + 2;
constexpr UINT BloomVerticalBlurRtvIndex = FrameBufferCount + 3;
constexpr UINT ShadowMapSize = 4096;
constexpr DXGI_FORMAT ColorBufferFormat = DXGI_FORMAT_R8G8B8A8_UNORM;
constexpr DXGI_FORMAT SceneColorFormat = DXGI_FORMAT_R16G16B16A16_FLOAT;
constexpr DXGI_FORMAT DepthBufferFormat = DXGI_FORMAT_D32_FLOAT;
constexpr DXGI_FORMAT ShadowMapResourceFormat = DXGI_FORMAT_R32_TYPELESS;
constexpr DXGI_FORMAT ShadowMapDepthFormat = DXGI_FORMAT_D32_FLOAT;
constexpr DXGI_FORMAT ShadowMapSrvFormat = DXGI_FORMAT_R32_FLOAT;
constexpr float ShadowCameraDistance = 8.0f;
constexpr float ShadowCameraSize = 9.0f;
constexpr float ShadowCameraNearZ = 0.1f;
constexpr float ShadowCameraFarZ = 20.0f;
constexpr float DirectionalShadowStrength = 0.9f;
constexpr float BloomThreshold = 0.8f;
constexpr float BloomKnee = 0.5f;
constexpr float BloomStrength = 0.3f;
constexpr float BloomBlurScale = 3.0f;
constexpr float ParticleTrailBaseAlpha = 0.08f;
constexpr float ParticleTrailFadeAlphaScale = 0.28f;
constexpr float ParticleTrailBaseSizeScale = 0.5f;
constexpr float ParticleTrailFadeSizeScale = 0.7f;
constexpr char PhysicsTriggerName[] = "physics_trigger";
constexpr char PhysicsMovingBoxName[] = "physics_moving_box";
constexpr char PhysicsMovingCapsuleName[] = "physics_moving_capsule";
constexpr float PhysicsDemoCenterX = 0.0f;
constexpr float PhysicsDemoCenterY = 3.0f;
constexpr float PhysicsDemoCenterZ = 2.0f;
constexpr float PhysicsDemoAmplitude = 3.2f;
constexpr float PhysicsDemoAngularSpeed = 1.0f;
constexpr float SwayModelMoveSpeed = 2.0f;
constexpr float BackgroundMusicGain = 0.25f;
constexpr float SpatialAudioGain = 0.5f;
constexpr DirectX::XMFLOAT3 SpatialAudioPosition = { 0.0f, 2.0f, 0.0f };
constexpr std::uint32_t SwaySolverPositionIterationCount = 8;
constexpr std::uint32_t SwaySolverVelocityIterationCount = 2;
constexpr float SwayMaximumDepenetrationVelocity = 3.0f;
constexpr UINT InvalidModelIndex = std::numeric_limits<UINT>::max();
constexpr UINT ParticleMaxVertexCount =
	ParticleEffectMaxInstances *
	ParticleEffectMaxParticlesPerInstance *
	(1 + ParticleEffectTrailSampleCount) *
	6;
constexpr UINT PhysicsDebugMaxVertexCount = 4096;
constexpr UINT PhysicsDebugCurveSegmentCount = 24;
constexpr UINT ParticleVertexBufferMaxVertexCount =
	ParticleMaxVertexCount + PhysicsDebugMaxVertexCount;
constexpr std::array<D3D_FEATURE_LEVEL, 5> FeatureLevels = {

	D3D_FEATURE_LEVEL_12_2,
	D3D_FEATURE_LEVEL_12_1,
	D3D_FEATURE_LEVEL_12_0,
	D3D_FEATURE_LEVEL_11_1,
	D3D_FEATURE_LEVEL_11_0

};

struct FrameContext{

	ComPtr<ID3D12CommandAllocator> commandAllocator;
	uint64_t fenceValue = 0;

};

struct ResourceUploadContext{

	ComPtr<ID3D12CommandAllocator> commandAllocator;
	ComPtr<ID3D12GraphicsCommandList> commandList;
	std::vector<ComPtr<ID3D12Resource>> uploadBuffers;
	uint64_t fenceValue = 0;

};

struct PreparedTextureUpload{

	TextureResource texture;
	ComPtr<ID3D12Resource> uploadResource;
	D3D12_PLACED_SUBRESOURCE_FOOTPRINT layout{};
	UINT rowCount = 0;
	UINT64 uploadBufferSize = 0;
	std::uint8_t* mappedData = nullptr;

};

struct InstancedModelGroup{

	std::string modelKey;
	UINT subMeshStart = 0;
	UINT subMeshCount = 0;
	bool useSkinning = false;
	bool useMorphTargets = false;
	bool hasTransparentSubMeshes = false;
	std::vector<InstanceData> instances;
	std::vector<InstanceData> drawInstances;
	ComPtr<ID3D12Resource> instanceBuffer;
	D3D12_VERTEX_BUFFER_VIEW instanceBufferView{};
	std::array<ComPtr<ID3D12Resource>, FrameBufferCount> instanceBuffers;
	std::array<D3D12_VERTEX_BUFFER_VIEW, FrameBufferCount> instanceBufferViews{};
	std::array<uint8_t*, FrameBufferCount> instanceBufferMappedData{};
	std::vector<BoneInfo> bones;
	std::vector<SkeletonNode> skeletonNodes;
	std::vector<AnimationClip> animationClips;
	AnimationPlaybackState animationPlayback;
	std::vector<std::string> morphTargetNames;
	MorphPlaybackState morphPlayback;
	std::vector<char> swayLocalOverrideEnabled;
	std::vector<DirectX::XMFLOAT4X4> swayLocalOverrides;
	DirectX::XMFLOAT4X4 rootInverseTransform;
	DirectX::XMFLOAT4X4 normalizationTransform;
	std::vector<ComPtr<ID3D12Resource>> constantBuffers;
	std::vector<uint8_t*> constantBufferMappedData;
	std::vector<ComPtr<ID3D12Resource>> skinningConstantBuffers;
	std::vector<uint8_t*> skinningConstantBufferMappedData;
	std::vector<std::vector<ComPtr<ID3D12Resource>>> nonInstancedConstantBuffers;
	std::vector<std::vector<uint8_t*>> nonInstancedConstantBufferMappedData;

};

struct LoadedModelInfo{

	UINT subMeshStart = 0;
	UINT subMeshCount = 0;
	UINT boneCount = 0;
	float boundsMinY = 0.0f;
	DefaultModelType defaultModel = DefaultModelType::None;
	bool useSkinning = false;
	bool useMorphTargets = false;
	std::vector<BoneInfo> bones;
	std::vector<SkeletonNode> skeletonNodes;
	std::vector<AnimationClip> animationClips;
	std::vector<std::string> morphTargetNames;
	DirectX::XMFLOAT4X4 rootInverseTransform;
	DirectX::XMFLOAT4X4 normalizationTransform;

};

DirectX::XMVECTOR SampleVectorKeys(
	const std::vector<AnimationVectorKey>& keys,
	double timeTicks,
	DirectX::XMVECTOR fallbackValue){

	if (keys.empty()){

		return fallbackValue;

	}

	if (timeTicks <= keys.front().time || keys.size() == 1){

		return DirectX::XMLoadFloat3(&keys.front().value);

	}

	for (size_t keyIndex = 0; keyIndex + 1 < keys.size(); ++keyIndex){

		const AnimationVectorKey& currentKey = keys[keyIndex];
		const AnimationVectorKey& nextKey = keys[keyIndex + 1];
		if (timeTicks > nextKey.time){

			continue;

		}

		const double interval = nextKey.time - currentKey.time;
		const float blend = interval > 0.0
			? static_cast<float>((timeTicks - currentKey.time) / interval)
			: 0.0f;
		return DirectX::XMVectorLerp(
			DirectX::XMLoadFloat3(&currentKey.value),
			DirectX::XMLoadFloat3(&nextKey.value),
			blend);

	}

	return DirectX::XMLoadFloat3(&keys.back().value);

}

DirectX::XMVECTOR SampleQuaternionKeys(
	const std::vector<AnimationQuaternionKey>& keys,
	double timeTicks,
	DirectX::XMVECTOR fallbackValue){

	if (keys.empty()){

		return fallbackValue;

	}

	if (timeTicks <= keys.front().time || keys.size() == 1){

		return DirectX::XMQuaternionNormalize(DirectX::XMLoadFloat4(&keys.front().value));

	}

	for (size_t keyIndex = 0; keyIndex + 1 < keys.size(); ++keyIndex){

		const AnimationQuaternionKey& currentKey = keys[keyIndex];
		const AnimationQuaternionKey& nextKey = keys[keyIndex + 1];
		if (timeTicks > nextKey.time){

			continue;

		}

		const double interval = nextKey.time - currentKey.time;
		const float blend = interval > 0.0
			? static_cast<float>((timeTicks - currentKey.time) / interval)
			: 0.0f;
		return DirectX::XMQuaternionSlerp(
			DirectX::XMLoadFloat4(&currentKey.value),
			DirectX::XMLoadFloat4(&nextKey.value),
			blend);

	}

	return DirectX::XMQuaternionNormalize(DirectX::XMLoadFloat4(&keys.back().value));

}

DirectX::XMMATRIX SampleAnimationLocalTransform(
	const AnimationNodeChannel& channel,
	double timeTicks,
	const DirectX::XMMATRIX& bindLocalTransform){

	DirectX::XMVECTOR scale{};
	DirectX::XMVECTOR rotation{};
	DirectX::XMVECTOR translation{};
	if (!DirectX::XMMatrixDecompose(
		&scale,
		&rotation,
		&translation,
		bindLocalTransform)){

		scale = DirectX::XMVectorSet(1.0f, 1.0f, 1.0f, 0.0f);
		rotation = DirectX::XMQuaternionIdentity();
		translation = bindLocalTransform.r[3];

	}

	const DirectX::XMVECTOR sampledTranslation = SampleVectorKeys(
		channel.positionKeys,
		timeTicks,
		translation);
	const DirectX::XMVECTOR sampledRotation = SampleQuaternionKeys(
		channel.rotationKeys,
		timeTicks,
		rotation);
	const DirectX::XMVECTOR sampledScale = SampleVectorKeys(
		channel.scalingKeys,
		timeTicks,
		scale);

	return
		DirectX::XMMatrixScalingFromVector(sampledScale) *
		DirectX::XMMatrixRotationQuaternion(sampledRotation) *
		DirectX::XMMatrixTranslationFromVector(sampledTranslation);

}

template<typename SkinningSource>
std::vector<DirectX::XMMATRIX> EvaluateAnimatedLocalTransforms(const SkinningSource& model){

	std::vector<DirectX::XMMATRIX> localNodeTransforms;
	localNodeTransforms.reserve(model.skeletonNodes.size());
	for (const SkeletonNode& node : model.skeletonNodes){

		localNodeTransforms.push_back(DirectX::XMLoadFloat4x4(&node.localTransform));

	}

	if (!model.animationClips.empty()){

		const size_t activeClipIndex = std::min(
			model.animationPlayback.activeClipIndex,
			model.animationClips.size() - 1);
		const AnimationClip& clip = model.animationClips[activeClipIndex];
		double timeTicks = model.animationPlayback.timeSeconds * clip.ticksPerSecond;
		if (model.animationPlayback.loop && clip.durationTicks > 0.0){

			timeTicks = std::fmod(timeTicks, clip.durationTicks);

		}
		else{

			timeTicks = std::min(timeTicks, clip.durationTicks);

		}

		for (const AnimationNodeChannel& channel : clip.channels){

			if (channel.nodeIndex < 0 ||
				channel.nodeIndex >= static_cast<int>(localNodeTransforms.size())){

				continue;

			}

			localNodeTransforms[channel.nodeIndex] = SampleAnimationLocalTransform(
				channel,
				timeTicks,
				localNodeTransforms[channel.nodeIndex]);

		}

	}

	if (model.swayLocalOverrideEnabled.size() == model.skeletonNodes.size() &&
		model.swayLocalOverrides.size() == model.skeletonNodes.size()){

		for (size_t nodeIndex = 0; nodeIndex < model.skeletonNodes.size(); ++nodeIndex){

			if (model.swayLocalOverrideEnabled[nodeIndex]){

				localNodeTransforms[nodeIndex] =
					DirectX::XMLoadFloat4x4(&model.swayLocalOverrides[nodeIndex]);

			}

		}

	}

	return localNodeTransforms;

}

template<typename SkinningSource>
std::vector<DirectX::XMMATRIX> BuildGlobalNodeTransforms(
	const SkinningSource& model,
	const std::vector<DirectX::XMMATRIX>& localNodeTransforms){

	std::vector<DirectX::XMMATRIX> globalNodeTransforms(model.skeletonNodes.size());
	for (size_t nodeIndex = 0; nodeIndex < model.skeletonNodes.size(); ++nodeIndex){

		const SkeletonNode& node = model.skeletonNodes[nodeIndex];
		globalNodeTransforms[nodeIndex] = localNodeTransforms[nodeIndex];
		if (node.parentIndex >= 0){

			globalNodeTransforms[nodeIndex] *= globalNodeTransforms[node.parentIndex];

		}

	}

	return globalNodeTransforms;

}

int FindSkeletonNodeIndex(
	const std::vector<SkeletonNode>& skeletonNodes,
	const std::string& nodeName){

	for (size_t nodeIndex = 0; nodeIndex < skeletonNodes.size(); ++nodeIndex){

		if (skeletonNodes[nodeIndex].name == nodeName){

			return static_cast<int>(nodeIndex);

		}

	}

	return -1;

}

Transform CreateTransformFromMatrix(DirectX::FXMMATRIX matrix){

	DirectX::XMVECTOR scale{};
	DirectX::XMVECTOR rotation{};
	DirectX::XMVECTOR translation{};
	if (!DirectX::XMMatrixDecompose(&scale, &rotation, &translation, matrix)){

		throw std::runtime_error("Failed to decompose bone transform matrix.");

	}

	Transform transform;
	DirectX::XMStoreFloat3(&transform.position, translation);
	DirectX::XMStoreFloat4(&transform.rotationQuaternion, DirectX::XMQuaternionNormalize(rotation));
	DirectX::XMStoreFloat3(&transform.scale, scale);
	transform.useQuaternion = true;
	return transform;

}

DirectX::XMMATRIX CreateSwayLocalTransform(
	DirectX::FXMMATRIX animatedLocalTransform,
	DirectX::CXMMATRIX simulatedLocalTransform){

	DirectX::XMVECTOR animatedScale{};
	DirectX::XMVECTOR animatedRotation{};
	DirectX::XMVECTOR animatedTranslation{};
	if (!DirectX::XMMatrixDecompose(
		&animatedScale,
		&animatedRotation,
		&animatedTranslation,
		animatedLocalTransform)){

		throw std::runtime_error("Failed to decompose animated sway bone transform.");

	}

	DirectX::XMVECTOR simulatedScale{};
	DirectX::XMVECTOR simulatedRotation{};
	DirectX::XMVECTOR simulatedTranslation{};
	if (!DirectX::XMMatrixDecompose(
		&simulatedScale,
		&simulatedRotation,
		&simulatedTranslation,
		simulatedLocalTransform)){

		throw std::runtime_error("Failed to decompose simulated sway bone transform.");

	}

	return
		DirectX::XMMatrixScalingFromVector(animatedScale) *
		DirectX::XMMatrixRotationQuaternion(
			DirectX::XMQuaternionNormalize(simulatedRotation)) *
		DirectX::XMMatrixTranslationFromVector(animatedTranslation);

}

template<typename SkinningSource>
void BuildSkinningConstantBuffer(
	const SkinningSource& model,
	SkinningConstantBuffer& skinningConstantBuffer){

	const std::vector<DirectX::XMMATRIX> localNodeTransforms =
		EvaluateAnimatedLocalTransforms(model);
	const std::vector<DirectX::XMMATRIX> globalNodeTransforms =
		BuildGlobalNodeTransforms(model, localNodeTransforms);

	const DirectX::XMMATRIX rootInverseTransform =
		DirectX::XMLoadFloat4x4(&model.rootInverseTransform);
	const DirectX::XMMATRIX normalizationTransform =
		DirectX::XMLoadFloat4x4(&model.normalizationTransform);
	for (UINT boneIndex = 0; boneIndex < model.bones.size(); ++boneIndex){

		const BoneInfo& bone = model.bones[boneIndex];
		if (bone.nodeIndex < 0){

			DirectX::XMStoreFloat4x4(
				&skinningConstantBuffer.boneMatrices[boneIndex],
				DirectX::XMMatrixIdentity());
			continue;

		}

		const DirectX::XMMATRIX offsetMatrix = DirectX::XMLoadFloat4x4(&bone.offsetMatrix);
		const DirectX::XMMATRIX skinMatrix =
			offsetMatrix *
			globalNodeTransforms[bone.nodeIndex] *
			rootInverseTransform *
			normalizationTransform;
		DirectX::XMStoreFloat4x4(
			&skinningConstantBuffer.boneMatrices[boneIndex],
			DirectX::XMMatrixTranspose(skinMatrix));

	}

	for (UINT boneIndex = static_cast<UINT>(model.bones.size());
		boneIndex < MaxSkinBoneCount;
		++boneIndex){

		DirectX::XMStoreFloat4x4(
			&skinningConstantBuffer.boneMatrices[boneIndex],
			DirectX::XMMatrixIdentity());

	}

}

template<typename AnimationSource>
void UpdateAnimationPlayback(AnimationSource& source, double deltaSeconds){

	if (source.animationClips.empty()){

		return;

	}

	source.animationPlayback.activeClipIndex = std::min(
		source.animationPlayback.activeClipIndex,
		source.animationClips.size() - 1);
	const AnimationClip& clip =
		source.animationClips[source.animationPlayback.activeClipIndex];
	if (clip.durationTicks <= 0.0 || clip.ticksPerSecond <= 0.0){

		source.animationPlayback.timeSeconds = 0.0;
		return;

	}

	source.animationPlayback.timeSeconds += deltaSeconds;
	const double durationSeconds = clip.durationTicks / clip.ticksPerSecond;
	if (source.animationPlayback.loop){

		source.animationPlayback.timeSeconds = std::fmod(
			source.animationPlayback.timeSeconds,
			durationSeconds);

	}
	else{

		source.animationPlayback.timeSeconds = std::min(
			source.animationPlayback.timeSeconds,
			durationSeconds);

	}

}

template<typename AnimationSource>
bool SelectNextAnimationClip(AnimationSource& source){

	if (source.animationClips.size() < 2){

		return false;

	}

	source.animationPlayback.activeClipIndex =
		(source.animationPlayback.activeClipIndex + 1) %
		source.animationClips.size();
	source.animationPlayback.timeSeconds = 0.0;
	return true;

}

struct MorphTargetVariant{

	std::string name;
	std::array<size_t, MaxMorphTargetsPerCategory> targetIndices = {
		InvalidMorphTargetIndex,
		InvalidMorphTargetIndex
	};
	UINT targetCount = 0;

};

size_t GetMorphTargetCategoryIndex(MorphTargetCategory category){

	return static_cast<size_t>(category);

}

MorphTargetCategory GetMorphTargetCategory(const std::string& targetName){

	if (targetName.find("_Eye") != std::string::npos){

		return MorphTargetCategory::Eye;

	}
	if (targetName.find("_BR_") != std::string::npos){

		return MorphTargetCategory::Brow;

	}
	if (targetName.find("_Tongue_") != std::string::npos){

		return MorphTargetCategory::Tongue;

	}

	return MorphTargetCategory::Mouth;

}

std::string GetMorphTargetVariantName(const std::string& targetName){

	if (targetName.size() > 2){

		const std::string suffix = targetName.substr(targetName.size() - 2);
		if (suffix == "_L" || suffix == "_R"){

			return targetName.substr(0, targetName.size() - 2);

		}

	}

	return targetName;

}

std::vector<MorphTargetVariant> BuildMorphTargetVariants(
	const std::vector<std::string>& targetNames,
	MorphTargetCategory category){

	std::vector<MorphTargetVariant> variants;
	for (size_t targetIndex = 0; targetIndex < targetNames.size(); ++targetIndex){

		if (GetMorphTargetCategory(targetNames[targetIndex]) != category){

			continue;

		}

		const std::string variantName = GetMorphTargetVariantName(targetNames[targetIndex]);
		auto variantIterator = std::find_if(
			variants.begin(),
			variants.end(),
			[&variantName](const MorphTargetVariant& variant){

				return variant.name == variantName;

			});
		if (variantIterator == variants.end()){

			MorphTargetVariant variant;
			variant.name = variantName;
			variants.push_back(variant);
			variantIterator = variants.end() - 1;

		}
		if (variantIterator->targetCount < MaxMorphTargetsPerCategory){

			variantIterator->targetIndices[variantIterator->targetCount] = targetIndex;
			++variantIterator->targetCount;

		}

	}

	return variants;

}

void ClearMorphCategory(MorphCategoryPlaybackState& categoryState){

	categoryState.activeVariantIndex = InvalidMorphTargetIndex;
	categoryState.targetIndices.fill(InvalidMorphTargetIndex);
	categoryState.targetCount = 0;

}

void SetMorphCategoryVariant(
	MorphCategoryPlaybackState& categoryState,
	const MorphTargetVariant& variant,
	size_t variantIndex){

	categoryState.activeVariantIndex = variantIndex;
	categoryState.targetIndices = variant.targetIndices;
	categoryState.targetCount = variant.targetCount;

}

template<typename MorphSource>
void EnsureMouthIsOpenForTongue(MorphSource& source){

	MorphPlaybackState& playback = source.morphPlayback;
	MorphCategoryPlaybackState& tongueState = playback.categories[
		GetMorphTargetCategoryIndex(MorphTargetCategory::Tongue)];
	MorphCategoryPlaybackState& mouthState = playback.categories[
		GetMorphTargetCategoryIndex(MorphTargetCategory::Mouth)];
	if (tongueState.targetCount == 0 || mouthState.targetCount > 0){

		return;

	}

	const std::vector<MorphTargetVariant> mouthVariants = BuildMorphTargetVariants(
		source.morphTargetNames,
		MorphTargetCategory::Mouth);
	for (size_t variantIndex = 0; variantIndex < mouthVariants.size(); ++variantIndex){

		const MorphTargetVariant& variant = mouthVariants[variantIndex];
		if (variant.name == "Head_Mth_A"){

			SetMorphCategoryVariant(mouthState, variant, variantIndex);
			mouthState.weight = 1.0f;
			playback.mouthOpenedForTongue = true;
			return;

		}

	}

}

template<typename MorphSource>
bool SelectNextMorphTarget(MorphSource& source, MorphTargetCategory category){

	if (source.morphTargetNames.empty()){

		return false;

	}

	MorphPlaybackState& playback = source.morphPlayback;
	playback.selectedCategory = category;
	if (category == MorphTargetCategory::Tongue && playback.mouthOpenedForTongue){

		ClearMorphCategory(playback.categories[
			GetMorphTargetCategoryIndex(MorphTargetCategory::Mouth)]);
		playback.mouthOpenedForTongue = false;

	}
	else if (category == MorphTargetCategory::Mouth){

		playback.mouthOpenedForTongue = false;

	}

	const std::vector<MorphTargetVariant> variants = BuildMorphTargetVariants(
		source.morphTargetNames,
		category);
	if (variants.empty()){

		return false;

	}

	MorphCategoryPlaybackState& categoryState = playback.categories[
		GetMorphTargetCategoryIndex(category)];
	if (categoryState.activeVariantIndex == InvalidMorphTargetIndex){

		SetMorphCategoryVariant(categoryState, variants[0], 0);

	}
	else if (categoryState.activeVariantIndex + 1 >= variants.size()){

		ClearMorphCategory(categoryState);

	}
	else{

		const size_t nextVariantIndex = categoryState.activeVariantIndex + 1;
		SetMorphCategoryVariant(categoryState, variants[nextVariantIndex], nextVariantIndex);

	}

	EnsureMouthIsOpenForTongue(source);
	return true;

}

template<typename MorphSource>
bool AdjustMorphTargetWeight(MorphSource& source, float amount){

	MorphCategoryPlaybackState& categoryState = source.morphPlayback.categories[
		GetMorphTargetCategoryIndex(source.morphPlayback.selectedCategory)];
	if (categoryState.targetCount == 0){

		return false;

	}

	const float previousWeight = categoryState.weight;
	categoryState.weight = std::clamp(previousWeight + amount, 0.0f, 1.0f);
	return categoryState.weight != previousWeight;

}

template<typename MorphSource>
void ClearMorphTargets(MorphSource& source){

	for (MorphCategoryPlaybackState& categoryState : source.morphPlayback.categories){

		ClearMorphCategory(categoryState);

	}
	source.morphPlayback.selectedCategory = MorphTargetCategory::Mouth;
	source.morphPlayback.mouthOpenedForTongue = false;

}

const char* GetMorphTargetCategoryName(MorphTargetCategory category){

	switch (category){

	case MorphTargetCategory::Mouth:
		return "Mouth";

	case MorphTargetCategory::Eye:
		return "Eye";

	case MorphTargetCategory::Brow:
		return "Brow";

	case MorphTargetCategory::Tongue:
		return "Tongue";

	default:
		return "Morph";

	}

}

template<typename MorphSource>
std::string GetSelectedMorphTargetName(const MorphSource& source){

	const MorphTargetCategory selectedCategory = source.morphPlayback.selectedCategory;
	const MorphCategoryPlaybackState& categoryState = source.morphPlayback.categories[
		GetMorphTargetCategoryIndex(selectedCategory)];
	std::string displayName = GetMorphTargetCategoryName(selectedCategory);
	displayName += ": ";
	if (categoryState.targetCount == 0 ||
		categoryState.targetIndices[0] >= source.morphTargetNames.size()){

		return displayName + "Neutral";

	}

	return displayName + GetMorphTargetVariantName(
		source.morphTargetNames[categoryState.targetIndices[0]]);

}

template<typename MorphSource>
float GetSelectedMorphTargetWeight(const MorphSource& source){

	const MorphCategoryPlaybackState& categoryState = source.morphPlayback.categories[
		GetMorphTargetCategoryIndex(source.morphPlayback.selectedCategory)];
	return categoryState.targetCount == 0 ? 0.0f : categoryState.weight;

}

template<typename MorphSource>
UINT CountActiveMorphTargets(const MorphSource& source){

	UINT activeTargetCount = 0;
	for (const MorphCategoryPlaybackState& categoryState : source.morphPlayback.categories){

		activeTargetCount += categoryState.targetCount;

	}

	return activeTargetCount;

}

struct ParticleDrawBatch{

	UINT textureIndex = InvalidTextureIndex;
	UINT startVertex = 0;
	UINT vertexCount = 0;

};

struct ModelSubMeshDrawItem{

	UINT modelIndex = 0;
	UINT subMeshIndex = 0;
	float distanceSquared = 0.0f;

};

struct InstancedSubMeshDrawItem{

	UINT groupIndex = 0;
	UINT subMeshIndex = 0;

};

void CheckHResult(HRESULT result, const char* message){

	if (FAILED(result)){

		std::stringstream stream;
		stream << message << ": HRESULT = 0x"
			<< std::hex << std::uppercase << static_cast<unsigned long>(result);

		throw std::runtime_error(stream.str());

	}

}

#ifdef _DEBUG
#define ThrowIfFailed(result, message) CheckHResult((result), (message))
#else
#define ThrowIfFailed(result, message) (result)
#endif

LRESULT CALLBACK WindowProc(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam){

	if (DebugUi::HandleWindowMessage(hwnd, message, wparam, lparam)){

		return 1;

	}

	switch (message){

	case WM_DESTROY:
		PostQuitMessage(0);
		return 0;
	default:
		return DefWindowProc(hwnd, message, wparam, lparam);

	}

}

HWND CreateMainWindow(){

	HINSTANCE instance = GetModuleHandle(nullptr);

	WNDCLASSEX windowClass{};
	windowClass.cbSize = sizeof(WNDCLASSEX);
	windowClass.style = CS_HREDRAW | CS_VREDRAW;
	windowClass.lpfnWndProc = WindowProc;
	windowClass.hInstance = instance;
	windowClass.hCursor = LoadCursor(nullptr, IDC_ARROW);
	windowClass.lpszClassName = WindowClassName;

	RegisterClassEx(&windowClass);

	RECT windowRect{ 0, 0, ClientWidth, ClientHeight };
	AdjustWindowRect(&windowRect, WS_OVERLAPPEDWINDOW, FALSE);

	const int windowWidth = windowRect.right - windowRect.left;
	const int windowHeight = windowRect.bottom - windowRect.top;

	return CreateWindowEx(
		0,
		WindowClassName,
		WindowTitle,
		WS_OVERLAPPEDWINDOW,
		CW_USEDEFAULT,
		CW_USEDEFAULT,
		windowWidth,
		windowHeight,
		nullptr,
		nullptr,
		instance,
		nullptr);

}

void UpdateWindowTitle(
	HWND hwnd,
	double fps,
	bool vsyncEnabled,
	bool tearingEnabled,
	RenderMode renderMode,
	bool gpuInstancingEnabled,
	bool bloomEnabled,
	bool particleTrailEnabled,
	LightType lightType,
	const std::string& animationClipName,
	const std::string& morphTargetName,
	float morphTargetWeight,
	UINT activeMorphTargetCount,
	bool swayEnabled){

	std::wstring renderModeLabel = L"Phong";
	if (renderMode == RenderMode::Normal){

		renderModeLabel = L"Normal";

	}

	std::wstring lightTypeLabel = L"Directional";
	if (lightType == LightType::Point){

		lightTypeLabel = L"Point";

	}
	else if (lightType == LightType::Directional){

		lightTypeLabel = L"Directional";

	}
	else if (lightType == LightType::Spot){

		lightTypeLabel = L"Spot";

	}
	else if (lightType == LightType::None){

		lightTypeLabel = L"None";

	}

	std::wstringstream titleStream;
	titleStream
		<< WindowTitle
		<< L" Render: "
		<< renderModeLabel
		<< L" Instancing: "
		<< (gpuInstancingEnabled ? L"ON" : L"OFF")
		<< L" Bloom: "
		<< (bloomEnabled ? L"ON" : L"OFF")
		<< L" Trail: "
		<< (particleTrailEnabled ? L"ON" : L"OFF")
		<< L" Light: "
		<< lightTypeLabel;

	if (!animationClipName.empty()){

		titleStream
			<< L" Animation: "
			<< std::wstring(animationClipName.begin(), animationClipName.end());

	}

	if (!morphTargetName.empty()){

		titleStream
			<< L" Morph: "
			<< std::wstring(morphTargetName.begin(), morphTargetName.end())
			<< L" Weight: "
			<< static_cast<int>(std::lround(morphTargetWeight * 100.0f))
			<< L"% Active: "
			<< activeMorphTargetCount;

	}

	titleStream
		<< L" Sway: "
		<< (swayEnabled ? L"ON" : L"OFF");

	titleStream
		<< L" FPS: "
		<< static_cast<int>(fps)
		<< L" VSync: "
		<< (vsyncEnabled ? L"ON" : L"OFF")
		<< L" Tearing: "
		<< (tearingEnabled ? L"ON" : L"OFF");

	SetWindowTextW(hwnd, titleStream.str().c_str());

}

class D3D12Renderer{

public:
	void Initialize(HWND hwnd){

		using Clock = std::chrono::steady_clock;

		m_startupTimings.clear();
		m_modelImportTimeMilliseconds = 0.0f;
		m_textureDecodeTimeMilliseconds = 0.0f;
		m_textureResourceTimeMilliseconds = 0.0f;
		const auto startupStartTime = Clock::now();
		const auto measureInitializationStep =
			[this](const char* name, auto&& initializeStep){

			const auto stepStartTime = Clock::now();
			initializeStep();
			const float elapsedMilliseconds =
				std::chrono::duration<float, std::milli>(
					Clock::now() - stepStartTime).count();
			m_startupTimings.push_back({ name, elapsedMilliseconds });
			return elapsedMilliseconds;

		};

		measureInitializationStep("DirectX12 setup", [this, hwnd](){

			EnableDebugLayer();
			CreateFactory();
			CheckTearingSupport();
			CreateDevice();
			CreateCommandQueue();
			CreateSwapChain(hwnd);
			CreateRenderTargetViews();
			CreateDepthBuffer();
			CreateCommandObjects();
			CreateFence();
			CreateTextureDescriptorHeap();

		});

		measureInitializationStep("Render resources", [this](){

			CreateSceneColorTexture();
			CreateBloomTextures();
			CreateShadowMap();
			CreateMeshPipeline();

		});

		BeginResourceUploadBatch();
		const float modelAndTextureTimeMilliseconds =
			measureInitializationStep("Models and textures", [this](){

			CreateMeshBuffers();

		});
		m_startupTimings.push_back({ "  Model import", m_modelImportTimeMilliseconds });
		m_startupTimings.push_back({ "  Texture decode", m_textureDecodeTimeMilliseconds });
		m_startupTimings.push_back({ "  Texture GPU setup", m_textureResourceTimeMilliseconds });
		const float overlappedLoadTimeMilliseconds = std::max(
			m_modelImportTimeMilliseconds,
			m_textureDecodeTimeMilliseconds + m_textureResourceTimeMilliseconds);
		const float meshAndInstanceTimeMilliseconds = std::max(
			modelAndTextureTimeMilliseconds - overlappedLoadTimeMilliseconds,
			0.0f);
		m_startupTimings.push_back({ "  Mesh and instance setup", meshAndInstanceTimeMilliseconds });

		measureInitializationStep("Physics and draw lists", [this](){

			InitializePhysics();
			CreateDrawItemLists();

		});

		measureInitializationStep("Frame resources", [this](){

			CreateInstanceBuffers();
			CreateConstantBuffer();
			CreateParticleBuffers();
			m_spriteRenderer.Initialize(
				m_device.Get(),
				ColorBufferFormat,
				FrameBufferCount,
				MaximumSpriteCount);

		});

		measureInitializationStep("Particle effects", [this](){

			InitializeParticleEffects();

		});

		measureInitializationStep("Screen UI", [this](){

			InitializeScreenUi();

		});

		measureInitializationStep("GPU upload wait", [this](){

			EndResourceUploadBatch();

		});

		measureInitializationStep("Scene light", [this](){

			m_sceneLightManager.Initialize();

		});

		measureInitializationStep("Audio", [this](){

			InitializeAudio();

		});
		m_startupTimings.push_back({
			"  Device and context",
			m_audioDeviceInitializationTimeMilliseconds });
		m_startupTimings.push_back({
			"  BGM decode and setup",
			m_backgroundMusicSetupTimeMilliseconds });
		m_startupTimings.push_back({
			"  3D decode and setup",
			m_spatialAudioSetupTimeMilliseconds });

		measureInitializationStep("Debug UI", [this, hwnd](){

			m_debugUi.Initialize(
				hwnd,
				m_device.Get(),
				m_commandQueue.Get(),
				FrameBufferCount,
				ColorBufferFormat);

		});

		m_startupTimeMilliseconds =
			std::chrono::duration<float, std::milli>(
				Clock::now() - startupStartTime).count();

	}

	void Update(double deltaSeconds, double fps){

		m_debugUi.BeginFrame();
		if (InputManager::IsKeyPressed(VK_F1)){

			m_debugUi.ToggleVisibility();

		}
		UpdateAudioInput();

		const bool processInput = !m_debugUi.WantsKeyboard();
		if (processInput){

			if (InputManager::IsKeyPressed('V')){

				ToggleVSync();

			}

			UpdateCamera(deltaSeconds);
			UpdateRenderModeInput();
			UpdateAnimationInput();
			UpdateMorphTargetInput();
			m_sceneLightManager.UpdateInput();
			UpdateParticleEffectInput();

		}

		UpdateAudioListener(deltaSeconds);
		m_audioSystem.Update(static_cast<float>(deltaSeconds));
		m_audioDeviceUiRefreshElapsedSeconds +=
			static_cast<float>(std::max(deltaSeconds, 0.0));
		if (m_audioDeviceUiRefreshElapsedSeconds >= 0.5f){

			m_audioDeviceUiRefreshElapsedSeconds = 0.0f;
			RefreshAudioOutputDevices();

		}

		UpdateAnimations(deltaSeconds);
		UpdatePhysics(deltaSeconds, processInput);
		UpdateParticles(deltaSeconds);
		BuildScreenUi();

		DebugUiFrameData frameData{};
		frameData.fps = static_cast<float>(fps);
		frameData.frameTimeMilliseconds = static_cast<float>(deltaSeconds * 1000.0);
		frameData.startupTimeMilliseconds = m_startupTimeMilliseconds;
		frameData.startupTimings = &m_startupTimings;
		frameData.audioOutputDeviceNames = &m_audioOutputDeviceNames;
		frameData.defaultAudioOutputDeviceName =
			&m_defaultAudioOutputDeviceName;
		frameData.currentAudioOutputDeviceName =
			&m_currentAudioOutputDeviceName;

		DebugUiControls controls{};
		controls.vsyncEnabled = m_vsyncEnabled;
		controls.gpuInstancingEnabled = m_gpuInstancingEnabled;
		controls.bloomEnabled = m_bloomEnabled;
		controls.particleTrailEnabled = m_particleTrailEnabled;
		controls.physicsDebugDrawEnabled = m_physicsDebugDrawEnabled;
		controls.swayEnabled = m_swayEnabled;
		controls.backgroundMusicGain = m_backgroundMusicGain;
		controls.selectedAudioOutputDeviceIndex =
			m_selectedAudioOutputDeviceIndex;
		const AudioPlaybackState backgroundMusicState =
			m_audioSystem.GetPlaybackState(m_backgroundMusicSourceHandle);
		controls.backgroundMusicPlaying =
			backgroundMusicState == AudioPlaybackState::Playing;
		controls.backgroundMusicPaused =
			backgroundMusicState == AudioPlaybackState::Paused;
		controls.spatialAudioPlaying =
			m_audioSystem.IsPlaying(m_spatialAudioSourceHandle);
		m_debugUi.Build(frameData, controls);

		m_vsyncEnabled = controls.vsyncEnabled;
		m_gpuInstancingEnabled = controls.gpuInstancingEnabled;
		m_bloomEnabled = controls.bloomEnabled;
		m_particleTrailEnabled = controls.particleTrailEnabled;
		m_physicsDebugDrawEnabled = controls.physicsDebugDrawEnabled;
		m_swayEnabled = controls.swayEnabled;
		const bool audioOutputDeviceChanged =
			controls.selectedAudioOutputDeviceIndex !=
			m_selectedAudioOutputDeviceIndex;
		m_selectedAudioOutputDeviceIndex =
			controls.selectedAudioOutputDeviceIndex;
		if (audioOutputDeviceChanged){

			ApplyAudioOutputDevice();

		}
		if (controls.backgroundMusicGain != m_backgroundMusicGain){

			m_backgroundMusicGain = controls.backgroundMusicGain;
			m_audioSystem.SetGain(
				m_backgroundMusicSourceHandle,
				m_backgroundMusicGain);

		}
		if (controls.playBackgroundMusicRequested){

			m_audioSystem.Play(m_backgroundMusicSourceHandle);

		}
		if (controls.pauseBackgroundMusicRequested){

			m_audioSystem.Pause(m_backgroundMusicSourceHandle);

		}
		if (controls.stopBackgroundMusicRequested){

			m_audioSystem.Stop(m_backgroundMusicSourceHandle);

		}
		if (controls.playSpatialAudioRequested){

			m_audioSystem.Stop(m_spatialAudioSourceHandle);
			m_audioSystem.Play(m_spatialAudioSourceHandle);

		}

	}

	void Render(){

		FrameContext& frameContext = BeginFrame();
		BeginCommandRecording(frameContext);
		SetCommonGraphicsState();

		DrawShadowMapPass();
		DrawSceneColorPass();
		if (m_bloomEnabled){

			DrawBloomPass();

		}
		DrawBackBufferPass();

		EndFrame(frameContext);

	}

	FrameContext& BeginFrame(){

		// 現在のバックバッファに対応するフレーム情報を使う。
		// GPUがまだこのFrameContextのCommandAllocatorを使っているなら、Reset前に待つ。
		FrameContext& frameContext = m_frameContexts[m_frameIndex];
		WaitForFrame(frameContext);
		BuildParticleVertices();
		m_spriteRenderer.Upload(m_frameIndex);
		UpdateConstantBuffer();
		return frameContext;

	}

	void BeginCommandRecording(FrameContext& frameContext){

		ThrowIfFailed(frameContext.commandAllocator->Reset(), "CommandAllocator Reset");
		ThrowIfFailed(
			m_commandList->Reset(
				frameContext.commandAllocator.Get(),
				m_pipelineStateManager.GetPipelineState(m_renderMode, BlendMode::Opaque)),
			"CommandList Reset");

	}

	void SetCommonGraphicsState(){

		ID3D12DescriptorHeap* descriptorHeaps[] = { m_srvHeap.Get() };
		m_commandList->SetDescriptorHeaps(1, descriptorHeaps);
		m_commandList->SetGraphicsRootSignature(m_rootSignature.Get());
		m_commandList->SetGraphicsRootDescriptorTable(9, m_morphTargetSrvGpuHandle);
		m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
		m_commandList->IASetIndexBuffer(&m_indexBufferView);

	}

	void EndFrame(FrameContext& frameContext){

		ThrowIfFailed(m_commandList->Close(), "CommandList Close");

		ID3D12CommandList* commandLists[] = { m_commandList.Get() };
		m_commandQueue->ExecuteCommandLists(1, commandLists);

		// VSync OFFかつTearing対応環境なら、DXGI_PRESENT_ALLOW_TEARINGを付ける。
		// これを付けないと、環境によってはPresent(0, 0)でもリフレッシュレート付近に制限される。
		const UINT syncInterval = m_vsyncEnabled ? 1 : 0;
		const UINT presentFlags = IsTearingEnabled() ? DXGI_PRESENT_ALLOW_TEARING : 0;

		ThrowIfFailed(m_swapChain->Present(syncInterval, presentFlags), "SwapChain Present");

		// このFrameContextのCommandAllocatorが、どのFence値までGPUに使われるかを記録する。
		frameContext.fenceValue = Signal();

		m_frameIndex = m_swapChain->GetCurrentBackBufferIndex();

	}

	void TransitionResource(
		ID3D12Resource* resource,
		D3D12_RESOURCE_STATES stateBefore,
		D3D12_RESOURCE_STATES stateAfter){

		D3D12_RESOURCE_BARRIER barrier{};
		barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
		barrier.Transition.pResource = resource;
		barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
		barrier.Transition.StateBefore = stateBefore;
		barrier.Transition.StateAfter = stateAfter;
		m_commandList->ResourceBarrier(1, &barrier);

	}

	D3D12_CPU_DESCRIPTOR_HANDLE GetCurrentBackBufferRtvHandle() const{

		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();
		rtvHandle.ptr += static_cast<SIZE_T>(m_frameIndex) * m_rtvDescriptorSize;
		return rtvHandle;

	}

	void DrawShadowMapPass(){

		TransitionResource(
			m_shadowMap.Get(),
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
			D3D12_RESOURCE_STATE_DEPTH_WRITE);

		m_commandList->RSSetViewports(1, &m_shadowViewport);
		m_commandList->RSSetScissorRects(1, &m_shadowScissorRect);
		m_commandList->OMSetRenderTargets(0, nullptr, FALSE, &m_shadowDsvHandle);
		m_commandList->ClearDepthStencilView(
			m_shadowDsvHandle,
			D3D12_CLEAR_FLAG_DEPTH,
			1.0f,
			0,
			0,
			nullptr);
		for (const ModelSubMeshDrawItem& drawItem : m_shadowModelDrawItems){

			const ModelInstance& model = m_modelInstances[drawItem.modelIndex];
			ID3D12PipelineState* pipelineState = model.useSkinning
				? m_pipelineStateManager.GetSkinnedShadowPipelineState()
				: m_pipelineStateManager.GetShadowPipelineState();
			m_commandList->SetPipelineState(pipelineState);
			m_commandList->SetGraphicsRootConstantBufferView(
				0,
				model.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
			if (model.useSkinning){

				m_commandList->SetGraphicsRootConstantBufferView(
					8,
					model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];
			if (model.useSkinning){

				SetMorphTargetConstants(
					subMesh,
					model.morphTargetNames,
					model.morphPlayback);

			}
			m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

		}

		DrawInstancedShadowPass();

		TransitionResource(
			m_shadowMap.Get(),
			D3D12_RESOURCE_STATE_DEPTH_WRITE,
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

	}

	void DrawSceneColorPass(){

		TransitionResource(
			m_sceneColorTexture.Get(),
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
			D3D12_RESOURCE_STATE_RENDER_TARGET);

		const float clearColor[] = { 0.0f, 0.0f, 0.1f, 1.0f };
		D3D12_CPU_DESCRIPTOR_HANDLE dsvHandle = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();

		m_commandList->OMSetRenderTargets(1, &m_sceneColorRtvHandle, FALSE, &dsvHandle);
		m_commandList->ClearRenderTargetView(m_sceneColorRtvHandle, clearColor, 0, nullptr);

		// DepthBufferは前フレームの深度値が残るので、毎フレーム1.0でクリアする。
		// DirectX12では、1.0が一番奥、0.0が一番手前として扱われる。
		m_commandList->ClearDepthStencilView(
			dsvHandle,
			D3D12_CLEAR_FLAG_DEPTH,
			1.0f,
			0,
			0,
			nullptr);

		m_commandList->RSSetViewports(1, &m_viewport);
		m_commandList->RSSetScissorRects(1, &m_scissorRect);
		m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
		m_commandList->IASetIndexBuffer(&m_indexBufferView);

		DrawModelPass(BlendMode::Opaque);
		DrawModelPass(BlendMode::Transparent);
		DrawParticlePass();

		TransitionResource(
			m_sceneColorTexture.Get(),
			D3D12_RESOURCE_STATE_RENDER_TARGET,
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

	}

	void DrawBackBufferPass(){

		TransitionResource(
			m_renderTargets[m_frameIndex].Get(),
			D3D12_RESOURCE_STATE_PRESENT,
			D3D12_RESOURCE_STATE_RENDER_TARGET);

		const float clearColor[] = { 0.0f, 0.0f, 0.1f, 1.0f };
		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = GetCurrentBackBufferRtvHandle();
		m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);
		m_commandList->ClearRenderTargetView(rtvHandle, clearColor, 0, nullptr);
		DrawFullscreenPass();
		DrawPhysicsDebugPass();
		m_spriteRenderer.Render(
			m_commandList.Get(),
			m_frameIndex,
			m_srvHeap.Get(),
			m_srvHeap->GetGPUDescriptorHandleForHeapStart(),
			m_srvDescriptorSize);
		m_debugUi.Render(m_commandList.Get());

		TransitionResource(
			m_renderTargets[m_frameIndex].Get(),
			D3D12_RESOURCE_STATE_RENDER_TARGET,
			D3D12_RESOURCE_STATE_PRESENT);

	}

	void DrawBloomPass(){

		MaterialConstants fullscreenConstants{};
		fullscreenConstants.diffuseColor[0] = BloomThreshold;
		fullscreenConstants.diffuseColor[1] = BloomKnee;

		DrawPostEffectPass(
			m_bloomExtractTexture.Get(),
			m_bloomExtractRtvHandle,
			m_pipelineStateManager.GetBloomExtractPipelineState(),
			m_sceneColorSrvGpuHandle,
			{},
			fullscreenConstants);

		fullscreenConstants = {};
		fullscreenConstants.diffuseColor[0] = 1.0f / static_cast<float>(ClientWidth);
		fullscreenConstants.diffuseColor[1] = 1.0f / static_cast<float>(ClientHeight);
		fullscreenConstants.diffuseColor[2] = BloomBlurScale;
		fullscreenConstants.diffuseColor[3] = 0.0f;

		DrawPostEffectPass(
			m_bloomHorizontalBlurTexture.Get(),
			m_bloomHorizontalBlurRtvHandle,
			m_pipelineStateManager.GetBloomBlurPipelineState(),
			m_bloomExtractSrvGpuHandle,
			{},
			fullscreenConstants);

		fullscreenConstants.diffuseColor[2] = 0.0f;
		fullscreenConstants.diffuseColor[3] = BloomBlurScale;

		DrawPostEffectPass(
			m_bloomVerticalBlurTexture.Get(),
			m_bloomVerticalBlurRtvHandle,
			m_pipelineStateManager.GetBloomBlurPipelineState(),
			m_bloomHorizontalBlurSrvGpuHandle,
			{},
			fullscreenConstants);

	}

	void DrawParticlePass(){

		if (m_particleDrawBatches.empty()){

			return;

		}

		m_commandList->SetPipelineState(m_pipelineStateManager.GetParticlePipelineState());
		m_commandList->SetGraphicsRootConstantBufferView(
			0,
			m_particleConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());
		m_commandList->IASetVertexBuffers(
			0,
			1,
			&m_particleVertexBufferViews[m_frameIndex]);
		m_commandList->IASetIndexBuffer(nullptr);
		m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);

		for (const ParticleDrawBatch& batch : m_particleDrawBatches){

			if (batch.textureIndex == InvalidTextureIndex || batch.vertexCount == 0){

				continue;

			}

			m_commandList->SetGraphicsRootDescriptorTable(
				1,
				m_textures[batch.textureIndex].srvGpuHandle);
			m_commandList->DrawInstanced(batch.vertexCount, 1, batch.startVertex, 0);

		}

	}

	void DrawPhysicsDebugPass(){

		if (!m_physicsDebugDrawEnabled ||
			m_physicsDebugVertexCount == 0 ||
			m_whiteTextureIndex == InvalidTextureIndex){

			return;

		}

		m_commandList->SetPipelineState(
			m_pipelineStateManager.GetPhysicsDebugPipelineState());
		m_commandList->SetGraphicsRootConstantBufferView(
			0,
			m_particleConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());
		m_commandList->SetGraphicsRootDescriptorTable(
			1,
			m_textures[m_whiteTextureIndex].srvGpuHandle);
		m_commandList->IASetVertexBuffers(
			0,
			1,
			&m_particleVertexBufferViews[m_frameIndex]);
		m_commandList->IASetIndexBuffer(nullptr);
		m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_LINELIST);
		m_commandList->DrawInstanced(
			m_physicsDebugVertexCount,
			1,
			m_physicsDebugStartVertex,
			0);

	}

	void DrawPostEffectPass(
		ID3D12Resource* renderTarget,
		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle,
		ID3D12PipelineState* pipelineState,
		D3D12_GPU_DESCRIPTOR_HANDLE sourceSrvHandle,
		D3D12_GPU_DESCRIPTOR_HANDLE secondSourceSrvHandle,
		const MaterialConstants& fullscreenConstants){

		TransitionResource(
			renderTarget,
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
			D3D12_RESOURCE_STATE_RENDER_TARGET);

		const float clearColor[] = { 0.0f, 0.0f, 0.0f, 1.0f };
		m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);
		m_commandList->ClearRenderTargetView(rtvHandle, clearColor, 0, nullptr);
		m_commandList->SetPipelineState(pipelineState);
		m_commandList->SetGraphicsRootDescriptorTable(1, sourceSrvHandle);
		if (secondSourceSrvHandle.ptr != 0){

			m_commandList->SetGraphicsRootDescriptorTable(2, secondSourceSrvHandle);

		}
		m_commandList->SetGraphicsRoot32BitConstants(
			7,
			static_cast<UINT>(sizeof(MaterialConstants) / sizeof(float)),
			&fullscreenConstants,
			0);
		DrawFullscreenQuad();

		TransitionResource(
			renderTarget,
			D3D12_RESOURCE_STATE_RENDER_TARGET,
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

	}

	void DrawModelPass(BlendMode blendMode){

		if (blendMode == BlendMode::Transparent){

			DrawTransparentModelPass();
			return;

		}

		for (const ModelSubMeshDrawItem& drawItem : m_opaqueModelDrawItems){

			// 頂点シェーダーで使う行列用ConstantBufferをモデルごとに切り替える。
			const ModelInstance& model = m_modelInstances[drawItem.modelIndex];
			m_commandList->SetGraphicsRootConstantBufferView(
				0,
				model.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
			if (model.useSkinning){

				m_commandList->SetGraphicsRootConstantBufferView(
					8,
					model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			DrawSubMesh(
				m_subMeshes[drawItem.subMeshIndex],
				model.useSkinning,
				model.morphTargetNames,
				model.morphPlayback);

		}

		DrawInstancedModelPass();

	}

	void DrawTransparentModelPass(){

		if (!m_transparentModelDrawItems.empty()){

			const DirectX::XMVECTOR cameraPosition = DirectX::XMLoadFloat3(&m_camera.eye);

			for (ModelSubMeshDrawItem& drawItem : m_transparentModelDrawItems){

				const ModelInstance& model = m_modelInstances[drawItem.modelIndex];
				const DirectX::XMVECTOR modelPosition = DirectX::XMLoadFloat3(&model.transform.position);
				const DirectX::XMVECTOR offset = DirectX::XMVectorSubtract(modelPosition, cameraPosition);
				DirectX::XMStoreFloat(
					&drawItem.distanceSquared,
					DirectX::XMVector3LengthSq(offset));

			}

			std::sort(
				m_transparentModelDrawItems.begin(),
				m_transparentModelDrawItems.end(),
				[](const ModelSubMeshDrawItem& left, const ModelSubMeshDrawItem& right){

					return left.distanceSquared > right.distanceSquared;

				});

			for (const ModelSubMeshDrawItem& drawItem : m_transparentModelDrawItems){

				const ModelInstance& model = m_modelInstances[drawItem.modelIndex];
				m_commandList->SetGraphicsRootConstantBufferView(
					0,
					model.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
				if (model.useSkinning){

					m_commandList->SetGraphicsRootConstantBufferView(
						8,
						model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

				}
				DrawSubMesh(
					m_subMeshes[drawItem.subMeshIndex],
					model.useSkinning,
					model.morphTargetNames,
					model.morphPlayback);

			}

		}

		DrawTransparentInstancedModelPass();

	}

	void SetMorphTargetConstants(
		const SubMesh& subMesh,
		const std::vector<std::string>& morphTargetNames,
		const MorphPlaybackState& morphPlayback){

		MorphConstants morphConstants{};
		if (subMesh.morphVertexCount > 0){

			for (const MorphCategoryPlaybackState& categoryState : morphPlayback.categories){

				for (UINT categoryTargetIndex = 0;
					categoryTargetIndex < categoryState.targetCount;
					++categoryTargetIndex){

					if (morphConstants.activeTargetCount >= MorphTargetSlotCount){

						break;

					}

					const size_t sourceTargetIndex =
						categoryState.targetIndices[categoryTargetIndex];
					if (sourceTargetIndex >= morphTargetNames.size()){

						continue;

					}

					const auto targetIterator = std::find(
						subMesh.morphTargetNames.begin(),
						subMesh.morphTargetNames.end(),
						morphTargetNames[sourceTargetIndex]);
					if (targetIterator == subMesh.morphTargetNames.end()){

						continue;

					}

					const UINT targetIndex = static_cast<UINT>(std::distance(
						subMesh.morphTargetNames.begin(),
						targetIterator));
					const UINT activeTargetIndex = morphConstants.activeTargetCount;
					morphConstants.targetDataOffsets[activeTargetIndex] =
						subMesh.morphTargetDataOffset + targetIndex * subMesh.morphVertexCount;
					morphConstants.weights[activeTargetIndex] = categoryState.weight;
					++morphConstants.activeTargetCount;

				}

			}

			if (morphConstants.activeTargetCount > 0){

				morphConstants.vertexOffset = subMesh.morphVertexOffset;
				morphConstants.vertexCount = subMesh.morphVertexCount;

			}

		}

		m_commandList->SetGraphicsRoot32BitConstants(
			10,
			static_cast<UINT>(sizeof(MorphConstants) / sizeof(UINT)),
			&morphConstants,
			0);

	}

	void DrawSubMesh(
		const SubMesh& subMesh,
		bool useSkinning,
		const std::vector<std::string>& morphTargetNames,
		const MorphPlaybackState& morphPlayback){

		const Material& material = m_materials[subMesh.materialIndex];
		const BlendMode drawBlendMode = m_renderMode == RenderMode::Normal ? BlendMode::Opaque : material.blendMode;
		ID3D12PipelineState* pipelineState = useSkinning
			? m_pipelineStateManager.GetSkinnedPipelineState(m_renderMode, drawBlendMode)
			: m_pipelineStateManager.GetPipelineState(m_renderMode, drawBlendMode);
		m_commandList->SetPipelineState(pipelineState);
		m_commandList->SetGraphicsRootDescriptorTable(
			1,
			m_textures[material.baseTextureIndex].srvGpuHandle);
		m_commandList->SetGraphicsRootDescriptorTable(
			2,
			m_textures[material.shadowTextureIndex].srvGpuHandle);
		m_commandList->SetGraphicsRootDescriptorTable(
			3,
			m_textures[material.specularTextureIndex].srvGpuHandle);
		m_commandList->SetGraphicsRootDescriptorTable(
			4,
			m_textures[material.emissionTextureIndex].srvGpuHandle);
		m_commandList->SetGraphicsRootDescriptorTable(
			5,
			m_textures[material.normalTextureIndex].srvGpuHandle);
		m_commandList->SetGraphicsRootDescriptorTable(
			6,
			m_shadowMapSrvGpuHandle);
		m_commandList->SetGraphicsRoot32BitConstants(
			7,
			static_cast<UINT>(sizeof(MaterialConstants) / sizeof(float)),
			&material.constants,
			0);
		if (useSkinning){

			SetMorphTargetConstants(subMesh, morphTargetNames, morphPlayback);

		}

		m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

	}

	void DrawInstancedShadowPass(){

		if (m_instancedModelGroups.empty()){

			return;

		}

		if (!m_gpuInstancingEnabled){

			DrawNonInstancedShadowPass();
			return;

		}

		for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex){

			const InstancedModelGroup& group = m_instancedModelGroups[groupIndex];
			if (group.instances.empty()){

				continue;

			}

			D3D12_VERTEX_BUFFER_VIEW vertexBufferViews[] = {
				m_vertexBufferView,
				group.hasTransparentSubMeshes
					? group.instanceBufferViews[m_frameIndex]
					: group.instanceBufferView
			};

			ID3D12PipelineState* pipelineState = group.useSkinning
				? m_pipelineStateManager.GetSkinnedInstancedShadowPipelineState()
				: m_pipelineStateManager.GetInstancedShadowPipelineState();
			m_commandList->SetPipelineState(pipelineState);
			m_commandList->SetGraphicsRootConstantBufferView(
				0,
				group.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
			if (group.useSkinning){

				m_commandList->SetGraphicsRootConstantBufferView(
					8,
					group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			m_commandList->IASetVertexBuffers(0, _countof(vertexBufferViews), vertexBufferViews);

			for (const InstancedSubMeshDrawItem& drawItem : m_shadowInstancedDrawItems){

				if (drawItem.groupIndex != groupIndex){

					continue;

				}

				const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];
				if (group.useSkinning){

					SetMorphTargetConstants(
						subMesh,
						group.morphTargetNames,
						group.morphPlayback);

				}
				m_commandList->DrawIndexedInstanced(
					subMesh.indexCount,
					static_cast<UINT>(group.instances.size()),
					subMesh.startIndex,
					0,
					0);

			}

		}

		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

	}

	void DrawInstancedModelPass(){

		if (m_instancedModelGroups.empty()){

			return;

		}

		if (!m_gpuInstancingEnabled){

			DrawNonInstancedModelPass(BlendMode::Opaque);
			return;

		}

		for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex){

			const InstancedModelGroup& group = m_instancedModelGroups[groupIndex];
			if (group.instances.empty()){

				continue;

			}

			D3D12_VERTEX_BUFFER_VIEW vertexBufferViews[] = {
				m_vertexBufferView,
				group.hasTransparentSubMeshes
					? group.instanceBufferViews[m_frameIndex]
					: group.instanceBufferView
			};

			m_commandList->SetGraphicsRootConstantBufferView(
				0,
				group.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
			if (group.useSkinning){

				m_commandList->SetGraphicsRootConstantBufferView(
					8,
					group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			m_commandList->IASetVertexBuffers(0, _countof(vertexBufferViews), vertexBufferViews);

			for (const InstancedSubMeshDrawItem& drawItem : m_opaqueInstancedDrawItems){

				if (drawItem.groupIndex != groupIndex){

					continue;

				}

				const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];
				const Material& material = m_materials[subMesh.materialIndex];
				const BlendMode drawBlendMode = m_renderMode == RenderMode::Normal ? BlendMode::Opaque : material.blendMode;
				ID3D12PipelineState* pipelineState = group.useSkinning
					? m_pipelineStateManager.GetSkinnedInstancedPipelineState(m_renderMode, drawBlendMode)
					: m_pipelineStateManager.GetInstancedPipelineState(m_renderMode, drawBlendMode);
				m_commandList->SetPipelineState(pipelineState);
				m_commandList->SetGraphicsRootDescriptorTable(
					1,
					m_textures[material.baseTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					2,
					m_textures[material.shadowTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					3,
					m_textures[material.specularTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					4,
					m_textures[material.emissionTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					5,
					m_textures[material.normalTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					6,
					m_shadowMapSrvGpuHandle);
				m_commandList->SetGraphicsRoot32BitConstants(
					7,
					static_cast<UINT>(sizeof(MaterialConstants) / sizeof(float)),
					&material.constants,
					0);
				if (group.useSkinning){

					SetMorphTargetConstants(
						subMesh,
						group.morphTargetNames,
						group.morphPlayback);

				}
				m_commandList->DrawIndexedInstanced(
					subMesh.indexCount,
					static_cast<UINT>(group.instances.size()),
					subMesh.startIndex,
					0,
					0);

			}

		}

		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

	}

	void DrawTransparentInstancedModelPass(){

		if (m_transparentInstancedDrawItems.empty()){

			return;

		}

		if (!m_gpuInstancingEnabled){

			DrawNonInstancedModelPass(BlendMode::Transparent);
			return;

		}

		for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex){

			const InstancedModelGroup& group = m_instancedModelGroups[groupIndex];
			if (group.instances.empty() || !group.hasTransparentSubMeshes){

				continue;

			}

			D3D12_VERTEX_BUFFER_VIEW vertexBufferViews[] = {
				m_vertexBufferView,
				group.instanceBufferViews[m_frameIndex]
			};

			m_commandList->SetGraphicsRootConstantBufferView(
				0,
				group.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
			if (group.useSkinning){

				m_commandList->SetGraphicsRootConstantBufferView(
					8,
					group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			m_commandList->IASetVertexBuffers(0, _countof(vertexBufferViews), vertexBufferViews);

			for (const InstancedSubMeshDrawItem& drawItem : m_transparentInstancedDrawItems){

				if (drawItem.groupIndex != groupIndex){

					continue;

				}

				const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];
				const Material& material = m_materials[subMesh.materialIndex];
				const BlendMode drawBlendMode =
					m_renderMode == RenderMode::Normal ? BlendMode::Opaque : material.blendMode;
				ID3D12PipelineState* pipelineState = group.useSkinning
					? m_pipelineStateManager.GetSkinnedInstancedPipelineState(
						m_renderMode,
						drawBlendMode)
					: m_pipelineStateManager.GetInstancedPipelineState(
						m_renderMode,
						drawBlendMode);
				m_commandList->SetPipelineState(pipelineState);
				m_commandList->SetGraphicsRootDescriptorTable(
					1,
					m_textures[material.baseTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					2,
					m_textures[material.shadowTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					3,
					m_textures[material.specularTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					4,
					m_textures[material.emissionTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					5,
					m_textures[material.normalTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					6,
					m_shadowMapSrvGpuHandle);
				m_commandList->SetGraphicsRoot32BitConstants(
					7,
					static_cast<UINT>(sizeof(MaterialConstants) / sizeof(float)),
					&material.constants,
					0);
				if (group.useSkinning){

					SetMorphTargetConstants(
						subMesh,
						group.morphTargetNames,
						group.morphPlayback);

				}
				m_commandList->DrawIndexedInstanced(
					subMesh.indexCount,
					static_cast<UINT>(group.instances.size()),
					subMesh.startIndex,
					0,
					0);

			}

		}

		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

	}

	void DrawNonInstancedShadowPass(){

		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

		for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex){

			const InstancedModelGroup& group = m_instancedModelGroups[groupIndex];
			ID3D12PipelineState* pipelineState = group.useSkinning
				? m_pipelineStateManager.GetSkinnedShadowPipelineState()
				: m_pipelineStateManager.GetShadowPipelineState();
			m_commandList->SetPipelineState(pipelineState);

			for (size_t instanceIndex = 0; instanceIndex < group.instances.size(); ++instanceIndex){

				m_commandList->SetGraphicsRootConstantBufferView(
					0,
					group.nonInstancedConstantBuffers[instanceIndex][m_frameIndex]->GetGPUVirtualAddress());
				if (group.useSkinning){

					m_commandList->SetGraphicsRootConstantBufferView(
						8,
						group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

				}

				for (const InstancedSubMeshDrawItem& drawItem : m_shadowInstancedDrawItems){

					if (drawItem.groupIndex != groupIndex){

						continue;

					}

					const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];
					if (group.useSkinning){

						SetMorphTargetConstants(
							subMesh,
							group.morphTargetNames,
							group.morphPlayback);

					}

					m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

				}

			}

		}

	}

	void DrawNonInstancedModelPass(BlendMode blendMode){

		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
		const std::vector<InstancedSubMeshDrawItem>& drawItems =
			blendMode == BlendMode::Opaque
			? m_opaqueInstancedDrawItems
			: m_transparentInstancedDrawItems;

		for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex){

			const InstancedModelGroup& group = m_instancedModelGroups[groupIndex];

			for (size_t instanceIndex = 0; instanceIndex < group.instances.size(); ++instanceIndex){

				m_commandList->SetGraphicsRootConstantBufferView(
					0,
					group.nonInstancedConstantBuffers[instanceIndex][m_frameIndex]->GetGPUVirtualAddress());
				if (group.useSkinning){

					m_commandList->SetGraphicsRootConstantBufferView(
						8,
						group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

				}

				for (const InstancedSubMeshDrawItem& drawItem : drawItems){

					if (drawItem.groupIndex != groupIndex){

						continue;

					}

					const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];

					DrawSubMesh(
						subMesh,
						group.useSkinning,
						group.morphTargetNames,
						group.morphPlayback);

				}

			}

		}

	}

	void DrawFullscreenPass(){

		MaterialConstants fullscreenConstants{};
		if (!m_bloomEnabled){

			m_commandList->SetPipelineState(m_pipelineStateManager.GetFullscreenPipelineState());
			m_commandList->SetGraphicsRootDescriptorTable(1, m_sceneColorSrvGpuHandle);
			m_commandList->SetGraphicsRoot32BitConstants(
				7,
				static_cast<UINT>(sizeof(MaterialConstants) / sizeof(float)),
				&fullscreenConstants,
				0);
			DrawFullscreenQuad();
			return;

		}

		fullscreenConstants.diffuseColor[0] = BloomStrength;
		m_commandList->SetPipelineState(m_pipelineStateManager.GetBloomCompositePipelineState());
		m_commandList->SetGraphicsRootDescriptorTable(1, m_sceneColorSrvGpuHandle);
		m_commandList->SetGraphicsRootDescriptorTable(2, m_bloomVerticalBlurSrvGpuHandle);
		m_commandList->SetGraphicsRoot32BitConstants(
			7,
			static_cast<UINT>(sizeof(MaterialConstants) / sizeof(float)),
			&fullscreenConstants,
			0);
		DrawFullscreenQuad();

	}

	void DrawFullscreenQuad(){

		m_commandList->IASetVertexBuffers(0, 0, nullptr);
		m_commandList->IASetIndexBuffer(nullptr);
		m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
		m_commandList->RSSetViewports(1, &m_viewport);
		m_commandList->RSSetScissorRects(1, &m_scissorRect);
		m_commandList->DrawInstanced(6, 1, 0, 0);

	}

	void UpdateRenderModeInput(){

		if (InputManager::IsKeyPressed('G')){

			m_gpuInstancingEnabled = !m_gpuInstancingEnabled;

		}

		if (InputManager::IsKeyPressed('B')){

			m_bloomEnabled = !m_bloomEnabled;

		}

		if (InputManager::IsKeyPressed('T')){

			m_particleTrailEnabled = !m_particleTrailEnabled;

		}

	}

	void UpdateAnimationInput(){

		if (InputManager::IsKeyPressed('N')){

			for (ModelInstance& model : m_modelInstances){

				SelectNextAnimationClip(model);

			}

			for (InstancedModelGroup& group : m_instancedModelGroups){

				SelectNextAnimationClip(group);

			}

		}

		if (InputManager::IsKeyPressed('R')){

			for (ModelInstance& model : m_modelInstances){

				model.animationPlayback.timeSeconds = 0.0;

			}

			for (InstancedModelGroup& group : m_instancedModelGroups){

				group.animationPlayback.timeSeconds = 0.0;

			}

		}

	}

	void UpdateMorphTargetInput(){

		bool categoryChanged = false;
		MorphTargetCategory category = MorphTargetCategory::Mouth;
		if (InputManager::IsKeyPressed('1')){

			categoryChanged = true;
			category = MorphTargetCategory::Mouth;

		}
		else if (InputManager::IsKeyPressed('2')){

			categoryChanged = true;
			category = MorphTargetCategory::Eye;

		}
		else if (InputManager::IsKeyPressed('3')){

			categoryChanged = true;
			category = MorphTargetCategory::Brow;

		}
		else if (InputManager::IsKeyPressed('4')){

			categoryChanged = true;
			category = MorphTargetCategory::Tongue;

		}

		if (categoryChanged){

			for (ModelInstance& model : m_modelInstances){

				if (model.useMorphTargets){

					SelectNextMorphTarget(model, category);

				}

			}

			for (InstancedModelGroup& group : m_instancedModelGroups){

				if (group.useMorphTargets){

					SelectNextMorphTarget(group, category);

				}

			}

		}

		if (InputManager::IsKeyPressed('0')){

			for (ModelInstance& model : m_modelInstances){

				if (model.useMorphTargets){

					ClearMorphTargets(model);

				}

			}

			for (InstancedModelGroup& group : m_instancedModelGroups){

				if (group.useMorphTargets){

					ClearMorphTargets(group);

				}

			}

		}

		float weightAdjustment = 0.0f;
		if (InputManager::IsKeyPressed(VK_OEM_4)){

			weightAdjustment -= 0.1f;

		}
		if (InputManager::IsKeyPressed(VK_OEM_6)){

			weightAdjustment += 0.1f;

		}

		if (weightAdjustment == 0.0f){

			return;

		}

		for (ModelInstance& model : m_modelInstances){

			if (model.useMorphTargets){

				AdjustMorphTargetWeight(model, weightAdjustment);

			}

		}

		for (InstancedModelGroup& group : m_instancedModelGroups){

			if (group.useMorphTargets){

				AdjustMorphTargetWeight(group, weightAdjustment);

			}

		}

	}

	void UpdateAnimations(double deltaSeconds){

		for (ModelInstance& model : m_modelInstances){

			UpdateAnimationPlayback(model, deltaSeconds);

		}

		for (InstancedModelGroup& group : m_instancedModelGroups){

			UpdateAnimationPlayback(group, deltaSeconds);

		}

	}

	void UpdateParticleEffectInput(){

		const bool chargeKeyDown = InputManager::IsKeyDown('C');
		if (chargeKeyDown && !m_chargeKeyWasDown){

			if (!m_particleEffectManager.IsPlaying(m_chargeEffectHandle)){

				m_chargeEffectHandle = m_particleEffectManager.Play("charge_shot");

			}

		}

		if (!chargeKeyDown && m_chargeKeyWasDown){

			if (m_particleEffectManager.IsPlaying(m_chargeEffectHandle)){

				m_particleEffectManager.SetFlag(m_chargeEffectHandle, "released", true);
				m_chargeReleased = true;

			}

		}

		if (!m_particleEffectManager.IsPlaying(m_chargeEffectHandle)){

			// 発射が終わった瞬間に命中Effectを再生する。
			// ゲームでは命中判定側からPlayする想定の、最小の連携例
			if (m_chargeEffectHandle != -1 && m_chargeReleased){

				m_particleEffectManager.Play("hit_spark", { 0.0f, 1.2f, -3.0f });

			}

			m_chargeEffectHandle = -1;
			m_chargeReleased = false;

		}

		m_chargeKeyWasDown = chargeKeyDown;

	}

	void ToggleVSync(){

		m_vsyncEnabled = !m_vsyncEnabled;

	}

	bool IsVSyncEnabled() const{

		return m_vsyncEnabled;

	}

	bool IsTearingEnabled() const{

		return !m_vsyncEnabled && m_tearingSupported;

	}

	LightType GetLightType() const{

		return m_sceneLightManager.GetLightType();

	}

	RenderMode GetRenderMode() const{

		return m_renderMode;

	}

	bool IsNormalTextureEnabled() const{

		return m_normalTextureEnabled;

	}

	bool IsGpuInstancingEnabled() const{

		return m_gpuInstancingEnabled;

	}

	bool IsBloomEnabled() const{

		return m_bloomEnabled;

	}

	bool IsParticleTrailEnabled() const{

		return m_particleTrailEnabled;

	}

	bool IsSwayEnabled() const{

		return m_swayEnabled;

	}

	std::string GetActiveAnimationClipName() const{

		for (const ModelInstance& model : m_modelInstances){

			if (model.animationClips.size() < 2){

				continue;

			}

			const size_t activeClipIndex = std::min(
				model.animationPlayback.activeClipIndex,
				model.animationClips.size() - 1);
			return model.animationClips[activeClipIndex].name;

		}

		for (const InstancedModelGroup& group : m_instancedModelGroups){

			if (group.animationClips.size() < 2){

				continue;

			}

			const size_t activeClipIndex = std::min(
				group.animationPlayback.activeClipIndex,
				group.animationClips.size() - 1);
			return group.animationClips[activeClipIndex].name;

		}

		return {};

	}

	std::string GetActiveMorphTargetName() const{

		for (const ModelInstance& model : m_modelInstances){

			if (!model.useMorphTargets || model.morphTargetNames.empty()){

				continue;

			}

			return GetSelectedMorphTargetName(model);

		}

		for (const InstancedModelGroup& group : m_instancedModelGroups){

			if (!group.useMorphTargets || group.morphTargetNames.empty()){

				continue;

			}

			return GetSelectedMorphTargetName(group);

		}

		return {};

	}

	float GetActiveMorphTargetWeight() const{

		for (const ModelInstance& model : m_modelInstances){

			if (model.useMorphTargets && !model.morphTargetNames.empty()){

				return GetSelectedMorphTargetWeight(model);

			}

		}

		for (const InstancedModelGroup& group : m_instancedModelGroups){

			if (group.useMorphTargets && !group.morphTargetNames.empty()){

				return GetSelectedMorphTargetWeight(group);

			}

		}

		return 0.0f;

	}

	UINT GetActiveMorphTargetCount() const{

		for (const ModelInstance& model : m_modelInstances){

			if (model.useMorphTargets && !model.morphTargetNames.empty()){

				return CountActiveMorphTargets(model);

			}

		}

		for (const InstancedModelGroup& group : m_instancedModelGroups){

			if (group.useMorphTargets && !group.morphTargetNames.empty()){

				return CountActiveMorphTargets(group);

			}

		}

		return 0;

	}

	void Shutdown(){

		if (m_commandQueue != nullptr && m_fence != nullptr && m_fenceEvent != nullptr){

			WaitForGpu();

		}

		m_debugUi.Shutdown();
		m_spriteRenderer.Shutdown();
		UnmapConstantBuffers();
		m_physicsSystem.Shutdown();
		m_audioSystem.Shutdown();

		if (m_fenceEvent != nullptr){

			CloseHandle(m_fenceEvent);
			m_fenceEvent = nullptr;

		}

	}

private:
	void EnableDebugLayer(){

#ifdef _DEBUG
		ComPtr<ID3D12Debug> debugController;
		if (SUCCEEDED(D3D12GetDebugInterface(IID_PPV_ARGS(&debugController)))){

			debugController->EnableDebugLayer();

		}
#endif

	}

	void CreateFactory(){

		UINT factoryFlags = 0;

#ifdef _DEBUG
		factoryFlags = DXGI_CREATE_FACTORY_DEBUG;
#endif

		ThrowIfFailed(CreateDXGIFactory2(factoryFlags, IID_PPV_ARGS(&m_factory)), "CreateDXGIFactory2");

	}

	void CheckTearingSupport(){

		BOOL allowTearing = FALSE;

		if (SUCCEEDED(m_factory->CheckFeatureSupport(
			DXGI_FEATURE_PRESENT_ALLOW_TEARING,
			&allowTearing,
			sizeof(allowTearing)))){

			m_tearingSupported = allowTearing == TRUE;

		}

	}

	void CreateDevice(){

		for (UINT adapterIndex = 0; ; ++adapterIndex){

			ComPtr<IDXGIAdapter4> adapter;
			if (FAILED(m_factory->EnumAdapterByGpuPreference(
				adapterIndex,
				DXGI_GPU_PREFERENCE_HIGH_PERFORMANCE,
				IID_PPV_ARGS(&adapter)))){

				break;

			}

			DXGI_ADAPTER_DESC3 adapterDesc{};
			adapter->GetDesc3(&adapterDesc);

			if ((adapterDesc.Flags & DXGI_ADAPTER_FLAG3_SOFTWARE) != 0){

				continue;

			}

			for (D3D_FEATURE_LEVEL featureLevel : FeatureLevels){

				if (SUCCEEDED(D3D12CreateDevice(adapter.Get(), featureLevel, IID_PPV_ARGS(&m_device)))){

					m_featureLevel = featureLevel;
					break;

				}

			}

			if (m_device != nullptr){

				break;

			}

		}

		if (m_device == nullptr){

			ComPtr<IDXGIAdapter> warpAdapter;
			ThrowIfFailed(m_factory->EnumWarpAdapter(IID_PPV_ARGS(&warpAdapter)), "EnumWarpAdapter");

			for (D3D_FEATURE_LEVEL featureLevel : FeatureLevels){

				if (SUCCEEDED(D3D12CreateDevice(warpAdapter.Get(), featureLevel, IID_PPV_ARGS(&m_device)))){

					m_featureLevel = featureLevel;
					break;

				}

			}

		}

		if (m_device == nullptr){

			throw std::runtime_error("D3D12CreateDevice failed.");

		}

	}

	void CreateCommandQueue(){

		D3D12_COMMAND_QUEUE_DESC commandQueueDesc{};
		commandQueueDesc.Type = D3D12_COMMAND_LIST_TYPE_DIRECT;

		ThrowIfFailed(m_device->CreateCommandQueue(&commandQueueDesc, IID_PPV_ARGS(&m_commandQueue)), "CreateCommandQueue");

	}

	void CreateSwapChain(HWND hwnd){

		DXGI_SWAP_CHAIN_DESC1 swapChainDesc{};
		swapChainDesc.Width = ClientWidth;
		swapChainDesc.Height = ClientHeight;
		swapChainDesc.Format = ColorBufferFormat;
		swapChainDesc.SampleDesc.Count = 1;
		swapChainDesc.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT;
		swapChainDesc.BufferCount = FrameBufferCount;
		swapChainDesc.SwapEffect = DXGI_SWAP_EFFECT_FLIP_DISCARD;
		swapChainDesc.Flags = m_tearingSupported ? DXGI_SWAP_CHAIN_FLAG_ALLOW_TEARING : 0;

		ComPtr<IDXGISwapChain1> swapChain;
		ThrowIfFailed(m_factory->CreateSwapChainForHwnd(
			m_commandQueue.Get(),
			hwnd,
			&swapChainDesc,
			nullptr,
			nullptr,
			&swapChain), "CreateSwapChainForHwnd");

		ThrowIfFailed(m_factory->MakeWindowAssociation(hwnd, DXGI_MWA_NO_ALT_ENTER), "MakeWindowAssociation");
		ThrowIfFailed(swapChain.As(&m_swapChain), "SwapChain As IDXGISwapChain3");

		m_frameIndex = m_swapChain->GetCurrentBackBufferIndex();

	}

	void CreateRenderTargetViews(){

		D3D12_DESCRIPTOR_HEAP_DESC rtvHeapDesc{};
		rtvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_RTV;
		rtvHeapDesc.NumDescriptors = FrameBufferCount + 4;

		ThrowIfFailed(m_device->CreateDescriptorHeap(&rtvHeapDesc, IID_PPV_ARGS(&m_rtvHeap)), "CreateDescriptorHeap RTV");

		m_rtvDescriptorSize = m_device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_RTV);

		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();

		for (UINT i = 0; i < FrameBufferCount; ++i){

			ThrowIfFailed(m_swapChain->GetBuffer(i, IID_PPV_ARGS(&m_renderTargets[i])), "SwapChain GetBuffer");

			m_device->CreateRenderTargetView(m_renderTargets[i].Get(), nullptr, rtvHandle);
			rtvHandle.ptr += m_rtvDescriptorSize;

		}

	}

	void CreateSceneColorTexture(){

		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		D3D12_RESOURCE_DESC resourceDesc{};
		resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
		resourceDesc.Alignment = 0;
		resourceDesc.Width = ClientWidth;
		resourceDesc.Height = ClientHeight;
		resourceDesc.DepthOrArraySize = 1;
		resourceDesc.MipLevels = 1;
		resourceDesc.Format = SceneColorFormat;
		resourceDesc.SampleDesc.Count = 1;
		resourceDesc.SampleDesc.Quality = 0;
		resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
		resourceDesc.Flags = D3D12_RESOURCE_FLAG_ALLOW_RENDER_TARGET;

		D3D12_CLEAR_VALUE clearValue{};
		clearValue.Format = SceneColorFormat;
		clearValue.Color[0] = 0.0f;
		clearValue.Color[1] = 0.0f;
		clearValue.Color[2] = 0.1f;
		clearValue.Color[3] = 1.0f;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&heapProperties,
			D3D12_HEAP_FLAG_NONE,
			&resourceDesc,
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
			&clearValue,
			IID_PPV_ARGS(&m_sceneColorTexture)), "CreateCommittedResource SceneColorTexture");

		m_sceneColorRtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();
		m_sceneColorRtvHandle.ptr += static_cast<SIZE_T>(SceneColorRtvIndex) * m_rtvDescriptorSize;
		m_device->CreateRenderTargetView(m_sceneColorTexture.Get(), nullptr, m_sceneColorRtvHandle);

		D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
		srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
		srvDesc.Format = SceneColorFormat;
		srvDesc.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
		srvDesc.Texture2D.MipLevels = 1;

		D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		srvCpuHandle.ptr += static_cast<SIZE_T>(SceneColorSrvIndex) * m_srvDescriptorSize;

		m_sceneColorSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		m_sceneColorSrvGpuHandle.ptr += static_cast<UINT64>(SceneColorSrvIndex) * m_srvDescriptorSize;

		m_device->CreateShaderResourceView(m_sceneColorTexture.Get(), &srvDesc, srvCpuHandle);

	}

	void CreateBloomTextures(){

		CreatePostEffectTexture(
			m_bloomExtractTexture,
			m_bloomExtractRtvHandle,
			m_bloomExtractSrvGpuHandle,
			BloomExtractRtvIndex,
			BloomExtractSrvIndex,
			"CreateCommittedResource BloomExtractTexture");

		CreatePostEffectTexture(
			m_bloomHorizontalBlurTexture,
			m_bloomHorizontalBlurRtvHandle,
			m_bloomHorizontalBlurSrvGpuHandle,
			BloomHorizontalBlurRtvIndex,
			BloomHorizontalBlurSrvIndex,
			"CreateCommittedResource BloomHorizontalBlurTexture");

		CreatePostEffectTexture(
			m_bloomVerticalBlurTexture,
			m_bloomVerticalBlurRtvHandle,
			m_bloomVerticalBlurSrvGpuHandle,
			BloomVerticalBlurRtvIndex,
			BloomVerticalBlurSrvIndex,
			"CreateCommittedResource BloomVerticalBlurTexture");

	}

	void CreatePostEffectTexture(
		ComPtr<ID3D12Resource>& texture,
		D3D12_CPU_DESCRIPTOR_HANDLE& rtvHandle,
		D3D12_GPU_DESCRIPTOR_HANDLE& srvGpuHandle,
		UINT rtvIndex,
		UINT srvIndex,
		const char* createResourceLabel,
		DXGI_FORMAT format = SceneColorFormat){

		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		D3D12_RESOURCE_DESC resourceDesc{};
		resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
		resourceDesc.Alignment = 0;
		resourceDesc.Width = ClientWidth;
		resourceDesc.Height = ClientHeight;
		resourceDesc.DepthOrArraySize = 1;
		resourceDesc.MipLevels = 1;
		resourceDesc.Format = format;
		resourceDesc.SampleDesc.Count = 1;
		resourceDesc.SampleDesc.Quality = 0;
		resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
		resourceDesc.Flags = D3D12_RESOURCE_FLAG_ALLOW_RENDER_TARGET;

		D3D12_CLEAR_VALUE clearValue{};
		clearValue.Format = format;
		clearValue.Color[0] = 0.0f;
		clearValue.Color[1] = 0.0f;
		clearValue.Color[2] = 0.0f;
		clearValue.Color[3] = 1.0f;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&heapProperties,
			D3D12_HEAP_FLAG_NONE,
			&resourceDesc,
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
			&clearValue,
			IID_PPV_ARGS(&texture)), createResourceLabel);

		rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();
		rtvHandle.ptr += static_cast<SIZE_T>(rtvIndex) * m_rtvDescriptorSize;
		m_device->CreateRenderTargetView(texture.Get(), nullptr, rtvHandle);

		D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
		srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
		srvDesc.Format = format;
		srvDesc.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
		srvDesc.Texture2D.MipLevels = 1;

		D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		srvCpuHandle.ptr += static_cast<SIZE_T>(srvIndex) * m_srvDescriptorSize;

		srvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		srvGpuHandle.ptr += static_cast<UINT64>(srvIndex) * m_srvDescriptorSize;

		m_device->CreateShaderResourceView(texture.Get(), &srvDesc, srvCpuHandle);

	}

	void CreateDepthBuffer(){

		// DSVはDepthStencilViewのこと。
		// DepthBufferを描画時に使うためのViewを置くDescriptorHeapを作る。
		D3D12_DESCRIPTOR_HEAP_DESC dsvHeapDesc{};
		dsvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_DSV;
		dsvHeapDesc.NumDescriptors = 2;

		ThrowIfFailed(m_device->CreateDescriptorHeap(&dsvHeapDesc, IID_PPV_ARGS(&m_dsvHeap)), "CreateDescriptorHeap DSV");

		// DepthBufferはGPUが深度を書き込むので、Default Heapに作る。
		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		// DepthBufferは画面サイズと同じ2Dテクスチャとして作る。
		// RenderTargetではなくDepthStencilとして使うので、ALLOW_DEPTH_STENCILを指定する。
		D3D12_RESOURCE_DESC resourceDesc{};
		resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
		resourceDesc.Alignment = 0;
		resourceDesc.Width = ClientWidth;
		resourceDesc.Height = ClientHeight;
		resourceDesc.DepthOrArraySize = 1;
		resourceDesc.MipLevels = 1;
		resourceDesc.Format = DepthBufferFormat;
		resourceDesc.SampleDesc.Count = 1;
		resourceDesc.SampleDesc.Quality = 0;
		resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
		resourceDesc.Flags = D3D12_RESOURCE_FLAG_ALLOW_DEPTH_STENCIL;

		// DepthBufferをクリアするときの値。
		// 深度は1.0でクリアして、これから描くものが手前なら通るようにする。
		D3D12_CLEAR_VALUE clearValue{};
		clearValue.Format = DepthBufferFormat;
		clearValue.DepthStencil.Depth = 1.0f;
		clearValue.DepthStencil.Stencil = 0;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&heapProperties,
			D3D12_HEAP_FLAG_NONE,
			&resourceDesc,
			D3D12_RESOURCE_STATE_DEPTH_WRITE,
			&clearValue,
			IID_PPV_ARGS(&m_depthBuffer)), "CreateCommittedResource DepthBuffer");

		// 作成したDepthBufferをDepthStencilとして見るためのViewを作る。
		D3D12_DEPTH_STENCIL_VIEW_DESC dsvDesc{};
		dsvDesc.Format = DepthBufferFormat;
		dsvDesc.ViewDimension = D3D12_DSV_DIMENSION_TEXTURE2D;

		m_device->CreateDepthStencilView(
			m_depthBuffer.Get(),
			&dsvDesc,
			m_dsvHeap->GetCPUDescriptorHandleForHeapStart());

	}

	void CreateCommandObjects(){

		for (FrameContext& frameContext : m_frameContexts){

			ThrowIfFailed(m_device->CreateCommandAllocator(
				D3D12_COMMAND_LIST_TYPE_DIRECT,
				IID_PPV_ARGS(&frameContext.commandAllocator)), "CreateCommandAllocator");

		}

		ThrowIfFailed(m_device->CreateCommandList(
			0,
			D3D12_COMMAND_LIST_TYPE_DIRECT,
			m_frameContexts[m_frameIndex].commandAllocator.Get(),
			nullptr,
			IID_PPV_ARGS(&m_commandList)), "CreateCommandList");

		ThrowIfFailed(m_commandList->Close(), "CommandList Close");

		for (ResourceUploadContext& uploadContext : m_resourceUploadContexts){

			ThrowIfFailed(m_device->CreateCommandAllocator(
				D3D12_COMMAND_LIST_TYPE_DIRECT,
				IID_PPV_ARGS(&uploadContext.commandAllocator)),
				"CreateCommandAllocator ResourceUpload");
			ThrowIfFailed(m_device->CreateCommandList(
				0,
				D3D12_COMMAND_LIST_TYPE_DIRECT,
				uploadContext.commandAllocator.Get(),
				nullptr,
				IID_PPV_ARGS(&uploadContext.commandList)),
				"CreateCommandList ResourceUpload");
			ThrowIfFailed(
				uploadContext.commandList->Close(),
				"ResourceUpload CommandList Close");

		}

	}

	void CreateFence(){

		ThrowIfFailed(m_device->CreateFence(0, D3D12_FENCE_FLAG_NONE, IID_PPV_ARGS(&m_fence)), "CreateFence");

		m_nextFenceValue = 1;
		m_fenceEvent = CreateEvent(nullptr, FALSE, FALSE, nullptr);

		if (m_fenceEvent == nullptr){

			throw std::runtime_error("CreateEvent failed.");

		}

	}

	void CreateTextureDescriptorHeap(){

		D3D12_DESCRIPTOR_HEAP_DESC srvHeapDesc{};
		srvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV;
		srvHeapDesc.NumDescriptors = MaxTextureCount;
		srvHeapDesc.Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE;

		ThrowIfFailed(m_device->CreateDescriptorHeap(&srvHeapDesc, IID_PPV_ARGS(&m_srvHeap)), "CreateDescriptorHeap SRV");

		m_srvDescriptorSize = m_device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV);

	}

	void CreateShadowMap(){

		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		D3D12_RESOURCE_DESC resourceDesc{};
		resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
		resourceDesc.Alignment = 0;
		resourceDesc.Width = ShadowMapSize;
		resourceDesc.Height = ShadowMapSize;
		resourceDesc.DepthOrArraySize = 1;
		resourceDesc.MipLevels = 1;
		resourceDesc.Format = ShadowMapResourceFormat;
		resourceDesc.SampleDesc.Count = 1;
		resourceDesc.SampleDesc.Quality = 0;
		resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
		resourceDesc.Flags = D3D12_RESOURCE_FLAG_ALLOW_DEPTH_STENCIL;

		D3D12_CLEAR_VALUE clearValue{};
		clearValue.Format = ShadowMapDepthFormat;
		clearValue.DepthStencil.Depth = 1.0f;
		clearValue.DepthStencil.Stencil = 0;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&heapProperties,
			D3D12_HEAP_FLAG_NONE,
			&resourceDesc,
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
			&clearValue,
			IID_PPV_ARGS(&m_shadowMap)), "CreateCommittedResource ShadowMap");

		D3D12_DEPTH_STENCIL_VIEW_DESC dsvDesc{};
		dsvDesc.Format = ShadowMapDepthFormat;
		dsvDesc.ViewDimension = D3D12_DSV_DIMENSION_TEXTURE2D;

		m_shadowDsvHandle = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
		m_shadowDsvHandle.ptr += m_device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_DSV);
		m_device->CreateDepthStencilView(m_shadowMap.Get(), &dsvDesc, m_shadowDsvHandle);

		D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
		srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
		srvDesc.Format = ShadowMapSrvFormat;
		srvDesc.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
		srvDesc.Texture2D.MipLevels = 1;

		D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		srvCpuHandle.ptr += static_cast<SIZE_T>(ShadowMapSrvIndex) * m_srvDescriptorSize;

		m_shadowMapSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		m_shadowMapSrvGpuHandle.ptr += static_cast<UINT64>(ShadowMapSrvIndex) * m_srvDescriptorSize;

		m_device->CreateShaderResourceView(m_shadowMap.Get(), &srvDesc, srvCpuHandle);

		m_shadowViewport.TopLeftX = 0.0f;
		m_shadowViewport.TopLeftY = 0.0f;
		m_shadowViewport.Width = static_cast<float>(ShadowMapSize);
		m_shadowViewport.Height = static_cast<float>(ShadowMapSize);
		m_shadowViewport.MinDepth = 0.0f;
		m_shadowViewport.MaxDepth = 1.0f;

		m_shadowScissorRect.left = 0;
		m_shadowScissorRect.top = 0;
		m_shadowScissorRect.right = ShadowMapSize;
		m_shadowScissorRect.bottom = ShadowMapSize;

	}

	UINT CreateTextureFromFile(const std::filesystem::path& path){

		const bool finishUploadBatch = !m_resourceUploadBatchActive;
		if (finishUploadBatch){

			BeginResourceUploadBatch();

		}

		const auto infoStartTime = std::chrono::steady_clock::now();
		const ImageFileInfo imageInfo = ImageLoader::ReadImageFileInfo(path);
		m_textureDecodeTimeMilliseconds +=
			std::chrono::duration<float, std::milli>(
				std::chrono::steady_clock::now() - infoStartTime).count();

		const auto prepareStartTime = std::chrono::steady_clock::now();
		PreparedTextureUpload preparedUpload = PrepareTextureUpload(
			imageInfo.width,
			imageInfo.height);
		m_textureResourceTimeMilliseconds +=
			std::chrono::duration<float, std::milli>(
				std::chrono::steady_clock::now() - prepareStartTime).count();

		const auto decodeStartTime = std::chrono::steady_clock::now();
		try{

			ImageLoader::DecodeImageFile(
				path,
				imageInfo,
				preparedUpload.layout.Footprint.RowPitch,
				static_cast<size_t>(preparedUpload.uploadBufferSize),
				preparedUpload.mappedData);

		}
		catch (...){

			UnmapPreparedTextureUpload(preparedUpload);
			throw;

		}
		m_textureDecodeTimeMilliseconds +=
			std::chrono::duration<float, std::milli>(
				std::chrono::steady_clock::now() - decodeStartTime).count();

		const auto finishStartTime = std::chrono::steady_clock::now();
		UnmapPreparedTextureUpload(preparedUpload);
		const UINT textureIndex = RecordPreparedTextureUpload(std::move(preparedUpload));
		m_textureResourceTimeMilliseconds +=
			std::chrono::duration<float, std::milli>(
				std::chrono::steady_clock::now() - finishStartTime).count();

		if (finishUploadBatch){

			EndResourceUploadBatch();

		}

		return textureIndex;

	}

	UINT CreateWhiteTexture(){

		ImageData image;
		image.width = 1;
		image.height = 1;
		image.pixels = { 255, 255, 255, 255 };

		return CreateTextureFromImage(image);

	}

	UINT CreateBlackTexture(){

		ImageData image;
		image.width = 1;
		image.height = 1;
		image.pixels = { 0, 0, 0, 255 };

		return CreateTextureFromImage(image);

	}

	UINT CreateFlatNormalTexture(){

		ImageData image;
		image.width = 1;
		image.height = 1;
		image.pixels = { 128, 128, 255, 255 };

		return CreateTextureFromImage(image);

	}

	UINT CreateTextureFromImage(const ImageData& image){

		const auto textureResourceStartTime = std::chrono::steady_clock::now();
		const UINT textureIndex = static_cast<UINT>(m_textures.size());
		if (textureIndex >= MorphTargetSrvIndex){

			throw std::runtime_error("Texture descriptor heap is full.");

		}

		const bool finishUploadBatch = !m_resourceUploadBatchActive;
		if (finishUploadBatch){

			BeginResourceUploadBatch();

		}
		const UINT bytesPerPixel = 4;
		const UINT sourceRowPitch = image.width * bytesPerPixel;

		TextureResource texture;
		ComPtr<ID3D12Resource> uploadResource;

		D3D12_HEAP_PROPERTIES defaultHeapProperties{};
		defaultHeapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
		defaultHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		defaultHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		defaultHeapProperties.CreationNodeMask = 1;
		defaultHeapProperties.VisibleNodeMask = 1;

		D3D12_RESOURCE_DESC textureDesc{};
		textureDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
		textureDesc.Alignment = 0;
		textureDesc.Width = image.width;
		textureDesc.Height = image.height;
		textureDesc.DepthOrArraySize = 1;
		textureDesc.MipLevels = 1;
		textureDesc.Format = ColorBufferFormat;
		textureDesc.SampleDesc.Count = 1;
		textureDesc.SampleDesc.Quality = 0;
		textureDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
		textureDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&defaultHeapProperties,
			D3D12_HEAP_FLAG_NONE,
			&textureDesc,
			D3D12_RESOURCE_STATE_COPY_DEST,
			nullptr,
			IID_PPV_ARGS(&texture.resource)), "CreateCommittedResource Texture");

		D3D12_PLACED_SUBRESOURCE_FOOTPRINT textureLayout{};
		UINT numRows = 0;
		UINT64 rowSizeInBytes = 0;
		UINT64 uploadBufferSize = 0;
		m_device->GetCopyableFootprints(
			&textureDesc,
			0,
			1,
			0,
			&textureLayout,
			&numRows,
			&rowSizeInBytes,
			&uploadBufferSize);

		D3D12_HEAP_PROPERTIES uploadHeapProperties{};
		uploadHeapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
		uploadHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		uploadHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		uploadHeapProperties.CreationNodeMask = 1;
		uploadHeapProperties.VisibleNodeMask = 1;

		D3D12_RESOURCE_DESC uploadDesc{};
		uploadDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		uploadDesc.Alignment = 0;
		uploadDesc.Width = uploadBufferSize;
		uploadDesc.Height = 1;
		uploadDesc.DepthOrArraySize = 1;
		uploadDesc.MipLevels = 1;
		uploadDesc.Format = DXGI_FORMAT_UNKNOWN;
		uploadDesc.SampleDesc.Count = 1;
		uploadDesc.SampleDesc.Quality = 0;
		uploadDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		uploadDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&uploadHeapProperties,
			D3D12_HEAP_FLAG_NONE,
			&uploadDesc,
			D3D12_RESOURCE_STATE_GENERIC_READ,
			nullptr,
			IID_PPV_ARGS(&uploadResource)), "CreateCommittedResource TextureUpload");

		void* mappedData = nullptr;
		ThrowIfFailed(uploadResource->Map(0, nullptr, &mappedData), "TextureUpload Map");

		uint8_t* destination = static_cast<uint8_t*>(mappedData);
		for (UINT y = 0; y < numRows; ++y){

			const uint8_t* source = image.pixels.data() + static_cast<size_t>(sourceRowPitch) * y;
			std::memcpy(
				destination + textureLayout.Footprint.RowPitch * y,
				source,
				sourceRowPitch);

		}

		uploadResource->Unmap(0, nullptr);

		D3D12_TEXTURE_COPY_LOCATION sourceLocation{};
		sourceLocation.pResource = uploadResource.Get();
		sourceLocation.Type = D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT;
		sourceLocation.PlacedFootprint = textureLayout;

		D3D12_TEXTURE_COPY_LOCATION destinationLocation{};
		destinationLocation.pResource = texture.resource.Get();
		destinationLocation.Type = D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX;
		destinationLocation.SubresourceIndex = 0;

		ID3D12GraphicsCommandList* uploadCommandList = GetResourceUploadCommandList();
		uploadCommandList->CopyTextureRegion(
			&destinationLocation,
			0,
			0,
			0,
			&sourceLocation,
			nullptr);

		D3D12_RESOURCE_BARRIER barrier{};
		barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
		barrier.Transition.pResource = texture.resource.Get();
		barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
		barrier.Transition.StateBefore = D3D12_RESOURCE_STATE_COPY_DEST;
		barrier.Transition.StateAfter = D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE;
		uploadCommandList->ResourceBarrier(1, &barrier);
		KeepResourceUploadBuffer(uploadResource);

		D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
		srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
		srvDesc.Format = ColorBufferFormat;
		srvDesc.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
		srvDesc.Texture2D.MipLevels = 1;

		D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		srvCpuHandle.ptr += static_cast<SIZE_T>(textureIndex) * m_srvDescriptorSize;

		texture.srvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		texture.srvGpuHandle.ptr += static_cast<UINT64>(textureIndex) * m_srvDescriptorSize;

		m_device->CreateShaderResourceView(texture.resource.Get(), &srvDesc, srvCpuHandle);
		m_textures.push_back(texture);
		m_textureResourceTimeMilliseconds +=
			std::chrono::duration<float, std::milli>(
				std::chrono::steady_clock::now() - textureResourceStartTime).count();

		if (finishUploadBatch){

			EndResourceUploadBatch();

		}

		return textureIndex;

	}

	PreparedTextureUpload PrepareTextureUpload(UINT width, UINT height){

		if (width == 0 || height == 0){

			throw std::runtime_error("Texture size is zero.");

		}

		PreparedTextureUpload preparedUpload;

		D3D12_HEAP_PROPERTIES defaultHeapProperties{};
		defaultHeapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
		defaultHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		defaultHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		defaultHeapProperties.CreationNodeMask = 1;
		defaultHeapProperties.VisibleNodeMask = 1;

		D3D12_RESOURCE_DESC textureDesc{};
		textureDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
		textureDesc.Alignment = 0;
		textureDesc.Width = width;
		textureDesc.Height = height;
		textureDesc.DepthOrArraySize = 1;
		textureDesc.MipLevels = 1;
		textureDesc.Format = ColorBufferFormat;
		textureDesc.SampleDesc.Count = 1;
		textureDesc.SampleDesc.Quality = 0;
		textureDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
		textureDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&defaultHeapProperties,
			D3D12_HEAP_FLAG_NONE,
			&textureDesc,
			D3D12_RESOURCE_STATE_COPY_DEST,
			nullptr,
			IID_PPV_ARGS(&preparedUpload.texture.resource)),
			"CreateCommittedResource Texture");

		UINT64 rowSizeInBytes = 0;
		m_device->GetCopyableFootprints(
			&textureDesc,
			0,
			1,
			0,
			&preparedUpload.layout,
			&preparedUpload.rowCount,
			&rowSizeInBytes,
			&preparedUpload.uploadBufferSize);
		if (preparedUpload.uploadBufferSize > std::numeric_limits<UINT>::max()){

			throw std::runtime_error("Texture upload buffer is too large for WIC.");

		}

		D3D12_HEAP_PROPERTIES uploadHeapProperties{};
		uploadHeapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
		uploadHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		uploadHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		uploadHeapProperties.CreationNodeMask = 1;
		uploadHeapProperties.VisibleNodeMask = 1;

		D3D12_RESOURCE_DESC uploadDesc{};
		uploadDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		uploadDesc.Alignment = 0;
		uploadDesc.Width = preparedUpload.uploadBufferSize;
		uploadDesc.Height = 1;
		uploadDesc.DepthOrArraySize = 1;
		uploadDesc.MipLevels = 1;
		uploadDesc.Format = DXGI_FORMAT_UNKNOWN;
		uploadDesc.SampleDesc.Count = 1;
		uploadDesc.SampleDesc.Quality = 0;
		uploadDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		uploadDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&uploadHeapProperties,
			D3D12_HEAP_FLAG_NONE,
			&uploadDesc,
			D3D12_RESOURCE_STATE_GENERIC_READ,
			nullptr,
			IID_PPV_ARGS(&preparedUpload.uploadResource)),
			"CreateCommittedResource TextureUpload");

		void* mappedData = nullptr;
		const D3D12_RANGE readRange{ 0, 0 };
		ThrowIfFailed(
			preparedUpload.uploadResource->Map(0, &readRange, &mappedData),
			"TextureUpload Map");
		preparedUpload.mappedData =
			static_cast<std::uint8_t*>(mappedData) + preparedUpload.layout.Offset;
		return preparedUpload;

	}

	void UnmapPreparedTextureUpload(PreparedTextureUpload& preparedUpload){

		if (preparedUpload.uploadResource == nullptr || preparedUpload.mappedData == nullptr){

			return;

		}

		const SIZE_T writtenStart = static_cast<SIZE_T>(preparedUpload.layout.Offset);
		const SIZE_T writtenEnd = static_cast<SIZE_T>(preparedUpload.uploadBufferSize);
		const D3D12_RANGE writtenRange{ writtenStart, writtenEnd };
		preparedUpload.uploadResource->Unmap(0, &writtenRange);
		preparedUpload.mappedData = nullptr;

	}

	UINT RecordPreparedTextureUpload(PreparedTextureUpload&& preparedUpload){

		const UINT textureIndex = static_cast<UINT>(m_textures.size());
		if (textureIndex >= MorphTargetSrvIndex){

			throw std::runtime_error("Texture descriptor heap is full.");

		}

		ID3D12GraphicsCommandList* uploadCommandList = GetResourceUploadCommandList();

		D3D12_TEXTURE_COPY_LOCATION sourceLocation{};
		sourceLocation.pResource = preparedUpload.uploadResource.Get();
		sourceLocation.Type = D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT;
		sourceLocation.PlacedFootprint = preparedUpload.layout;

		D3D12_TEXTURE_COPY_LOCATION destinationLocation{};
		destinationLocation.pResource = preparedUpload.texture.resource.Get();
		destinationLocation.Type = D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX;
		destinationLocation.SubresourceIndex = 0;

		uploadCommandList->CopyTextureRegion(
			&destinationLocation,
			0,
			0,
			0,
			&sourceLocation,
			nullptr);

		D3D12_RESOURCE_BARRIER barrier{};
		barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
		barrier.Transition.pResource = preparedUpload.texture.resource.Get();
		barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
		barrier.Transition.StateBefore = D3D12_RESOURCE_STATE_COPY_DEST;
		barrier.Transition.StateAfter = D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE;
		uploadCommandList->ResourceBarrier(1, &barrier);
		KeepResourceUploadBuffer(preparedUpload.uploadResource);

		D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
		srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
		srvDesc.Format = ColorBufferFormat;
		srvDesc.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
		srvDesc.Texture2D.MipLevels = 1;

		D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		srvCpuHandle.ptr += static_cast<SIZE_T>(textureIndex) * m_srvDescriptorSize;

		preparedUpload.texture.srvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		preparedUpload.texture.srvGpuHandle.ptr +=
			static_cast<UINT64>(textureIndex) * m_srvDescriptorSize;

		m_device->CreateShaderResourceView(
			preparedUpload.texture.resource.Get(),
			&srvDesc,
			srvCpuHandle);
		m_textures.push_back(std::move(preparedUpload.texture));
		return textureIndex;

	}

	void CreateMeshPipeline(){

		// ビルド時に作ったCSOを、相対パスでShadersフォルダから読む。
		// Visual Studio実行時はプロジェクト側、exe直接実行時は出力先側のShadersを見る想定。
		m_vertexShader = FileLoader::LoadBinaryFile(L"Shaders/VertexShader.cso");
		m_instancedVertexShader = FileLoader::LoadBinaryFile(L"Shaders/InstancedVertexShader.cso");
		m_skinnedVertexShader = FileLoader::LoadBinaryFile(L"Shaders/SkinnedVertexShader.cso");
		m_skinnedInstancedVertexShader = FileLoader::LoadBinaryFile(L"Shaders/SkinnedInstancedVertexShader.cso");
		m_shadowVertexShader = FileLoader::LoadBinaryFile(L"Shaders/ShadowVertexShader.cso");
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

		D3D12_DESCRIPTOR_RANGE srvRanges[7]{};
		for (UINT rangeIndex = 0; rangeIndex < _countof(srvRanges); ++rangeIndex){

			srvRanges[rangeIndex].RangeType = D3D12_DESCRIPTOR_RANGE_TYPE_SRV;
			srvRanges[rangeIndex].NumDescriptors = 1;
			srvRanges[rangeIndex].BaseShaderRegister = rangeIndex;
			srvRanges[rangeIndex].RegisterSpace = 0;
			srvRanges[rangeIndex].OffsetInDescriptorsFromTableStart = D3D12_DESCRIPTOR_RANGE_OFFSET_APPEND;

		}

		D3D12_ROOT_PARAMETER rootParameters[11]{};
		rootParameters[0].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
		rootParameters[0].Descriptor.ShaderRegister = 0;
		rootParameters[0].Descriptor.RegisterSpace = 0;
		rootParameters[0].ShaderVisibility = D3D12_SHADER_VISIBILITY_ALL;

		// PixelShaderへBase Texture用のSRVを渡す。
		rootParameters[1].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
		rootParameters[1].DescriptorTable.NumDescriptorRanges = 1;
		rootParameters[1].DescriptorTable.pDescriptorRanges = &srvRanges[0];
		rootParameters[1].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		// PixelShaderへShadow Texture用のSRVを渡す。
		rootParameters[2].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
		rootParameters[2].DescriptorTable.NumDescriptorRanges = 1;
		rootParameters[2].DescriptorTable.pDescriptorRanges = &srvRanges[1];
		rootParameters[2].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		// PixelShaderへSpecular Texture用のSRVを渡す。
		rootParameters[3].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
		rootParameters[3].DescriptorTable.NumDescriptorRanges = 1;
		rootParameters[3].DescriptorTable.pDescriptorRanges = &srvRanges[2];
		rootParameters[3].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		// PixelShaderへEmission Texture用のSRVを渡す。
		rootParameters[4].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
		rootParameters[4].DescriptorTable.NumDescriptorRanges = 1;
		rootParameters[4].DescriptorTable.pDescriptorRanges = &srvRanges[3];
		rootParameters[4].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		// PixelShaderへNormal Texture用のSRVを渡す。
		rootParameters[5].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
		rootParameters[5].DescriptorTable.NumDescriptorRanges = 1;
		rootParameters[5].DescriptorTable.pDescriptorRanges = &srvRanges[4];
		rootParameters[5].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		// PixelShaderへShadowMap用のSRVを渡す。
		rootParameters[6].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
		rootParameters[6].DescriptorTable.NumDescriptorRanges = 1;
		rootParameters[6].DescriptorTable.pDescriptorRanges = &srvRanges[5];
		rootParameters[6].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		// PixelShaderへMaterialの色や光沢パラメータを渡す。
		rootParameters[7].ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS;
		rootParameters[7].Constants.ShaderRegister = 1;
		rootParameters[7].Constants.RegisterSpace = 0;
		rootParameters[7].Constants.Num32BitValues = static_cast<UINT>(sizeof(MaterialConstants) / sizeof(float));
		rootParameters[7].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		// VertexShaderへSkinning用のBone Matrix Paletteを渡す。
		rootParameters[8].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
		rootParameters[8].Descriptor.ShaderRegister = 2;
		rootParameters[8].Descriptor.RegisterSpace = 0;
		rootParameters[8].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;

		// VertexShaderへMorph Targetの頂点差分を渡す。
		rootParameters[9].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
		rootParameters[9].DescriptorTable.NumDescriptorRanges = 1;
		rootParameters[9].DescriptorTable.pDescriptorRanges = &srvRanges[6];
		rootParameters[9].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;

		// VertexShaderへ選択中のMorph TargetとWeightを渡す。
		rootParameters[10].ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS;
		rootParameters[10].Constants.ShaderRegister = 3;
		rootParameters[10].Constants.RegisterSpace = 0;
		rootParameters[10].Constants.Num32BitValues =
			static_cast<UINT>(sizeof(MorphConstants) / sizeof(UINT));
		rootParameters[10].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;

		D3D12_STATIC_SAMPLER_DESC samplerDescs[3]{};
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

		// RootSignatureには、シェーダーへ渡すリソースの受け口を登録する。
		// 今回はb0からb3、t0からt6、s0からs2を設定する。
		D3D12_ROOT_SIGNATURE_DESC rootSignatureDesc{};
		rootSignatureDesc.NumParameters = _countof(rootParameters);
		rootSignatureDesc.pParameters = rootParameters;
		rootSignatureDesc.NumStaticSamplers = _countof(samplerDescs);
		rootSignatureDesc.pStaticSamplers = samplerDescs;
		rootSignatureDesc.Flags = D3D12_ROOT_SIGNATURE_FLAG_ALLOW_INPUT_ASSEMBLER_INPUT_LAYOUT;

		// RootSignatureはDescから直接作れない。
		// まずバイナリ形式へシリアライズしてからCreateRootSignatureへ渡す。
		ComPtr<ID3DBlob> rootSignatureBlob;
		ComPtr<ID3DBlob> errorBlob;
		HRESULT serializeResult = D3D12SerializeRootSignature(
			&rootSignatureDesc,
			D3D_ROOT_SIGNATURE_VERSION_1,
			&rootSignatureBlob,
			&errorBlob);

		if (FAILED(serializeResult)){

			// シリアライズ失敗時は、DirectX側が出した説明文を優先して表示する。
			if (errorBlob != nullptr){

				throw std::runtime_error(static_cast<const char*>(errorBlob->GetBufferPointer()));

			}

			CheckHResult(serializeResult, "D3D12SerializeRootSignature");

		}

		// シリアライズ済みRootSignatureから、実際にGPUで使うRootSignatureを作る。
		ThrowIfFailed(m_device->CreateRootSignature(
			0,
			rootSignatureBlob->GetBufferPointer(),
			rootSignatureBlob->GetBufferSize(),
			IID_PPV_ARGS(&m_rootSignature)), "CreateRootSignature");

		// Vertex構造体の中身を、頂点シェーダーの入力セマンティクスへ対応させる。
		D3D12_INPUT_ELEMENT_DESC inputElements[] = {

			{ "POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, position)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, color)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "NORMAL", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, normal)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TANGENT", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, tangent)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, texcoord)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 }

		};

		D3D12_INPUT_ELEMENT_DESC instancedInputElements[] = {

			{ "POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, position)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, color)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "NORMAL", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, normal)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TANGENT", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, tangent)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, texcoord)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "INSTANCEWORLD", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 1, static_cast<UINT>(offsetof(InstanceData, world) + sizeof(float) * 0), D3D12_INPUT_CLASSIFICATION_PER_INSTANCE_DATA, 1 },
			{ "INSTANCEWORLD", 1, DXGI_FORMAT_R32G32B32A32_FLOAT, 1, static_cast<UINT>(offsetof(InstanceData, world) + sizeof(float) * 4), D3D12_INPUT_CLASSIFICATION_PER_INSTANCE_DATA, 1 },
			{ "INSTANCEWORLD", 2, DXGI_FORMAT_R32G32B32A32_FLOAT, 1, static_cast<UINT>(offsetof(InstanceData, world) + sizeof(float) * 8), D3D12_INPUT_CLASSIFICATION_PER_INSTANCE_DATA, 1 },
			{ "INSTANCEWORLD", 3, DXGI_FORMAT_R32G32B32A32_FLOAT, 1, static_cast<UINT>(offsetof(InstanceData, world) + sizeof(float) * 12), D3D12_INPUT_CLASSIFICATION_PER_INSTANCE_DATA, 1 }

		};

		D3D12_INPUT_ELEMENT_DESC skinnedInputElements[] = {

			{ "POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, position)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, color)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "NORMAL", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, normal)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TANGENT", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, tangent)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, texcoord)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "BONEINDICES", 0, DXGI_FORMAT_R32G32B32A32_UINT, 0, static_cast<UINT>(offsetof(Vertex, boneIndices)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "BONEWEIGHTS", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, boneWeights)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 }

		};

		D3D12_INPUT_ELEMENT_DESC skinnedInstancedInputElements[] = {

			{ "POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, position)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, color)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "NORMAL", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, normal)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TANGENT", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, tangent)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, texcoord)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "BONEINDICES", 0, DXGI_FORMAT_R32G32B32A32_UINT, 0, static_cast<UINT>(offsetof(Vertex, boneIndices)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "BONEWEIGHTS", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, boneWeights)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "INSTANCEWORLD", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 1, static_cast<UINT>(offsetof(InstanceData, world) + sizeof(float) * 0), D3D12_INPUT_CLASSIFICATION_PER_INSTANCE_DATA, 1 },
			{ "INSTANCEWORLD", 1, DXGI_FORMAT_R32G32B32A32_FLOAT, 1, static_cast<UINT>(offsetof(InstanceData, world) + sizeof(float) * 4), D3D12_INPUT_CLASSIFICATION_PER_INSTANCE_DATA, 1 },
			{ "INSTANCEWORLD", 2, DXGI_FORMAT_R32G32B32A32_FLOAT, 1, static_cast<UINT>(offsetof(InstanceData, world) + sizeof(float) * 8), D3D12_INPUT_CLASSIFICATION_PER_INSTANCE_DATA, 1 },
			{ "INSTANCEWORLD", 3, DXGI_FORMAT_R32G32B32A32_FLOAT, 1, static_cast<UINT>(offsetof(InstanceData, world) + sizeof(float) * 12), D3D12_INPUT_CLASSIFICATION_PER_INSTANCE_DATA, 1 }

		};

		D3D12_INPUT_ELEMENT_DESC particleInputElements[] = {

			{ "POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(ParticleVertex, position)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(ParticleVertex, color)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(ParticleVertex, texcoord)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 }

		};

		PipelineStateManager::BuildSettings pipelineSettings{};
		pipelineSettings.rootSignature = m_rootSignature.Get();
		pipelineSettings.vertexShaderData = m_vertexShader.data();
		pipelineSettings.vertexShaderSize = m_vertexShader.size();
		pipelineSettings.instancedVertexShaderData = m_instancedVertexShader.data();
		pipelineSettings.instancedVertexShaderSize = m_instancedVertexShader.size();
		pipelineSettings.skinnedVertexShaderData = m_skinnedVertexShader.data();
		pipelineSettings.skinnedVertexShaderSize = m_skinnedVertexShader.size();
		pipelineSettings.skinnedInstancedVertexShaderData = m_skinnedInstancedVertexShader.data();
		pipelineSettings.skinnedInstancedVertexShaderSize = m_skinnedInstancedVertexShader.size();
		pipelineSettings.fullscreenVertexShaderData = m_fullscreenVertexShader.data();
		pipelineSettings.fullscreenVertexShaderSize = m_fullscreenVertexShader.size();
		pipelineSettings.shadowVertexShaderData = m_shadowVertexShader.data();
		pipelineSettings.shadowVertexShaderSize = m_shadowVertexShader.size();
		pipelineSettings.instancedShadowVertexShaderData = m_instancedShadowVertexShader.data();
		pipelineSettings.instancedShadowVertexShaderSize = m_instancedShadowVertexShader.size();
		pipelineSettings.skinnedShadowVertexShaderData = m_skinnedShadowVertexShader.data();
		pipelineSettings.skinnedShadowVertexShaderSize = m_skinnedShadowVertexShader.size();
		pipelineSettings.skinnedInstancedShadowVertexShaderData =
			m_skinnedInstancedShadowVertexShader.data();
		pipelineSettings.skinnedInstancedShadowVertexShaderSize =
			m_skinnedInstancedShadowVertexShader.size();
		pipelineSettings.pixelShaderData = m_phongPixelShader.data();
		pipelineSettings.pixelShaderSize = m_phongPixelShader.size();
		pipelineSettings.normalPixelShaderData = m_normalPixelShader.data();
		pipelineSettings.normalPixelShaderSize = m_normalPixelShader.size();
		pipelineSettings.fullscreenPixelShaderData = m_fullscreenPixelShader.data();
		pipelineSettings.fullscreenPixelShaderSize = m_fullscreenPixelShader.size();
		pipelineSettings.particleVertexShaderData = m_particleVertexShader.data();
		pipelineSettings.particleVertexShaderSize = m_particleVertexShader.size();
		pipelineSettings.particlePixelShaderData = m_particlePixelShader.data();
		pipelineSettings.particlePixelShaderSize = m_particlePixelShader.size();
		pipelineSettings.bloomExtractPixelShaderData = m_bloomExtractPixelShader.data();
		pipelineSettings.bloomExtractPixelShaderSize = m_bloomExtractPixelShader.size();
		pipelineSettings.bloomBlurPixelShaderData = m_bloomBlurPixelShader.data();
		pipelineSettings.bloomBlurPixelShaderSize = m_bloomBlurPixelShader.size();
		pipelineSettings.bloomCompositePixelShaderData = m_bloomCompositePixelShader.data();
		pipelineSettings.bloomCompositePixelShaderSize = m_bloomCompositePixelShader.size();
		pipelineSettings.colorBufferFormat = ColorBufferFormat;
		pipelineSettings.sceneColorFormat = SceneColorFormat;
		pipelineSettings.depthBufferFormat = DepthBufferFormat;
		pipelineSettings.inputElements = inputElements;
		pipelineSettings.inputElementCount = _countof(inputElements);
		pipelineSettings.instancedInputElements = instancedInputElements;
		pipelineSettings.instancedInputElementCount = _countof(instancedInputElements);
		pipelineSettings.skinnedInputElements = skinnedInputElements;
		pipelineSettings.skinnedInputElementCount = _countof(skinnedInputElements);
		pipelineSettings.skinnedInstancedInputElements = skinnedInstancedInputElements;
		pipelineSettings.skinnedInstancedInputElementCount = _countof(skinnedInstancedInputElements);
		pipelineSettings.particleInputElements = particleInputElements;
		pipelineSettings.particleInputElementCount = _countof(particleInputElements);
		m_pipelineStateManager.Initialize(m_device.Get(), pipelineSettings);

		// Viewportは、クリップ空間から変換された結果を画面のどこへ出すかを決める。
		m_viewport.TopLeftX = 0.0f;
		m_viewport.TopLeftY = 0.0f;
		m_viewport.Width = static_cast<float>(ClientWidth);
		m_viewport.Height = static_cast<float>(ClientHeight);
		m_viewport.MinDepth = 0.0f;
		m_viewport.MaxDepth = 1.0f;

		// ScissorRectは、実際に描画してよい範囲を決める。
		// Viewportが変換先、ScissorRectが切り抜き範囲というイメージ。
		m_scissorRect.left = 0;
		m_scissorRect.top = 0;
		m_scissorRect.right = ClientWidth;
		m_scissorRect.bottom = ClientHeight;

	}

	void CreateModelTextureCache(
		const std::vector<std::filesystem::path>& texturePaths,
		std::unordered_map<std::wstring, UINT>& textureCache){

		std::vector<std::filesystem::path> pendingTexturePaths;
		pendingTexturePaths.reserve(texturePaths.size());
		for (const std::filesystem::path& texturePath : texturePaths){

			const std::wstring cacheKey = texturePath.lexically_normal().wstring();
			if (!textureCache.contains(cacheKey)){

				pendingTexturePaths.push_back(texturePath);

			}

		}

		textureCache.reserve(textureCache.size() + pendingTexturePaths.size());
		for (size_t batchStart = 0;
			batchStart < pendingTexturePaths.size();
			batchStart += ModelTextureDecodeBatchSize){

			const size_t batchEnd = std::min(
				batchStart + ModelTextureDecodeBatchSize,
				pendingTexturePaths.size());
			const size_t batchTextureCount = batchEnd - batchStart;

			const auto infoStartTime = std::chrono::steady_clock::now();
			std::vector<ImageFileInfo> imageInfos(batchTextureCount);
			std::vector<std::exception_ptr> infoExceptions(batchTextureCount);
			std::vector<std::thread> infoThreads;
			infoThreads.reserve(batchTextureCount);
			try{

				for (size_t batchTextureIndex = 0;
					batchTextureIndex < batchTextureCount;
					++batchTextureIndex){

					infoThreads.emplace_back(
						[&, batchTextureIndex,
						texturePath = pendingTexturePaths[batchStart + batchTextureIndex]](){

						try{

							imageInfos[batchTextureIndex] =
								ImageLoader::ReadImageFileInfo(texturePath);

						}
						catch (...){

							infoExceptions[batchTextureIndex] = std::current_exception();

						}

					});

				}

			}
			catch (...){

				for (std::thread& infoThread : infoThreads){

					infoThread.join();

				}
				throw;

			}

			for (std::thread& infoThread : infoThreads){

				infoThread.join();

			}
			for (const std::exception_ptr& infoException : infoExceptions){

				if (infoException){

					std::rethrow_exception(infoException);

				}

			}
			m_textureDecodeTimeMilliseconds +=
				std::chrono::duration<float, std::milli>(
					std::chrono::steady_clock::now() - infoStartTime).count();

			const auto prepareStartTime = std::chrono::steady_clock::now();
			std::vector<PreparedTextureUpload> preparedUploads;
			preparedUploads.reserve(batchTextureCount);
			try{

				for (const ImageFileInfo& imageInfo : imageInfos){

					preparedUploads.push_back(PrepareTextureUpload(
						imageInfo.width,
						imageInfo.height));

				}

			}
			catch (...){

				for (PreparedTextureUpload& preparedUpload : preparedUploads){

					UnmapPreparedTextureUpload(preparedUpload);

				}
				throw;

			}
			m_textureResourceTimeMilliseconds +=
				std::chrono::duration<float, std::milli>(
					std::chrono::steady_clock::now() - prepareStartTime).count();

			const auto decodeStartTime = std::chrono::steady_clock::now();
			std::vector<std::exception_ptr> decodeExceptions(batchTextureCount);
			std::vector<std::thread> decodeThreads;
			decodeThreads.reserve(batchTextureCount);
			try{

				for (size_t batchTextureIndex = 0;
					batchTextureIndex < batchTextureCount;
					++batchTextureIndex){

					decodeThreads.emplace_back(
						[&, batchTextureIndex,
						texturePath = pendingTexturePaths[batchStart + batchTextureIndex]](){

						PreparedTextureUpload& preparedUpload =
							preparedUploads[batchTextureIndex];
						try{

							ImageLoader::DecodeImageFile(
								texturePath,
								imageInfos[batchTextureIndex],
								preparedUpload.layout.Footprint.RowPitch,
								static_cast<size_t>(preparedUpload.uploadBufferSize),
								preparedUpload.mappedData);

						}
						catch (...){

							decodeExceptions[batchTextureIndex] = std::current_exception();

						}

					});

				}

			}
			catch (...){

				for (std::thread& decodeThread : decodeThreads){

					decodeThread.join();

				}
				for (PreparedTextureUpload& preparedUpload : preparedUploads){

					UnmapPreparedTextureUpload(preparedUpload);

				}
				throw;

			}

			for (std::thread& decodeThread : decodeThreads){

				decodeThread.join();

			}
			m_textureDecodeTimeMilliseconds +=
				std::chrono::duration<float, std::milli>(
					std::chrono::steady_clock::now() - decodeStartTime).count();

			for (const std::exception_ptr& decodeException : decodeExceptions){

				if (decodeException){

					for (PreparedTextureUpload& preparedUpload : preparedUploads){

						UnmapPreparedTextureUpload(preparedUpload);

					}
					std::rethrow_exception(decodeException);

				}

			}

			const auto recordStartTime = std::chrono::steady_clock::now();
			for (size_t batchTextureIndex = 0;
				batchTextureIndex < preparedUploads.size();
				++batchTextureIndex){

				const size_t texturePathIndex = batchStart + batchTextureIndex;
				const std::wstring cacheKey =
					pendingTexturePaths[texturePathIndex].lexically_normal().wstring();
				UnmapPreparedTextureUpload(preparedUploads[batchTextureIndex]);
				const UINT textureIndex = RecordPreparedTextureUpload(
					std::move(preparedUploads[batchTextureIndex]));
				textureCache.emplace(cacheKey, textureIndex);

			}
			SubmitResourceUploadContext();
			m_textureResourceTimeMilliseconds +=
				std::chrono::duration<float, std::milli>(
					std::chrono::steady_clock::now() - recordStartTime).count();

		}

	}

	std::vector<std::filesystem::path> CollectOverrideTexturePaths(
		const std::vector<ModelLoadSettings>& modelSettings){

		std::vector<std::filesystem::path> texturePaths;
		std::unordered_map<std::wstring, bool> collectedTexturePaths;
		const auto appendTexturePath = [&texturePaths, &collectedTexturePaths](
			const std::filesystem::path& texturePath){

			if (texturePath.empty()){

				return;

			}

			const std::wstring cacheKey = texturePath.lexically_normal().wstring();
			if (collectedTexturePaths.emplace(cacheKey, true).second){

				texturePaths.push_back(texturePath);

			}

		};

		for (const ModelLoadSettings& setting : modelSettings){

			for (const auto& materialOverrideEntry : setting.materialOverrides){

				const MaterialOverride& materialOverride = materialOverrideEntry.second;
				appendTexturePath(materialOverride.baseTexturePath);
				appendTexturePath(materialOverride.shadowTexturePath);
				appendTexturePath(materialOverride.specularTexturePath);
				appendTexturePath(materialOverride.emissionTexturePath);
				appendTexturePath(materialOverride.normalTexturePath);

			}

		}

		return texturePaths;

	}

	void CreateMeshBuffers(){

		const std::vector<ModelLoadSettings> modelSettings = ModelLoader::LoadSceneConfig(SceneConfigPath);
		if (modelSettings.empty()){

			throw std::runtime_error("Scene config has no models.");

		}

		std::unordered_map<std::string, size_t> uniqueModelIndices;
		uniqueModelIndices.reserve(modelSettings.size());
		std::vector<const ModelLoadSettings*> uniqueModelSettings;
		uniqueModelSettings.reserve(modelSettings.size());
		for (const ModelLoadSettings& setting : modelSettings){

			const bool inserted = uniqueModelIndices.emplace(
				setting.modelKey,
				uniqueModelSettings.size()).second;
			if (inserted){

				uniqueModelSettings.push_back(&setting);

			}

		}

		std::vector<MeshData> importedModelData(uniqueModelSettings.size());
		std::vector<float> modelImportTimes(uniqueModelSettings.size(), 0.0f);
		std::vector<std::exception_ptr> modelImportExceptions(uniqueModelSettings.size());
		std::vector<std::thread> modelImportThreads;
		modelImportThreads.reserve(uniqueModelSettings.size());
		// Modelごとに独立したAssimp::Importerを使うLoadModelを並列実行する。
		try{

			for (size_t modelIndex = 0;
				modelIndex < uniqueModelSettings.size();
				++modelIndex){

				modelImportThreads.emplace_back([&, modelIndex](){

					const auto modelImportStartTime = std::chrono::steady_clock::now();
					try{

						importedModelData[modelIndex] =
							ModelLoader::LoadModel(*uniqueModelSettings[modelIndex]);

					}
					catch (...){

						modelImportExceptions[modelIndex] = std::current_exception();

					}
					modelImportTimes[modelIndex] =
						std::chrono::duration<float, std::milli>(
							std::chrono::steady_clock::now() - modelImportStartTime).count();

				});

			}

		}
		catch (...){

			for (std::thread& modelImportThread : modelImportThreads){

				modelImportThread.join();

			}

			throw;

		}

		std::unordered_map<std::wstring, UINT> textureCache;
		try{

			// JSONから確定するTextureを、Assimpの読み込みと同時に準備する。
			CreateModelTextureCache(
				CollectOverrideTexturePaths(modelSettings),
				textureCache);

		}
		catch (...){

			for (std::thread& modelImportThread : modelImportThreads){

				modelImportThread.join();

			}

			throw;

		}

		for (std::thread& modelImportThread : modelImportThreads){

			modelImportThread.join();

		}
		for (const std::exception_ptr& modelImportException : modelImportExceptions){

			if (modelImportException){

				std::rethrow_exception(modelImportException);

			}

		}
		m_modelImportTimeMilliseconds = modelImportTimes.empty()
			? 0.0f
			: *std::max_element(modelImportTimes.begin(), modelImportTimes.end());

		std::vector<Vertex> vertices;
		std::vector<uint32_t> indices;
		std::vector<MorphVertexDelta> morphVertexDeltas;
		std::unordered_map<std::string, MeshData> importedModels;
		importedModels.reserve(uniqueModelSettings.size());
		for (size_t modelIndex = 0; modelIndex < uniqueModelSettings.size(); ++modelIndex){

			importedModels.emplace(
				uniqueModelSettings[modelIndex]->modelKey,
				std::move(importedModelData[modelIndex]));

		}

		m_whiteTextureIndex = CreateWhiteTexture();
		const UINT whiteTextureIndex = m_whiteTextureIndex;
		const UINT blackTextureIndex = CreateBlackTexture();
		const UINT flatNormalTextureIndex = CreateFlatNormalTexture();

		size_t totalVertexCount = 0;
		size_t totalIndexCount = 0;
		size_t totalMaterialCount = 0;
		size_t totalSubMeshCount = 0;
		size_t totalMorphVertexCount = 0;
		for (const auto& importedModel : importedModels){

			const MeshData& meshData = importedModel.second;

			totalVertexCount += meshData.vertices.size();
			totalIndexCount += meshData.indices.size();
			totalMaterialCount += meshData.materials.size();
			totalSubMeshCount += meshData.subMeshes.size();
			for (const MorphTargetSet& morphTargetSet : meshData.morphTargetSets){

				for (const MorphTarget& morphTarget : morphTargetSet.targets){

					totalMorphVertexCount += morphTarget.vertexDeltas.size();

				}

			}

		}
		vertices.reserve(totalVertexCount);
		indices.reserve(totalIndexCount);
		morphVertexDeltas.reserve(totalMorphVertexCount);

		std::unordered_map<std::string, LoadedModelInfo> loadedModels;
		loadedModels.reserve(uniqueModelSettings.size());
		m_subMeshes.clear();
		m_subMeshes.reserve(totalSubMeshCount);
		m_materials.clear();
		m_materials.reserve(totalMaterialCount);
		m_modelInstances.clear();
		m_instancedModelGroups.clear();

		std::vector<std::filesystem::path> modelTexturePaths;
		modelTexturePaths.reserve(totalMaterialCount * 5);
		std::unordered_map<std::wstring, size_t> texturePathIndices;
		texturePathIndices.reserve(totalMaterialCount * 5);
		const auto appendTexturePath =
			[&modelTexturePaths, &texturePathIndices](const std::filesystem::path& texturePath){

			if (texturePath.empty()){

				return;

			}

			const std::wstring cacheKey = texturePath.lexically_normal().wstring();
			if (texturePathIndices.emplace(cacheKey, modelTexturePaths.size()).second){

				modelTexturePaths.push_back(texturePath);

			}

		};
		std::unordered_map<std::string, bool> collectedModelTextures;
		collectedModelTextures.reserve(uniqueModelSettings.size());
		for (const ModelLoadSettings& setting : modelSettings){

			if (!collectedModelTextures.emplace(setting.modelKey, true).second){

				continue;

			}

			const MeshData& meshData = importedModels.at(setting.modelKey);
			for (const Material& material : meshData.materials){

				appendTexturePath(material.baseTexturePath);
				appendTexturePath(material.shadowTexturePath);
				appendTexturePath(material.specularTexturePath);
				appendTexturePath(material.emissionTexturePath);
				appendTexturePath(material.normalTexturePath);

			}

		}

		CreateModelTextureCache(modelTexturePaths, textureCache);

		const auto loadTexture = [&](const std::filesystem::path& texturePath, UINT fallbackTextureIndex){

			if (texturePath.empty()){

				return fallbackTextureIndex;

			}

			const std::wstring cacheKey = texturePath.lexically_normal().wstring();
			const auto iterator = textureCache.find(cacheKey);
			if (iterator == textureCache.end()){

				throw std::runtime_error("Predecoded model texture was not found.");

			}

			return iterator->second;

		};

		for (const ModelLoadSettings& setting : modelSettings){

			if (setting.physics.bodyType != PhysicsBodyType::None && setting.useInstancing){

				throw std::runtime_error("PhysX bodies must be non-instanced.");

			}

			if (setting.physics.bodyType != PhysicsBodyType::None &&
				setting.physics.shapeType == PhysicsShapeType::Box &&
				setting.defaultModel != DefaultModelType::Cube){

				throw std::runtime_error("PhysX box bodies require a default cube.");

			}

			if (setting.physics.bodyType != PhysicsBodyType::None &&
				setting.physics.shapeType == PhysicsShapeType::Capsule &&
				setting.defaultModel != DefaultModelType::Capsule){

				throw std::runtime_error("PhysX capsule bodies require a default capsule.");

			}

			auto loadedModelIterator = loadedModels.find(setting.modelKey);
			if (loadedModelIterator == loadedModels.end()){

				MeshData meshData = std::move(importedModels.at(setting.modelKey));
				const uint32_t baseVertex = static_cast<uint32_t>(vertices.size());
				const UINT baseIndex = static_cast<UINT>(indices.size());
				const UINT materialBase = static_cast<UINT>(m_materials.size());
				const UINT subMeshStart = static_cast<UINT>(m_subMeshes.size());
				std::vector<UINT> morphTargetDataOffsets(meshData.morphTargetSets.size(), 0);

				vertices.insert(vertices.end(), meshData.vertices.begin(), meshData.vertices.end());
				for (const uint32_t index : meshData.indices){

					indices.push_back(baseVertex + index);

				}

				for (Material& material : meshData.materials){

					material.baseTextureIndex = loadTexture(material.baseTexturePath, whiteTextureIndex);
					material.shadowTextureIndex = loadTexture(material.shadowTexturePath, material.baseTextureIndex);
					material.specularTextureIndex = loadTexture(material.specularTexturePath, blackTextureIndex);
					material.emissionTextureIndex = loadTexture(material.emissionTexturePath, blackTextureIndex);
					material.normalTextureIndex = loadTexture(material.normalTexturePath, flatNormalTextureIndex);
					m_materials.push_back(std::move(material));

				}

				for (size_t morphTargetSetIndex = 0;
					morphTargetSetIndex < meshData.morphTargetSets.size();
					++morphTargetSetIndex){

					const MorphTargetSet& morphTargetSet =
						meshData.morphTargetSets[morphTargetSetIndex];
					morphTargetDataOffsets[morphTargetSetIndex] =
						static_cast<UINT>(morphVertexDeltas.size());

					for (const MorphTarget& morphTarget : morphTargetSet.targets){

						morphVertexDeltas.insert(
							morphVertexDeltas.end(),
							morphTarget.vertexDeltas.begin(),
							morphTarget.vertexDeltas.end());

					}

				}

				for (SubMesh subMesh : meshData.subMeshes){

					subMesh.startIndex += baseIndex;
					subMesh.materialIndex += materialBase;
					if (subMesh.morphTargetSetIndex >= 0){

						const size_t morphTargetSetIndex =
							static_cast<size_t>(subMesh.morphTargetSetIndex);
						const MorphTargetSet& morphTargetSet =
							meshData.morphTargetSets[morphTargetSetIndex];
						subMesh.morphTargetDataOffset =
							morphTargetDataOffsets[morphTargetSetIndex];
						subMesh.morphVertexOffset = baseVertex + morphTargetSet.vertexOffset;
						subMesh.morphVertexCount = morphTargetSet.vertexCount;
						for (const MorphTarget& morphTarget : morphTargetSet.targets){

							subMesh.morphTargetNames.push_back(morphTarget.name);

						}

					}
					m_subMeshes.push_back(subMesh);

				}

				LoadedModelInfo loadedModel{};
				loadedModel.subMeshStart = subMeshStart;
				loadedModel.subMeshCount = static_cast<UINT>(m_subMeshes.size()) - subMeshStart;
				loadedModel.boneCount = static_cast<UINT>(meshData.bones.size());
				loadedModel.boundsMinY = meshData.boundsMinY;
				loadedModel.defaultModel = setting.defaultModel;
				loadedModel.useSkinning = setting.useSkinning;
				loadedModel.useMorphTargets = setting.useMorphTargets;
				loadedModel.bones = std::move(meshData.bones);
				loadedModel.skeletonNodes = std::move(meshData.skeletonNodes);
				loadedModel.animationClips = std::move(meshData.animationClips);
				loadedModel.morphTargetNames = std::move(meshData.morphTargetNames);
				loadedModel.rootInverseTransform = meshData.rootInverseTransform;
				loadedModel.normalizationTransform = meshData.normalizationTransform;
				loadedModelIterator = loadedModels.emplace(
					setting.modelKey,
					std::move(loadedModel)).first;

			}
			const LoadedModelInfo& loadedModel = loadedModelIterator->second;

			ModelInstance model;
			model.name = setting.name;
			model.transform = setting.transform;
			model.physics = setting.physics;
			if (setting.useSway){

				model.swayChainSettings = setting.swayChains;
				model.swayColliderSettings = setting.swayColliders;

			}
			if (loadedModel.defaultModel == DefaultModelType::None){

				model.transform.position.y -= loadedModel.boundsMinY * setting.transform.scale.y;

			}
			model.subMeshStart = loadedModel.subMeshStart;
			model.subMeshCount = loadedModel.subMeshCount;
			model.boneCount = loadedModel.boneCount;
			model.useSkinning = loadedModel.useSkinning;
			model.useMorphTargets = loadedModel.useMorphTargets;
			model.bones = loadedModel.bones;
			model.skeletonNodes = loadedModel.skeletonNodes;
			model.animationClips = loadedModel.animationClips;
			model.morphTargetNames = loadedModel.morphTargetNames;
			model.rootInverseTransform = loadedModel.rootInverseTransform;
			model.normalizationTransform = loadedModel.normalizationTransform;

			if (setting.useInstancing){

				if (setting.useSway){

					throw std::runtime_error(
						"Sway chains and colliders require a non-instanced skinned model.");

				}

				AddInstancedModelInstance(setting, model);

			}
			else{

				m_modelInstances.push_back(model);

			}

		}

		m_indexCount = static_cast<UINT>(indices.size());
		const UINT vertexBufferSize = static_cast<UINT>(vertices.size() * sizeof(Vertex));
		const UINT indexBufferSize = static_cast<UINT>(indices.size() * sizeof(uint32_t));

		// VertexBufferは通常のバッファリソースとして作る。
		// テクスチャではないので、DimensionはBUFFER、FormatはUNKNOWNにする。
		D3D12_RESOURCE_DESC vertexResourceDesc{};
		vertexResourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		vertexResourceDesc.Alignment = 0;
		vertexResourceDesc.Width = vertexBufferSize;
		vertexResourceDesc.Height = 1;
		vertexResourceDesc.DepthOrArraySize = 1;
		vertexResourceDesc.MipLevels = 1;
		vertexResourceDesc.Format = DXGI_FORMAT_UNKNOWN;
		vertexResourceDesc.SampleDesc.Count = 1;
		vertexResourceDesc.SampleDesc.Quality = 0;
		vertexResourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		vertexResourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		CreateStaticBuffer(
			vertices.data(),
			vertexBufferSize,
			D3D12_RESOURCE_STATE_VERTEX_AND_CONSTANT_BUFFER,
			m_vertexBuffer,
			"VertexBuffer");

		// 描画時にVertexBufferをCommandListへ渡すためのViewを作る。
		// BufferLocationはGPUから見たバッファの先頭アドレス。
		m_vertexBufferView.BufferLocation = m_vertexBuffer->GetGPUVirtualAddress();
		m_vertexBufferView.SizeInBytes = vertexBufferSize;
		m_vertexBufferView.StrideInBytes = sizeof(Vertex);

		// IndexBufferも通常のバッファリソースとして作る。
		// Assimpから読み込むIndexに合わせて、uint32_tのIndexBufferにする。
		D3D12_RESOURCE_DESC indexResourceDesc{};
		indexResourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		indexResourceDesc.Alignment = 0;
		indexResourceDesc.Width = indexBufferSize;
		indexResourceDesc.Height = 1;
		indexResourceDesc.DepthOrArraySize = 1;
		indexResourceDesc.MipLevels = 1;
		indexResourceDesc.Format = DXGI_FORMAT_UNKNOWN;
		indexResourceDesc.SampleDesc.Count = 1;
		indexResourceDesc.SampleDesc.Quality = 0;
		indexResourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		indexResourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		CreateStaticBuffer(
			indices.data(),
			indexBufferSize,
			D3D12_RESOURCE_STATE_INDEX_BUFFER,
			m_indexBuffer,
			"IndexBuffer");

		// 描画時にIndexBufferをCommandListへ渡すためのViewを作る。
		m_indexBufferView.BufferLocation = m_indexBuffer->GetGPUVirtualAddress();
		m_indexBufferView.SizeInBytes = indexBufferSize;
		m_indexBufferView.Format = DXGI_FORMAT_R32_UINT;

		CreateMorphTargetBuffer(std::move(morphVertexDeltas));

	}

	void CreateMorphTargetBuffer(std::vector<MorphVertexDelta> morphVertexDeltas){

		if (morphVertexDeltas.empty()){

			morphVertexDeltas.push_back(MorphVertexDelta{});

		}

		const size_t bufferSize = morphVertexDeltas.size() * sizeof(MorphVertexDelta);
		if (bufferSize > std::numeric_limits<UINT>::max()){

			throw std::runtime_error("Morph Target buffer is too large.");

		}

		CreateStaticBuffer(
			morphVertexDeltas.data(),
			static_cast<UINT>(bufferSize),
			D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE,
			m_morphTargetBuffer,
			"MorphTargetBuffer");

		D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
		srvDesc.Format = DXGI_FORMAT_UNKNOWN;
		srvDesc.ViewDimension = D3D12_SRV_DIMENSION_BUFFER;
		srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
		srvDesc.Buffer.FirstElement = 0;
		srvDesc.Buffer.NumElements = static_cast<UINT>(morphVertexDeltas.size());
		srvDesc.Buffer.StructureByteStride = sizeof(MorphVertexDelta);
		srvDesc.Buffer.Flags = D3D12_BUFFER_SRV_FLAG_NONE;

		D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle =
			m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		srvCpuHandle.ptr += static_cast<SIZE_T>(MorphTargetSrvIndex) * m_srvDescriptorSize;
		m_morphTargetSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		m_morphTargetSrvGpuHandle.ptr +=
			static_cast<UINT64>(MorphTargetSrvIndex) * m_srvDescriptorSize;
		m_device->CreateShaderResourceView(m_morphTargetBuffer.Get(), &srvDesc, srvCpuHandle);

	}

	void CreateDrawItemLists(){

		m_shadowModelDrawItems.clear();
		m_opaqueModelDrawItems.clear();
		m_transparentModelDrawItems.clear();
		m_shadowInstancedDrawItems.clear();
		m_opaqueInstancedDrawItems.clear();
		m_transparentInstancedDrawItems.clear();

		for (UINT modelIndex = 0; modelIndex < m_modelInstances.size(); ++modelIndex){

			const ModelInstance& model = m_modelInstances[modelIndex];
			for (UINT subMeshOffset = 0; subMeshOffset < model.subMeshCount; ++subMeshOffset){

				const UINT subMeshIndex = model.subMeshStart + subMeshOffset;
				const SubMesh& subMesh = m_subMeshes[subMeshIndex];
				const Material& material = m_materials[subMesh.materialIndex];
				if (!material.visible){

					continue;

				}

				if (material.blendMode == BlendMode::Opaque){

					m_shadowModelDrawItems.push_back({ modelIndex, subMeshIndex, 0.0f });
					m_opaqueModelDrawItems.push_back({ modelIndex, subMeshIndex, 0.0f });

				}
				else{

					m_transparentModelDrawItems.push_back({ modelIndex, subMeshIndex, 0.0f });

				}

			}

		}

		for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex){

			InstancedModelGroup& group = m_instancedModelGroups[groupIndex];
			group.hasTransparentSubMeshes = false;
			for (UINT subMeshOffset = 0; subMeshOffset < group.subMeshCount; ++subMeshOffset){

				const UINT subMeshIndex = group.subMeshStart + subMeshOffset;
				const SubMesh& subMesh = m_subMeshes[subMeshIndex];
				const Material& material = m_materials[subMesh.materialIndex];
				if (!material.visible){

					continue;

				}

				if (material.blendMode == BlendMode::Opaque){

					m_shadowInstancedDrawItems.push_back({ groupIndex, subMeshIndex });
					m_opaqueInstancedDrawItems.push_back({ groupIndex, subMeshIndex });

				}
				else{

					group.hasTransparentSubMeshes = true;
					m_transparentInstancedDrawItems.push_back({ groupIndex, subMeshIndex });

				}

			}

		}

	}

	void AddInstancedModelInstance(
		const ModelLoadSettings& setting,
		const ModelInstance& model){

		if (model.subMeshCount == 0){

			return;

		}

		InstancedModelGroup* targetGroup = nullptr;
		for (InstancedModelGroup& group : m_instancedModelGroups){

			if (group.modelKey == setting.modelKey && group.useSkinning == model.useSkinning){

				targetGroup = &group;
				break;

			}

		}

		if (targetGroup == nullptr){

			InstancedModelGroup group;
			group.modelKey = setting.modelKey;
			group.subMeshStart = model.subMeshStart;
			group.subMeshCount = model.subMeshCount;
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

	}

	void CreateInstanceBuffers(){

		for (InstancedModelGroup& group : m_instancedModelGroups){

			CreateInstanceBuffer(group);

		}

	}

	void CreateInstanceBuffer(InstancedModelGroup& group){

		const UINT instanceBufferSize =
			static_cast<UINT>(group.instances.size() * sizeof(InstanceData));
		if (!group.hasTransparentSubMeshes){

			CreateStaticBuffer(
				group.instances.data(),
				instanceBufferSize,
				D3D12_RESOURCE_STATE_VERTEX_AND_CONSTANT_BUFFER,
				group.instanceBuffer,
				"InstanceBuffer");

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

		for (UINT frameIndex = 0; frameIndex < FrameBufferCount; ++frameIndex){

			ThrowIfFailed(m_device->CreateCommittedResource(
				&heapProperties,
				D3D12_HEAP_FLAG_NONE,
				&resourceDesc,
				D3D12_RESOURCE_STATE_GENERIC_READ,
				nullptr,
				IID_PPV_ARGS(&group.instanceBuffers[frameIndex])),
				"CreateCommittedResource InstanceBuffer");

			void* mappedData = nullptr;
			ThrowIfFailed(
				group.instanceBuffers[frameIndex]->Map(0, nullptr, &mappedData),
				"InstanceBuffer Map");
			group.instanceBufferMappedData[frameIndex] = static_cast<uint8_t*>(mappedData);
			std::memcpy(mappedData, group.instances.data(), instanceBufferSize);

			group.instanceBufferViews[frameIndex].BufferLocation =
				group.instanceBuffers[frameIndex]->GetGPUVirtualAddress();
			group.instanceBufferViews[frameIndex].SizeInBytes = instanceBufferSize;
			group.instanceBufferViews[frameIndex].StrideInBytes = sizeof(InstanceData);

		}

	}

	void CreateConstantBuffer(){

		// ConstantBufferは256バイト境界に合わせる必要がある。
		const UINT constantBufferSize = (sizeof(SceneConstantBuffer) + 255) & ~255;
		const UINT skinningConstantBufferSize = (sizeof(SkinningConstantBuffer) + 255) & ~255;

		// CPUから毎フレーム行列を書き込むので、Upload Heapに作る。
		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		// ConstantBufferもBufferリソースとして作る。
		D3D12_RESOURCE_DESC resourceDesc{};
		resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		resourceDesc.Alignment = 0;
		resourceDesc.Width = constantBufferSize;
		resourceDesc.Height = 1;
		resourceDesc.DepthOrArraySize = 1;
		resourceDesc.MipLevels = 1;
		resourceDesc.Format = DXGI_FORMAT_UNKNOWN;
		resourceDesc.SampleDesc.Count = 1;
		resourceDesc.SampleDesc.Quality = 0;
		resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		resourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;
		D3D12_RESOURCE_DESC skinningResourceDesc = resourceDesc;
		skinningResourceDesc.Width = skinningConstantBufferSize;

		for (ModelInstance& model : m_modelInstances){

			model.constantBuffers.resize(FrameBufferCount);
			model.constantBufferMappedData.resize(FrameBufferCount, nullptr);
			for (UINT frameIndex = 0; frameIndex < FrameBufferCount; ++frameIndex){

				ThrowIfFailed(m_device->CreateCommittedResource(
					&heapProperties,
					D3D12_HEAP_FLAG_NONE,
					&resourceDesc,
					D3D12_RESOURCE_STATE_GENERIC_READ,
					nullptr,
					IID_PPV_ARGS(&model.constantBuffers[frameIndex])), "CreateCommittedResource ConstantBuffer");

				void* mappedData = nullptr;
				ThrowIfFailed(
					model.constantBuffers[frameIndex]->Map(0, nullptr, &mappedData),
					"ConstantBuffer Map");
				model.constantBufferMappedData[frameIndex] = static_cast<uint8_t*>(mappedData);

			}

			if (model.useSkinning){

				model.skinningConstantBuffers.resize(FrameBufferCount);
				model.skinningConstantBufferMappedData.resize(FrameBufferCount, nullptr);
				for (UINT frameIndex = 0; frameIndex < FrameBufferCount; ++frameIndex){

					ThrowIfFailed(m_device->CreateCommittedResource(
						&heapProperties,
						D3D12_HEAP_FLAG_NONE,
						&skinningResourceDesc,
						D3D12_RESOURCE_STATE_GENERIC_READ,
						nullptr,
						IID_PPV_ARGS(&model.skinningConstantBuffers[frameIndex])), "CreateCommittedResource Skinning ConstantBuffer");

					void* mappedData = nullptr;
					ThrowIfFailed(
						model.skinningConstantBuffers[frameIndex]->Map(0, nullptr, &mappedData),
						"Skinning ConstantBuffer Map");
					model.skinningConstantBufferMappedData[frameIndex] = static_cast<uint8_t*>(mappedData);

				}

			}

		}

		for (InstancedModelGroup& group : m_instancedModelGroups){

			group.constantBuffers.resize(FrameBufferCount);
			group.constantBufferMappedData.resize(FrameBufferCount, nullptr);
			group.nonInstancedConstantBuffers.resize(group.instances.size());
			group.nonInstancedConstantBufferMappedData.resize(group.instances.size());

			for (UINT frameIndex = 0; frameIndex < FrameBufferCount; ++frameIndex){

				ThrowIfFailed(m_device->CreateCommittedResource(
					&heapProperties,
					D3D12_HEAP_FLAG_NONE,
					&resourceDesc,
					D3D12_RESOURCE_STATE_GENERIC_READ,
					nullptr,
					IID_PPV_ARGS(&group.constantBuffers[frameIndex])), "CreateCommittedResource Instanced ConstantBuffer");

				void* mappedData = nullptr;
				ThrowIfFailed(
					group.constantBuffers[frameIndex]->Map(0, nullptr, &mappedData),
					"Instanced ConstantBuffer Map");
				group.constantBufferMappedData[frameIndex] = static_cast<uint8_t*>(mappedData);

			}

			if (group.useSkinning){

				group.skinningConstantBuffers.resize(FrameBufferCount);
				group.skinningConstantBufferMappedData.resize(FrameBufferCount, nullptr);
				for (UINT frameIndex = 0; frameIndex < FrameBufferCount; ++frameIndex){

					ThrowIfFailed(m_device->CreateCommittedResource(
						&heapProperties,
						D3D12_HEAP_FLAG_NONE,
						&skinningResourceDesc,
						D3D12_RESOURCE_STATE_GENERIC_READ,
						nullptr,
						IID_PPV_ARGS(&group.skinningConstantBuffers[frameIndex])),
						"CreateCommittedResource Instanced Skinning ConstantBuffer");

					void* mappedData = nullptr;
					ThrowIfFailed(
						group.skinningConstantBuffers[frameIndex]->Map(0, nullptr, &mappedData),
						"Instanced Skinning ConstantBuffer Map");
					group.skinningConstantBufferMappedData[frameIndex] = static_cast<uint8_t*>(mappedData);

				}

			}

			for (size_t constantBufferIndex = 0;
				constantBufferIndex < group.nonInstancedConstantBuffers.size();
				++constantBufferIndex){

				group.nonInstancedConstantBuffers[constantBufferIndex].resize(FrameBufferCount);
				group.nonInstancedConstantBufferMappedData[constantBufferIndex].resize(
					FrameBufferCount,
					nullptr);

				for (UINT frameIndex = 0; frameIndex < FrameBufferCount; ++frameIndex){

					ComPtr<ID3D12Resource>& constantBuffer =
						group.nonInstancedConstantBuffers[constantBufferIndex][frameIndex];

					ThrowIfFailed(m_device->CreateCommittedResource(
						&heapProperties,
						D3D12_HEAP_FLAG_NONE,
						&resourceDesc,
						D3D12_RESOURCE_STATE_GENERIC_READ,
						nullptr,
						IID_PPV_ARGS(&constantBuffer)), "CreateCommittedResource NonInstanced ConstantBuffer");

					void* mappedData = nullptr;
					ThrowIfFailed(
						constantBuffer->Map(0, nullptr, &mappedData),
						"NonInstanced ConstantBuffer Map");
					group.nonInstancedConstantBufferMappedData[constantBufferIndex][frameIndex] =
						static_cast<uint8_t*>(mappedData);

				}

			}

		}

	}

	void CreateParticleBuffers(){

		const UINT particleVertexBufferSize =
			sizeof(ParticleVertex) * ParticleVertexBufferMaxVertexCount;

		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		D3D12_RESOURCE_DESC vertexBufferDesc{};
		vertexBufferDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		vertexBufferDesc.Alignment = 0;
		vertexBufferDesc.Width = particleVertexBufferSize;
		vertexBufferDesc.Height = 1;
		vertexBufferDesc.DepthOrArraySize = 1;
		vertexBufferDesc.MipLevels = 1;
		vertexBufferDesc.Format = DXGI_FORMAT_UNKNOWN;
		vertexBufferDesc.SampleDesc.Count = 1;
		vertexBufferDesc.SampleDesc.Quality = 0;
		vertexBufferDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		vertexBufferDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		for (UINT frameIndex = 0; frameIndex < FrameBufferCount; ++frameIndex){

			ThrowIfFailed(m_device->CreateCommittedResource(
				&heapProperties,
				D3D12_HEAP_FLAG_NONE,
				&vertexBufferDesc,
				D3D12_RESOURCE_STATE_GENERIC_READ,
				nullptr,
				IID_PPV_ARGS(&m_particleVertexBuffers[frameIndex])),
				"CreateCommittedResource ParticleVertexBuffer");

			void* mappedVertexData = nullptr;
			ThrowIfFailed(
				m_particleVertexBuffers[frameIndex]->Map(0, nullptr, &mappedVertexData),
				"ParticleVertexBuffer Map");
			m_particleVertexMappedData[frameIndex] =
				static_cast<ParticleVertex*>(mappedVertexData);

			m_particleVertexBufferViews[frameIndex].BufferLocation =
				m_particleVertexBuffers[frameIndex]->GetGPUVirtualAddress();
			m_particleVertexBufferViews[frameIndex].SizeInBytes =
				particleVertexBufferSize;
			m_particleVertexBufferViews[frameIndex].StrideInBytes =
				sizeof(ParticleVertex);

		}

		const UINT constantBufferSize = (sizeof(SceneConstantBuffer) + 255) & ~255;

		D3D12_RESOURCE_DESC constantBufferDesc = vertexBufferDesc;
		constantBufferDesc.Width = constantBufferSize;

		for (UINT frameIndex = 0; frameIndex < FrameBufferCount; ++frameIndex){

			ThrowIfFailed(m_device->CreateCommittedResource(
				&heapProperties,
				D3D12_HEAP_FLAG_NONE,
				&constantBufferDesc,
				D3D12_RESOURCE_STATE_GENERIC_READ,
				nullptr,
				IID_PPV_ARGS(&m_particleConstantBuffers[frameIndex])), "CreateCommittedResource Particle ConstantBuffer");

			void* mappedConstantData = nullptr;
			ThrowIfFailed(
				m_particleConstantBuffers[frameIndex]->Map(0, nullptr, &mappedConstantData),
				"Particle ConstantBuffer Map");
			m_particleConstantBufferMappedData[frameIndex] = static_cast<uint8_t*>(mappedConstantData);

		}

	}

	void BeginResourceUploadBatch(){

		if (m_resourceUploadBatchActive){

			return;

		}
		m_resourceUploadBatchActive = true;
		BeginResourceUploadContext();

	}

	void BeginResourceUploadContext(){

		if (m_activeResourceUploadContextIndex < ResourceUploadContextCount){

			return;

		}

		ResourceUploadContext& uploadContext =
			m_resourceUploadContexts[m_nextResourceUploadContextIndex];
		if (uploadContext.fenceValue != 0){

			WaitForFenceValue(uploadContext.fenceValue);
			uploadContext.fenceValue = 0;

		}
		uploadContext.uploadBuffers.clear();
		ThrowIfFailed(
			uploadContext.commandAllocator->Reset(),
			"ResourceUpload CommandAllocator Reset");
		ThrowIfFailed(
			uploadContext.commandList->Reset(
				uploadContext.commandAllocator.Get(),
				nullptr),
			"ResourceUpload CommandList Reset");

		m_activeResourceUploadContextIndex = m_nextResourceUploadContextIndex;
		m_nextResourceUploadContextIndex =
			(m_nextResourceUploadContextIndex + 1) % ResourceUploadContextCount;

	}

	ID3D12GraphicsCommandList* GetResourceUploadCommandList(){

		if (!m_resourceUploadBatchActive){

			BeginResourceUploadBatch();

		}
		else{

			BeginResourceUploadContext();

		}
		return m_resourceUploadContexts[m_activeResourceUploadContextIndex].commandList.Get();

	}

	void KeepResourceUploadBuffer(const ComPtr<ID3D12Resource>& uploadBuffer){

		GetResourceUploadCommandList();
		m_resourceUploadContexts[m_activeResourceUploadContextIndex]
			.uploadBuffers.push_back(uploadBuffer);

	}

	void SubmitResourceUploadContext(){

		if (m_activeResourceUploadContextIndex >= ResourceUploadContextCount){

			return;

		}

		ResourceUploadContext& uploadContext =
			m_resourceUploadContexts[m_activeResourceUploadContextIndex];
		ThrowIfFailed(
			uploadContext.commandList->Close(),
			"ResourceUpload CommandList Close");
		ID3D12CommandList* commandLists[] = { uploadContext.commandList.Get() };
		m_commandQueue->ExecuteCommandLists(1, commandLists);
		uploadContext.fenceValue = Signal();
		m_activeResourceUploadContextIndex = ResourceUploadContextCount;

	}

	void EndResourceUploadBatch(){

		if (!m_resourceUploadBatchActive){

			return;

		}

		SubmitResourceUploadContext();
		for (ResourceUploadContext& uploadContext : m_resourceUploadContexts){

			if (uploadContext.fenceValue != 0){

				WaitForFenceValue(uploadContext.fenceValue);
				uploadContext.fenceValue = 0;

			}
			uploadContext.uploadBuffers.clear();

		}
		m_resourceUploadBatchActive = false;

	}

	void CreateStaticBuffer(
		const void* sourceData,
		UINT bufferSize,
		D3D12_RESOURCE_STATES finalState,
		ComPtr<ID3D12Resource>& destinationBuffer,
		const char* debugName){

		if (bufferSize == 0){

			return;

		}

		const bool finishUploadBatch = !m_resourceUploadBatchActive;
		if (finishUploadBatch){

			BeginResourceUploadBatch();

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

		ThrowIfFailed(m_device->CreateCommittedResource(
			&defaultHeapProperties,
			D3D12_HEAP_FLAG_NONE,
			&resourceDesc,
			D3D12_RESOURCE_STATE_COPY_DEST,
			nullptr,
			IID_PPV_ARGS(&destinationBuffer)), debugName);

		D3D12_HEAP_PROPERTIES uploadHeapProperties{};
		uploadHeapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
		uploadHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		uploadHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		uploadHeapProperties.CreationNodeMask = 1;
		uploadHeapProperties.VisibleNodeMask = 1;

		ComPtr<ID3D12Resource> uploadBuffer;
		ThrowIfFailed(m_device->CreateCommittedResource(
			&uploadHeapProperties,
			D3D12_HEAP_FLAG_NONE,
			&resourceDesc,
			D3D12_RESOURCE_STATE_GENERIC_READ,
			nullptr,
			IID_PPV_ARGS(&uploadBuffer)), "CreateCommittedResource StaticBufferUpload");

		void* mappedData = nullptr;
		ThrowIfFailed(uploadBuffer->Map(0, nullptr, &mappedData), "StaticBufferUpload Map");
		std::memcpy(mappedData, sourceData, bufferSize);
		uploadBuffer->Unmap(0, nullptr);

		ID3D12GraphicsCommandList* uploadCommandList = GetResourceUploadCommandList();
		uploadCommandList->CopyBufferRegion(
			destinationBuffer.Get(),
			0,
			uploadBuffer.Get(),
			0,
			bufferSize);

		D3D12_RESOURCE_BARRIER barrier{};
		barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
		barrier.Transition.pResource = destinationBuffer.Get();
		barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
		barrier.Transition.StateBefore = D3D12_RESOURCE_STATE_COPY_DEST;
		barrier.Transition.StateAfter = finalState;
		uploadCommandList->ResourceBarrier(1, &barrier);
		KeepResourceUploadBuffer(uploadBuffer);

		if (finishUploadBatch){

			EndResourceUploadBatch();

		}

	}

	void InitializePhysics(){

		m_physicsSystem.Initialize();
		m_physicsTriggerModelIndex = InvalidModelIndex;
		m_physicsMovingBoxModelIndex = InvalidModelIndex;
		m_physicsMovingCapsuleModelIndex = InvalidModelIndex;
		m_physicsFallingCubeModelIndex = InvalidModelIndex;
		m_physicsDemoTimeSeconds = 0.0;

		for (UINT modelIndex = 0;
			modelIndex < static_cast<UINT>(m_modelInstances.size());
			++modelIndex){

			ModelInstance& model = m_modelInstances[modelIndex];
			if (model.physics.bodyType == PhysicsBodyType::Dynamic &&
				m_physicsFallingCubeModelIndex == InvalidModelIndex){

				m_physicsFallingCubeModelIndex = modelIndex;
				m_physicsFallingCubeInitialTransform = model.transform;

			}

			model.physicsBodyHandle =
				m_physicsSystem.AddBody(model.transform, model.physics);

			if (model.name == PhysicsTriggerName){

				m_physicsTriggerModelIndex = modelIndex;

			}
			else if (model.name == PhysicsMovingBoxName){

				m_physicsMovingBoxModelIndex = modelIndex;

			}
			else if (model.name == PhysicsMovingCapsuleName){

				m_physicsMovingCapsuleModelIndex = modelIndex;

			}

		}

		if (m_physicsTriggerModelIndex == InvalidModelIndex ||
			m_physicsMovingBoxModelIndex == InvalidModelIndex ||
			m_physicsMovingCapsuleModelIndex == InvalidModelIndex){

			throw std::runtime_error("Physics trigger demo models were not found.");

		}

		InitializeSwayChains();

	}

	DirectX::XMMATRIX CreateBoneModelMatrix(
		const ModelInstance& model,
		const DirectX::XMMATRIX& globalNodeTransform) const{

		const DirectX::XMMATRIX rootInverseTransform =
			DirectX::XMLoadFloat4x4(&model.rootInverseTransform);
		const DirectX::XMMATRIX normalizationTransform =
			DirectX::XMLoadFloat4x4(&model.normalizationTransform);
		return globalNodeTransform * rootInverseTransform * normalizationTransform;

	}

	DirectX::XMMATRIX CreateBoneWorldMatrix(
		const ModelInstance& model,
		const DirectX::XMMATRIX& globalNodeTransform) const{

		return CreateBoneModelMatrix(model, globalNodeTransform) *
			CreateWorldMatrix(model.transform);

	}

	Transform CreateSwayColliderTransform(
		const ModelInstance& model,
		const DirectX::XMMATRIX& globalNodeTransform,
		const DirectX::XMFLOAT3& localPosition) const{

		Transform transform = CreateTransformFromMatrix(
			CreateBoneWorldMatrix(model, globalNodeTransform));
		const DirectX::XMVECTOR scaledLocalPosition = DirectX::XMVectorSet(
			localPosition.x * model.transform.scale.x,
			localPosition.y * model.transform.scale.y,
			localPosition.z * model.transform.scale.z,
			0.0f);
		const DirectX::XMVECTOR rotation =
			DirectX::XMLoadFloat4(&transform.rotationQuaternion);
		const DirectX::XMVECTOR rotatedOffset =
			DirectX::XMVector3Rotate(scaledLocalPosition, rotation);
		const DirectX::XMVECTOR position =
			DirectX::XMVectorAdd(
				DirectX::XMLoadFloat3(&transform.position),
				rotatedOffset);
		DirectX::XMStoreFloat3(&transform.position, position);
		transform.scale = { 1.0f, 1.0f, 1.0f };
		return transform;

	}

	void InitializeSwayChains(){

		UINT nextSwayColliderId = 0;
		for (ModelInstance& model : m_modelInstances){

			if (model.swayChainSettings.empty() &&
				model.swayColliderSettings.empty()){

				continue;

			}

			if (!model.useSkinning){

				throw std::runtime_error("Sway chains require a skinned model.");

			}

			model.swayLocalOverrideEnabled.assign(model.skeletonNodes.size(), 0);
			model.swayLocalOverrides.resize(model.skeletonNodes.size());
			for (DirectX::XMFLOAT4X4& overrideMatrix : model.swayLocalOverrides){

				DirectX::XMStoreFloat4x4(&overrideMatrix, DirectX::XMMatrixIdentity());

			}

			const std::vector<DirectX::XMMATRIX> localNodeTransforms =
				EvaluateAnimatedLocalTransforms(model);
			const std::vector<DirectX::XMMATRIX> globalNodeTransforms =
				BuildGlobalNodeTransforms(model, localNodeTransforms);
			if (nextSwayColliderId + model.swayColliderSettings.size() >
				SwayColliderMaximumCount){

				throw std::runtime_error("Too many sway colliders for collision filtering.");

			}

			std::unordered_map<std::string, std::uint32_t> swayColliderIds;
			for (UINT colliderIndex = 0;
				colliderIndex < static_cast<UINT>(model.swayColliderSettings.size());
				++colliderIndex){

				const std::string& colliderName =
					model.swayColliderSettings[colliderIndex].name;
				const bool inserted = swayColliderIds.emplace(
					colliderName,
					1u << nextSwayColliderId).second;
				if (!inserted){

					throw std::runtime_error(
						"Sway collider name is configured more than once: " +
						colliderName);

				}
				++nextSwayColliderId;

			}

			// AddBody は渡した Transform へのポインタを保持するため、
			// ベクタへ後から移動させると不正参照になる。あらかじめ領域を確保し、
			// その場で確定した要素へ AddBody するようにする。
			model.swayChains.reserve(model.swayChainSettings.size());
			std::vector<char> configuredSwayNodes(model.skeletonNodes.size(), 0);

			for (const SwayChainSettings& chainSettings : model.swayChainSettings){

				model.swayChains.push_back(SwayChainRuntime{});
				SwayChainRuntime& chain = model.swayChains.back();
				chain.attachNodeIndex = FindSkeletonNodeIndex(
					model.skeletonNodes,
					chainSettings.attachBoneName);
				if (chain.attachNodeIndex < 0){

					throw std::runtime_error(
						"Sway attachBone was not found: " + chainSettings.attachBoneName);

				}

				chain.attachTransform = CreateTransformFromMatrix(
					CreateBoneWorldMatrix(
						model,
						globalNodeTransforms[chain.attachNodeIndex]));
				chain.attachTransform.scale = { 1.0f, 1.0f, 1.0f };

				PhysicsSettings attachPhysics;
				attachPhysics.bodyType = PhysicsBodyType::Kinematic;
				attachPhysics.shapeType = chainSettings.shapeType;
				attachPhysics.size = chainSettings.size;
				attachPhysics.debugDraw = chainSettings.debugDraw;
				attachPhysics.disableCollision = true;
				chain.attachBodyHandle =
					m_physicsSystem.AddBody(chain.attachTransform, attachPhysics);

				PhysicsSystem::BodyHandle previousBodyHandle = chain.attachBodyHandle;
				int expectedParentNodeIndex = chain.attachNodeIndex;
				chain.bones.reserve(chainSettings.bones.size());
				for (const SwayBoneSettings& boneSettings : chainSettings.bones){

					SwayBoneRuntime& swayBone = chain.bones.emplace_back();
					swayBone.nodeIndex = FindSkeletonNodeIndex(
						model.skeletonNodes,
						boneSettings.boneName);
					if (swayBone.nodeIndex < 0){

						throw std::runtime_error(
							"Sway bone was not found: " + boneSettings.boneName);

					}
					if (model.skeletonNodes[swayBone.nodeIndex].parentIndex !=
						expectedParentNodeIndex){

						throw std::runtime_error(
							"Sway bones must be listed in direct parent-child order: " +
							boneSettings.boneName);

					}
					if (configuredSwayNodes[swayBone.nodeIndex]){

						throw std::runtime_error(
							"Sway bone is configured more than once: " +
							boneSettings.boneName);

					}
					configuredSwayNodes[swayBone.nodeIndex] = 1;

					swayBone.bodyTransform = CreateTransformFromMatrix(
						CreateBoneWorldMatrix(
							model,
							globalNodeTransforms[swayBone.nodeIndex]));
					swayBone.bodyTransform.scale = { 1.0f, 1.0f, 1.0f };

					PhysicsSettings bonePhysics;
					bonePhysics.bodyType = PhysicsBodyType::Dynamic;
					bonePhysics.shapeType = chainSettings.shapeType;
					bonePhysics.size = chainSettings.size;
					bonePhysics.density = chainSettings.density;
					bonePhysics.gravityScale = chainSettings.gravityScale;
					bonePhysics.debugDraw = chainSettings.debugDraw;
					bonePhysics.enableSpeculativeCcd = true;
					bonePhysics.solverPositionIterations =
						SwaySolverPositionIterationCount;
					bonePhysics.solverVelocityIterations =
						SwaySolverVelocityIterationCount;
					bonePhysics.maximumDepenetrationVelocity =
						SwayMaximumDepenetrationVelocity;
					std::uint32_t collisionMask = 0;
					if (chainSettings.collideWithHeadCollider){

						collisionMask |= PhysicsCollisionLayerSwayHeadCollider;

					}
					if (chainSettings.collideWithBodyCollider){

						collisionMask |= PhysicsCollisionLayerSwayBodyCollider;

					}
					bonePhysics.disableCollision = collisionMask == 0;
					if (collisionMask != 0){

						bonePhysics.collisionLayer = PhysicsCollisionLayerSway;
						bonePhysics.collisionMask = collisionMask;

					}
					for (const std::string& ignoredColliderName :
						boneSettings.ignoredColliderNames){

						const auto colliderIterator =
							swayColliderIds.find(ignoredColliderName);
						if (colliderIterator == swayColliderIds.end()){

							throw std::runtime_error(
								"Ignored sway collider was not found: " +
								ignoredColliderName);

						}

						bonePhysics.ignoredCollisionIds |= colliderIterator->second;

					}
					swayBone.physicsBodyHandle =
						m_physicsSystem.AddBody(swayBone.bodyTransform, bonePhysics);
					m_physicsSystem.SetBodyDamping(
						swayBone.physicsBodyHandle,
						chainSettings.linearDamping,
						chainSettings.angularDamping);
					m_physicsSystem.CreateD6SwayJoint(
						previousBodyHandle,
						swayBone.physicsBodyHandle,
						chainSettings.driveStiffness,
						chainSettings.driveDamping,
						chainSettings.twistLimit,
						chainSettings.swingLimit);

					previousBodyHandle = swayBone.physicsBodyHandle;
					expectedParentNodeIndex = swayBone.nodeIndex;

				}

			}

			model.swayColliders.reserve(model.swayColliderSettings.size());
			for (UINT colliderIndex = 0;
				colliderIndex < static_cast<UINT>(model.swayColliderSettings.size());
				++colliderIndex){

				const SwayColliderSettings& colliderSettings =
					model.swayColliderSettings[colliderIndex];

				const int nodeIndex = FindSkeletonNodeIndex(
					model.skeletonNodes,
					colliderSettings.boneName);
				if (nodeIndex < 0){

					throw std::runtime_error(
						"Sway collider bone was not found: " + colliderSettings.boneName);

				}
				SwayColliderRuntime& collider = model.swayColliders.emplace_back();
				collider.nodeIndex = nodeIndex;
				collider.localPosition = colliderSettings.localPosition;
				collider.bodyTransform = CreateSwayColliderTransform(
					model,
					globalNodeTransforms[nodeIndex],
					collider.localPosition);

				PhysicsSettings colliderPhysics;
				colliderPhysics.bodyType = PhysicsBodyType::Kinematic;
				colliderPhysics.shapeType = colliderSettings.shapeType;
				colliderPhysics.size = colliderSettings.size;
				colliderPhysics.debugDraw = colliderSettings.debugDraw;
				colliderPhysics.enableSpeculativeCcd = true;
				colliderPhysics.collisionLayer =
					colliderSettings.group == SwayColliderGroup::Head
					? PhysicsCollisionLayerSwayHeadCollider
					: PhysicsCollisionLayerSwayBodyCollider;
				colliderPhysics.collisionMask = PhysicsCollisionLayerSway;
				colliderPhysics.collisionId = swayColliderIds.at(
					colliderSettings.name);
				collider.physicsBodyHandle =
					m_physicsSystem.AddBody(collider.bodyTransform, colliderPhysics);

			}

		}

	}

	void UpdateSwayChains(){

		for (ModelInstance& model : m_modelInstances){

			if (model.swayChains.empty()){

				continue;

			}

			const DirectX::XMMATRIX characterWorld = CreateWorldMatrix(model.transform);
			DirectX::XMVECTOR worldDeterminant{};
			const DirectX::XMMATRIX inverseCharacterWorld =
				DirectX::XMMatrixInverse(&worldDeterminant, characterWorld);
			const DirectX::XMMATRIX rootInverseTransform =
				DirectX::XMLoadFloat4x4(&model.rootInverseTransform);
			const DirectX::XMMATRIX normalizationTransform =
				DirectX::XMLoadFloat4x4(&model.normalizationTransform);
			DirectX::XMVECTOR modelSpaceDeterminant{};
			const DirectX::XMMATRIX inverseModelSpace =
				DirectX::XMMatrixInverse(
					&modelSpaceDeterminant,
					rootInverseTransform * normalizationTransform);

			std::vector<DirectX::XMMATRIX> localNodeTransforms =
				EvaluateAnimatedLocalTransforms(model);
			std::vector<DirectX::XMMATRIX> globalNodeTransforms =
				BuildGlobalNodeTransforms(model, localNodeTransforms);

			for (SwayChainRuntime& chain : model.swayChains){

				for (SwayBoneRuntime& swayBone : chain.bones){

					const DirectX::XMMATRIX boneWorld =
						CreateWorldMatrix(swayBone.bodyTransform);
					const DirectX::XMMATRIX boneGlobal =
						boneWorld * inverseCharacterWorld * inverseModelSpace;

					DirectX::XMMATRIX parentGlobal = DirectX::XMMatrixIdentity();
					const int parentIndex =
						model.skeletonNodes[swayBone.nodeIndex].parentIndex;
					if (parentIndex >= 0){

						parentGlobal = globalNodeTransforms[parentIndex];

					}

					DirectX::XMVECTOR parentDeterminant{};
					const DirectX::XMMATRIX simulatedLocalTransform =
						boneGlobal * DirectX::XMMatrixInverse(&parentDeterminant, parentGlobal);
					const DirectX::XMMATRIX localTransform = CreateSwayLocalTransform(
						localNodeTransforms[swayBone.nodeIndex],
						simulatedLocalTransform);
					DirectX::XMStoreFloat4x4(
						&model.swayLocalOverrides[swayBone.nodeIndex],
						localTransform);
					model.swayLocalOverrideEnabled[swayBone.nodeIndex] = 1;
					localNodeTransforms[swayBone.nodeIndex] = localTransform;
					globalNodeTransforms[swayBone.nodeIndex] = localTransform * parentGlobal;

				}

			}

		}

	}

	void UpdateSwayModelMovement(double deltaSeconds){

		DirectX::XMFLOAT3 move{};
		const float moveSpeed = SwayModelMoveSpeed * static_cast<float>(deltaSeconds);
		if (InputManager::IsKeyDown('I')){

			move.z += moveSpeed;

		}
		if (InputManager::IsKeyDown('K')){

			move.z -= moveSpeed;

		}
		if (InputManager::IsKeyDown('J')){

			move.x -= moveSpeed;

		}
		if (InputManager::IsKeyDown('L')){

			move.x += moveSpeed;

		}

		if (move.x == 0.0f && move.z == 0.0f){

			return;

		}

		for (ModelInstance& model : m_modelInstances){

			if (model.swayChainSettings.empty()){

				continue;

			}

			model.transform.position.x += move.x;
			model.transform.position.z += move.z;
			break;

		}

	}

	void UpdatePhysics(double deltaSeconds, bool processInput){

		if (processInput && InputManager::IsKeyPressed('P')){

			m_physicsDebugDrawEnabled = !m_physicsDebugDrawEnabled;

		}

		if (processInput && InputManager::IsKeyPressed('O')){

			m_swayEnabled = !m_swayEnabled;

		}

		if (processInput){

			UpdateSwayModelMovement(deltaSeconds);

		}

		if (processInput &&
			InputManager::IsKeyPressed('F') &&
			m_physicsFallingCubeModelIndex != InvalidModelIndex){

			ModelInstance& fallingCube =
				m_modelInstances[m_physicsFallingCubeModelIndex];
			m_physicsSystem.ResetDynamicBody(
				fallingCube.physicsBodyHandle,
				m_physicsFallingCubeInitialTransform);

		}

		m_physicsDemoTimeSeconds += deltaSeconds;
		const float motionAngle =
			static_cast<float>(m_physicsDemoTimeSeconds) * PhysicsDemoAngularSpeed;

		if (m_physicsMovingBoxModelIndex != InvalidModelIndex){

			ModelInstance& movingBox = m_modelInstances[m_physicsMovingBoxModelIndex];
			Transform targetTransform = movingBox.transform;
			targetTransform.position = {
				PhysicsDemoCenterX + std::sin(motionAngle) * PhysicsDemoAmplitude,
				PhysicsDemoCenterY,
				PhysicsDemoCenterZ
			};
			m_physicsSystem.SetKinematicTarget(
				movingBox.physicsBodyHandle,
				targetTransform);

		}

		if (m_physicsMovingCapsuleModelIndex != InvalidModelIndex){

			ModelInstance& movingCapsule =
				m_modelInstances[m_physicsMovingCapsuleModelIndex];
			Transform targetTransform = movingCapsule.transform;
			targetTransform.position = {
				PhysicsDemoCenterX +
					std::cos(motionAngle) * PhysicsDemoAmplitude,
				PhysicsDemoCenterY,
				PhysicsDemoCenterZ
			};
			m_physicsSystem.SetKinematicTarget(
				movingCapsule.physicsBodyHandle,
				targetTransform);

		}

		for (ModelInstance& model : m_modelInstances){

			if (model.swayChains.empty() && model.swayColliders.empty()){

				continue;

			}

			std::fill(
				model.swayLocalOverrideEnabled.begin(),
				model.swayLocalOverrideEnabled.end(),
				0);
			const std::vector<DirectX::XMMATRIX> animatedLocalTransforms =
				EvaluateAnimatedLocalTransforms(model);
			const std::vector<DirectX::XMMATRIX> animatedGlobalTransforms =
				BuildGlobalNodeTransforms(model, animatedLocalTransforms);

			for (SwayChainRuntime& chain : model.swayChains){

				chain.attachTransform = CreateTransformFromMatrix(
					CreateBoneWorldMatrix(
						model,
						animatedGlobalTransforms[chain.attachNodeIndex]));
				chain.attachTransform.scale = { 1.0f, 1.0f, 1.0f };
				m_physicsSystem.SetKinematicTarget(
					chain.attachBodyHandle,
					chain.attachTransform);

			}

			for (SwayColliderRuntime& collider : model.swayColliders){

				collider.bodyTransform = CreateSwayColliderTransform(
					model,
					animatedGlobalTransforms[collider.nodeIndex],
					collider.localPosition);
				m_physicsSystem.SetKinematicTarget(
					collider.physicsBodyHandle,
					collider.bodyTransform);

			}

		}

		m_physicsSystem.Update(deltaSeconds, TimeManager::FixedDeltaTime());
		if (m_swayEnabled){

			UpdateSwayChains();

		}
		UpdatePhysicsTriggerColor();

	}

	void UpdatePhysicsTriggerColor(){

		if (m_physicsTriggerModelIndex == InvalidModelIndex){

			return;

		}

		const ModelInstance& trigger = m_modelInstances[m_physicsTriggerModelIndex];
		const bool overlapsBox =
			m_physicsMovingBoxModelIndex != InvalidModelIndex &&
			m_physicsSystem.IsTriggerOverlapping(
				trigger.physicsBodyHandle,
				m_modelInstances[m_physicsMovingBoxModelIndex].physicsBodyHandle);
		const bool overlapsCapsule =
			m_physicsMovingCapsuleModelIndex != InvalidModelIndex &&
			m_physicsSystem.IsTriggerOverlapping(
				trigger.physicsBodyHandle,
				m_modelInstances[m_physicsMovingCapsuleModelIndex].physicsBodyHandle);

		DirectX::XMFLOAT3 color = { 1.0f, 1.0f, 1.0f };
		if (overlapsBox){

			color = { 1.0f, 0.0f, 0.0f };

		}
		if (overlapsCapsule){

			color = { 0.0f, 0.0f, 1.0f };

		}

		for (UINT subMeshOffset = 0;
			subMeshOffset < trigger.subMeshCount;
			++subMeshOffset){

			const SubMesh& subMesh =
				m_subMeshes[trigger.subMeshStart + subMeshOffset];
			Material& material = m_materials[subMesh.materialIndex];
			material.constants.diffuseColor[0] = color.x;
			material.constants.diffuseColor[1] = color.y;
			material.constants.diffuseColor[2] = color.z;
			material.constants.ambientColor[0] = color.x * 0.25f;
			material.constants.ambientColor[1] = color.y * 0.25f;
			material.constants.ambientColor[2] = color.z * 0.25f;

		}

	}

	DirectX::XMMATRIX CreateWorldMatrix(const Transform& transform) const{

		// Transformのscale、rotation、positionをWorld行列にまとめる。
		const DirectX::XMMATRIX scale = DirectX::XMMatrixScaling(
			transform.scale.x,
			transform.scale.y,
			transform.scale.z);

		DirectX::XMMATRIX rotation;
		if (transform.useQuaternion){

			const DirectX::XMVECTOR rotationQuaternion =
				DirectX::XMLoadFloat4(&transform.rotationQuaternion);
			rotation = DirectX::XMMatrixRotationQuaternion(
				DirectX::XMQuaternionNormalize(rotationQuaternion));

		}
		else{

			rotation = DirectX::XMMatrixRotationRollPitchYaw(
				transform.rotation.x,
				transform.rotation.y,
				transform.rotation.z);

		}

		const DirectX::XMMATRIX translation = DirectX::XMMatrixTranslation(
			transform.position.x,
			transform.position.y,
			transform.position.z);

		return scale * rotation * translation;

	}

	DirectX::XMMATRIX CreateViewMatrix() const{

		// Cameraの位置、注視点、上方向からView行列を作る。
		// LookAtなので、eyeを動かしてもtargetを見続ける。
		const DirectX::XMVECTOR eye = DirectX::XMLoadFloat3(&m_camera.eye);
		const DirectX::XMVECTOR target = DirectX::XMLoadFloat3(&m_camera.target);
		const DirectX::XMVECTOR up = DirectX::XMLoadFloat3(&m_camera.up);

		return DirectX::XMMatrixLookAtLH(eye, target, up);

	}

	DirectX::XMMATRIX CreateProjectionMatrix() const{

		// 画面の縦横比に合わせて透視投影行列を作る。
		const float aspectRatio = static_cast<float>(ClientWidth) / static_cast<float>(ClientHeight);

		return DirectX::XMMatrixPerspectiveFovLH(
			DirectX::XMConvertToRadians(m_camera.fovY),
			aspectRatio,
			m_camera.nearZ,
			m_camera.farZ);

	}

	DirectX::XMMATRIX CreateDirectionalLightViewProjectionMatrix() const{

		const DirectX::XMFLOAT3 lightDirectionFloat = m_sceneLightManager.GetDirectionalLightDirection();
		DirectX::XMVECTOR lightDirection = DirectX::XMLoadFloat3(&lightDirectionFloat);
		lightDirection = DirectX::XMVector3Normalize(lightDirection);

		const DirectX::XMVECTOR target = DirectX::XMLoadFloat3(&m_camera.target);

		const DirectX::XMVECTOR eye = DirectX::XMVectorSubtract(
			target,
			DirectX::XMVectorScale(lightDirection, ShadowCameraDistance));
		const DirectX::XMVECTOR up = DirectX::XMVectorSet(0.0f, 1.0f, 0.0f, 0.0f);

		const DirectX::XMMATRIX lightView = DirectX::XMMatrixLookAtLH(eye, target, up);
		const DirectX::XMMATRIX lightProjection = DirectX::XMMatrixOrthographicLH(
			ShadowCameraSize,
			ShadowCameraSize,
			ShadowCameraNearZ,
			ShadowCameraFarZ);

		return lightView * lightProjection;

	}

	void UpdateCamera(double deltaSeconds){

		const float moveSpeed = static_cast<float>(2.0 * deltaSeconds);
		const float rotateSpeed = static_cast<float>(1.6 * deltaSeconds);
		DirectX::XMFLOAT3 move{};

		if (InputManager::IsKeyDown('W')){

			move.z += moveSpeed;

		}

		if (InputManager::IsKeyDown('S')){

			move.z -= moveSpeed;

		}

		if (InputManager::IsKeyDown('A')){

			move.x -= moveSpeed;

		}

		if (InputManager::IsKeyDown('D')){

			move.x += moveSpeed;

		}

		if (InputManager::IsKeyDown('Q')){

			move.y += moveSpeed;

		}

		if (InputManager::IsKeyDown('E')){

			move.y -= moveSpeed;

		}

		m_camera.eye.x += move.x;
		m_camera.eye.y += move.y;
		m_camera.eye.z += move.z;
		m_camera.target.x += move.x;
		m_camera.target.y += move.y;
		m_camera.target.z += move.z;

		float yaw = 0.0f;
		float pitch = 0.0f;

		if (InputManager::IsKeyDown(VK_LEFT)){

			yaw -= rotateSpeed;

		}

		if (InputManager::IsKeyDown(VK_RIGHT)){

			yaw += rotateSpeed;

		}

		if (InputManager::IsKeyDown(VK_UP)){

			pitch += rotateSpeed;

		}

		if (InputManager::IsKeyDown(VK_DOWN)){

			pitch -= rotateSpeed;

		}

		if (yaw != 0.0f || pitch != 0.0f){

			RotateCameraAroundTarget(yaw, pitch);

		}

	}

	void RotateCameraAroundTarget(float yaw, float pitch){

		const DirectX::XMVECTOR target = DirectX::XMLoadFloat3(&m_camera.target);
		const DirectX::XMVECTOR eye = DirectX::XMLoadFloat3(&m_camera.eye);
		const DirectX::XMVECTOR up = DirectX::XMLoadFloat3(&m_camera.up);
		DirectX::XMVECTOR offset = DirectX::XMVectorSubtract(eye, target);

		if (DirectX::XMVectorGetX(DirectX::XMVector3LengthSq(offset)) < 0.0001f){

			return;

		}

		if (yaw != 0.0f){

			const DirectX::XMMATRIX yawMatrix = DirectX::XMMatrixRotationY(yaw);
			offset = DirectX::XMVector3TransformNormal(offset, yawMatrix);

		}

		if (pitch != 0.0f){

			const DirectX::XMVECTOR forward = DirectX::XMVector3Normalize(DirectX::XMVectorNegate(offset));
			const DirectX::XMVECTOR right = DirectX::XMVector3Normalize(DirectX::XMVector3Cross(up, forward));
			const DirectX::XMMATRIX pitchMatrix = DirectX::XMMatrixRotationAxis(right, pitch);
			const DirectX::XMVECTOR rotatedOffset = DirectX::XMVector3TransformNormal(offset, pitchMatrix);
			const DirectX::XMVECTOR rotatedForward = DirectX::XMVector3Normalize(DirectX::XMVectorNegate(rotatedOffset));
			const float upDot = DirectX::XMVectorGetX(DirectX::XMVector3Dot(rotatedForward, up));

			if (fabsf(upDot) < 0.96f){

				offset = rotatedOffset;

			}

		}

		const DirectX::XMVECTOR rotatedEye = DirectX::XMVectorAdd(target, offset);
		DirectX::XMStoreFloat3(&m_camera.eye, rotatedEye);

	}

	void InitializeParticleEffects(){

		m_particleEffectManager.LoadDefinitions(ParticleConfigPath);
		for (const std::string& effectName : m_particleEffectManager.GetAutoPlayEffectNames()){

			m_particleEffectManager.Play(effectName);

		}

		m_particleEffectManager.Update(0.0f);

	}

	void InitializeAudio(){

		const auto deviceInitializationStartTime =
			std::chrono::steady_clock::now();
		m_audioSystem.Initialize();
		RefreshAudioOutputDevices();
		m_audioDeviceInitializationTimeMilliseconds =
			std::chrono::duration<float, std::milli>(
				std::chrono::steady_clock::now() -
				deviceInitializationStartTime).count();

		AudioSourceSettings backgroundMusicSettings;
		backgroundMusicSettings.gain = m_backgroundMusicGain;
		backgroundMusicSettings.loop = true;
		const auto backgroundMusicSetupStartTime =
			std::chrono::steady_clock::now();
		const AudioBufferHandle backgroundMusicBufferHandle =
			m_audioSystem.LoadBuffer(
				BackgroundMusicPath,
				AudioChannelMode::Preserve);
		m_backgroundMusicSourceHandle = m_audioSystem.CreateSource(
			backgroundMusicBufferHandle,
			backgroundMusicSettings);
		m_backgroundMusicSetupTimeMilliseconds =
			std::chrono::duration<float, std::milli>(
				std::chrono::steady_clock::now() -
				backgroundMusicSetupStartTime).count();

		AudioSourceSettings spatialAudioSettings;
		spatialAudioSettings.position = SpatialAudioPosition;
		spatialAudioSettings.gain = SpatialAudioGain;
		spatialAudioSettings.referenceDistance = 2.0f;
		spatialAudioSettings.maximumDistance = 30.0f;
		spatialAudioSettings.spatial = true;
		const auto spatialAudioSetupStartTime =
			std::chrono::steady_clock::now();
		const AudioBufferHandle spatialAudioBufferHandle =
			m_audioSystem.LoadBuffer(
				BackgroundMusicPath,
				AudioChannelMode::Mono);
		m_spatialAudioSourceHandle = m_audioSystem.CreateSource(
			spatialAudioBufferHandle,
			spatialAudioSettings);
		m_spatialAudioSetupTimeMilliseconds =
			std::chrono::duration<float, std::milli>(
				std::chrono::steady_clock::now() -
				spatialAudioSetupStartTime).count();

		m_previousListenerPosition = m_camera.eye;
		UpdateAudioListener(0.0);
		m_audioSystem.Play(m_backgroundMusicSourceHandle);

	}

	void RefreshAudioOutputDevices(){

		std::string selectedDeviceName;
		if (m_selectedAudioOutputDeviceIndex > 0){

			const size_t selectedDeviceIndex = static_cast<size_t>(
				m_selectedAudioOutputDeviceIndex - 1);
			if (selectedDeviceIndex < m_audioOutputDeviceNames.size()){

				selectedDeviceName =
					m_audioOutputDeviceNames[selectedDeviceIndex];

			}

		}

		m_audioOutputDeviceNames = m_audioSystem.GetOutputDeviceNames();
		m_defaultAudioOutputDeviceName =
			m_audioSystem.GetDefaultOutputDeviceName();
		m_currentAudioOutputDeviceName =
			m_audioSystem.GetCurrentOutputDeviceName();
		m_selectedAudioOutputDeviceIndex = 0;
		if (!selectedDeviceName.empty()){

			const auto selectedDeviceIterator = std::find(
				m_audioOutputDeviceNames.begin(),
				m_audioOutputDeviceNames.end(),
				selectedDeviceName);
			if (selectedDeviceIterator != m_audioOutputDeviceNames.end()){

				m_selectedAudioOutputDeviceIndex =
					static_cast<int>(std::distance(
						m_audioOutputDeviceNames.begin(),
						selectedDeviceIterator)) + 1;

			}

		}

	}

	void ApplyAudioOutputDevice(){

		std::string deviceName;
		if (m_selectedAudioOutputDeviceIndex > 0){

			const size_t deviceIndex = static_cast<size_t>(
				m_selectedAudioOutputDeviceIndex - 1);
			if (deviceIndex < m_audioOutputDeviceNames.size()){

				deviceName = m_audioOutputDeviceNames[deviceIndex];

			}

		}

		if (!m_audioSystem.SetOutputDevice(deviceName)){

			m_selectedAudioOutputDeviceIndex = 0;
			m_audioSystem.SetOutputDevice("");

		}
		RefreshAudioOutputDevices();

	}

	void UpdateAudioInput(){

		if (InputManager::IsKeyPressed(VK_F2)){

			if (m_audioSystem.IsPlaying(m_backgroundMusicSourceHandle)){

				m_audioSystem.Pause(m_backgroundMusicSourceHandle);

			}
			else{

				m_audioSystem.Play(m_backgroundMusicSourceHandle);

			}

		}

		if (InputManager::IsKeyPressed(VK_F3)){

			m_audioSystem.Stop(m_spatialAudioSourceHandle);
			m_audioSystem.Play(m_spatialAudioSourceHandle);

		}

		if (InputManager::IsKeyPressed(VK_F4)){

			m_audioSystem.Stop(m_backgroundMusicSourceHandle);
			m_audioSystem.Stop(m_spatialAudioSourceHandle);

		}

	}

	void UpdateAudioListener(double deltaSeconds){

		DirectX::XMVECTOR forward = DirectX::XMVectorSubtract(
			DirectX::XMLoadFloat3(&m_camera.target),
			DirectX::XMLoadFloat3(&m_camera.eye));
		if (DirectX::XMVectorGetX(DirectX::XMVector3LengthSq(forward)) < 0.0001f){

			forward = DirectX::XMVectorSet(0.0f, 0.0f, 1.0f, 0.0f);

		}
		else{

			forward = DirectX::XMVector3Normalize(forward);

		}

		DirectX::XMVECTOR up = DirectX::XMLoadFloat3(&m_camera.up);
		if (DirectX::XMVectorGetX(DirectX::XMVector3LengthSq(up)) < 0.0001f){

			up = DirectX::XMVectorSet(0.0f, 1.0f, 0.0f, 0.0f);

		}
		else{

			up = DirectX::XMVector3Normalize(up);

		}

		DirectX::XMFLOAT3 forwardFloat;
		DirectX::XMFLOAT3 upFloat;
		DirectX::XMStoreFloat3(&forwardFloat, forward);
		DirectX::XMStoreFloat3(&upFloat, up);

		DirectX::XMFLOAT3 velocity{};
		if (deltaSeconds > 0.0){

			const float inverseDeltaSeconds =
				1.0f / static_cast<float>(deltaSeconds);
			velocity = {
				(m_camera.eye.x - m_previousListenerPosition.x) * inverseDeltaSeconds,
				(m_camera.eye.y - m_previousListenerPosition.y) * inverseDeltaSeconds,
				(m_camera.eye.z - m_previousListenerPosition.z) * inverseDeltaSeconds
			};

		}

		m_audioSystem.SetListener(
			m_camera.eye,
			forwardFloat,
			upFloat,
			velocity);
		m_previousListenerPosition = m_camera.eye;

	}

	void InitializeScreenUi(){

		m_screenIconTextureIndex = CreateTextureFromFile(ScreenIconPath);
		m_screenFont = CreateSdfFont(
			ScreenFontPath,
			SdfSourcePixelHeight,
			ScreenFontRegisteredCharacters,
			FontAtlasWidth,
			FontAtlasHeight,
			SdfGlyphPadding);
		m_screenFontTextureIndex = CreateTextureFromImage(m_screenFont.atlasImage);
		m_screenFont.atlasImage = {};

	}

	void BuildScreenUi(){

		m_spriteRenderer.BeginFrame(
			static_cast<float>(ClientWidth),
			static_cast<float>(ClientHeight));

		SpriteDrawData panel;
		panel.textureIndex = m_whiteTextureIndex;
		panel.position = { 790.0f, 24.0f };
		panel.size = { 466.0f, 156.0f };
		panel.color = { 1.0f, 1.0f, 1.0f, 1.0f };
		panel.layer = 0.0f;
		m_spriteRenderer.DrawSprite(panel);

		SpriteDrawData icon;
		icon.textureIndex = m_screenIconTextureIndex;
		icon.position = { 1112.0f, 38.0f };
		icon.size = { 128.0f, 128.0f };
		icon.layer = 1.0f;
		m_spriteRenderer.DrawSprite(icon);

		SpriteDrawData healthBarBackground;
		healthBarBackground.textureIndex = m_whiteTextureIndex;
		healthBarBackground.position = { 814.0f, 126.0f };
		healthBarBackground.size = { 270.0f, 20.0f };
		healthBarBackground.color = { 0.5f, 0.5f, 0.5f, 1.0f };
		healthBarBackground.layer = 1.0f;
		m_spriteRenderer.DrawSprite(healthBarBackground);

		SpriteDrawData healthBar;
		healthBar.textureIndex = m_whiteTextureIndex;
		healthBar.position = { 818.0f, 130.0f };
		healthBar.size = { 262.0f, 12.0f };
		healthBar.color = { 1.0f, 0.0f, 0.0f, 1.0f };
		healthBar.layer = 2.0f;
		m_spriteRenderer.DrawSprite(healthBar);

		TextDrawData title;
		title.text = ScreenTitleText;
		title.position = { 814.0f, 42.0f };
		title.color = { 0.0f, 0.0f, 0.0f, 1.0f };
		title.fontSize = 24.0f;
		title.layer = 3.0f;
		m_spriteRenderer.DrawText(
			m_screenFont,
			m_screenFontTextureIndex,
			title);

		TextDrawData healthText;
		healthText.text = ScreenHealthText;
		healthText.position = { 814.0f, 82.0f };
		healthText.color = { 0.0f, 0.0f, 0.0f, 1.0f };
		healthText.fontSize = 32.0f;
		healthText.layer = 3.0f;
		m_spriteRenderer.DrawText(
			m_screenFont,
			m_screenFontTextureIndex,
			healthText);

	}

	void UpdateParticles(double deltaSeconds){

		m_particleEffectManager.Update(static_cast<float>(deltaSeconds));

	}

	void BuildParticleVertices(){

		if (m_particleVertexMappedData[m_frameIndex] == nullptr){

			return;

		}

		m_particleVertexCount = 0;
		m_particleDrawBatches.clear();

		const DirectX::XMVECTOR eye = DirectX::XMLoadFloat3(&m_camera.eye);
		const DirectX::XMVECTOR target = DirectX::XMLoadFloat3(&m_camera.target);
		const DirectX::XMVECTOR cameraUp = DirectX::XMLoadFloat3(&m_camera.up);
		const DirectX::XMVECTOR forward =
			DirectX::XMVector3Normalize(DirectX::XMVectorSubtract(target, eye));
		const DirectX::XMVECTOR right =
			DirectX::XMVector3Normalize(DirectX::XMVector3Cross(cameraUp, forward));
		const DirectX::XMVECTOR up =
			DirectX::XMVector3Normalize(DirectX::XMVector3Cross(forward, right));

		const std::vector<ParticleDrawData>& drawParticles =
			m_particleEffectManager.GetDrawParticles();
		for (const ParticleDrawData& particle : drawParticles){

			const UINT textureIndex = ResolveParticleTextureIndex(particle.texture);
			const UINT batchStartVertex = m_particleVertexCount;

			if (m_particleTrailEnabled &&
				particle.trailEnabled &&
				particle.trailSampleCount > 0){

				const UINT trailSampleCount =
					std::min(particle.trailSampleCount, ParticleEffectTrailSampleCount);
				for (int trailIndex = static_cast<int>(trailSampleCount) - 1;
					trailIndex >= 0;
					--trailIndex){

					const float fade =
						1.0f - static_cast<float>(trailIndex) / static_cast<float>(trailSampleCount);
					const float alpha = ParticleTrailBaseAlpha + fade * ParticleTrailFadeAlphaScale;
					const float brightness = particle.trailBrightness * fade;
					const float size = particle.trailSize * (ParticleTrailBaseSizeScale + fade * ParticleTrailFadeSizeScale);
					DirectX::XMFLOAT4 color{
						particle.baseColor.x * brightness,
						particle.baseColor.y * brightness,
						particle.baseColor.z * brightness,
						alpha
					};

					AppendParticleQuad(
						particle.trailPositions[trailIndex],
						color,
						size,
						right,
						up);

				}

			}

			DirectX::XMFLOAT4 headColor{
				particle.baseColor.x * particle.headBrightness,
				particle.baseColor.y * particle.headBrightness,
				particle.baseColor.z * particle.headBrightness,
				0.9f
			};
			AppendParticleQuad(
				particle.position,
				headColor,
				particle.headSize,
				right,
				up);

			const UINT batchVertexCount = m_particleVertexCount - batchStartVertex;
			if (batchVertexCount > 0){

				m_particleDrawBatches.push_back({ textureIndex, batchStartVertex, batchVertexCount });

			}

		}

		BuildPhysicsDebugVertices();

	}

	void BuildPhysicsDebugVertices(){

		m_physicsDebugStartVertex = m_particleVertexCount;
		m_physicsDebugVertexCount = 0;
		if (!m_physicsDebugDrawEnabled){

			return;

		}

		m_physicsSystem.GetDebugShapes(m_physicsDebugShapes);
		for (const PhysicsDebugShape& debugShape : m_physicsDebugShapes){

			if (debugShape.shapeType == PhysicsShapeType::Box){

				AppendPhysicsDebugBox(debugShape);

			}
			else{

				AppendPhysicsDebugCapsule(debugShape);

			}

		}

		m_physicsDebugVertexCount =
			m_particleVertexCount - m_physicsDebugStartVertex;

	}

	void AppendPhysicsDebugBox(const PhysicsDebugShape& debugShape){

		const DirectX::XMFLOAT3 half = debugShape.boxHalfExtents;
		const std::array<DirectX::XMFLOAT3, 8> corners = { {
			{ -half.x, -half.y, -half.z },
			{ half.x, -half.y, -half.z },
			{ half.x, half.y, -half.z },
			{ -half.x, half.y, -half.z },
			{ -half.x, -half.y, half.z },
			{ half.x, -half.y, half.z },
			{ half.x, half.y, half.z },
			{ -half.x, half.y, half.z }
		} };
		const std::array<std::array<UINT, 2>, 12> edges = { {
			{ 0, 1 }, { 1, 5 }, { 5, 4 }, { 4, 0 },
			{ 3, 2 }, { 2, 6 }, { 6, 7 }, { 7, 3 },
			{ 0, 3 }, { 1, 2 }, { 5, 6 }, { 4, 7 }
		} };

		const DirectX::XMMATRIX world = CreateWorldMatrix(debugShape.transform);
		const DirectX::XMFLOAT4 color = debugShape.isTrigger
			? DirectX::XMFLOAT4{ 1.0f, 1.0f, 0.0f, 1.0f }
			: DirectX::XMFLOAT4{ 0.0f, 1.0f, 0.0f, 1.0f };
		for (const std::array<UINT, 2>& edge : edges){

			AppendPhysicsDebugLine(
				corners[edge[0]],
				corners[edge[1]],
				world,
				color);

		}

	}

	void AppendPhysicsDebugCapsule(const PhysicsDebugShape& debugShape){

		const float radius = debugShape.capsuleRadius;
		const float halfHeight = debugShape.capsuleHalfHeight;
		const float segmentCount = static_cast<float>(PhysicsDebugCurveSegmentCount);
		const DirectX::XMMATRIX world = CreateWorldMatrix(debugShape.transform);
		const DirectX::XMFLOAT4 color = debugShape.isTrigger
			? DirectX::XMFLOAT4{ 1.0f, 1.0f, 0.0f, 1.0f }
			: DirectX::XMFLOAT4{ 0.0f, 1.0f, 0.0f, 1.0f };

		for (UINT segmentIndex = 0;
			segmentIndex < PhysicsDebugCurveSegmentCount;
			++segmentIndex){

			const float angleA =
				DirectX::XM_2PI * static_cast<float>(segmentIndex) / segmentCount;
			const float angleB =
				DirectX::XM_2PI * static_cast<float>(segmentIndex + 1) / segmentCount;

			AppendPhysicsDebugLine(
				{ std::cos(angleA) * radius, halfHeight, std::sin(angleA) * radius },
				{ std::cos(angleB) * radius, halfHeight, std::sin(angleB) * radius },
				world,
				color);
			AppendPhysicsDebugLine(
				{ std::cos(angleA) * radius, -halfHeight, std::sin(angleA) * radius },
				{ std::cos(angleB) * radius, -halfHeight, std::sin(angleB) * radius },
				world,
				color);

			const float arcAngleA =
				DirectX::XM_PI * static_cast<float>(segmentIndex) / segmentCount;
			const float arcAngleB =
				DirectX::XM_PI * static_cast<float>(segmentIndex + 1) / segmentCount;
			const float bottomArcAngleA = DirectX::XM_PI + arcAngleA;
			const float bottomArcAngleB = DirectX::XM_PI + arcAngleB;

			AppendPhysicsDebugLine(
				{ std::cos(arcAngleA) * radius, halfHeight + std::sin(arcAngleA) * radius, 0.0f },
				{ std::cos(arcAngleB) * radius, halfHeight + std::sin(arcAngleB) * radius, 0.0f },
				world,
				color);
			AppendPhysicsDebugLine(
				{ std::cos(bottomArcAngleA) * radius, -halfHeight + std::sin(bottomArcAngleA) * radius, 0.0f },
				{ std::cos(bottomArcAngleB) * radius, -halfHeight + std::sin(bottomArcAngleB) * radius, 0.0f },
				world,
				color);
			AppendPhysicsDebugLine(
				{ 0.0f, halfHeight + std::sin(arcAngleA) * radius, std::cos(arcAngleA) * radius },
				{ 0.0f, halfHeight + std::sin(arcAngleB) * radius, std::cos(arcAngleB) * radius },
				world,
				color);
			AppendPhysicsDebugLine(
				{ 0.0f, -halfHeight + std::sin(bottomArcAngleA) * radius, std::cos(bottomArcAngleA) * radius },
				{ 0.0f, -halfHeight + std::sin(bottomArcAngleB) * radius, std::cos(bottomArcAngleB) * radius },
				world,
				color);

		}

		AppendPhysicsDebugLine(
			{ radius, -halfHeight, 0.0f },
			{ radius, halfHeight, 0.0f },
			world,
			color);
		AppendPhysicsDebugLine(
			{ -radius, -halfHeight, 0.0f },
			{ -radius, halfHeight, 0.0f },
			world,
			color);
		AppendPhysicsDebugLine(
			{ 0.0f, -halfHeight, radius },
			{ 0.0f, halfHeight, radius },
			world,
			color);
		AppendPhysicsDebugLine(
			{ 0.0f, -halfHeight, -radius },
			{ 0.0f, halfHeight, -radius },
			world,
			color);

	}

	void AppendPhysicsDebugLine(
		const DirectX::XMFLOAT3& localStart,
		const DirectX::XMFLOAT3& localEnd,
		const DirectX::XMMATRIX& world,
		const DirectX::XMFLOAT4& color){

		if (m_particleVertexCount + 2 > ParticleVertexBufferMaxVertexCount){

			return;

		}

		const DirectX::XMVECTOR start =
			DirectX::XMVector3TransformCoord(DirectX::XMLoadFloat3(&localStart), world);
		const DirectX::XMVECTOR end =
			DirectX::XMVector3TransformCoord(DirectX::XMLoadFloat3(&localEnd), world);
		const std::array<DirectX::XMVECTOR, 2> positions = { start, end };
		for (DirectX::XMVECTOR position : positions){

			ParticleVertex& vertex =
				m_particleVertexMappedData[m_frameIndex][m_particleVertexCount];
			DirectX::XMFLOAT3 storedPosition;
			DirectX::XMStoreFloat3(&storedPosition, position);
			vertex.position[0] = storedPosition.x;
			vertex.position[1] = storedPosition.y;
			vertex.position[2] = storedPosition.z;
			vertex.color[0] = color.x;
			vertex.color[1] = color.y;
			vertex.color[2] = color.z;
			vertex.color[3] = color.w;
			vertex.texcoord[0] = 0.0f;
			vertex.texcoord[1] = 0.0f;
			++m_particleVertexCount;

		}

	}

	UINT ResolveParticleTextureIndex(const std::string& textureName){

		if (textureName.empty()){

			return m_whiteTextureIndex;

		}

		std::filesystem::path texturePath = std::filesystem::path(textureName);
		if (texturePath.is_relative()){

			texturePath = std::filesystem::path(AssetDirectory) / texturePath;

		}

		const std::wstring cacheKey = texturePath.lexically_normal().wstring();
		const auto iterator = m_particleTextureIndices.find(cacheKey);
		if (iterator != m_particleTextureIndices.end()){

			return iterator->second;

		}

		const UINT textureIndex = CreateTextureFromFile(texturePath);
		m_particleTextureIndices.emplace(cacheKey, textureIndex);

		return textureIndex;

	}

	void AppendParticleQuad(
		const DirectX::XMFLOAT3& center,
		const DirectX::XMFLOAT4& color,
		float size,
		DirectX::XMVECTOR right,
		DirectX::XMVECTOR up){

		const DirectX::XMVECTOR centerVector = DirectX::XMLoadFloat3(&center);
		const DirectX::XMVECTOR halfRight = DirectX::XMVectorScale(right, size);
		const DirectX::XMVECTOR halfUp = DirectX::XMVectorScale(up, size);

		const DirectX::XMVECTOR topLeft =
			DirectX::XMVectorAdd(DirectX::XMVectorSubtract(centerVector, halfRight), halfUp);
		const DirectX::XMVECTOR topRight =
			DirectX::XMVectorAdd(DirectX::XMVectorAdd(centerVector, halfRight), halfUp);
		const DirectX::XMVECTOR bottomLeft =
			DirectX::XMVectorSubtract(DirectX::XMVectorSubtract(centerVector, halfRight), halfUp);
		const DirectX::XMVECTOR bottomRight =
			DirectX::XMVectorSubtract(DirectX::XMVectorAdd(centerVector, halfRight), halfUp);

		const std::array<DirectX::XMVECTOR, 6> positions = {
			topLeft,
			topRight,
			bottomLeft,
			bottomLeft,
			topRight,
			bottomRight
		};

		if (m_particleVertexCount + static_cast<UINT>(positions.size()) > ParticleMaxVertexCount){

			return;

		}

		const std::array<DirectX::XMFLOAT2, 6> texcoords = { {
			DirectX::XMFLOAT2{ 0.0f, 0.0f },
			DirectX::XMFLOAT2{ 1.0f, 0.0f },
			DirectX::XMFLOAT2{ 0.0f, 1.0f },
			DirectX::XMFLOAT2{ 0.0f, 1.0f },
			DirectX::XMFLOAT2{ 1.0f, 0.0f },
			DirectX::XMFLOAT2{ 1.0f, 1.0f }
		} };

		for (size_t vertexIndex = 0; vertexIndex < positions.size(); ++vertexIndex){

			ParticleVertex& vertex =
				m_particleVertexMappedData[m_frameIndex][m_particleVertexCount];
			DirectX::XMFLOAT3 storedPosition{};
			DirectX::XMStoreFloat3(&storedPosition, positions[vertexIndex]);
			vertex.position[0] = storedPosition.x;
			vertex.position[1] = storedPosition.y;
			vertex.position[2] = storedPosition.z;
			vertex.color[0] = color.x;
			vertex.color[1] = color.y;
			vertex.color[2] = color.z;
			vertex.color[3] = color.w;
			vertex.texcoord[0] = texcoords[vertexIndex].x;
			vertex.texcoord[1] = texcoords[vertexIndex].y;
			++m_particleVertexCount;

		}

	}

	void UpdateConstantBuffer(){

		const DirectX::XMMATRIX view = CreateViewMatrix();
		const DirectX::XMMATRIX projection = CreateProjectionMatrix();
		const DirectX::XMMATRIX lightViewProjection = CreateDirectionalLightViewProjectionMatrix();

		for (ModelInstance& model : m_modelInstances){

			const DirectX::XMMATRIX world = CreateWorldMatrix(model.transform);

			// HLSLへ渡す前に転置する。
			// DirectXMathの行列とHLSLの行列の並び方を合わせるため。
			SceneConstantBuffer constantBuffer{};
			DirectX::XMStoreFloat4x4(
				&constantBuffer.worldViewProjection,
				DirectX::XMMatrixTranspose(world * view * projection));
			DirectX::XMStoreFloat4x4(
				&constantBuffer.lightWorldViewProjection,
				DirectX::XMMatrixTranspose(world * lightViewProjection));
			DirectX::XMStoreFloat4x4(
				&constantBuffer.viewProjection,
				DirectX::XMMatrixTranspose(view * projection));
			DirectX::XMStoreFloat4x4(
				&constantBuffer.lightViewProjection,
				DirectX::XMMatrixTranspose(lightViewProjection));
			DirectX::XMStoreFloat4x4(
				&constantBuffer.world,
				DirectX::XMMatrixTranspose(world));
			m_sceneLightManager.FillSceneConstants(constantBuffer, m_camera.eye);
			constantBuffer.lightParams.z = m_normalTextureEnabled ? 1.0f : 0.0f;
			constantBuffer.lightParams.w = DirectionalShadowStrength;

			std::memcpy(
				model.constantBufferMappedData[m_frameIndex],
				&constantBuffer,
				sizeof(constantBuffer));

			if (model.useSkinning && model.skinningConstantBufferMappedData[m_frameIndex] != nullptr){

				SkinningConstantBuffer skinningConstantBuffer{};
				BuildSkinningConstantBuffer(
					model,
					skinningConstantBuffer);

				std::memcpy(
					model.skinningConstantBufferMappedData[m_frameIndex],
					&skinningConstantBuffer,
					sizeof(skinningConstantBuffer));

			}

		}

		for (InstancedModelGroup& group : m_instancedModelGroups){

			SceneConstantBuffer constantBuffer{};
			DirectX::XMStoreFloat4x4(
				&constantBuffer.worldViewProjection,
				DirectX::XMMatrixTranspose(view * projection));
			DirectX::XMStoreFloat4x4(
				&constantBuffer.lightWorldViewProjection,
				DirectX::XMMatrixTranspose(lightViewProjection));
			DirectX::XMStoreFloat4x4(
				&constantBuffer.viewProjection,
				DirectX::XMMatrixTranspose(view * projection));
			DirectX::XMStoreFloat4x4(
				&constantBuffer.lightViewProjection,
				DirectX::XMMatrixTranspose(lightViewProjection));
			DirectX::XMStoreFloat4x4(
				&constantBuffer.world,
				DirectX::XMMatrixIdentity());
			m_sceneLightManager.FillSceneConstants(constantBuffer, m_camera.eye);
			constantBuffer.lightParams.z = m_normalTextureEnabled ? 1.0f : 0.0f;
			constantBuffer.lightParams.w = DirectionalShadowStrength;

			std::memcpy(
				group.constantBufferMappedData[m_frameIndex],
				&constantBuffer,
				sizeof(constantBuffer));

			if (group.useSkinning &&
				group.skinningConstantBufferMappedData[m_frameIndex] != nullptr){

				SkinningConstantBuffer skinningConstantBuffer{};
				BuildSkinningConstantBuffer(
					group,
					skinningConstantBuffer);
				std::memcpy(
					group.skinningConstantBufferMappedData[m_frameIndex],
					&skinningConstantBuffer,
					sizeof(skinningConstantBuffer));

			}

			if (group.hasTransparentSubMeshes &&
				group.instanceBufferMappedData[m_frameIndex] != nullptr){

				group.drawInstances = group.instances;
				std::sort(
					group.drawInstances.begin(),
					group.drawInstances.end(),
					[&](const InstanceData& left, const InstanceData& right){

						const float leftX = left.world._41 - m_camera.eye.x;
						const float leftY = left.world._42 - m_camera.eye.y;
						const float leftZ = left.world._43 - m_camera.eye.z;
						const float rightX = right.world._41 - m_camera.eye.x;
						const float rightY = right.world._42 - m_camera.eye.y;
						const float rightZ = right.world._43 - m_camera.eye.z;
						const float leftDistanceSquared =
							leftX * leftX + leftY * leftY + leftZ * leftZ;
						const float rightDistanceSquared =
							rightX * rightX + rightY * rightY + rightZ * rightZ;
						return leftDistanceSquared > rightDistanceSquared;

					});
				std::memcpy(
					group.instanceBufferMappedData[m_frameIndex],
					group.drawInstances.data(),
					group.drawInstances.size() * sizeof(InstanceData));

			}

			if (m_gpuInstancingEnabled){

				continue;

			}

			const std::vector<InstanceData>& nonInstancedDrawInstances =
				group.hasTransparentSubMeshes ? group.drawInstances : group.instances;
			for (size_t instanceIndex = 0; instanceIndex < nonInstancedDrawInstances.size(); ++instanceIndex){

				const DirectX::XMMATRIX world =
					DirectX::XMLoadFloat4x4(&nonInstancedDrawInstances[instanceIndex].world);

				SceneConstantBuffer nonInstancedConstantBuffer{};
				DirectX::XMStoreFloat4x4(
					&nonInstancedConstantBuffer.worldViewProjection,
					DirectX::XMMatrixTranspose(world * view * projection));
				DirectX::XMStoreFloat4x4(
					&nonInstancedConstantBuffer.lightWorldViewProjection,
					DirectX::XMMatrixTranspose(world * lightViewProjection));
				DirectX::XMStoreFloat4x4(
					&nonInstancedConstantBuffer.viewProjection,
					DirectX::XMMatrixTranspose(view * projection));
				DirectX::XMStoreFloat4x4(
					&nonInstancedConstantBuffer.lightViewProjection,
					DirectX::XMMatrixTranspose(lightViewProjection));
				DirectX::XMStoreFloat4x4(
					&nonInstancedConstantBuffer.world,
					DirectX::XMMatrixTranspose(world));
				m_sceneLightManager.FillSceneConstants(nonInstancedConstantBuffer, m_camera.eye);
				nonInstancedConstantBuffer.lightParams.z = m_normalTextureEnabled ? 1.0f : 0.0f;
				nonInstancedConstantBuffer.lightParams.w = DirectionalShadowStrength;

				std::memcpy(
					group.nonInstancedConstantBufferMappedData[instanceIndex][m_frameIndex],
					&nonInstancedConstantBuffer,
					sizeof(nonInstancedConstantBuffer));

			}

		}

		SceneConstantBuffer particleConstantBuffer{};
		DirectX::XMStoreFloat4x4(
			&particleConstantBuffer.worldViewProjection,
			DirectX::XMMatrixTranspose(view * projection));
		DirectX::XMStoreFloat4x4(
			&particleConstantBuffer.viewProjection,
			DirectX::XMMatrixTranspose(view * projection));
		DirectX::XMStoreFloat4x4(
			&particleConstantBuffer.world,
			DirectX::XMMatrixIdentity());

		if (m_particleConstantBufferMappedData[m_frameIndex] != nullptr){

			std::memcpy(
				m_particleConstantBufferMappedData[m_frameIndex],
				&particleConstantBuffer,
				sizeof(particleConstantBuffer));

		}

	}

	void UnmapConstantBuffers(){

		for (ModelInstance& model : m_modelInstances){

			for (size_t frameIndex = 0; frameIndex < model.constantBuffers.size(); ++frameIndex){

				if (model.constantBuffers[frameIndex] != nullptr &&
					model.constantBufferMappedData[frameIndex] != nullptr){

					model.constantBuffers[frameIndex]->Unmap(0, nullptr);
					model.constantBufferMappedData[frameIndex] = nullptr;

				}

			}

			for (size_t frameIndex = 0; frameIndex < model.skinningConstantBuffers.size(); ++frameIndex){

				if (model.skinningConstantBuffers[frameIndex] != nullptr &&
					model.skinningConstantBufferMappedData[frameIndex] != nullptr){

					model.skinningConstantBuffers[frameIndex]->Unmap(0, nullptr);
					model.skinningConstantBufferMappedData[frameIndex] = nullptr;

				}

			}

		}

		for (InstancedModelGroup& group : m_instancedModelGroups){

			for (UINT frameIndex = 0; frameIndex < FrameBufferCount; ++frameIndex){

				if (group.instanceBuffers[frameIndex] != nullptr &&
					group.instanceBufferMappedData[frameIndex] != nullptr){

					group.instanceBuffers[frameIndex]->Unmap(0, nullptr);
					group.instanceBufferMappedData[frameIndex] = nullptr;

				}

			}

			for (size_t frameIndex = 0; frameIndex < group.constantBuffers.size(); ++frameIndex){

				if (group.constantBuffers[frameIndex] != nullptr &&
					group.constantBufferMappedData[frameIndex] != nullptr){

					group.constantBuffers[frameIndex]->Unmap(0, nullptr);
					group.constantBufferMappedData[frameIndex] = nullptr;

				}

			}

			for (size_t frameIndex = 0; frameIndex < group.skinningConstantBuffers.size(); ++frameIndex){

				if (group.skinningConstantBuffers[frameIndex] != nullptr &&
					group.skinningConstantBufferMappedData[frameIndex] != nullptr){

					group.skinningConstantBuffers[frameIndex]->Unmap(0, nullptr);
					group.skinningConstantBufferMappedData[frameIndex] = nullptr;

				}

			}

			for (size_t constantBufferIndex = 0;
				constantBufferIndex < group.nonInstancedConstantBuffers.size();
				++constantBufferIndex){

				for (size_t frameIndex = 0;
					frameIndex < group.nonInstancedConstantBuffers[constantBufferIndex].size();
					++frameIndex){

					if (group.nonInstancedConstantBuffers[constantBufferIndex][frameIndex] != nullptr &&
						group.nonInstancedConstantBufferMappedData[constantBufferIndex][frameIndex] != nullptr){

						group.nonInstancedConstantBuffers[constantBufferIndex][frameIndex]->Unmap(0, nullptr);
						group.nonInstancedConstantBufferMappedData[constantBufferIndex][frameIndex] = nullptr;

					}

				}

			}

		}

		for (UINT frameIndex = 0; frameIndex < FrameBufferCount; ++frameIndex){

			if (m_particleVertexBuffers[frameIndex] != nullptr &&
				m_particleVertexMappedData[frameIndex] != nullptr){

				m_particleVertexBuffers[frameIndex]->Unmap(0, nullptr);
				m_particleVertexMappedData[frameIndex] = nullptr;

			}

			if (m_particleConstantBuffers[frameIndex] != nullptr &&
				m_particleConstantBufferMappedData[frameIndex] != nullptr){

				m_particleConstantBuffers[frameIndex]->Unmap(0, nullptr);
				m_particleConstantBufferMappedData[frameIndex] = nullptr;

			}

		}

	}

	void WaitForGpu(){

		const uint64_t fenceValue = Signal();
		WaitForFenceValue(fenceValue);

	}

	uint64_t Signal(){

		const uint64_t fenceValue = m_nextFenceValue;
		ThrowIfFailed(m_commandQueue->Signal(m_fence.Get(), fenceValue), "CommandQueue Signal");

		++m_nextFenceValue;

		return fenceValue;

	}

	void WaitForFrame(const FrameContext& frameContext){

		if (frameContext.fenceValue == 0){

			return;

		}

		WaitForFenceValue(frameContext.fenceValue);

	}

	void WaitForFenceValue(uint64_t fenceValue){

		if (m_fence->GetCompletedValue() < fenceValue){

			ThrowIfFailed(m_fence->SetEventOnCompletion(fenceValue, m_fenceEvent), "Fence SetEventOnCompletion");
			WaitForSingleObject(m_fenceEvent, INFINITE);

		}

	}

	ComPtr<IDXGIFactory6> m_factory;
	ComPtr<ID3D12Device> m_device;
	ComPtr<ID3D12CommandQueue> m_commandQueue;
	ComPtr<IDXGISwapChain3> m_swapChain;
	ComPtr<ID3D12DescriptorHeap> m_rtvHeap;
	ComPtr<ID3D12DescriptorHeap> m_dsvHeap;
	ComPtr<ID3D12DescriptorHeap> m_srvHeap;
	std::array<ComPtr<ID3D12Resource>, FrameBufferCount> m_renderTargets;
	std::array<FrameContext, FrameBufferCount> m_frameContexts;
	std::array<ResourceUploadContext, ResourceUploadContextCount> m_resourceUploadContexts;
	ComPtr<ID3D12Resource> m_depthBuffer;
	ComPtr<ID3D12GraphicsCommandList> m_commandList;
	ComPtr<ID3D12Fence> m_fence;
	ComPtr<ID3D12RootSignature> m_rootSignature;
	PipelineStateManager m_pipelineStateManager;
	ComPtr<ID3D12Resource> m_vertexBuffer;
	ComPtr<ID3D12Resource> m_indexBuffer;
	ComPtr<ID3D12Resource> m_morphTargetBuffer;
	std::array<ComPtr<ID3D12Resource>, FrameBufferCount> m_particleVertexBuffers;
	std::array<ComPtr<ID3D12Resource>, FrameBufferCount> m_particleConstantBuffers;
	ComPtr<ID3D12Resource> m_sceneColorTexture;
	ComPtr<ID3D12Resource> m_bloomExtractTexture;
	ComPtr<ID3D12Resource> m_bloomHorizontalBlurTexture;
	ComPtr<ID3D12Resource> m_bloomVerticalBlurTexture;
	ComPtr<ID3D12Resource> m_shadowMap;
	std::vector<uint8_t> m_vertexShader;
	std::vector<uint8_t> m_instancedVertexShader;
	std::vector<uint8_t> m_skinnedVertexShader;
	std::vector<uint8_t> m_skinnedInstancedVertexShader;
	std::vector<uint8_t> m_shadowVertexShader;
	std::vector<uint8_t> m_instancedShadowVertexShader;
	std::vector<uint8_t> m_skinnedShadowVertexShader;
	std::vector<uint8_t> m_skinnedInstancedShadowVertexShader;
	std::vector<uint8_t> m_fullscreenVertexShader;
	std::vector<uint8_t> m_phongPixelShader;
	std::vector<uint8_t> m_normalPixelShader;
	std::vector<uint8_t> m_fullscreenPixelShader;
	std::vector<uint8_t> m_particleVertexShader;
	std::vector<uint8_t> m_particlePixelShader;
	std::vector<uint8_t> m_bloomExtractPixelShader;
	std::vector<uint8_t> m_bloomBlurPixelShader;
	std::vector<uint8_t> m_bloomCompositePixelShader;
	D3D12_VERTEX_BUFFER_VIEW m_vertexBufferView{};
	std::array<D3D12_VERTEX_BUFFER_VIEW, FrameBufferCount> m_particleVertexBufferViews{};
	D3D12_INDEX_BUFFER_VIEW m_indexBufferView{};
	UINT m_indexCount = 0;
	UINT m_particleVertexCount = 0;
	UINT m_physicsDebugStartVertex = 0;
	UINT m_physicsDebugVertexCount = 0;
	std::vector<ParticleDrawBatch> m_particleDrawBatches;
	std::vector<PhysicsDebugShape> m_physicsDebugShapes;
	D3D12_VIEWPORT m_viewport{};
	D3D12_VIEWPORT m_shadowViewport{};
	D3D12_RECT m_scissorRect{};
	D3D12_RECT m_shadowScissorRect{};
	D3D12_CPU_DESCRIPTOR_HANDLE m_sceneColorRtvHandle{};
	D3D12_CPU_DESCRIPTOR_HANDLE m_bloomExtractRtvHandle{};
	D3D12_CPU_DESCRIPTOR_HANDLE m_bloomHorizontalBlurRtvHandle{};
	D3D12_CPU_DESCRIPTOR_HANDLE m_bloomVerticalBlurRtvHandle{};
	D3D12_GPU_DESCRIPTOR_HANDLE m_sceneColorSrvGpuHandle{};
	D3D12_GPU_DESCRIPTOR_HANDLE m_bloomExtractSrvGpuHandle{};
	D3D12_GPU_DESCRIPTOR_HANDLE m_bloomHorizontalBlurSrvGpuHandle{};
	D3D12_GPU_DESCRIPTOR_HANDLE m_bloomVerticalBlurSrvGpuHandle{};
	D3D12_CPU_DESCRIPTOR_HANDLE m_shadowDsvHandle{};
	D3D12_GPU_DESCRIPTOR_HANDLE m_shadowMapSrvGpuHandle{};
	D3D12_GPU_DESCRIPTOR_HANDLE m_morphTargetSrvGpuHandle{};
	std::vector<TextureResource> m_textures;
	UINT m_whiteTextureIndex = InvalidTextureIndex;
	std::unordered_map<std::wstring, UINT> m_particleTextureIndices;
	std::vector<Material> m_materials;
	std::vector<SubMesh> m_subMeshes;
	std::vector<ModelInstance> m_modelInstances;
	std::vector<InstancedModelGroup> m_instancedModelGroups;
	UINT m_physicsTriggerModelIndex = InvalidModelIndex;
	UINT m_physicsMovingBoxModelIndex = InvalidModelIndex;
	UINT m_physicsMovingCapsuleModelIndex = InvalidModelIndex;
	UINT m_physicsFallingCubeModelIndex = InvalidModelIndex;
	Transform m_physicsFallingCubeInitialTransform;
	std::vector<ModelSubMeshDrawItem> m_shadowModelDrawItems;
	std::vector<ModelSubMeshDrawItem> m_opaqueModelDrawItems;
	std::vector<ModelSubMeshDrawItem> m_transparentModelDrawItems;
	std::vector<InstancedSubMeshDrawItem> m_shadowInstancedDrawItems;
	std::vector<InstancedSubMeshDrawItem> m_opaqueInstancedDrawItems;
	std::vector<InstancedSubMeshDrawItem> m_transparentInstancedDrawItems;
	std::array<uint8_t*, FrameBufferCount> m_particleConstantBufferMappedData{};
	std::array<ParticleVertex*, FrameBufferCount> m_particleVertexMappedData{};
	Camera m_camera;
	AudioSystem m_audioSystem;
	PhysicsSystem m_physicsSystem;
	SceneLightManager m_sceneLightManager;
	ParticleEffectManager m_particleEffectManager;
	SpriteRenderer m_spriteRenderer;
	SdfFont m_screenFont;
	DebugUi m_debugUi;
	std::vector<StartupTiming> m_startupTimings;
	std::vector<std::string> m_audioOutputDeviceNames;
	std::string m_defaultAudioOutputDeviceName;
	std::string m_currentAudioOutputDeviceName;
	HANDLE m_fenceEvent = nullptr;
	D3D_FEATURE_LEVEL m_featureLevel = D3D_FEATURE_LEVEL_11_0;
	UINT m_rtvDescriptorSize = 0;
	UINT m_srvDescriptorSize = 0;
	UINT m_frameIndex = 0;
	UINT m_screenIconTextureIndex = InvalidTextureIndex;
	UINT m_screenFontTextureIndex = InvalidTextureIndex;
	AudioSourceHandle m_backgroundMusicSourceHandle = InvalidAudioSourceHandle;
	AudioSourceHandle m_spatialAudioSourceHandle = InvalidAudioSourceHandle;
	int m_selectedAudioOutputDeviceIndex = 0;
	UINT m_activeResourceUploadContextIndex = ResourceUploadContextCount;
	UINT m_nextResourceUploadContextIndex = 0;
	uint64_t m_nextFenceValue = 1;
	double m_physicsDemoTimeSeconds = 0.0;
	DirectX::XMFLOAT3 m_previousListenerPosition{};
	float m_startupTimeMilliseconds = 0.0f;
	float m_modelImportTimeMilliseconds = 0.0f;
	float m_textureDecodeTimeMilliseconds = 0.0f;
	float m_textureResourceTimeMilliseconds = 0.0f;
	float m_audioDeviceInitializationTimeMilliseconds = 0.0f;
	float m_backgroundMusicSetupTimeMilliseconds = 0.0f;
	float m_spatialAudioSetupTimeMilliseconds = 0.0f;
	float m_backgroundMusicGain = BackgroundMusicGain;
	float m_audioDeviceUiRefreshElapsedSeconds = 0.0f;
	RenderMode m_renderMode = RenderMode::Phong;
	bool m_normalTextureEnabled = false;
	bool m_gpuInstancingEnabled = true;
	bool m_bloomEnabled = true;
	bool m_particleTrailEnabled = true;
	bool m_physicsDebugDrawEnabled = true;
	bool m_swayEnabled = true;
	bool m_vsyncEnabled = true;
	bool m_tearingSupported = false;
	bool m_chargeKeyWasDown = false;
	bool m_chargeReleased = false;
	bool m_resourceUploadBatchActive = false;
	int m_chargeEffectHandle = -1;

};

int Run(int commandShow){

	HWND hwnd = CreateMainWindow();
	if (hwnd == nullptr){

		return -1;

	}

	D3D12Renderer renderer;
	bool comInitialized = false;

#ifdef _DEBUG
	try{

#endif
		const HRESULT coInitializeResult = CoInitializeEx(nullptr, COINIT_MULTITHREADED);
		if (SUCCEEDED(coInitializeResult)){

			comInitialized = true;

		}
		else if (coInitializeResult != RPC_E_CHANGED_MODE){

			CheckHResult(coInitializeResult, "CoInitializeEx");

		}

		renderer.Initialize(hwnd);

		ShowWindow(hwnd, commandShow);

		using Clock = std::chrono::steady_clock;
		TimeManager::Reset();
		TimeManager::SetFixedDeltaTime(1.0 / 120.0);

		auto previousTime = Clock::now();
		FpsCounter fpsCounter;
		bool shouldUpdateTitle = true;

		MSG message{};
		while (message.message != WM_QUIT){

			if (PeekMessage(&message, nullptr, 0, 0, PM_REMOVE)){

				TranslateMessage(&message);
				DispatchMessage(&message);

			}
			else{

				const auto currentTime = Clock::now();
				const auto deltaTime = currentTime - previousTime;
				previousTime = currentTime;

				const auto deltaTimeNs = std::chrono::duration_cast<std::chrono::nanoseconds>(deltaTime);
				const double deltaSeconds = std::chrono::duration<double>(deltaTimeNs).count();

				TimeManager::Update(deltaSeconds);
				InputManager::Update();

				if (InputManager::IsKeyPressed(VK_ESCAPE)){

					PostQuitMessage(0);
					continue;

				}

				if (InputManager::IsKeyPressed('G') ||
					InputManager::IsKeyPressed('V') ||
					InputManager::IsKeyPressed('B') ||
					InputManager::IsKeyPressed('T') ||
					InputManager::IsKeyPressed('N') ||
					InputManager::IsKeyPressed('1') ||
					InputManager::IsKeyPressed('2') ||
					InputManager::IsKeyPressed('3') ||
					InputManager::IsKeyPressed('4') ||
					InputManager::IsKeyPressed('0') ||
					InputManager::IsKeyPressed(VK_OEM_4) ||
					InputManager::IsKeyPressed(VK_OEM_6) ||
					InputManager::IsKeyPressed('O')){

					shouldUpdateTitle = true;

				}

				const bool fpsUpdated = fpsCounter.Update(TimeManager::DeltaTime());
				renderer.Update(TimeManager::DeltaTime(), fpsCounter.Fps());
				renderer.Render();

				if (fpsUpdated || shouldUpdateTitle){

					UpdateWindowTitle(
						hwnd,
						fpsCounter.Fps(),
						renderer.IsVSyncEnabled(),
						renderer.IsTearingEnabled(),
						renderer.GetRenderMode(),
						renderer.IsGpuInstancingEnabled(),
						renderer.IsBloomEnabled(),
						renderer.IsParticleTrailEnabled(),
						renderer.GetLightType(),
						renderer.GetActiveAnimationClipName(),
						renderer.GetActiveMorphTargetName(),
						renderer.GetActiveMorphTargetWeight(),
						renderer.GetActiveMorphTargetCount(),
						renderer.IsSwayEnabled());
					shouldUpdateTitle = false;

				}

			}

		}

		renderer.Shutdown();
		if (comInitialized){

			CoUninitialize();

		}

		return static_cast<int>(message.wParam);
#ifdef _DEBUG

	}
	catch (const std::exception& exception){

		renderer.Shutdown();
		if (comInitialized){

			CoUninitialize();

		}

		MessageBoxA(nullptr, exception.what(), "Application Error", MB_OK | MB_ICONERROR);
		return -1;

	}
#endif

}

#ifdef _DEBUG
int main(){

	return Run(SW_SHOWDEFAULT);

}
#else
int WINAPI wWinMain(HINSTANCE, HINSTANCE, PWSTR, int commandShow){

	return Run(commandShow);

}
#endif
