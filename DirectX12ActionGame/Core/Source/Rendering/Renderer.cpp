#include "pch.h"

#include "DebugUi.h"
#include "DecalRenderer.h"
#include "DirectionalShadowProjection.h"
#include "CascadedShadowMap.h"
#include "EnvironmentRenderer.h"
#include "MaterialConstantArena.h"
#include "EffekseerSystem.h"
#include "FileLoader.h"
#include "GameTypes.h"
#include "ImageLoader.h"
#include "InstanceVisibility.h"
#include "ModelLoader.h"
#include "ParticleEffectSystem.h"
#include "PhysicsSystem.h"
#include "PipelineStateManager.h"
#include "PreparedAssetCache.h"
#include "RenderingSystem.h"
#include "SceneLightManager.h"
#include "SpriteRenderer.h"
#include "CoreBuildSettings.h"
#include "CoreUtilities.h"
#include "WindowSystem.h"

// Maximum Frame Buffer Countを保持する。
constexpr UINT MaximumFrameBufferCount = 3;
// Resource Upload Context Countを保持する。
constexpr UINT ResourceUploadContextCount = 2;
// GPU待ち中にDeviceの切断状態を確認する間隔（ms）を保持する。
constexpr DWORD GpuWaitCheckMilliseconds = 100;
// Max Texture Countを保持する。
constexpr UINT MaxTextureCount = 256;
// Maximum Sprite Countを保持する。
constexpr UINT MaximumSpriteCount = 4096;
// 8K Textureを同時に展開しすぎないよう、CPU Decodeは2枚ずつ進める。
constexpr size_t ModelTextureDecodeBatchSize = 2;
// Morph Target Srv Indexを保持する。
constexpr UINT MorphTargetSrvIndex = MaxTextureCount - 8;
// Scene DepthをFogから参照する予約Slotを保持する。
constexpr UINT SceneDepthSrvIndex = MaxTextureCount - 9;
// HDR Fog出力の予約SRV Slotを保持する。
constexpr UINT FogColorSrvIndex = MaxTextureCount - 10;
// 後描画の投影で受信面だけを識別する保存深度のSRV Slotを保持する。
constexpr UINT DecalReceiverDepthSrvIndex = MaxTextureCount - 11;
// Post Process First Srv Indexを保持する。
constexpr UINT PostProcessFirstSrvIndex = MaxTextureCount - 7;
// Post Process Second Srv Indexを保持する。
constexpr UINT PostProcessSecondSrvIndex = MaxTextureCount - 6;
// Bloom Extract Srv Indexを保持する。
constexpr UINT BloomExtractSrvIndex = MaxTextureCount - 5;
// Bloom Horizontal Blur Srv Indexを保持する。
constexpr UINT BloomHorizontalBlurSrvIndex = MaxTextureCount - 4;
// Bloom Vertical Blur Srv Indexを保持する。
constexpr UINT BloomVerticalBlurSrvIndex = MaxTextureCount - 3;
// Scene Color Srv Indexを保持する。
constexpr UINT SceneColorSrvIndex = MaxTextureCount - 2;
// Shadow Map Srv Indexを保持する。
constexpr UINT ShadowMapSrvIndex = MaxTextureCount - 1;
// Scene Color Rtv Indexを保持する。
constexpr UINT SceneColorRtvIndex = MaximumFrameBufferCount;
// Bloom Extract Rtv Indexを保持する。
constexpr UINT BloomExtractRtvIndex = MaximumFrameBufferCount + 1;
// Bloom Horizontal Blur Rtv Indexを保持する。
constexpr UINT BloomHorizontalBlurRtvIndex = MaximumFrameBufferCount + 2;
// Bloom Vertical Blur Rtv Indexを保持する。
constexpr UINT BloomVerticalBlurRtvIndex = MaximumFrameBufferCount + 3;
// Post Process First Rtv Indexを保持する。
constexpr UINT PostProcessFirstRtvIndex = MaximumFrameBufferCount + 4;
// Post Process Second Rtv Indexを保持する。
constexpr UINT PostProcessSecondRtvIndex = MaximumFrameBufferCount + 5;
// HDR Fog出力のRTV Slotを保持する。
constexpr UINT FogColorRtvIndex = MaximumFrameBufferCount + 6;
// Color Buffer Formatを保持する。
constexpr DXGI_FORMAT ColorBufferFormat = DXGI_FORMAT_R8G8B8A8_UNORM;
// Scene Color Formatを保持する。
constexpr DXGI_FORMAT SceneColorFormat = DXGI_FORMAT_R16G16B16A16_FLOAT;
// Depth Buffer Formatを保持する。
constexpr DXGI_FORMAT DepthBufferFormat = DXGI_FORMAT_D32_FLOAT;

// Particle Trail Base Alphaを保持する。
constexpr float ParticleTrailBaseAlpha = 0.08f;
// Particle Trail Fade Alpha Scaleを保持する。
constexpr float ParticleTrailFadeAlphaScale = 0.28f;
// Particle Trail Base Size Scaleを保持する。
constexpr float ParticleTrailBaseSizeScale = 0.5f;
// Particle Trail Fade Size Scaleを保持する。
constexpr float ParticleTrailFadeSizeScale = 0.7f;
// Sway Solver Position Iteration Countを保持する。
constexpr std::uint32_t SwaySolverPositionIterationCount = 8;
// Sway Solver Velocity Iteration Countを保持する。
constexpr std::uint32_t SwaySolverVelocityIterationCount = 2;
// Sway Maximum Depenetration Velocityを保持する。
constexpr float SwayMaximumDepenetrationVelocity = 3.0f;
// Root移動の不連続判定に使う最大移動量を保持する。
constexpr float SwayRootInertiaMaximumTranslationDiscontinuity = 1.0f;
// Root回転の不連続判定に使う最大回転量を保持する。
constexpr float SwayRootInertiaMaximumRotationDiscontinuity = DirectX::XM_PIDIV2;
// 1Frameで慣性へ変換するRoot速度変化の最大量を保持する。
constexpr float SwayRootInertiaMaximumLinearVelocityChange = 4.0f;
// 1Frameで慣性へ変換するRoot角速度変化の最大量を保持する。
constexpr float SwayRootInertiaMaximumAngularVelocityChange = 8.0f;
// 1FrameでSwayへ加える角速度変化の最大量を保持する。
constexpr float SwayRootInertiaMaximumAngularKick = 3.0f;
// Sway Bodyへ許可する角速度の最大量を保持する。
constexpr float SwayRootInertiaMaximumAngularSpeed = 8.0f;
// 1FrameのAttach Bone移動をTeleportとみなし、揺れ物を全量運ぶ距離を保持する。
constexpr float SwayAttachTeleportDistance = 0.3f;
// 1FrameのAttach Bone回転をTeleportとみなし、揺れ物を全量運ぶ角度を保持する。
constexpr float SwayAttachTeleportAngle = 1.0f;
// Root移動を角速度へ変換するときに使う最小Bone長を保持する。
constexpr float SwayRootInertiaMinimumBoneLength = 0.02f;
// Invalid Model Indexを保持する。
constexpr UINT InvalidModelIndex = std::numeric_limits<UINT>::max();
// Particle Max Vertex Countを保持する。
constexpr UINT ParticleMaxVertexCount =
	ParticleEffectMaxDrawParticles *
	(1 + ParticleEffectTrailSampleCount) *
	6;
// Physics Debug Max Vertex Countを保持する。
constexpr UINT PhysicsDebugMaxVertexCount = 4096;
// Physics Debug Curve Segment Countを保持する。
constexpr UINT PhysicsDebugCurveSegmentCount = 24;
// Particle Vertex Buffer Max Vertex Countを保持する。
constexpr UINT ParticleVertexBufferMaxVertexCount =
	ParticleMaxVertexCount + PhysicsDebugMaxVertexCount;
// Feature Levelsを保持する。
constexpr std::array<D3D_FEATURE_LEVEL, 5> FeatureLevels = {

	D3D_FEATURE_LEVEL_12_2,
	D3D_FEATURE_LEVEL_12_1,
	D3D_FEATURE_LEVEL_12_0,
	D3D_FEATURE_LEVEL_11_1,
	D3D_FEATURE_LEVEL_11_0

};

/// <summary>
/// FrameContextで受け渡すDataをまとめる構造体。
/// </summary>
struct FrameContext {

	// command Allocatorを保持する。
	ComPtr<ID3D12CommandAllocator> commandAllocator;
	// fence Valueを保持する。
	uint64_t fenceValue = 0;

};

/// <summary>
/// ResourceUploadContextで受け渡すDataをまとめる構造体。
/// </summary>
struct ResourceUploadContext {

	// command Allocatorを保持する。
	ComPtr<ID3D12CommandAllocator> commandAllocator;
	// command Listを保持する。
	ComPtr<ID3D12GraphicsCommandList> commandList;
	// upload Buffersを保持する。
	std::vector<ComPtr<ID3D12Resource>> uploadBuffers;
	// fence Valueを保持する。
	uint64_t fenceValue = 0;

};

/// <summary>
/// PreparedTextureUploadで受け渡すDataをまとめる構造体。
/// </summary>
struct PreparedTextureUpload {

	// textureを保持する。
	TextureResource texture;
	// upload Resourceを保持する。
	ComPtr<ID3D12Resource> uploadResource;
	// layoutを保持する。
	D3D12_PLACED_SUBRESOURCE_FOOTPRINT layout{};
	// row Countを保持する。
	UINT rowCount = 0;
	// upload Buffer Sizeを保持する。
	UINT64 uploadBufferSize = 0;
	// mapped Dataを保持する。
	std::uint8_t* mappedData = nullptr;

};

/// <summary>
/// InstancedModelGroupで受け渡すDataをまとめる構造体。
/// </summary>
struct InstancedModelGroup {

	// 投影の前後どちらで不透明面を描くかを保持する。
	bool receivesDecals = true;
	// GPU固定Bufferと同じ姿勢の境界と各Passの可視範囲を保持する。
	InstanceVisibility visibility;
	// Import後のMesh全体の境界を保持する。
	VisibilityBounds localBounds;
	// model Keyを保持する。
	std::string modelKey;
	// sub Mesh Startを保持する。
	UINT subMeshStart = 0;
	// sub Mesh Countを保持する。
	UINT subMeshCount = 0;
	// material Startを保持する。
	UINT materialStart = 0;
	// material Countを保持する。
	UINT materialCount = 0;
	// material Overridesを保持する。
	std::vector<std::uint64_t> materialOverrides;
	// use Skinningかどうかを保持する。
	bool useSkinning = false;
	// use Morph Targetsかどうかを保持する。
	bool useMorphTargets = false;
	// has Non Opaque Sub Meshesかどうかを保持する。
	bool hasNonOpaqueSubMeshes = false;
	// instancesを保持する。
	std::vector<InstanceData> instances;
	// draw Instancesを保持する。
	std::vector<InstanceData> drawInstances;
	// instance Idsを保持する。
	std::vector<std::uint64_t> instanceIds;
	// instance Bufferを保持する。
	ComPtr<ID3D12Resource> instanceBuffer;
	// instance Buffer Viewを保持する。
	D3D12_VERTEX_BUFFER_VIEW instanceBufferView{};
	// instance Buffersを保持する。
	std::array<ComPtr<ID3D12Resource>, MaximumFrameBufferCount> instanceBuffers;
	// instance Buffer Viewsを保持する。
	std::array<D3D12_VERTEX_BUFFER_VIEW, MaximumFrameBufferCount> instanceBufferViews{};
	// instance Buffer Mapped Dataを保持する。
	std::array<uint8_t*, MaximumFrameBufferCount> instanceBufferMappedData{};
	// bonesを保持する。
	std::vector<BoneInfo> bones;
	// skeleton Nodesを保持する。
	std::vector<SkeletonNode> skeletonNodes;
	// animation Clipsを保持する。
	std::vector<AnimationClip> animationClips;
	// animation Playbackを保持する。
	AnimationPlaybackState animationPlayback;
	// morph Target Namesを保持する。
	std::vector<std::string> morphTargetNames;
	// morph Playbackを保持する。
	MorphPlaybackState morphPlayback;
	// sway Local Override Enabledを保持する。
	std::vector<char> swayLocalOverrideEnabled;
	// sway Local Overridesを保持する。
	std::vector<DirectX::XMFLOAT4X4> swayLocalOverrides;
	// Animationの上へ重ねるNodeごとのLocal回転Offsetが有効かを保持する。
	std::vector<char> poseRotationEnabled;
	// Animationの上へ重ねるNodeごとのLocal回転Offset（Quaternion）を保持する。
	std::vector<DirectX::XMFLOAT4> poseRotationOffsets;
	// root Inverse Transformを保持する。
	DirectX::XMFLOAT4X4 rootInverseTransform;
	// normalization Transformを保持する。
	DirectX::XMFLOAT4X4 normalizationTransform;
	// constant Buffersを保持する。
	std::vector<ComPtr<ID3D12Resource>> constantBuffers;
	// constant Buffer Mapped Dataを保持する。
	std::vector<uint8_t*> constantBufferMappedData;
	// skinning Constant Buffersを保持する。
	std::vector<ComPtr<ID3D12Resource>> skinningConstantBuffers;
	// skinning Constant Buffer Mapped Dataを保持する。
	std::vector<uint8_t*> skinningConstantBufferMappedData;
	// non Instanced Constant Buffersを保持する。
	std::vector<std::vector<ComPtr<ID3D12Resource>>> nonInstancedConstantBuffers;
	// non Instanced Constant Buffer Mapped Dataを保持する。
	std::vector<std::vector<uint8_t*>> nonInstancedConstantBufferMappedData;

};

/// <summary>
/// LoadedModelInfoで受け渡すDataをまとめる構造体。
/// </summary>
struct LoadedModelInfo {

	// Import後の頂点と同じ座標の境界を保持する。
	VisibilityBounds localBounds;
	// sub Mesh Startを保持する。
	UINT subMeshStart = 0;
	// sub Mesh Countを保持する。
	UINT subMeshCount = 0;
	// material Startを保持する。
	UINT materialStart = 0;
	// material Countを保持する。
	UINT materialCount = 0;
	// bone Countを保持する。
	UINT boneCount = 0;
	// bounds Min Yを保持する。
	float boundsMinY = 0.0f;
	// default Modelを保持する。
	DefaultModelType defaultModel = DefaultModelType::None;
	// use Skinningかどうかを保持する。
	bool useSkinning = false;
	// use Morph Targetsかどうかを保持する。
	bool useMorphTargets = false;
	// bonesを保持する。
	std::vector<BoneInfo> bones;
	// skeleton Nodesを保持する。
	std::vector<SkeletonNode> skeletonNodes;
	// animation Clipsを保持する。
	std::vector<AnimationClip> animationClips;
	// morph Target Namesを保持する。
	std::vector<std::string> morphTargetNames;
	// root Inverse Transformを保持する。
	DirectX::XMFLOAT4X4 rootInverseTransform;
	// normalization Transformを保持する。
	DirectX::XMFLOAT4X4 normalizationTransform;

};

/// <summary>
/// PostProcessRuntimeで受け渡すDataをまとめる構造体。
/// </summary>
struct PostProcessRuntime {

	// constantsを保持する。
	MaterialConstants constants;
	// pixel Shaderを保持する。
	std::vector<std::uint8_t> pixelShader;
	// pipeline Stateを保持する。
	ComPtr<ID3D12PipelineState> pipelineState;

};

/// <summary>
/// RuntimeModelDefinitionで受け渡すDataをまとめる構造体。
/// </summary>
struct RuntimeModelDefinition {

	// Renderer外からModelを識別するRuntime IDを保持する。
	std::uint64_t id = 0;
	// Model再構築時にも再利用するImport / Transform / Physics設定を保持する。
	ModelLoadSettings settings;
	// GPU再構築を跨いで固定PoseとInstance色を維持する。
	ModelVisualState visual;
	// Slotごとに差し替えたRuntime Material IDを保持する。0はDefault Materialを表す。
	std::vector<std::uint64_t> materialOverrides;
	// Model Resource再構築を跨いで維持するAnimation再生時間・速度・Loop状態を保持する。
	AnimationPlaybackState animationPlayback;
	// SetMorphを呼んだ順番とWeightを保持し、Model再構築後に同じCategory状態を復元する。
	std::vector<std::pair<std::string, float>> morphRequests;
	// 名前とWeightを独立合成で復元するかを保持する。
	bool independentMorphs = false;
	// falseの間はModel ResourceとAnimation状態を保持したまま描画対象から除外する。
	bool enabled = true;

};

/// <summary>
/// RuntimeMaterialResourceで受け渡すDataをまとめる構造体。
/// </summary>
struct RuntimeMaterialResource {

	// idを保持する。
	std::uint64_t id = 0;
	// materialを保持する。
	Material material;
	// builtin Shaderを保持する。
	std::string builtinShader = "Phong";
	// custom Shaderかどうかを保持する。
	bool customShader = false;
	// custom Shader Pathを保持する。
	std::filesystem::path customShaderPath;
	// custom Pixel Shaderを保持する。
	std::vector<std::uint8_t> customPixelShader;

};

/// <summary>
/// RuntimeSpriteで受け渡すDataをまとめる構造体。
/// </summary>
struct RuntimeSprite {

	// C ABIからSpriteを識別するRuntime IDを保持する。
	std::uint64_t id = 0;
	// 共有Texture Cache内で参照するSRV Descriptor Indexを保持する。
	UINT textureIndex = InvalidTextureIndex;
	// 同一画像を複数Spriteで再利用し、破棄後のTexture GC判定にも使うCache Keyを保持する。
	std::wstring textureCacheKey;
	// Position / Size / Color / Layer / Visibilityの現在値を保持する。
	CoreSpriteData data{};

};

/// <summary>
/// RuntimeFontで受け渡すDataをまとめる構造体。
/// </summary>
struct RuntimeFont {

	// idを保持する。
	std::uint64_t id = 0;
	// fontを保持する。
	std::shared_ptr<const SdfFont> font;
	// texture Indexを保持する。
	UINT textureIndex = InvalidTextureIndex;

};

/// <summary>
/// RuntimeTextで受け渡すDataをまとめる構造体。
/// </summary>
struct RuntimeText {

	// idを保持する。
	std::uint64_t id = 0;
	// fontを保持する。
	std::shared_ptr<const SdfFont> font;
	// font Texture Indexを保持する。
	UINT fontTextureIndex = InvalidTextureIndex;
	// textを保持する。
	std::string text;
	// dataを保持する。
	CoreTextData data{};

};

/// <summary>
/// Animation Clip名を大小文字差を吸収して照合する。
/// </summary>
/// <param name="importedName">対象を識別するimported名</param>
/// <param name="requestedName">対象を識別するrequested名</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool MatchesAnimationClipName(
	const std::string& importedName,
	const std::string& requestedName) {

	if (importedName == requestedName) {

		return true;

	}
	const size_t separatorIndex = importedName.find_last_of("|:");
	return separatorIndex != std::string::npos &&
		importedName.substr(separatorIndex + 1) == requestedName;

}

/// <summary>
/// Texture Cache Keyを比較・検索に使える表記へ正規化する。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <returns>正規化したTexture Cache Keyを返す。</returns>
std::wstring NormalizeTextureCacheKey(const std::filesystem::path& path) {

	std::wstring key = path.lexically_normal().generic_wstring();
	std::transform(key.begin(), key.end(), key.begin(), [](wchar_t character) {

		return character >= L'A' && character <= L'Z'
			? static_cast<wchar_t>(character - L'A' + L'a')
			: character;

	});
	return key;

}

/// <summary>
/// Vector Key配列をAnimation時刻で補間する。
/// </summary>
/// <param name="keys">Animation ChannelのKey一覧</param>
/// <param name="timeTicks">Animation Clip内の時刻（tick）</param>
/// <param name="fallbackValue">設定がない場合に使用する既定値</param>
/// <returns>SamplingしたVector Keysを返す。</returns>
DirectX::XMVECTOR SampleVectorKeys(
	const std::vector<AnimationVectorKey>& keys,
	double timeTicks,
	DirectX::XMVECTOR fallbackValue) {

	if (keys.empty()) {

		return fallbackValue;

	}

	if (timeTicks <= keys.front().time || keys.size() == 1) {

		return DirectX::XMLoadFloat3(&keys.front().value);

	}

	for (size_t keyIndex = 0; keyIndex + 1 < keys.size(); ++keyIndex) {

		const AnimationVectorKey& currentKey = keys[keyIndex];
		const AnimationVectorKey& nextKey = keys[keyIndex + 1];
		if (timeTicks > nextKey.time) {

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

/// <summary>
/// Quaternion Key配列をAnimation時刻でSlerpする。
/// </summary>
/// <param name="keys">Animation ChannelのKey一覧</param>
/// <param name="timeTicks">Animation Clip内の時刻（tick）</param>
/// <param name="fallbackValue">設定がない場合に使用する既定値</param>
/// <returns>SamplingしたQuaternion Keysを返す。</returns>
DirectX::XMVECTOR SampleQuaternionKeys(
	const std::vector<AnimationQuaternionKey>& keys,
	double timeTicks,
	DirectX::XMVECTOR fallbackValue) {

	if (keys.empty()) {

		return fallbackValue;

	}

	if (timeTicks <= keys.front().time || keys.size() == 1) {

		return DirectX::XMQuaternionNormalize(DirectX::XMLoadFloat4(&keys.front().value));

	}

	for (size_t keyIndex = 0; keyIndex + 1 < keys.size(); ++keyIndex) {

		const AnimationQuaternionKey& currentKey = keys[keyIndex];
		const AnimationQuaternionKey& nextKey = keys[keyIndex + 1];
		if (timeTicks > nextKey.time) {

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

/// <summary>
/// Animation ChannelのPosition / Rotation / Scale Keyを現在時刻で補間する。
/// </summary>
/// <param name="channel">Animation変換対象のAssimp NodeAnim Channel</param>
/// <param name="timeTicks">Animation Clip内の時刻（tick）</param>
/// <param name="bindLocalTransform">Model Bind Pose時のBone Local Transform</param>
/// <returns>SamplingしたAnimation Local Transformを返す。</returns>
DirectX::XMMATRIX SampleAnimationLocalTransform(
	const AnimationNodeChannel& channel,
	double timeTicks,
	const DirectX::XMMATRIX& bindLocalTransform) {

	DirectX::XMVECTOR scale{};
	DirectX::XMVECTOR rotation{};
	DirectX::XMVECTOR translation{};
	if (!DirectX::XMMatrixDecompose(
		&scale,
		&rotation,
		&translation,
		bindLocalTransform)) {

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

/// <summary>
/// 指定ClipをSampleし、Animation ChannelのあるNodeのLocal Transformを上書きする。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="clipIndex">SampleするClipの番号</param>
/// <param name="timeSeconds">Clip上の秒</param>
/// <param name="loop">Loop再生として時刻を折り返す場合はtrue</param>
/// <param name="localNodeTransforms">上書きするLocal Transform一覧</param>
template<typename SkinningSource>
void SampleClipLocalTransforms(
	const SkinningSource& model,
	size_t clipIndex,
	double timeSeconds,
	bool loop,
	std::vector<DirectX::XMMATRIX>& localNodeTransforms) {

	const AnimationClip& clip = model.animationClips[std::min(clipIndex, model.animationClips.size() - 1)];
	double timeTicks = timeSeconds * clip.ticksPerSecond;
	if (loop && clip.durationTicks > 0.0) {

		timeTicks = std::fmod(timeTicks, clip.durationTicks);

	}
	else {

		timeTicks = std::min(timeTicks, clip.durationTicks);

	}

	for (const AnimationNodeChannel& channel : clip.channels) {

		if (channel.nodeIndex < 0 ||
			channel.nodeIndex >= static_cast<int>(localNodeTransforms.size())) {

			continue;

		}

		localNodeTransforms[channel.nodeIndex] = SampleAnimationLocalTransform(
			channel,
			timeTicks,
			localNodeTransforms[channel.nodeIndex]);

	}

}

/// <summary>
/// 現在Animation時刻とSway OverrideからSkeleton NodeのLocal Transform一覧を構築する。
/// Clipの切り替え直後は、補間元Clipの姿勢から現在のClipの姿勢へNodeごとに補間する。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
template<typename SkinningSource>
std::vector<DirectX::XMMATRIX> EvaluateAnimatedLocalTransforms(const SkinningSource& model) {

	std::vector<DirectX::XMMATRIX> localNodeTransforms;
	localNodeTransforms.reserve(model.skeletonNodes.size());
	for (const SkeletonNode& node : model.skeletonNodes) {

		localNodeTransforms.push_back(DirectX::XMLoadFloat4x4(&node.localTransform));

	}

	if (!model.animationClips.empty()) {

		const AnimationPlaybackState& playback = model.animationPlayback;
		std::vector<DirectX::XMMATRIX> fromTransforms;
		const bool blending = playback.blendDuration > 0.0f && playback.blendElapsed < playback.blendDuration;
		if (blending) {

			fromTransforms = localNodeTransforms;
			SampleClipLocalTransforms(model, playback.blendFromClipIndex, playback.blendFromTimeSeconds, playback.blendFromLoop, fromTransforms);

		}
		SampleClipLocalTransforms(model, playback.activeClipIndex, playback.timeSeconds, playback.loop, localNodeTransforms);

		// 補間元と現在のClipを、拡大・回転・移動に分けてNodeごとに補間する。重みはSmoothstepで出入りをなめらかにする。
		if (blending) {

			float weight = std::clamp(playback.blendElapsed / playback.blendDuration, 0.0f, 1.0f);
			weight = weight * weight * (3.0f - 2.0f * weight);
			for (size_t nodeIndex = 0; nodeIndex < localNodeTransforms.size(); ++nodeIndex) {

				DirectX::XMVECTOR fromScale{};
				DirectX::XMVECTOR fromRotation{};
				DirectX::XMVECTOR fromTranslation{};
				DirectX::XMVECTOR toScale{};
				DirectX::XMVECTOR toRotation{};
				DirectX::XMVECTOR toTranslation{};
				if (!DirectX::XMMatrixDecompose(&fromScale, &fromRotation, &fromTranslation, fromTransforms[nodeIndex]) ||
					!DirectX::XMMatrixDecompose(&toScale, &toRotation, &toTranslation, localNodeTransforms[nodeIndex])) {

					continue;

				}
				localNodeTransforms[nodeIndex] =
					DirectX::XMMatrixScalingFromVector(DirectX::XMVectorLerp(fromScale, toScale, weight)) *
					DirectX::XMMatrixRotationQuaternion(DirectX::XMQuaternionSlerp(fromRotation, toRotation, weight)) *
					DirectX::XMMatrixTranslationFromVector(DirectX::XMVectorLerp(fromTranslation, toTranslation, weight));

			}

		}

	}

	// Gameplay側から重ねた回転は、Animationを読んだ後のBone Local空間で先に掛ける。
	if (model.poseRotationEnabled.size() == model.skeletonNodes.size() &&
		model.poseRotationOffsets.size() == model.skeletonNodes.size()) {

		for (size_t nodeIndex = 0; nodeIndex < model.skeletonNodes.size(); ++nodeIndex) {

			if (model.poseRotationEnabled[nodeIndex]) {

				localNodeTransforms[nodeIndex] =
					DirectX::XMMatrixRotationQuaternion(DirectX::XMLoadFloat4(&model.poseRotationOffsets[nodeIndex])) *
					localNodeTransforms[nodeIndex];

			}

		}

	}

	if (model.swayLocalOverrideEnabled.size() == model.skeletonNodes.size() &&
		model.swayLocalOverrides.size() == model.skeletonNodes.size()) {

		for (size_t nodeIndex = 0; nodeIndex < model.skeletonNodes.size(); ++nodeIndex) {

			if (model.swayLocalOverrideEnabled[nodeIndex]) {

				localNodeTransforms[nodeIndex] =
					DirectX::XMLoadFloat4x4(&model.swayLocalOverrides[nodeIndex]);

			}

		}

	}

	return localNodeTransforms;

}

/// <summary>
/// Global Node Transformsを構築する。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="localNodeTransforms">Skeleton Nodeごとの現在Local Transform一覧</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
template<typename SkinningSource>
std::vector<DirectX::XMMATRIX> BuildGlobalNodeTransforms(
	const SkinningSource& model,
	const std::vector<DirectX::XMMATRIX>& localNodeTransforms) {

	std::vector<DirectX::XMMATRIX> globalNodeTransforms(model.skeletonNodes.size());
	for (size_t nodeIndex = 0; nodeIndex < model.skeletonNodes.size(); ++nodeIndex) {

		const SkeletonNode& node = model.skeletonNodes[nodeIndex];
		globalNodeTransforms[nodeIndex] = localNodeTransforms[nodeIndex];
		if (node.parentIndex >= 0) {

			globalNodeTransforms[nodeIndex] *= globalNodeTransforms[node.parentIndex];

		}

	}

	return globalNodeTransforms;

}

/// <summary>
/// Skeleton Node Indexを検索する。
/// </summary>
/// <param name="skeletonNodes">Skeleton階層を構成するNode一覧</param>
/// <param name="nodeName">対象を識別するnode名</param>
/// <returns>検索したSkeleton Node Indexを返す。</returns>
int FindSkeletonNodeIndex(
	const std::vector<SkeletonNode>& skeletonNodes,
	const std::string& nodeName) {

	for (size_t nodeIndex = 0; nodeIndex < skeletonNodes.size(); ++nodeIndex) {

		if (skeletonNodes[nodeIndex].name == nodeName) {

			return static_cast<int>(nodeIndex);

		}

	}

	return -1;

}

/// <summary>
/// Transform From Matrixを生成する。
/// </summary>
/// <param name="matrix">変換またはGPUへ転送する4x4 Matrix</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
Transform CreateTransformFromMatrix(DirectX::FXMMATRIX matrix) {

	DirectX::XMVECTOR scale{};
	DirectX::XMVECTOR rotation{};
	DirectX::XMVECTOR translation{};
	if (!DirectX::XMMatrixDecompose(&scale, &rotation, &translation, matrix)) {

		throw std::runtime_error("Failed to decompose bone transform matrix.");

	}

	Transform transform;
	DirectX::XMStoreFloat3(&transform.position, translation);
	DirectX::XMStoreFloat4(&transform.rotationQuaternion, DirectX::XMQuaternionNormalize(rotation));
	DirectX::XMStoreFloat3(&transform.scale, scale);
	transform.useQuaternion = true;
	return transform;

}

/// <summary>
/// Sway Local Transformを生成する。
/// </summary>
/// <param name="animatedLocalTransform">Animation Sampling後のBone Local Transform</param>
/// <param name="simulatedLocalTransform">Physics Sway結果を反映したBone Local Transform</param>
/// <param name="animationFollowFactor">このFrameでAnimationの回転へ戻す割合(0〜1)</param>
/// <param name="maxAngleFromAnimation">Animationの回転から離れてよい最大角度(ラジアン)</param>
/// <param name="smoothingFactor">前Frameの描画回転から今Frameの目標回転へ近づける割合(0〜1)。1なら平滑化しない</param>
/// <param name="displayRotation">前Frameの描画回転を読み、今Frameの描画回転を書き戻す入出力</param>
/// <param name="hasDisplayRotation">displayRotationが有効かの入出力</param>
/// <param name="outClamped">最大角度で制限した場合はtrueを書き込む出力先</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
DirectX::XMMATRIX CreateSwayLocalTransform(
	DirectX::FXMMATRIX animatedLocalTransform,
	DirectX::CXMMATRIX simulatedLocalTransform,
	float animationFollowFactor,
	float maxAngleFromAnimation,
	float smoothingFactor,
	DirectX::XMFLOAT4& displayRotation,
	bool& hasDisplayRotation,
	bool& outClamped) {

	DirectX::XMVECTOR animatedScale{};
	DirectX::XMVECTOR animatedRotation{};
	DirectX::XMVECTOR animatedTranslation{};
	if (!DirectX::XMMatrixDecompose(
		&animatedScale,
		&animatedRotation,
		&animatedTranslation,
		animatedLocalTransform)) {

		throw std::runtime_error("Failed to decompose animated sway bone transform.");

	}

	DirectX::XMVECTOR simulatedScale{};
	DirectX::XMVECTOR simulatedRotation{};
	DirectX::XMVECTOR simulatedTranslation{};
	if (!DirectX::XMMatrixDecompose(
		&simulatedScale,
		&simulatedRotation,
		&simulatedTranslation,
		simulatedLocalTransform)) {

		throw std::runtime_error("Failed to decompose simulated sway bone transform.");

	}

	// 物理結果を、Animationの回転へ向けて拘束してから描画へ使う。
	// Joint Driveは1つ前の物理Bodyとの相対Poseを保つだけで、頭や胴の急な動きで起きる共振や衝突のばたつきを
	// Animationの姿勢へ戻す力にはならない。そこで物理Bodyの運動はそのままにし、描画するBone回転だけを
	// 「Animationからの最大角度で制限」→「Animationへ一定割合で戻す」→「前Frameの描画回転へ平滑化」の順で拘束する。
	// Joint Drive(SLERP Drive)は休止Poseへ向かう設定のままにし、Animationの姿勢への引き戻しは物理へ力を足さない描画側の拘束だけで行う。
	DirectX::XMVECTOR resultRotation = DirectX::XMQuaternionNormalize(simulatedRotation);
	const DirectX::XMVECTOR animatedRotationNormalized = DirectX::XMQuaternionNormalize(animatedRotation);
	const float dot = DirectX::XMVectorGetX(DirectX::XMQuaternionDot(resultRotation, animatedRotationNormalized));
	const float angle = 2.0f * std::acos(std::clamp(std::fabs(dot), 0.0f, 1.0f));
	outClamped = false;
	if (maxAngleFromAnimation < DirectX::XM_PI && angle > maxAngleFromAnimation && angle > 1.0e-5f) {

		outClamped = true;
		resultRotation = DirectX::XMQuaternionSlerp(
			animatedRotationNormalized,
			resultRotation,
			maxAngleFromAnimation / angle);

	}
	if (animationFollowFactor > 0.0f) {

		resultRotation = DirectX::XMQuaternionSlerp(
			resultRotation,
			animatedRotationNormalized,
			std::clamp(animationFollowFactor, 0.0f, 1.0f));

	}

	// 前Frameの描画回転から目標回転へ時定数で近づけ、物理の1Frame単位のばたつきが描画へ出ないようにする。
	// 目標がAnimationから最大角度以内にあるため、補間結果も最大角度以内に収まる。
	if (smoothingFactor < 1.0f && hasDisplayRotation) {

		resultRotation = DirectX::XMQuaternionSlerp(
			DirectX::XMLoadFloat4(&displayRotation),
			DirectX::XMQuaternionNormalize(resultRotation),
			smoothingFactor);

	}
	DirectX::XMStoreFloat4(&displayRotation, DirectX::XMQuaternionNormalize(resultRotation));
	hasDisplayRotation = true;

	return
		DirectX::XMMatrixScalingFromVector(animatedScale) *
		DirectX::XMMatrixRotationQuaternion(DirectX::XMQuaternionNormalize(resultRotation)) *
		DirectX::XMMatrixTranslationFromVector(animatedTranslation);

}

/// <summary>
/// Skinning Constant Bufferを構築する。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="skinningConstantBuffer">Bone MatrixをGPU Skinningへ渡すConstant Buffer</param>
template<typename SkinningSource>
void BuildSkinningConstantBuffer(
	const SkinningSource& model,
	SkinningConstantBuffer& skinningConstantBuffer) {

	const std::vector<DirectX::XMMATRIX> localNodeTransforms =
		EvaluateAnimatedLocalTransforms(model);
	const std::vector<DirectX::XMMATRIX> globalNodeTransforms =
		BuildGlobalNodeTransforms(model, localNodeTransforms);

	const DirectX::XMMATRIX rootInverseTransform =
		DirectX::XMLoadFloat4x4(&model.rootInverseTransform);
	const DirectX::XMMATRIX normalizationTransform =
		DirectX::XMLoadFloat4x4(&model.normalizationTransform);
	for (UINT boneIndex = 0; boneIndex < model.bones.size(); ++boneIndex) {

		const BoneInfo& bone = model.bones[boneIndex];
		if (bone.nodeIndex < 0) {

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
		++boneIndex) {

		DirectX::XMStoreFloat4x4(
			&skinningConstantBuffer.boneMatrices[boneIndex],
			DirectX::XMMatrixIdentity());

	}

}

/// <summary>
/// Animation Playbackを更新する。
/// </summary>
/// <param name="source">変換または再生元となるSource Resource</param>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
template<typename AnimationSource>
void UpdateAnimationPlayback(AnimationSource& source, double deltaSeconds) {

	if (source.animationClips.empty()) {

		return;

	}

	source.animationPlayback.activeClipIndex = std::min(
		source.animationPlayback.activeClipIndex,
		source.animationClips.size() - 1);
	const AnimationClip& clip =
		source.animationClips[source.animationPlayback.activeClipIndex];
	if (clip.durationTicks <= 0.0 || clip.ticksPerSecond <= 0.0) {

		source.animationPlayback.timeSeconds = 0.0;
		return;

	}

	// 補間中は補間元Clipの時刻も進める。補間の経過は再生速度に関係なく実時間で進める。
	AnimationPlaybackState& playback = source.animationPlayback;
	if (playback.blendDuration > 0.0f && playback.blendElapsed < playback.blendDuration) {

		playback.blendElapsed += static_cast<float>(deltaSeconds);
		const AnimationClip& fromClip =
			source.animationClips[std::min(playback.blendFromClipIndex, source.animationClips.size() - 1)];
		if (fromClip.durationTicks > 0.0 && fromClip.ticksPerSecond > 0.0) {

			const double fromDuration = fromClip.durationTicks / fromClip.ticksPerSecond;
			playback.blendFromTimeSeconds += deltaSeconds * static_cast<double>(playback.blendFromSpeed);
			playback.blendFromTimeSeconds = playback.blendFromLoop
				? std::fmod(playback.blendFromTimeSeconds, fromDuration)
				: std::min(playback.blendFromTimeSeconds, fromDuration);

		}

	}

	source.animationPlayback.timeSeconds +=
		deltaSeconds * static_cast<double>(source.animationPlayback.speed);
	const double durationSeconds = clip.durationTicks / clip.ticksPerSecond;
	if (source.animationPlayback.loop) {

		source.animationPlayback.timeSeconds = std::fmod(
			source.animationPlayback.timeSeconds,
			durationSeconds);

	}
	else {

		source.animationPlayback.timeSeconds = std::min(
			source.animationPlayback.timeSeconds,
			durationSeconds);

	}

}

/// <summary>
/// Morph Target Category Indexを取得する。
/// </summary>
/// <param name="category">Morph Targetを排他的にまとめるCategory名</param>
/// <returns>MorphTargetCategoryIndexの現在値を返す。</returns>
size_t GetMorphTargetCategoryIndex(MorphTargetCategory category) {

	return static_cast<size_t>(category);

}

/// <summary>
/// Morph Target Categoryを取得する。
/// </summary>
/// <param name="targetName">AnimationまたはMorphの対象名</param>
/// <returns>取得したMorph Target Categoryを返す。</returns>
MorphTargetCategory GetMorphTargetCategory(const std::string& targetName) {

	if (targetName.find("_Eye") != std::string::npos) {

		return MorphTargetCategory::Eye;

	}
	if (targetName.find("_BR_") != std::string::npos) {

		return MorphTargetCategory::Brow;

	}
	if (targetName.find("_Tongue_") != std::string::npos) {

		return MorphTargetCategory::Tongue;

	}

	return MorphTargetCategory::Mouth;

}

/// <summary>
/// Morph Categoryをクリアする。
/// </summary>
/// <param name="categoryState">同一Morph Category内で適用中のTarget状態</param>
void ClearMorphCategory(MorphCategoryPlaybackState& categoryState) {

	categoryState.activeVariantIndex = InvalidMorphTargetIndex;
	categoryState.targetIndices.fill(InvalidMorphTargetIndex);
	categoryState.targetCount = 0;

}

/// <summary>
/// Morph Targetsをクリアする。
/// </summary>
/// <param name="source">変換または再生元となるSource Resource</param>
template<typename MorphSource>
void ClearMorphTargets(MorphSource& source) {

	for (MorphCategoryPlaybackState& categoryState : source.morphPlayback.categories) {

		ClearMorphCategory(categoryState);

	}
	source.morphPlayback.selectedCategory = MorphTargetCategory::Mouth;
	source.morphPlayback.independent = false;
	source.morphPlayback.independentCount = 0;
	source.morphPlayback.mouthOpenedForTongue = false;

}

/// <summary>
/// Morph Target Requestを適用する。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="targetName">AnimationまたはMorphの対象名</param>
/// <param name="weight">Morph Targetへ適用するWeight</param>
void ApplyMorphTargetRequest(
	ModelInstance& model,
	std::string_view targetName,
	float weight) {

	// Target名をModel固有Indexへ解決し、存在しない要求は再構築後も黙って捨てない。
	const auto iterator = std::find(
		model.morphTargetNames.begin(),
		model.morphTargetNames.end(),
		targetName);
	if (iterator == model.morphTargetNames.end()) {

		throw std::runtime_error("Morph target was not found: " + std::string(targetName));

	}

	// 同じCategoryでは最後に設定したTargetを有効にする既存契約を維持する。
	model.morphPlayback.independent = false;
	const size_t targetIndex = static_cast<size_t>(
		std::distance(model.morphTargetNames.begin(), iterator));
	const MorphTargetCategory category = GetMorphTargetCategory(*iterator);
	MorphCategoryPlaybackState& state = model.morphPlayback.categories[
		GetMorphTargetCategoryIndex(category)];
	state.targetIndices = { targetIndex, InvalidMorphTargetIndex };
	state.targetCount = 1;
	state.weight = weight;
	state.activeVariantIndex = 0;

}

/// <summary>
/// GPUの既存8 Slotへ名前と独立したWeightを解決する。
/// </summary>
/// <param name="model">対象Instance</param>
/// <param name="requests">名前とWeightの一覧</param>
void ApplyIndependentMorphs(ModelInstance& model, const std::vector<std::pair<std::string, float>>& requests) {

	MorphPlaybackState next = model.morphPlayback;
	next.independent = true;
	next.independentCount = 0;
	for (const auto& request : requests) {

		const auto found = std::find(model.morphTargetNames.begin(), model.morphTargetNames.end(), request.first);
		if (found == model.morphTargetNames.end()) {

			std::string available;
			for (const auto& name : model.morphTargetNames) {

				available += name + ", ";

			}
			throw std::invalid_argument("Morph not found: " + request.first + ". Available: " + available);

		}
		next.independentIndices[next.independentCount] = std::distance(model.morphTargetNames.begin(), found);
		next.independentWeights[next.independentCount] = request.second;
		++next.independentCount;

	}
	model.morphPlayback = next;

}

/// <summary>
/// ParticleDrawBatchで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleDrawBatch {

	// texture Indexを保持する。
	UINT textureIndex = InvalidTextureIndex;
	// start Vertexを保持する。
	UINT startVertex = 0;
	// vertex Countを保持する。
	UINT vertexCount = 0;
	// アルファ合成の粒かを保持する。
	bool alpha = false;

};

/// <summary>
/// ModelSubMeshDrawItemで受け渡すDataをまとめる構造体。
/// </summary>
struct ModelSubMeshDrawItem {

	// model Indexを保持する。
	UINT modelIndex = 0;
	// sub Mesh Indexを保持する。
	UINT subMeshIndex = 0;
	// distance Squaredを保持する。
	float distanceSquared = 0.0f;

};

/// <summary>
/// InstancedSubMeshDrawItemで受け渡すDataをまとめる構造体。
/// </summary>
struct InstancedSubMeshDrawItem {

	// group Indexを保持する。
	UINT groupIndex = 0;
	// sub Mesh Indexを保持する。
	UINT subMeshIndex = 0;

};

/// <summary>
/// HRESULTの失敗を検出し、DirectX処理の例外へ変換する。
/// </summary>
/// <param name="result">API呼出しの成功・失敗結果</param>
/// <param name="message">失敗時に例外へ含める処理名</param>
void CheckHResult(HRESULT result, const char* message) {

	if (FAILED(result)) {

		std::stringstream stream;
		stream << message << ": HRESULT = 0x"
			<< std::hex << std::uppercase << static_cast<unsigned long>(result);

		throw std::runtime_error(stream.str());

	}

}

#define ThrowIfFailed(result, message) CheckHResult((result), (message))

/// <summary>
/// D3D12Rendererの描画状態と対応するNative Resourceを管理する。
/// </summary>
class D3D12Renderer {

public:
	/// <summary>
	/// Build設定とSubsystem参照をRenderer内部状態へ適用する。
	/// </summary>
	/// <param name="settings">Configureへ適用する設定Data</param>
	void Configure(const CoreBuildSettings& settings) {

		m_vsyncEnabled = settings.vsyncEnabled;
		m_clientWidth = settings.windowWidth;
		m_clientHeight = settings.windowHeight;
		m_frameBufferCount = settings.backBufferCount;
		m_shadowMapSize = settings.shadowMapSize;
		SetRenderSettings(settings.renderSettings);

	}

	/// <summary>
	/// Dependenciesを接続する。
	/// </summary>
	/// <param name="preparedAssets">Workerで準備済みCPU Asset Cache</param>
	/// <param name="physicsSystem">Bone Sway連携に参照するPhysicsSystem</param>
	/// <param name="particleEffects">描画対象Particle一覧</param>
	void BindDependencies(
		PreparedAssetCache& preparedAssets,
		PhysicsSystem& physicsSystem,
		const ParticleEffectManager& particleEffects) {

		m_preparedAssets = &preparedAssets;
		m_physicsSystem = &physicsSystem;
		m_particleEffectManager = &particleEffects;

	}

	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	/// <param name="window">描画対象WindowとMessageを処理する管理元</param>
	/// <param name="audioInitializationTimeMilliseconds">Audio Subsystem初期化に要した時間（ms）</param>
	void Initialize(WindowSystem& window, float audioInitializationTimeMilliseconds) {

		using Clock = std::chrono::steady_clock;
		m_windowSystem = &window;
		const HWND hwnd = window.Handle();

		m_startupTimings.clear();
		m_modelImportTimeMilliseconds = 0.0f;
		m_textureDecodeTimeMilliseconds = 0.0f;
		m_textureResourceTimeMilliseconds = 0.0f;
		const auto startupStartTime = Clock::now();
		const auto measureInitializationStep =
			[this](const char* name, auto&& initializeStep) {

			const auto stepStartTime = Clock::now();
			initializeStep();
			const float elapsedMilliseconds =
				std::chrono::duration<float, std::milli>(
					Clock::now() - stepStartTime).count();
			m_startupTimings.push_back({ name, elapsedMilliseconds });
			return elapsedMilliseconds;

		};

		measureInitializationStep("DirectX12 setup", [this, hwnd]() {

			EnableDebugLayer();
			CreateFactory();
			CheckTearingSupport();
			CreateDevice();
			CreateCommandQueue();
			CreateSwapChain(hwnd);
			CreateRenderTargetViews();
			CreateTextureDescriptorHeap();
			CreateDepthBuffer();
			CreateCommandObjects();
			CreateFence();

		});

		measureInitializationStep("Render resources", [this]() {

			CreateSceneColorTexture();
			CreateFogColorTexture();
			CreateBloomTextures();
			CreatePostProcessTextures();
			CreateShadowMap();
			CreateMeshPipeline();
			m_materialConstants.Initialize(m_device.Get(), MaximumFrameBufferCount);
			CreatePostProcessPipelines();

		});

		BeginResourceUploadBatch();
		const float modelAndTextureTimeMilliseconds =
			measureInitializationStep("Models and textures", [this]() {

			CreateMeshBuffers(m_runtimeModelDefinitions);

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

		measureInitializationStep("Model physics and draw lists", [this]() {

			InitializeModelPhysics();
			CreateDrawItemLists();

		});

		measureInitializationStep("Frame resources", [this]() {

			CreateInstanceBuffers();
			CreateConstantBuffer();
			CreateParticleBuffers();
			// EffekseerはHDR Scene ColorとScene Depthへ描くため、同じ形式でPipelineを作る。
			m_effekseer.Initialize(
				m_device.Get(),
				m_commandQueue.Get(),
				m_frameBufferCount,
				SceneColorFormat,
				DepthBufferFormat);
			m_spriteRenderer.Initialize(
				m_device.Get(),
				ColorBufferFormat,
				m_frameBufferCount,
				MaximumSpriteCount);

		});

		measureInitializationStep("GPU upload wait", [this]() {

			EndResourceUploadBatch();

		});

		measureInitializationStep("Scene light", [this]() {

			m_sceneLightManager.Initialize();

		});

		m_startupTimings.push_back({
			"Audio device and context",
			audioInitializationTimeMilliseconds });

		if (m_debugUiEnabled) {

			measureInitializationStep("Debug UI", [this, hwnd]() {

				m_debugUi.Initialize(
					hwnd,
					m_device.Get(),
					m_commandQueue.Get(),
					m_frameBufferCount,
					ColorBufferFormat);

			});

		}

		m_startupTimeMilliseconds =
			std::chrono::duration<float, std::milli>(
				Clock::now() - startupStartTime).count();

	}

	/// <summary>
	/// 全non-instanced ModelのAnimation再生時刻をdeltaSeconds分進める。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void AdvanceAnimations(double deltaSeconds) {

		UpdateAnimations(deltaSeconds);
		m_swayFrameDeltaSeconds = static_cast<float>(std::clamp(deltaSeconds, 1.0 / 1000.0, 0.1));
		ApplySwayRootInertia(deltaSeconds);

	}

	/// <summary>
	/// Physics Frameを事前準備する。
	/// </summary>
	void PreparePhysicsFrame() {

		ResetDiscontinuousSwayPoses();
		UpdateSwayKinematicTargets();

	}

	/// <summary>
	/// Physics Frameを適用する。
	/// </summary>
	void ApplyPhysicsFrame() {

		if (m_swayEnabled) {

			UpdateSwayChains();

		}

	}

	/// <summary>
	/// Debug Uiを更新する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	/// <param name="fps">計測したFrames Per Second</param>
	/// <param name="toggleVisibility">Debug UI表示切替要求</param>
	/// <param name="audioDebugData">audioDebugへ適用するData</param>
	/// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
	int UpdateDebugUi(
		double deltaSeconds,
		double fps,
		bool toggleVisibility,
		const RenderingAudioDebugData& audioDebugData) {

		if (!m_debugUiEnabled) {

			return audioDebugData.selectedOutputDeviceIndex;

		}

		m_debugUi.BeginFrame();
		if (toggleVisibility) {

			m_debugUi.ToggleVisibility();

		}
		DebugUiFrameData frameData{};
		frameData.fps = static_cast<float>(fps);
		frameData.frameTimeMilliseconds = static_cast<float>(deltaSeconds * 1000.0);
		frameData.startupTimeMilliseconds = m_startupTimeMilliseconds;
		frameData.startupTimings = &m_startupTimings;
		frameData.audioOutputDeviceNames = audioDebugData.outputDeviceNames;
		frameData.defaultAudioOutputDeviceName = audioDebugData.defaultOutputDeviceName;
		frameData.currentAudioOutputDeviceName = audioDebugData.currentOutputDeviceName;

		DebugUiControls controls{};
		controls.vsyncEnabled = m_vsyncEnabled;
		controls.gpuInstancingEnabled = m_gpuInstancingEnabled;
		controls.bloomEnabled = m_bloomEnabled;
		controls.particleTrailEnabled = m_particleTrailEnabled;
		controls.physicsDebugDrawEnabled = m_physicsDebugDrawEnabled;
		controls.swayEnabled = m_swayEnabled;
		controls.selectedAudioOutputDeviceIndex = audioDebugData.selectedOutputDeviceIndex;
		m_debugUi.Build(frameData, controls);

		m_vsyncEnabled = controls.vsyncEnabled;
		m_gpuInstancingEnabled = controls.gpuInstancingEnabled;
		m_bloomEnabled = controls.bloomEnabled;
		m_particleTrailEnabled = controls.particleTrailEnabled;
		m_physicsDebugDrawEnabled = controls.physicsDebugDrawEnabled;
		m_swayEnabled = controls.swayEnabled;
		return controls.selectedAudioOutputDeviceIndex;

	}

	/// <summary>
	/// Debug UIが表示中か返す。
	/// </summary>
	/// <returns>表示中ならtrue</returns>
	bool IsDebugUiVisible() const{

		return m_debugUiEnabled && m_debugUi.IsVisible();

	}

	/// <summary>
	/// 現在の描画状態をCommandへ反映する。
	/// </summary>
	void Render() {

		BeginExternalFrame();
		EndExternalFrame();

	}

	/// <summary>
	/// External Frameを開始する。
	/// </summary>
	void BeginExternalFrame() {

		RebuildModelResourcesIfNeeded();

		if (m_externalFrameContext != nullptr) {

			throw std::runtime_error("A render frame is already active.");

		}

		FrameContext& frameContext = BeginFrame();
		m_externalFrameContext = &frameContext;
		BeginCommandRecording(frameContext);
		SetCommonGraphicsState();

	}

	/// <summary>
	/// External Frameを終了する。
	/// </summary>
	void EndExternalFrame() {

		if (m_externalFrameContext == nullptr) {

			throw std::runtime_error("No render frame is active.");

		}

		m_materialConstants.BeginFrame(m_frameIndex);
		DrawShadowMapPass();
		DrawSceneColorPass();
		if (m_bloomEnabled) {

			DrawBloomPass();

		}
		DrawBackBufferPass();

		FrameContext* frameContext = m_externalFrameContext;
		m_externalFrameContext = nullptr;
		EndFrame(*frameContext);

	}

			/// <summary>
			/// Fullscreenを設定する。
			/// </summary>
			/// <param name="fullscreenEnabled">Exclusive Fullscreenを要求する場合はtrue</param>
			/// <returns>条件を満たす場合はtrueを返す。</returns>
			bool SetFullscreen(bool fullscreenEnabled) {

			if (m_swapChain == nullptr) {

			throw std::runtime_error("Swap chain is not initialized.");

		}

			const HRESULT result = m_swapChain->SetFullscreenState(
				fullscreenEnabled,
				nullptr);
			if (fullscreenEnabled &&
				(result == DXGI_ERROR_NOT_CURRENTLY_AVAILABLE ||
				result == DXGI_ERROR_UNSUPPORTED)) {

				return false;

			}

			CheckHResult(result, "SetFullscreenState");
				return true;

			}

			/// <summary>
			/// Exclusive Fullscreenかどうかを確認する。
			/// </summary>
			/// <returns>条件を満たす場合はtrueを返す。</returns>
			bool IsExclusiveFullscreen() const{

				if (m_swapChain == nullptr) {

					return false;

				}
				BOOL fullscreen = FALSE;
				CheckHResult(
					m_swapChain->GetFullscreenState(&fullscreen, nullptr),
					"GetFullscreenState");
				return fullscreen != FALSE;

			}

		/// <summary>
		/// Cameraを設定する。
		/// </summary>
		/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
		void SetCamera(const CoreCameraData& camera) {

		const DirectX::XMFLOAT3 position = {
			camera.position[0], camera.position[1], camera.position[2]
		};
		const DirectX::XMFLOAT3 forward = {
			camera.forward[0], camera.forward[1], camera.forward[2]
		};
		const DirectX::XMFLOAT3 up = {
			camera.up[0], camera.up[1], camera.up[2]
		};
			if (!std::isfinite(camera.fovYDegrees) || camera.fovYDegrees <= 0.0f ||
				camera.fovYDegrees >= 180.0f || !std::isfinite(camera.nearZ) ||
				!std::isfinite(camera.farZ) || camera.nearZ <= 0.0f ||
				camera.farZ <= camera.nearZ) {

				throw std::invalid_argument("Camera projection values are invalid.");

			}
			m_camera.eye = position;
			m_camera.target = {
				position.x + forward.x,
				position.y + forward.y,
				position.z + forward.z
			};
			m_camera.up = up;
			m_camera.fovY = camera.fovYDegrees;
			m_camera.nearZ = camera.nearZ;
			m_camera.farZ = camera.farZ;

		}

		/// <summary>
		/// Render Settingsを設定する。
		/// </summary>
		/// <param name="settings">SetRenderSettingsへ適用する設定Data</param>
		void SetRenderSettings(const CoreRenderSettingsData& settings) {

		const std::array<float, 16> finiteValues = {
			settings.clearColor[0],
			settings.clearColor[1],
			settings.clearColor[2],
			settings.clearColor[3],
			settings.bloomThreshold,
			settings.bloomKnee,
			settings.bloomStrength,
			settings.bloomBlurScale,
			settings.directionalShadowDistance,
			settings.directionalShadowSize,
			settings.directionalShadowNearZ,
			settings.directionalShadowFarZ,
			settings.directionalShadowViewDistance,
			settings.directionalShadowNearSplit,
			settings.directionalShadowMiddleSplit,
			settings.directionalShadowBlendFraction
		};
		if (std::any_of(finiteValues.begin(), finiteValues.end(), [](float value) {

			return !std::isfinite(value);

		}) ||
			settings.bloomThreshold < 0.0f ||
			settings.bloomKnee < 0.0f ||
			settings.bloomStrength < 0.0f ||
			settings.bloomBlurScale <= 0.0f ||
			settings.directionalShadowDistance <= 0.0f ||
			settings.directionalShadowViewDistance <= 0.0f ||
			settings.directionalShadowSize <= 0.0f ||
			settings.directionalShadowNearZ <= 0.0f ||
			settings.directionalShadowFarZ <= settings.directionalShadowNearZ ||
			settings.directionalShadowNearSplit <= 0 ||
			settings.directionalShadowMiddleSplit <= settings.directionalShadowNearSplit ||
			settings.directionalShadowMiddleSplit >= settings.directionalShadowViewDistance ||
			settings.directionalShadowBlendFraction < 0 || settings.directionalShadowBlendFraction > 0.5f) {

			throw std::invalid_argument("Render settings are invalid.");

		}


		m_clearColor = {
			settings.clearColor[0],
			settings.clearColor[1],
			settings.clearColor[2],
			settings.clearColor[3]
		};
		m_normalTextureEnabled = settings.normalMappingEnabled != 0;
		m_gpuInstancingEnabled = settings.gpuInstancingEnabled != 0;
		m_bloomEnabled = settings.bloomEnabled != 0;
		m_particleTrailEnabled = settings.particleTrailEnabled != 0;
		m_debugUiEnabled = settings.debugUiEnabled != 0;
		m_physicsDebugDrawEnabled = settings.physicsDebugDrawEnabled != 0;
		m_swayEnabled = settings.swayEnabled != 0;
		m_bloomThreshold = settings.bloomThreshold;
		m_bloomKnee = settings.bloomKnee;
		m_bloomStrength = settings.bloomStrength;
		m_bloomBlurScale = settings.bloomBlurScale;
		m_shadowCameraDistance = settings.directionalShadowDistance;
		m_shadowCameraSize = settings.directionalShadowSize;
		m_shadowCameraNearZ = settings.directionalShadowNearZ;
		m_shadowCameraFarZ = settings.directionalShadowFarZ;
		m_shadowViewDistance = settings.directionalShadowViewDistance;
		m_shadowNearSplit = settings.directionalShadowNearSplit;
		m_shadowMiddleSplit = settings.directionalShadowMiddleSplit;
		m_shadowBlendFraction = settings.directionalShadowBlendFraction;

		}

	/// <summary>
	/// 環境ShaderとSkybox Textureを準備し設定を適用する。
	/// </summary>
	/// <param name="environment">SkyboxとFogの設定</param>
	void SetEnvironment(const CoreEnvironmentData& environment) {

		EnvironmentRenderer::Validate(environment);
		const std::string path = environment.skyboxTexturePathUtf8 != nullptr ? environment.skyboxTexturePathUtf8 : "";
		const UINT index = path.empty() ? InvalidTextureIndex : CreateTextureFromFile(CoreUtilities::PathFromUtf8(path));
		if (index != InvalidTextureIndex) {

			const auto description = m_textures[index].resource->GetDesc();
			if (description.Width % 4 != 0 || description.Height % 3 != 0 || description.Width / 4 != description.Height / 3) {

				throw std::invalid_argument("Skybox requires a 4x3 cross cubemap with square faces.");

			}

		}
		m_environment.Configure(environment, m_pipelineStateManager);
		m_directionalShadowStrength = environment.directionalShadowStrength;
		m_skyboxTextureIndex = index;
		m_skyboxTextureCacheKey = path.empty() ? std::wstring{} : NormalizeTextureCacheKey(CoreUtilities::PathFromUtf8(path));

	}

	/// <summary>
	/// Materialと全投影箱の検証が成功した場合だけ一覧を更新する。
	/// </summary>
	/// <param name="decals">新しいデカールの一覧</param>
	void SetDecals(const std::vector<DecalDrawData>& decals) {

		if (!decals.empty()) {

			m_decals.Prepare(m_pipelineStateManager);

		}
		for (const auto& decal : decals) {

			const auto& resource = FindRuntimeMaterial(decal.materialId);
			if (!resource.customShader && resource.builtinShader != "Decal") {

				throw std::invalid_argument("Projected decals require Decal or a custom decal PixelShader.");

			}
			m_decals.Pipeline(resource.material.blendMode);
			if (resource.customShader) {

				ResolveFullscreenPipelineState(resource, true, decal.renderLayer == CoreRenderLayer_Scene);

			}

		}
		m_decals.Set(decals);

	}


		/// <summary>
		/// Modelを生成する。
		/// </summary>
		/// <param name="createData">createへ適用するData</param>
		/// <param name="transform">対象Objectへ適用するTransform</param>
		/// <returns>生成したModelを返す。</returns>
		std::uint64_t CreateModel(
		const CoreModelCreateData& createData,
		const Transform& transform) {

		ModelLoadSettings settings = ModelLoader::LoadModelConfig(
			CoreUtilities::Utf8ToWideString(createData.configAssetPathUtf8));
		const std::uint64_t modelId = m_nextRuntimeResourceId++;
			const std::string requestedName = createData.instanceNameUtf8 == nullptr
				? "Model"
				: createData.instanceNameUtf8;
			settings.runtimeId = modelId;
			settings.name = requestedName + "#" + std::to_string(modelId);
			settings.transform = transform;
			settings.useInstancing = createData.useInstancing != 0;
			if (!std::isfinite(createData.sourceUnitScale) || createData.sourceUnitScale < 0) {

				throw std::invalid_argument("Model sourceUnitScale must be finite and non-negative.");

			}
			if (createData.sourceUnitScale > 0) {

				settings.sourceUnitScale = createData.sourceUnitScale;

			}
			ModelLoader::ApplyRuntimeImportOptions(
				settings,
				createData.useSkinning != 0,
				createData.useMorphTargets != 0);
			settings.useSway = createData.useSway != 0;
		if (createData.initialAnimationUtf8 != nullptr) {

			settings.initialAnimationName = createData.initialAnimationUtf8;

		}
		m_runtimeModelDefinitions.push_back({ modelId, std::move(settings) });
		m_modelResourcesDirty = true;
		return modelId;

	}

	/// <summary>
	/// Modelを破棄する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	void DestroyModel(std::uint64_t modelId) {

		const auto iterator = std::find_if(
			m_runtimeModelDefinitions.begin(),
			m_runtimeModelDefinitions.end(),
			[modelId](const RuntimeModelDefinition& definition) {

				return definition.id == modelId;

			});
		if (iterator == m_runtimeModelDefinitions.end()) {

			throw std::runtime_error("Model resource was not found.");

		}
		m_runtimeModelDefinitions.erase(iterator);
				m_modelResourcesDirty = true;

		}

		/// <summary>
		/// Model Materialを初期状態へ戻す。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <param name="materialSlot">0始まりのModel Material Slot</param>
		void ResetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot) {

			RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
			if (definition.materialOverrides.size() <= materialSlot) {

				return;

			}
			definition.materialOverrides[materialSlot] = 0;
			m_modelResourcesDirty = true;

		}

		/// <summary>
		/// Model Enabledを設定する。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <param name="enabled">有効にする場合はtrue</param>
		void SetModelEnabled(std::uint64_t modelId, bool enabled) {

			RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
			if (definition.enabled == enabled) {

				return;

			}
			definition.enabled = enabled;
			// 非Instanced ModelはDraw側でenabledを読むので、Poolの出入りで
			// GPU Bufferや全Sway Bodyを再生成しない。Instancingは一覧を再構築する。
			if (definition.settings.useInstancing) {

				m_modelResourcesDirty = true;

			}
			else {

				for (ModelInstance& model : m_modelInstances) {

					if (model.runtimeId == modelId) {

						model.enabled = enabled;

					}

				}

			}

		}

	/// <summary>
	/// Model Transformを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	void SetModelTransform(std::uint64_t modelId, const Transform& transform) {

		const auto finiteFloat3 = [](const DirectX::XMFLOAT3& value) {

			return std::isfinite(value.x) &&
				std::isfinite(value.y) &&
				std::isfinite(value.z);

		};
		if (!finiteFloat3(transform.position) ||
			!finiteFloat3(transform.rotation) ||
			!finiteFloat3(transform.scale)) {

			throw std::invalid_argument("Model Transform must contain finite values.");

		}

		const auto definitionIterator = std::find_if(
			m_runtimeModelDefinitions.begin(),
			m_runtimeModelDefinitions.end(),
			[modelId](const RuntimeModelDefinition& definition) {

				return definition.id == modelId;

			});
		if (definitionIterator == m_runtimeModelDefinitions.end()) {

			throw std::runtime_error("Model resource was not found.");

		}
		definitionIterator->settings.transform = transform;
		if (!definitionIterator->enabled && definitionIterator->settings.useInstancing) {

			return;

		}
		for (ModelInstance& model : m_modelInstances) {

			if (model.runtimeId == modelId) {

				RebaseSwayRootTransform(model, transform);
				model.transform = transform;
				return;

			}

		}
		for (InstancedModelGroup& group : m_instancedModelGroups) {

			const auto idIterator = std::find(
				group.instanceIds.begin(),
				group.instanceIds.end(),
				modelId);
			if (idIterator == group.instanceIds.end()) {

				continue;

			}
			const size_t instanceIndex = static_cast<size_t>(std::distance(
				group.instanceIds.begin(),
				idIterator));
			DirectX::XMStoreFloat4x4(
				&group.instances[instanceIndex].world,
				CreateWorldMatrix(transform));
			return;

		}
		if (!m_modelResourcesDirty) {

			throw std::runtime_error(
				"Model instance was not found for runtime ID: " + std::to_string(modelId));

		}

	}


		/// <summary>
		/// Model Materialを設定する。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <param name="materialSlot">0始まりのModel Material Slot</param>
		/// <param name="materialId">対象MaterialのRuntime ID</param>
		void SetModelMaterial(
			std::uint64_t modelId,
			std::uint32_t materialSlot,
			std::uint64_t materialId) {

			const RuntimeMaterialResource& runtimeMaterial = FindRuntimeMaterial(materialId);
			if (!runtimeMaterial.customShader &&
				CoreUtilities::ToLowerAscii(runtimeMaterial.builtinShader) != "phong") {

				throw std::invalid_argument(
					"Model Material must use the Phong builtin Shader or a custom Model PixelShader.");

			}
			RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
		if (definition.materialOverrides.size() <= materialSlot) {

			definition.materialOverrides.resize(static_cast<size_t>(materialSlot) + 1, 0);

		}
			definition.materialOverrides[materialSlot] = materialId;
			// Material Slot変更はInstancing GroupとDraw Listの分類にも影響するため、
			// 次のFrame開始時にModel Resourceを安全に組み直す。
			m_modelResourcesDirty = true;

	}

		/// <summary>
		/// Model Animationを設定する。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <param name="clipName">再生するAnimation Clip名</param>
		/// <param name="restart">先頭から再開する場合はtrue</param>
		void SetModelAnimation(
			std::uint64_t modelId,
			std::string_view clipName,
			bool restart) {

			if (clipName.empty()) {

				throw std::invalid_argument("Animation clip name must not be empty.");

			}
			RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
			if (definition.settings.useInstancing) {

				throw std::invalid_argument(
					"Runtime animation control requires a non-instanced model.");

			}
				// 最初のGPU再構築前でも要求を失わないよう、Clip名とRestart時の
				// 再生位置をRuntime Definitionへ保存してから既存Instanceへ反映する。
				definition.settings.initialAnimationName = std::string(clipName);
				if (restart) {

					definition.animationPlayback.timeSeconds = 0.0;

				}
			for (ModelInstance& model : m_modelInstances) {

				if (model.runtimeId != modelId) {

					continue;

				}
				const auto iterator = std::find_if(
					model.animationClips.begin(),
					model.animationClips.end(),
					[clipName](const AnimationClip& clip) {

						return MatchesAnimationClipName(clip.name, std::string(clipName));

					});
				if (iterator == model.animationClips.end()) {

					throw std::runtime_error("Animation clip was not found: " + std::string(clipName));

				}
				const size_t nextClipIndex = static_cast<size_t>(
					std::distance(model.animationClips.begin(), iterator));
				const bool poseDiscontinuous = restart ||
					model.animationPlayback.activeClipIndex != nextClipIndex;
				// Swayの再同期は、Model JSONのswayResetAnimationsで指定したAnimationへ入る時と、
				// そのAnimationから別のClipへ戻る時だけ行う。
				// Idle / Walk同士の切り替えでは髪や尻尾の揺れを保ったまま自然につなげる。
				const auto isSwayResetClip = [&model](const AnimationClip& clip) {

					return std::any_of(
						model.swayResetAnimations.begin(),
						model.swayResetAnimations.end(),
						[&clip](const std::string& resetAnimationName) {

							return MatchesAnimationClipName(clip.name, resetAnimationName);

						});

				};
				const size_t previousClipIndex = model.animationPlayback.activeClipIndex;
				const bool leavingSwayResetClip =
					previousClipIndex != nextClipIndex &&
					previousClipIndex < model.animationClips.size() &&
					isSwayResetClip(model.animationClips[previousClipIndex]);
				const bool swayResetAnimation = isSwayResetClip(*iterator) || leavingSwayResetClip;

				// Crossfadeが有効なら、切り替える直前の再生状態を補間元として残す。
				const bool crossfade = poseDiscontinuous && model.animationPlayback.crossfadeSeconds > 0.0f;
				if (crossfade) {

					model.animationPlayback.blendFromClipIndex = model.animationPlayback.activeClipIndex;
					model.animationPlayback.blendFromTimeSeconds = model.animationPlayback.timeSeconds;
					model.animationPlayback.blendFromSpeed = model.animationPlayback.speed;
					model.animationPlayback.blendFromLoop = model.animationPlayback.loop;
					model.animationPlayback.blendDuration = model.animationPlayback.crossfadeSeconds;
					model.animationPlayback.blendElapsed = 0.0f;

				}
				model.animationPlayback.activeClipIndex = nextClipIndex;
					if (restart) {

						model.animationPlayback.timeSeconds = 0.0;

					}
					// 姿勢が補間でつながる場合は揺れ物を再同期せず、そのまま揺れを続ける。
					if (poseDiscontinuous && swayResetAnimation && !crossfade &&
						(!model.swayChains.empty() || !model.swayColliders.empty())) {

						model.swayPoseResetPending = true;

					}
					definition.animationPlayback = model.animationPlayback;
					return;

			}
			if (!m_modelResourcesDirty) {

				throw std::runtime_error(
					"Model instance was not found for runtime ID: " + std::to_string(modelId));

			}

		}

		/// <summary>
		/// Model Animation Playbackを設定する。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <param name="loop">Loop再生する場合はtrue</param>
		/// <param name="speed">再生または移動に使用するSpeed</param>
		void SetModelAnimationPlayback(
			std::uint64_t modelId,
			bool loop,
			float speed) {

				// Playback設定はRuntime Definitionにも保存し、無関係なModel追加や
				// Material変更でModel Resourceを組み直しても同じ状態を復元する。
			if (!std::isfinite(speed) || speed < 0.0f) {

				throw std::invalid_argument("Animation playback speed must be finite and non-negative.");

			}
			RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
				if (definition.settings.useInstancing) {

				throw std::invalid_argument(
					"Runtime animation control requires a non-instanced model.");

				}
				definition.animationPlayback.loop = loop;
				definition.animationPlayback.speed = speed;
				for (ModelInstance& model : m_modelInstances) {

				if (model.runtimeId == modelId) {

					model.animationPlayback.loop = loop;
					model.animationPlayback.speed = speed;
					return;

				}

			}
			if (!m_modelResourcesDirty) {

				throw std::runtime_error(
					"Model instance was not found for runtime ID: " + std::to_string(modelId));

			}

		}

		/// <summary>
		/// 現在Clipの指定秒へ移り、切替中の補間と揺れ物を再同期する。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <param name="seconds">0以上の有限秒。準備済みClipの終端を超える値は終端へ収める</param>
		void SetModelAnimationTime(std::uint64_t modelId, float seconds) {

			if (!std::isfinite(seconds) || seconds < 0.0f) {

				throw std::invalid_argument("Animation time must be finite and non-negative.");

			}
			RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
			if (definition.settings.useInstancing) {

				throw std::invalid_argument("Runtime animation control requires a non-instanced model.");

			}
			for (ModelInstance& model : m_modelInstances) {

				if (model.runtimeId != modelId) {

					continue;

				}
				if (model.animationPlayback.activeClipIndex >= model.animationClips.size()) {

					throw std::invalid_argument("Animation time requires an active animation clip.");

				}
				const AnimationClip& clip = model.animationClips[model.animationPlayback.activeClipIndex];
				const double duration = clip.ticksPerSecond > 0.0 ? std::max(0.0, clip.durationTicks / clip.ticksPerSecond) : 0.0;
				// 古いPoseを混ぜず指定時刻を評価し、次の通常のClip切替用の設定は残す。
				model.animationPlayback.timeSeconds = std::clamp(static_cast<double>(seconds), 0.0, duration);
				model.animationPlayback.blendDuration = 0.0f;
				model.animationPlayback.blendElapsed = 0.0f;
				model.swayPoseResetPending = !model.swayChains.empty() || !model.swayColliders.empty();
				definition.animationPlayback = model.animationPlayback;
				return;

			}
			throw std::runtime_error("Animation time requires a prepared model instance.");

		}

		/// <summary>
		/// 現在のAnimation時刻でのSkeleton NodeのModel空間位置を取得する。
		/// Skinningと同じ順でNodeのGlobal Transformを組み立て、Root逆行列と正規化を掛けた原点を返す。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <param name="nodeName">Skeleton Node名</param>
		/// <param name="outPosition">見つかった場合のModel空間位置</param>
		/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
		bool TryGetModelNodePosition(
			std::uint64_t modelId,
			std::string_view nodeName,
			DirectX::XMFLOAT3& outPosition) {

			FindRuntimeModelDefinition(modelId);
			for (const ModelInstance& model : m_modelInstances) {

				if (model.runtimeId != modelId) {

					continue;

				}
				const int nodeIndex = FindSkeletonNodeIndex(model.skeletonNodes, std::string(nodeName));
				if (nodeIndex < 0) {

					return false;

				}

				// Skinning Matrixと同じ空間へ揃えるため、Root逆行列と正規化を同じ順で掛ける。
				const std::vector<DirectX::XMMATRIX> globalNodeTransforms =
					BuildGlobalNodeTransforms(model, EvaluateAnimatedLocalTransforms(model));
				const DirectX::XMMATRIX nodeToModel =
					globalNodeTransforms[nodeIndex] *
					DirectX::XMLoadFloat4x4(&model.rootInverseTransform) *
					DirectX::XMLoadFloat4x4(&model.normalizationTransform);
				DirectX::XMStoreFloat3(
					&outPosition,
					DirectX::XMVector3TransformCoord(DirectX::XMVectorZero(), nodeToModel));
				return true;

			}
			return false;

		}

		/// <summary>
		/// 次のClip切り替えから使うCrossfadeの秒数を設定する。0ならカットで切り替える。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <param name="seconds">補間にかける秒数</param>
		void SetModelAnimationCrossfade(std::uint64_t modelId, float seconds) {

			if (!std::isfinite(seconds) || seconds < 0.0f) {

				throw std::invalid_argument("Animation crossfade seconds must be finite and not negative.");

			}
			RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
			definition.animationPlayback.crossfadeSeconds = seconds;
			for (ModelInstance& model : m_modelInstances) {

				if (model.runtimeId == modelId) {

					model.animationPlayback.crossfadeSeconds = seconds;

				}

			}

		}

		/// <summary>
		/// Skeleton NodeのLocal回転へ、Animationの上から重ねる回転Offsetを設定する。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <param name="nodeName">Skeleton Node名</param>
		/// <param name="rotation">重ねる回転（Quaternion）</param>
		/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
		bool SetModelNodeRotationOffset(
			std::uint64_t modelId,
			std::string_view nodeName,
			const DirectX::XMFLOAT4& rotation) {

			FindRuntimeModelDefinition(modelId);
			for (ModelInstance& model : m_modelInstances) {

				if (model.runtimeId != modelId) {

					continue;

				}
				const int nodeIndex = FindSkeletonNodeIndex(model.skeletonNodes, std::string(nodeName));
				if (nodeIndex < 0) {

					return false;

				}
				if (model.poseRotationEnabled.size() != model.skeletonNodes.size()) {

					model.poseRotationEnabled.assign(model.skeletonNodes.size(), 0);
					model.poseRotationOffsets.assign(model.skeletonNodes.size(), DirectX::XMFLOAT4(0.0f, 0.0f, 0.0f, 1.0f));

				}
				DirectX::XMStoreFloat4(
					&model.poseRotationOffsets[nodeIndex],
					DirectX::XMQuaternionNormalize(DirectX::XMLoadFloat4(&rotation)));
				model.poseRotationEnabled[nodeIndex] = 1;
				return true;

			}
			return false;

		}

		/// <summary>
		/// Animationの上から重ねた回転Offsetをすべて外す。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		void ClearModelNodeRotationOffsets(std::uint64_t modelId) {

			FindRuntimeModelDefinition(modelId);
			for (ModelInstance& model : m_modelInstances) {

				if (model.runtimeId == modelId) {

					std::fill(model.poseRotationEnabled.begin(), model.poseRotationEnabled.end(), 0);

				}

			}

		}

		/// <summary>
		/// Model Animation Finishedかどうかを確認する。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <returns>条件を満たす場合はtrueを返す。</returns>
		bool IsModelAnimationFinished(std::uint64_t modelId) {

			// Morph要求はModel Instance生成前でも保持し、再構築時にTarget名から
			// 再解決できるようRuntime Definitionへ呼出し順を保存する。
			FindRuntimeModelDefinition(modelId);
			for (const ModelInstance& model : m_modelInstances) {

				if (model.runtimeId != modelId) {

					continue;

				}
				if (model.animationPlayback.loop || model.animationClips.empty()) {

					return false;

				}
				const size_t clipIndex = std::min(
					model.animationPlayback.activeClipIndex,
					model.animationClips.size() - 1);
				const AnimationClip& clip = model.animationClips[clipIndex];
				if (clip.durationTicks <= 0.0 || clip.ticksPerSecond <= 0.0) {

					return true;

				}
				const double durationSeconds = clip.durationTicks / clip.ticksPerSecond;
				return model.animationPlayback.timeSeconds >= durationSeconds;

			}
			return false;

		}

	/// <summary>
	/// TargetごとのWeightを一括で置き換える。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="requests">最大8個の名前とWeight</param>
	void SetModelMorphWeights(std::uint64_t modelId, const std::vector<std::pair<std::string, float>>& requests) {

		RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
		if (definition.settings.useInstancing || !definition.settings.useMorphTargets || requests.size() > MorphTargetSlotCount) {

			throw std::invalid_argument("Independent Morphs require a non-instanced Morph Model and at most 8 targets.");

		}
		for (ModelInstance& model : m_modelInstances) {

			if (model.runtimeId == modelId) {

				ApplyIndependentMorphs(model, requests);
				definition.morphRequests = requests;
				definition.independentMorphs = true;
				return;

			}

		}
		if (m_modelResourcesDirty && m_preparedAssets != nullptr) {

			const auto prepared = m_preparedAssets->FindModel(definition.settings.modelKey);
			if (prepared != nullptr) {

				ModelInstance validationModel;
				validationModel.morphTargetNames = prepared->morphTargetNames;
				ApplyIndependentMorphs(validationModel, requests);
				definition.morphRequests = requests;
				definition.independentMorphs = true;
				return;

			}

		}
		throw std::runtime_error("Morph Model is not ready.");

	}
	/// <summary>
	/// 読み込み済みのModelからMorph名を改行区切りで取得する。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <returns>UTF-8の名前一覧</returns>
	std::string GetModelMorphNames(std::uint64_t modelId) {

		const RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
		for (const ModelInstance& model : m_modelInstances) {

			if (model.runtimeId == modelId) {

				std::string result;
				for (const std::string& name : model.morphTargetNames) {

					result += name + "\n";

				}
				return result;

			}

		}
		if (m_preparedAssets != nullptr) {

			const auto prepared = m_preparedAssets->FindModel(definition.settings.modelKey);
			if (prepared != nullptr) {

				std::string result;
				for (const std::string& name : prepared->morphTargetNames) {

					result += name + "\n";

				}
				return result;

			}

		}
		throw std::runtime_error("Morph Model is not ready.");

	}
	/// <summary>
	/// Model Morphを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="targetName">AnimationまたはMorphの対象名</param>
	/// <param name="weight">Morph Targetへ適用するWeight</param>
	void SetModelMorph(
		std::uint64_t modelId,
		std::string_view targetName,
		float weight) {

		if (targetName.empty() || !std::isfinite(weight)) {

			throw std::invalid_argument("Morph target name and weight must be valid.");

		}
			weight = std::clamp(weight, 0.0f, 1.0f);
			RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
			if (definition.settings.useInstancing) {

				throw std::invalid_argument(
					"Runtime Morph control requires a non-instanced model.");

			}
				if (!definition.settings.useMorphTargets) {

				throw std::invalid_argument("The Model was created without Morph Targets.");

				}
			definition.morphRequests.erase(
				std::remove_if(
					definition.morphRequests.begin(),
					definition.morphRequests.end(),
					[targetName](const auto& request) {

						return request.first == targetName;

					}),
				definition.morphRequests.end());
			definition.morphRequests.emplace_back(std::string(targetName), weight);
			definition.independentMorphs = false;
			for (ModelInstance& model : m_modelInstances) {

			if (model.runtimeId != modelId) {

				continue;

			}
				ApplyMorphTargetRequest(model, targetName, weight);
				return;

		}
		if (!m_modelResourcesDirty) {

			throw std::runtime_error(
				"Model instance was not found for runtime ID: " + std::to_string(modelId));

		}

	}

			/// <summary>
			/// Model Morphsをクリアする。
			/// </summary>
			/// <param name="modelId">対象ModelのRuntime ID</param>
			void ClearModelMorphs(std::uint64_t modelId) {

				// Clear要求もDefinitionへ保存し、後続のModel Resource再構築で
				// 破棄済みMorph状態が復活しないようにする。
				RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
			if (definition.settings.useInstancing) {

				throw std::invalid_argument(
						"Runtime Morph control requires a non-instanced model.");

				}
				definition.morphRequests.clear();
				definition.independentMorphs = false;
			for (ModelInstance& model : m_modelInstances) {

			if (model.runtimeId == modelId) {

				ClearMorphTargets(model);
				return;

			}

		}
		if (!m_modelResourcesDirty) {

			throw std::runtime_error(
				"Model instance was not found for runtime ID: " + std::to_string(modelId));

		}

	}

	/// <summary>
	/// Materialを生成する。
	/// </summary>
	/// <returns>生成したMaterialを返す。</returns>
	std::uint64_t CreateMaterial() {

		RuntimeMaterialResource material;
		material.id = m_nextRuntimeResourceId++;
		m_runtimeMaterials.push_back(std::move(material));
		return m_runtimeMaterials.back().id;

	}

	/// <summary>
	/// Materialを破棄する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	void DestroyMaterial(std::uint64_t materialId) {

		const auto iterator = std::find_if(
			m_runtimeMaterials.begin(),
			m_runtimeMaterials.end(),
			[materialId](const RuntimeMaterialResource& material) {

				return material.id == materialId;

			});
		if (iterator == m_runtimeMaterials.end()) {

			throw std::runtime_error("Material resource was not found.");

		}
		m_postProcessMaterialIds.erase(
			std::remove(m_postProcessMaterialIds.begin(), m_postProcessMaterialIds.end(), materialId),
			m_postProcessMaterialIds.end());
		bool modelReferenceRemoved = false;
		for (RuntimeModelDefinition& definition : m_runtimeModelDefinitions) {

			if (definition.visual.allSlotsMaterialId == materialId) {

				definition.visual.allSlotsMaterialId = 0;
				modelReferenceRemoved = true;

			}
			for (std::uint64_t& materialOverride : definition.materialOverrides) {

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
		RebuildPostProcessStack();

	}

	/// <summary>
	/// Material Builtin Shaderを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="shaderName">BuiltinまたはCustom Shader名</param>
	void SetMaterialBuiltinShader(std::uint64_t materialId, std::string_view shaderName) {

		if (shaderName.empty()) {

			throw std::invalid_argument("Builtin Shader name must not be empty.");

		}
		const std::string normalizedShaderName =
			CoreUtilities::ToLowerAscii(std::string(shaderName));
		if (normalizedShaderName != "phong" && normalizedShaderName != "fullscreen" && normalizedShaderName != "decal") {

			throw std::invalid_argument(
				"Builtin Material Shader must be Phong, Fullscreen or Decal. Sprite uses the Sprite API directly.");

		}
		RuntimeMaterialResource& material = FindRuntimeMaterial(materialId);
		material.builtinShader = normalizedShaderName == "phong" ? "Phong" : normalizedShaderName == "decal" ? "Decal" : "Fullscreen";
		material.customShader = false;
		material.customShaderPath.clear();
		material.material.customShaderPath.clear();
		material.customPixelShader.clear();
		// Model PSO CacheはShader PathをKeyにしており、旧PSOを保持しても描画選択へ影響しない。
		// GPU使用中PSOの早期Releaseを避けるため、Runtime Shader切替ではCacheを破棄しない。
		RebuildPostProcessIfUsed(materialId);

	}

	/// <summary>
	/// Material Custom Shaderを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="shaderAssetPath">shaderAssetのLogical PathまたはFile Path</param>
	void SetMaterialCustomShader(
		std::uint64_t materialId,
		std::string_view shaderAssetPath) {

		if (shaderAssetPath.empty()) {

			throw std::invalid_argument("Custom Shader asset path must not be empty.");

		}
		RuntimeMaterialResource& material = FindRuntimeMaterial(materialId);
		material.customShader = true;
		material.customShaderPath = CoreUtilities::PathFromUtf8(shaderAssetPath);
		material.material.customShaderPath = material.customShaderPath;
		material.customPixelShader = FileLoader::LoadBinaryFile(material.customShaderPath);
		// Custom Model PSOはPath + Skinning + Instancing + BlendMode単位でCacheする。
		// Cacheを維持し、GPU実行中のPSOをFence待機なしで早期解放しない。
		RebuildPostProcessIfUsed(materialId);

	}

	/// <summary>
	/// Material Floatを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="parameterName">Material Parameter名</param>
	/// <param name="value">Material float Parameterへ設定する値</param>
	void SetMaterialFloat(
		std::uint64_t materialId,
		std::string_view parameterName,
		float value) {

		if (!std::isfinite(value)) {

			throw std::invalid_argument("Material float parameter must be finite.");

		}
		RuntimeMaterialResource& resource = FindRuntimeMaterial(materialId);
		const std::string name = CoreUtilities::ToLowerAscii(std::string(parameterName));
		if (name == "shininess") {

			resource.material.constants.options[0] = value;

		}
		else if (name == "shadowthreshold") {

			resource.material.constants.options[1] = value;

		}
		else if (name == "shadowsmoothness") {

			resource.material.constants.options[2] = value;

		}
			else if (name == "specularstrength") {

				resource.material.constants.options[3] = value;

			}
			else if (name == "normalstrength") {

				resource.material.constants.normalStrength = value;

			}
			else if (name == "alphacutoff") {

				if (value < 0 || value > 1) {

					throw std::invalid_argument("AlphaCutoff must be in [0,1].");

				}
				resource.material.constants.alphaCutoff = value;

			}
				else if (name == "strength") {

				resource.material.constants.customParameters[0] = value;

			}
			else if (name.starts_with("customfloat")) {

				const std::string indexText = name.substr(std::string("customfloat").size());
				if (indexText.size() != 1 || indexText[0] < '0' || indexText[0] > '7') {

					throw std::invalid_argument(
						"Custom Material float parameter must be CustomFloat0 to CustomFloat7.");

				}
				resource.material.constants.customParameters[indexText[0] - '0'] = value;

			}
			else {

			throw std::invalid_argument("Unknown Material float parameter: " + std::string(parameterName));

		}
			RebuildPostProcessIfUsed(materialId);

	}

	/// <summary>
	/// Material Vector4を設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="parameterName">Material Parameter名</param>
	/// <param name="value">SetMaterialVector4へ適用する値</param>
	void SetMaterialVector4(
		std::uint64_t materialId,
		std::string_view parameterName,
		const std::array<float, 4>& value) {

		for (float component : value) {

			if (!std::isfinite(component)) {

				throw std::invalid_argument("Material vector parameter must be finite.");

			}

		}
		RuntimeMaterialResource& resource = FindRuntimeMaterial(materialId);
		float* destination = nullptr;
		const std::string name = CoreUtilities::ToLowerAscii(std::string(parameterName));
		if (name == "diffusecolor") {

			destination = resource.material.constants.diffuseColor;

		}
		else if (name == "ambientcolor") {

			destination = resource.material.constants.ambientColor;

		}
		else if (name == "specularcolor") {

			destination = resource.material.constants.specularColor;

		}
		else if (name == "emissivecolor") {

			destination = resource.material.constants.emissiveColor;

		}
		else if (name == "shadecolor") {

			destination = resource.material.constants.shadeColor;

		}
			else if (name == "tint") {

				destination = resource.material.constants.customParameters + 4;

			}
			else if (name == "customvector0") {

				destination = resource.material.constants.customParameters;

			}
			else if (name == "customvector1") {

				destination = resource.material.constants.customParameters + 4;

		}
		else {

			throw std::invalid_argument("Unknown Material vector parameter: " + std::string(parameterName));

		}
		std::copy(value.begin(), value.end(), destination);
			RebuildPostProcessIfUsed(materialId);

	}

	/// <summary>
	/// Material Textureを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="textureName">MaterialまたはModelが参照するTexture名</param>
	/// <param name="texturePath">Texture AssetのPath</param>
	void SetMaterialTexture(
		std::uint64_t materialId,
		std::string_view textureName,
		const std::filesystem::path& texturePath) {

		RuntimeMaterialResource& resource = FindRuntimeMaterial(materialId);
		const std::string name = CoreUtilities::ToLowerAscii(std::string(textureName));
		if (name == "base") {

			resource.material.baseTexturePath = texturePath;

		}
		else if (name == "shadow") {

			resource.material.shadowTexturePath = texturePath;

		}
		else if (name == "specular") {

			resource.material.specularTexturePath = texturePath;

		}
		else if (name == "emission") {

			resource.material.emissionTexturePath = texturePath;

		}
		else if (name == "normal") {

			resource.material.normalTexturePath = texturePath;

		}
		else {

			throw std::invalid_argument("Unknown Material texture slot: " + std::string(textureName));

		}
		m_modelResourcesDirty = true;

	}


		/// <summary>
		/// Material Visibleを設定する。
		/// </summary>
		/// <param name="materialId">対象MaterialのRuntime ID</param>
		/// <param name="visible">描画対象にする場合はtrue</param>
		void SetMaterialVisible(std::uint64_t materialId, bool visible) {

			RuntimeMaterialResource& resource = FindRuntimeMaterial(materialId);
			resource.material.visible = visible;
			if (!m_modelResourcesDirty) {

				CreateDrawItemLists();

			}

	}


	/// <summary>
	/// 元SlotのTextureとDiffuse色を引き継ぐか設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのID</param>
	/// <param name="enabled">継承する場合はtrue</param>
	void SetMaterialSurfaceInheritance(std::uint64_t materialId, bool enabled) {

		FindRuntimeMaterial(materialId).material.inheritSurface = enabled;

	}
	/// <summary>
	/// 元の合成方法とSlot名で演出の描画対象を制限する。
	/// </summary>
	/// <param name="materialId">対象MaterialのID</param>
	/// <param name="opaqueOnly">元SlotがOpaqueの時だけ表示するか</param>
	/// <param name="excludedSlots">除外する元Slot名</param>
	void SetMaterialSurfaceSelection(std::uint64_t materialId, bool opaqueOnly, const std::vector<std::string>& excludedSlots) {

		Material& material = FindRuntimeMaterial(materialId).material;
		material.opaqueSurfaceOnly = opaqueOnly;
		material.excludedSourceSlots.clear();
		for (const std::string& slot : excludedSlots) {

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
	void PrepareMaterial(std::uint64_t materialId, bool useSkinning, CoreMaterialUsage usage) {

		const RuntimeMaterialResource& resource = FindRuntimeMaterial(materialId);
		if (usage == CoreMaterialUsage_Decal) {

			if (!resource.customShader && resource.builtinShader != "Decal") {

				throw std::invalid_argument("Decal preparation requires Decal or a custom decal PixelShader.");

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
		if (usage == CoreMaterialUsage_Fullscreen) {

			ResolveFullscreenPipelineState(resource);

		}
		else {

			ResolveModelPipelineState(resource.material, useSkinning, false, resource.material.blendMode);

		}

	}
	/// <summary>
	/// Materialの合成方法を設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのID</param>
	/// <param name="blendMode">合成方法</param>
	void SetMaterialBlendMode(
		std::uint64_t materialId,
		CoreBlendMode blendMode) {

		RuntimeMaterialResource& resource = FindRuntimeMaterial(materialId);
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
			throw std::invalid_argument("Unsupported Material BlendMode.");

		}
			if (!m_modelResourcesDirty) {

				CreateDrawItemLists();

			}

	}

	/// <summary>
	/// Post Processをクリアする。
	/// </summary>
	void ClearPostProcess() {

		m_postProcessMaterialIds.clear();
		m_postProcess.clear();

	}

	/// <summary>
	/// Post Processを追加する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	void AddPostProcess(std::uint64_t materialId) {

		FindRuntimeMaterial(materialId);
		m_postProcessMaterialIds.push_back(materialId);
		RebuildPostProcessStack();

	}

		/// <summary>
		/// Spriteを生成する。
		/// </summary>
		/// <param name="texturePath">Texture AssetのPath</param>
		/// <param name="spriteData">Spriteへ適用する描画Data</param>
		/// <returns>生成したSpriteを返す。</returns>
		std::uint64_t CreateSprite(
		const std::filesystem::path& texturePath,
		const CoreSpriteData& spriteData) {

			RuntimeSprite sprite;
			sprite.id = m_nextRuntimeResourceId++;
			if (texturePath.empty()) {

				// Texture未指定Spriteは1x1 White TextureへColorを掛ける単色矩形として扱う。
				if (m_whiteTextureIndex == InvalidTextureIndex) {

					m_whiteTextureIndex = CreateWhiteTexture();

				}
				sprite.textureIndex = m_whiteTextureIndex;

			}
			else {

				sprite.textureCacheKey = NormalizeTextureCacheKey(texturePath);
				sprite.textureIndex = CreateTextureFromFile(texturePath);

			}
		sprite.data = spriteData;
		m_runtimeSprites.push_back(sprite);
		return sprite.id;

	}

	/// <summary>
	/// Sprite Dataを設定する。
	/// </summary>
	/// <param name="spriteId">対象SpriteのRuntime ID</param>
	/// <param name="spriteData">Spriteへ適用する描画Data</param>
	void SetSpriteData(std::uint64_t spriteId, const CoreSpriteData& spriteData) {

		FindRuntimeSprite(spriteId).data = spriteData;

	}

		/// <summary>
		/// Spriteを破棄する。
		/// </summary>
		/// <param name="spriteId">対象SpriteのRuntime ID</param>
		void DestroySprite(std::uint64_t spriteId) {

		const auto iterator = std::find_if(
			m_runtimeSprites.begin(),
			m_runtimeSprites.end(),
			[spriteId](const RuntimeSprite& sprite) { return sprite.id == spriteId; });
			if (iterator == m_runtimeSprites.end()) {

				throw std::runtime_error("Sprite resource was not found.");

				}
				m_runtimeSprites.erase(iterator);

			}

				/// <summary>
				/// Font Resourceを生成する。
				/// </summary>
				/// <param name="fontData">Font生成に使用する設定Data</param>
				/// <returns>生成したFont Resourceを返す。</returns>
				std::uint64_t CreateFontResource(const CoreFontCreateData& fontData) {

				if (m_preparedAssets == nullptr) {

					throw std::runtime_error("PreparedAssetCache is not bound.");

				}
				std::shared_ptr<const SdfFont> font = m_preparedAssets->GetFont(fontData);

			RuntimeFont runtimeFont;
			runtimeFont.id = m_nextRuntimeResourceId++;
			runtimeFont.textureIndex = CreateTextureFromImage(font->atlasImage);
			runtimeFont.font = std::move(font);
			const std::uint64_t fontId = runtimeFont.id;
			m_runtimeFonts.push_back(std::move(runtimeFont));
			return fontId;

		}

			/// <summary>
			/// Fontを破棄する。
			/// </summary>
			/// <param name="fontId">対象FontのRuntime ID</param>
			void DestroyFont(std::uint64_t fontId) {

				// TextはFontのAtlas Descriptorを直接参照するため、先に子Textが破棄されていることを要求する。
				const auto iterator = std::find_if(
				m_runtimeFonts.begin(),
				m_runtimeFonts.end(),
				[fontId](const RuntimeFont& font) {

					return font.id == fontId;

				});
			if (iterator == m_runtimeFonts.end()) {

					throw std::runtime_error("Font resource was not found.");

				}
				const UINT textureIndex = iterator->textureIndex;
				const bool referencedByText = std::any_of(
					m_runtimeTexts.begin(),
					m_runtimeTexts.end(),
					[textureIndex](const RuntimeText& text) {

						return text.fontTextureIndex == textureIndex;

					});
				if (referencedByText) {

					throw std::runtime_error("Font resource is still referenced by Text.");

				}

				// Font破棄は低頻度なのでFence完了を明示的に待ち、Atlas TextureのSRV Slotもその場で回収する。
				WaitForGpu();
				m_runtimeFonts.erase(iterator);
				ReleaseTextureDescriptorIndex(textureIndex);

			}

		/// <summary>
		/// Textを生成する。
		/// </summary>
		/// <param name="fontId">対象FontのRuntime ID</param>
		/// <param name="text">設定または変換する文字列</param>
		/// <param name="textData">Textへ適用する描画Data</param>
		/// <returns>生成したTextを返す。</returns>
		std::uint64_t CreateText(
			std::uint64_t fontId,
			std::string_view text,
			const CoreTextData& textData) {

			ValidateTextData(textData);
			const RuntimeFont& font = FindRuntimeFont(fontId);
			RuntimeText runtimeText;
			runtimeText.id = m_nextRuntimeResourceId++;
			runtimeText.font = font.font;
			runtimeText.fontTextureIndex = font.textureIndex;
			runtimeText.text = text;
			runtimeText.data = textData;
			const std::uint64_t textId = runtimeText.id;
			m_runtimeTexts.push_back(std::move(runtimeText));
			return textId;

		}

		/// <summary>
		/// Text Contentを設定する。
		/// </summary>
		/// <param name="textId">対象TextのRuntime ID</param>
		/// <param name="text">設定または変換する文字列</param>
		void SetTextContent(std::uint64_t textId, std::string_view text) {

			FindRuntimeText(textId).text = text;

		}

		/// <summary>
		/// Text Dataを設定する。
		/// </summary>
		/// <param name="textId">対象TextのRuntime ID</param>
		/// <param name="textData">Textへ適用する描画Data</param>
		void SetTextData(std::uint64_t textId, const CoreTextData& textData) {

			ValidateTextData(textData);
			FindRuntimeText(textId).data = textData;

		}

		/// <summary>
		/// Textを破棄する。
		/// </summary>
		/// <param name="textId">対象TextのRuntime ID</param>
		void DestroyText(std::uint64_t textId) {

			const auto iterator = std::find_if(
				m_runtimeTexts.begin(),
				m_runtimeTexts.end(),
				[textId](const RuntimeText& text) {

					return text.id == textId;

				});
			if (iterator == m_runtimeTexts.end()) {

				throw std::runtime_error("Text resource was not found.");

				}
				m_runtimeTexts.erase(iterator);

				}

	/// <summary>
	/// Lightを生成する。
	/// </summary>
	/// <param name="lightData">Lightへ適用する描画Data</param>
	/// <returns>生成したLightを返す。</returns>
	std::uint64_t CreateLight(const CoreLightData& lightData) {

		const std::uint64_t lightId = m_nextRuntimeResourceId++;
		m_sceneLightManager.CreateLight(lightId, lightData);
		return lightId;

	}

	/// <summary>
	/// Light Dataを設定する。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	/// <param name="lightData">Lightへ適用する描画Data</param>
	void SetLightData(std::uint64_t lightId, const CoreLightData& lightData) {

		m_sceneLightManager.SetLightData(lightId, lightData);

	}

	/// <summary>
	/// Light Enabledを設定する。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	/// <param name="enabled">有効にする場合はtrue</param>
	void SetLightEnabled(std::uint64_t lightId, bool enabled) {

		m_sceneLightManager.SetLightEnabled(lightId, enabled);

	}

	/// <summary>
	/// Lightを破棄する。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	void DestroyLight(std::uint64_t lightId) {

		m_sceneLightManager.DestroyLight(lightId);

	}

	/// <summary>
	/// 対象のSizeを変更する。
	/// </summary>
	/// <param name="width">対象の横幅</param>
	/// <param name="height">対象の縦幅</param>
	void Resize(UINT width, UINT height) {

		if (width == 0 || height == 0 ||
			(width == m_clientWidth && height == m_clientHeight)) {

			return;

		}
		if (m_externalFrameContext != nullptr) {

			throw std::runtime_error("The swap chain cannot be resized during a frame.");

		}

		WaitForGpu();
		for (ComPtr<ID3D12Resource>& renderTarget : m_renderTargets) {

			renderTarget.Reset();

		}
		m_depthBuffer.Reset();
		m_decalReceiverDepth.Reset();
		m_sceneColorTexture.Reset();
		m_fogColorTexture.Reset();
		m_bloomExtractTexture.Reset();
		m_bloomHorizontalBlurTexture.Reset();
		m_bloomVerticalBlurTexture.Reset();
		m_postProcessFirstTexture.Reset();
		m_postProcessSecondTexture.Reset();
		m_cascadedShadowMap = {};
		m_rtvHeap.Reset();
		m_dsvHeap.Reset();

		const UINT swapChainFlags = m_tearingSupported
			? DXGI_SWAP_CHAIN_FLAG_ALLOW_TEARING
			: 0;
		ThrowIfFailed(
			m_swapChain->ResizeBuffers(
				m_frameBufferCount,
				width,
				height,
				ColorBufferFormat,
				swapChainFlags),
			"ResizeBuffers");

		m_clientWidth = width;
		m_clientHeight = height;
		m_frameIndex = m_swapChain->GetCurrentBackBufferIndex();
		for (FrameContext& frameContext : m_frameContexts) {

			frameContext.fenceValue = 0;

		}

		CreateRenderTargetViews();
		CreateDepthBuffer();
		CreateSceneColorTexture();
		CreateFogColorTexture();
		CreateBloomTextures();
		CreatePostProcessTextures();
		CreateShadowMap();

		m_viewport.Width = static_cast<float>(m_clientWidth);
		m_viewport.Height = static_cast<float>(m_clientHeight);
		m_scissorRect.right = static_cast<LONG>(m_clientWidth);
		m_scissorRect.bottom = static_cast<LONG>(m_clientHeight);

	}

	/// <summary>
	/// Frameを開始する。
	/// </summary>
	/// <returns>現在のFrameContextを返す。</returns>
	FrameContext& BeginFrame() {

			// 現在のバックバッファに対応するフレーム情報を使う。
			// GPUがまだこのFrameContextのCommandAllocatorを使っているなら、Reset前に待つ。
			FrameContext& frameContext = m_frameContexts[m_frameIndex];
			WaitForFrame(frameContext);
			// C# Scene.Renderで同期された最新Sprite / Text状態を、このFrameへ確定する。
			BuildScreenUi();
		BuildParticleVertices();
		m_spriteRenderer.Upload(m_frameIndex);
		UpdateConstantBuffer();
		return frameContext;

	}

	/// <summary>
	/// Command Recordingを開始する。
	/// </summary>
	/// <param name="frameContext">現在FrameのCommand AllocatorとFence状態</param>
	void BeginCommandRecording(FrameContext& frameContext) {

		ThrowIfFailed(frameContext.commandAllocator->Reset(), "CommandAllocator Reset");
		ThrowIfFailed(
			m_commandList->Reset(
				frameContext.commandAllocator.Get(),
				m_pipelineStateManager.GetPipelineState(m_renderMode, BlendMode::Opaque)),
			"CommandList Reset");

	}

	/// <summary>
	/// Common Graphics Stateを設定する。
	/// </summary>
	void SetCommonGraphicsState() {

		ID3D12DescriptorHeap* descriptorHeaps[] = { m_srvHeap.Get() };
		m_commandList->SetDescriptorHeaps(1, descriptorHeaps);
		m_commandList->SetGraphicsRootSignature(m_rootSignature.Get());
		m_commandList->SetGraphicsRootDescriptorTable(9, m_morphTargetSrvGpuHandle);
		m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
		m_commandList->IASetIndexBuffer(&m_indexBufferView);

	}

	/// <summary>
	/// Frameを終了する。
	/// </summary>
	/// <param name="frameContext">現在FrameのCommand AllocatorとFence状態</param>
	void EndFrame(FrameContext& frameContext) {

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

	/// <summary>
	/// 指定D3D12 ResourceへBarrierを記録してResource Stateを遷移する。
	/// </summary>
	/// <param name="resource">Resource Barrierまたは生存期間管理対象のD3D12 Resource</param>
	/// <param name="stateBefore">Resource Barrier前のD3D12 Resource State</param>
	/// <param name="stateAfter">Resource Barrier後のD3D12 Resource State</param>
	void TransitionResource(
		ID3D12Resource* resource,
		D3D12_RESOURCE_STATES stateBefore,
		D3D12_RESOURCE_STATES stateAfter) {

		D3D12_RESOURCE_BARRIER barrier{};
		barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
		barrier.Transition.pResource = resource;
		barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
		barrier.Transition.StateBefore = stateBefore;
		barrier.Transition.StateAfter = stateAfter;
		m_commandList->ResourceBarrier(1, &barrier);

	}

	/// <summary>
	/// Current Back Buffer Rtv Handleを取得する。
	/// </summary>
	/// <returns>取得したCurrentBackBufferRtvHandleを返す。</returns>
	D3D12_CPU_DESCRIPTOR_HANDLE GetCurrentBackBufferRtvHandle() const{

		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();
		rtvHandle.ptr += static_cast<SIZE_T>(m_frameIndex) * m_rtvDescriptorSize;
		return rtvHandle;

	}

	/// <summary>
	/// Shadow Map Passを描画する。
	/// </summary>
	void DrawShadowMapPass() {

		m_materialConstants.BindData(m_commandList.Get(), &m_shadowFrame.constants, sizeof(m_shadowFrame.constants), 12);
		m_cascadedShadowMap.Begin(m_commandList.Get());
		for (m_shadowCascadeIndex = 0; m_shadowCascadeIndex < DirectionalShadowCascadeCount; ++m_shadowCascadeIndex) {

			m_cascadedShadowMap.Select(m_commandList.Get(), m_shadowCascadeIndex);
			for (const ModelSubMeshDrawItem& drawItem : m_shadowModelDrawItems) {

				const ModelInstance& model = m_modelInstances[drawItem.modelIndex];
				if (!model.enabled || model.visual.renderLayer != CoreRenderLayer_Scene) {

					continue;

				}
				ID3D12PipelineState* pipelineState = model.useSkinning
					? m_pipelineStateManager.GetSkinnedShadowPipelineState()
					: m_pipelineStateManager.GetShadowPipelineState();
				m_commandList->SetPipelineState(pipelineState);
				m_commandList->SetGraphicsRootConstantBufferView(
					0,
					model.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
				if (model.useSkinning) {

					m_commandList->SetGraphicsRootConstantBufferView(
						8,
						model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

				}
				const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];
				if (model.useSkinning) {

					SetMorphTargetConstants(
						subMesh,
						model.morphTargetNames,
						model.morphPlayback);

				}
				BindShadowMaterial(ResolveMaterial(model, subMesh), model.useSkinning, false);
				m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

			}

			DrawInstancedShadowPass();

		}
		m_cascadedShadowMap.End(m_commandList.Get());

	}

	/// <summary>
	/// Scene Color Passを描画する。
	/// </summary>
	void DrawSceneColorPass() {

		TransitionResource(
			m_sceneColorTexture.Get(),
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
			D3D12_RESOURCE_STATE_RENDER_TARGET);

		D3D12_CPU_DESCRIPTOR_HANDLE dsvHandle = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();

		m_commandList->OMSetRenderTargets(1, &m_sceneColorRtvHandle, FALSE, &dsvHandle);
		m_commandList->ClearRenderTargetView(
			m_sceneColorRtvHandle,
			m_clearColor.data(),
			0,
			nullptr);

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
		if (m_skyboxTextureIndex != InvalidTextureIndex) {

			m_commandList->OMSetRenderTargets(1, &m_sceneColorRtvHandle, FALSE, nullptr);
			m_commandList->SetPipelineState(m_environment.SkyPipeline());
			auto texture = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
			texture.ptr += static_cast<UINT64>(m_skyboxTextureIndex) * m_srvDescriptorSize;
			m_commandList->SetGraphicsRootDescriptorTable(1, texture);
			const auto constants = m_environment.SkyConstants(m_camera, static_cast<float>(m_clientWidth) / m_clientHeight);
			m_materialConstants.Bind(m_commandList.Get(), constants);
			DrawFullscreenQuad();
			m_commandList->OMSetRenderTargets(1, &m_sceneColorRtvHandle, FALSE, &dsvHandle);

		}
		m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
		m_commandList->IASetIndexBuffer(&m_indexBufferView);

		// 受信面へ投影した後に対象外の不透明面を描き、奥行きを保ったまま投影を隠す。
		DrawModelPass(BlendMode::Opaque, true);
		CaptureDecalReceiverDepth();
		DrawDecalPass(CoreRenderLayer_Scene, m_sceneColorRtvHandle);
		DrawModelPass(BlendMode::Opaque, false);
		DrawFogPass();
		DrawModelPass(BlendMode::Transparent);
		DrawParticlePass();
		DrawEffekseerPass();

		TransitionResource(
			m_sceneColorTexture.Get(),
			D3D12_RESOURCE_STATE_RENDER_TARGET,
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

	}

	/// <summary>
	/// 不透明面だけへ背景の深度で霧を重ね、透過演出の描画先を戻す。
	/// </summary>
	void DrawFogPass() {

		if (m_environment.FogEnabled()) {

			// 手前の透過演出を背景の深度で減衰させないよう、不透明描画の直後に合成する。
			TransitionResource(m_sceneColorTexture.Get(), D3D12_RESOURCE_STATE_RENDER_TARGET, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
			m_commandList->OMSetRenderTargets(0, nullptr, FALSE, nullptr);
			TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
			const auto constants = m_environment.FogConstants(m_camera, static_cast<float>(m_clientWidth) / m_clientHeight);
			DrawPostEffectPass(m_fogColorTexture.Get(), m_fogColorRtvHandle,
				m_environment.FogPipeline(), m_sceneColorSrvGpuHandle, m_sceneDepthSrvGpuHandle, constants);
			TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, D3D12_RESOURCE_STATE_DEPTH_WRITE);
			std::swap(m_sceneColorTexture, m_fogColorTexture);
			std::swap(m_sceneColorRtvHandle, m_fogColorRtvHandle);
			std::swap(m_sceneColorSrvGpuHandle, m_fogColorSrvGpuHandle);
			// HDR出力を透過物の描画先にし、元の深度で遮蔽できる状態へ戻す。
			TransitionResource(m_sceneColorTexture.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, D3D12_RESOURCE_STATE_RENDER_TARGET);
			const auto depth = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
			m_commandList->OMSetRenderTargets(1, &m_sceneColorRtvHandle, FALSE, &depth);
			SetCommonGraphicsState();

		}
	}

	/// <summary>
	/// 後描画の投影があるFrameだけ、受信する不透明面の深度を保存する。
	/// </summary>
	void CaptureDecalReceiverDepth() {

		const bool needed = std::any_of(m_decals.Items().begin(), m_decals.Items().end(), [](const DecalDrawData& decal) {

			return decal.renderLayer == CoreRenderLayer_AfterPostProcess && decal.opacity > 0;

		});
		if (!needed) {

			return;

		}
		m_commandList->OMSetRenderTargets(0, nullptr, FALSE, nullptr);
		TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE, D3D12_RESOURCE_STATE_COPY_SOURCE);
		TransitionResource(m_decalReceiverDepth.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, D3D12_RESOURCE_STATE_COPY_DEST);
		m_commandList->CopyResource(m_decalReceiverDepth.Get(), m_depthBuffer.Get());
		TransitionResource(m_decalReceiverDepth.Get(), D3D12_RESOURCE_STATE_COPY_DEST, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
		TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_COPY_SOURCE, D3D12_RESOURCE_STATE_DEPTH_WRITE);
		const auto depth = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
		m_commandList->OMSetRenderTargets(1, &m_sceneColorRtvHandle, FALSE, &depth);

	}
	/// <summary>
	/// 指定層の投影を、共通の深度復元とMaterialのPSOで合成する。
	/// </summary>
	/// <param name="layer">Sceneまたは画面効果後</param>
	/// <param name="target">合成先のRTV</param>
	void DrawDecalPass(CoreRenderLayer layer, D3D12_CPU_DESCRIPTOR_HANDLE target) {

		const bool needed = std::any_of(m_decals.Items().begin(), m_decals.Items().end(), [layer](const DecalDrawData& decal) {

			return decal.renderLayer == layer && decal.opacity > 0;

		});
		if (!needed) {

			return;

		}
		m_commandList->OMSetRenderTargets(1, &target, FALSE, nullptr);
		TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
		m_commandList->SetGraphicsRootDescriptorTable(2, m_sceneDepthSrvGpuHandle);
		m_commandList->SetGraphicsRootDescriptorTable(3, m_decalReceiverDepthSrvGpuHandle);
		const auto viewProjection = CreateViewMatrix() * CreateProjectionMatrix();
		for (const auto& decal : m_decals.Items()) {

			const auto& resource = FindRuntimeMaterial(decal.materialId);
			const auto& material = resource.material;
			if (!material.visible || decal.opacity == 0 || decal.renderLayer != layer) {

				continue;

			}
			const auto scissor = m_decals.Scissor(decal, viewProjection, m_viewport);
			if (scissor.left >= scissor.right || scissor.top >= scissor.bottom) {

				continue;

			}
			m_commandList->RSSetScissorRects(1, &scissor);
			const bool hdrTarget = layer == CoreRenderLayer_Scene;
			m_commandList->SetPipelineState(resource.customShader ? ResolveFullscreenPipelineState(resource, true, hdrTarget).Get() : m_decals.Pipeline(material.blendMode, hdrTarget));
			auto texture = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
			texture.ptr += static_cast<UINT64>(material.baseTextureIndex == InvalidTextureIndex ? 0 : material.baseTextureIndex) * m_srvDescriptorSize;
			m_commandList->SetGraphicsRootDescriptorTable(1, texture);
			const auto constants = m_decals.Constants(decal, viewProjection, material);
			m_materialConstants.BindData(m_commandList.Get(), &constants, sizeof(constants), 11);
			if (resource.customShader) {

				m_materialConstants.Bind(m_commandList.Get(), material.constants);

			}
			DrawFullscreenQuad(&scissor);

		}
		m_commandList->RSSetScissorRects(1, &m_scissorRect);
		m_commandList->OMSetRenderTargets(0, nullptr, FALSE, nullptr);
		TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, D3D12_RESOURCE_STATE_DEPTH_WRITE);
		const auto depth = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
		m_commandList->OMSetRenderTargets(1, &target, FALSE, &depth);
		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
		m_commandList->IASetIndexBuffer(&m_indexBufferView);

	}

	/// <summary>
	/// Back Buffer Passを描画する。
	/// </summary>
	void DrawBackBufferPass() {


		TransitionResource(
			m_renderTargets[m_frameIndex].Get(),
			D3D12_RESOURCE_STATE_PRESENT,
			D3D12_RESOURCE_STATE_RENDER_TARGET);

		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = GetCurrentBackBufferRtvHandle();
		m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);
		m_commandList->ClearRenderTargetView(rtvHandle, m_clearColor.data(), 0, nullptr);
		if (m_postProcess.empty()) {

			DrawFullscreenPass();

		}
		else {

			DrawPostProcessStack();

		}
		DrawDecalPass(CoreRenderLayer_AfterPostProcess, rtvHandle);
		// Scene Depthを保持したまま画面効果後のModelを重ね、UIはその後に描く。
		D3D12_CPU_DESCRIPTOR_HANDLE dsvHandle = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
		m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, &dsvHandle);
		m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
		m_commandList->IASetIndexBuffer(&m_indexBufferView);
		DrawNonOpaqueModelPass(CoreRenderLayer_AfterPostProcess);
		m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);
		DrawPhysicsDebugPass();
		m_spriteRenderer.Render(
			m_commandList.Get(),
			m_frameIndex,
			m_srvHeap.Get(),
			m_srvHeap->GetGPUDescriptorHandleForHeapStart(),
			m_srvDescriptorSize);
		if (m_debugUiEnabled) {

			m_debugUi.Render(m_commandList.Get());

		}

		TransitionResource(
			m_renderTargets[m_frameIndex].Get(),
			D3D12_RESOURCE_STATE_RENDER_TARGET,
			D3D12_RESOURCE_STATE_PRESENT);

	}

	/// <summary>
	/// Bloom Passを描画する。
	/// </summary>
	void DrawBloomPass() {

		MaterialConstants fullscreenConstants{};
		fullscreenConstants.diffuseColor[0] = m_bloomThreshold;
		fullscreenConstants.diffuseColor[1] = m_bloomKnee;

		DrawPostEffectPass(
			m_bloomExtractTexture.Get(),
			m_bloomExtractRtvHandle,
			m_pipelineStateManager.GetBloomExtractPipelineState(),
			m_sceneColorSrvGpuHandle,
			{},
			fullscreenConstants);

		fullscreenConstants = {};
		fullscreenConstants.diffuseColor[0] = 1.0f / static_cast<float>(m_clientWidth);
		fullscreenConstants.diffuseColor[1] = 1.0f / static_cast<float>(m_clientHeight);
		fullscreenConstants.diffuseColor[2] = m_bloomBlurScale;
		fullscreenConstants.diffuseColor[3] = 0.0f;

		DrawPostEffectPass(
			m_bloomHorizontalBlurTexture.Get(),
			m_bloomHorizontalBlurRtvHandle,
			m_pipelineStateManager.GetBloomBlurPipelineState(),
			m_bloomExtractSrvGpuHandle,
			{},
			fullscreenConstants);

		fullscreenConstants.diffuseColor[2] = 0.0f;
		fullscreenConstants.diffuseColor[3] = m_bloomBlurScale;

		DrawPostEffectPass(
			m_bloomVerticalBlurTexture.Get(),
			m_bloomVerticalBlurRtvHandle,
			m_pipelineStateManager.GetBloomBlurPipelineState(),
			m_bloomHorizontalBlurSrvGpuHandle,
			{},
			fullscreenConstants);

	}

	/// <summary>
	/// Effekseer EffectをScene Color・Scene Depthへ描画する。Bloomの前なので発光はBloomに乗る。
	/// </summary>
	void DrawEffekseerPass() {

		const DirectX::XMFLOAT3 forward = {
			m_camera.target.x - m_camera.eye.x,
			m_camera.target.y - m_camera.eye.y,
			m_camera.target.z - m_camera.eye.z
		};
		CoreCameraData camera{};
		camera.position[0] = m_camera.eye.x;
		camera.position[1] = m_camera.eye.y;
		camera.position[2] = m_camera.eye.z;
		camera.forward[0] = forward.x;
		camera.forward[1] = forward.y;
		camera.forward[2] = forward.z;
		camera.up[0] = m_camera.up.x;
		camera.up[1] = m_camera.up.y;
		camera.up[2] = m_camera.up.z;
		camera.fovYDegrees = m_camera.fovY;
		camera.nearZ = m_camera.nearZ;
		camera.farZ = m_camera.farZ;
		if (m_effekseer.Draw(m_commandList.Get(), camera, m_clientWidth, m_clientHeight, m_frameIndex)) {

			// EffekseerはDescriptor Heap・Root Signature・Vertex Bufferを差し替えるため、Engineの共通状態へ戻す。
			SetCommonGraphicsState();

		}

	}

	/// <summary>
	/// Particle Passを描画する。
	/// </summary>
	void DrawParticlePass() {

		if (m_particleDrawBatches.empty()) {

			return;

		}

		m_commandList->SetGraphicsRootConstantBufferView(
			0,
			m_particleConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());
		m_commandList->IASetVertexBuffers(
			0,
			1,
			&m_particleVertexBufferViews[m_frameIndex]);
		m_commandList->IASetIndexBuffer(nullptr);
		m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);

		// 加算の粒をすべて描いてから、アルファ合成の粒を重ねる。黒い粒が、内側や奥の光を隠せる。
		for (const bool alpha : { false, true }) {

			m_commandList->SetPipelineState(
				alpha
				? m_pipelineStateManager.GetParticleAlphaPipelineState()
				: m_pipelineStateManager.GetParticlePipelineState());
			for (const ParticleDrawBatch& batch : m_particleDrawBatches) {

				if (batch.alpha != alpha || batch.textureIndex == InvalidTextureIndex || batch.vertexCount == 0) {

					continue;

				}

				m_commandList->SetGraphicsRootDescriptorTable(
					1,
					m_textures[batch.textureIndex].srvGpuHandle);
				m_commandList->DrawInstanced(batch.vertexCount, 1, batch.startVertex, 0);

			}

		}

	}

	/// <summary>
	/// Physics Debug Passを描画する。
	/// </summary>
	void DrawPhysicsDebugPass() {

		if (!m_physicsDebugDrawEnabled ||
			m_physicsDebugVertexCount == 0 ||
			m_whiteTextureIndex == InvalidTextureIndex) {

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

	/// <summary>
	/// Post Effect Passを描画する。
	/// </summary>
	/// <param name="renderTarget">Resource Barrier対象のRender Target</param>
	/// <param name="rtvHandle">操作対象rtvのOpaque Handle</param>
	/// <param name="pipelineState">DrawでBindするPipeline State Object</param>
	/// <param name="sourceSrvHandle">操作対象sourceSrvのOpaque Handle</param>
	/// <param name="secondSourceSrvHandle">操作対象secondSourceSrvのOpaque Handle</param>
	/// <param name="fullscreenConstants">Fullscreen Passへ渡すRoot Constant値</param>
	void DrawPostEffectPass(
		ID3D12Resource* renderTarget,
		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle,
		ID3D12PipelineState* pipelineState,
		D3D12_GPU_DESCRIPTOR_HANDLE sourceSrvHandle,
		D3D12_GPU_DESCRIPTOR_HANDLE secondSourceSrvHandle,
		const MaterialConstants& fullscreenConstants) {

		TransitionResource(
			renderTarget,
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
			D3D12_RESOURCE_STATE_RENDER_TARGET);

		const float clearColor[] = { 0.0f, 0.0f, 0.0f, 1.0f };
		m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);
		m_commandList->ClearRenderTargetView(rtvHandle, clearColor, 0, nullptr);
		m_commandList->SetPipelineState(pipelineState);
		m_commandList->SetGraphicsRootDescriptorTable(1, sourceSrvHandle);
		if (secondSourceSrvHandle.ptr != 0) {

			m_commandList->SetGraphicsRootDescriptorTable(2, secondSourceSrvHandle);

		}
		m_materialConstants.Bind(m_commandList.Get(), fullscreenConstants);
		DrawFullscreenQuad();

		TransitionResource(
			renderTarget,
			D3D12_RESOURCE_STATE_RENDER_TARGET,
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

	}

	/// <summary>
	/// Model Passを描画する。
	/// </summary>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <param name="receivesDecals">不透明Passで受信面と対象外を分ける</param>
void DrawModelPass(BlendMode blendMode, bool receivesDecals = true) {

		if (blendMode == BlendMode::Transparent) {

			DrawNonOpaqueModelPass();
			return;

		}

			for (const ModelSubMeshDrawItem& drawItem : m_opaqueModelDrawItems) {

				// 頂点シェーダーで使う行列用ConstantBufferをモデルごとに切り替える。
				const ModelInstance& model = m_modelInstances[drawItem.modelIndex];
				if (!model.enabled || model.visual.renderLayer != CoreRenderLayer_Scene || model.visual.receivesDecals != receivesDecals) {

					continue;

				}
			m_commandList->SetGraphicsRootConstantBufferView(
				0,
				model.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
			if (model.useSkinning) {

				m_commandList->SetGraphicsRootConstantBufferView(
					8,
					model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];
			DrawSubMesh(
				subMesh,
				ResolveMaterial(model, subMesh),
				model.useSkinning,
				false,
				model.morphTargetNames,
				model.morphPlayback);

		}

		DrawInstancedModelPass(receivesDecals);

	}

	/// <summary>
	/// Non Opaque Model Passを描画する。
	/// </summary>
	/// <param name="renderLayer">描画対象の層</param>
	void DrawNonOpaqueModelPass(CoreRenderLayer renderLayer = CoreRenderLayer_Scene) {

		if (!m_nonOpaqueModelDrawItems.empty()) {

			const DirectX::XMVECTOR cameraPosition = DirectX::XMLoadFloat3(&m_camera.eye);

				for (ModelSubMeshDrawItem& drawItem : m_nonOpaqueModelDrawItems) {

					const ModelInstance& model = m_modelInstances[drawItem.modelIndex];
					if (!model.enabled || model.visual.renderLayer != renderLayer) {

						drawItem.distanceSquared = -1.0f;
						continue;

					}
				const DirectX::XMVECTOR modelPosition = DirectX::XMLoadFloat3(&model.transform.position);
				const DirectX::XMVECTOR offset = DirectX::XMVectorSubtract(modelPosition, cameraPosition);
				DirectX::XMStoreFloat(
					&drawItem.distanceSquared,
					DirectX::XMVector3LengthSq(offset));

			}

			std::sort(
				m_nonOpaqueModelDrawItems.begin(),
				m_nonOpaqueModelDrawItems.end(),
					[this](const ModelSubMeshDrawItem& left, const ModelSubMeshDrawItem& right) {

					if (left.distanceSquared != right.distanceSquared) {

						return left.distanceSquared > right.distanceSquared;

					}
					// 同じ位置の元の姿とOverlayを、Modelの登録順で安定して描く。
					if (left.modelIndex != right.modelIndex) {

						return left.modelIndex < right.modelIndex;

					}
					// 後描画でもOpaqueの本体を先に描き、元の透明・加算Slotをその上へ残す。
					const ModelInstance& model = m_modelInstances[left.modelIndex];
					if (model.visual.renderLayer == CoreRenderLayer_AfterPostProcess) {

						const BlendMode leftSource = ResolveMaterial<ModelInstance>(model, m_subMeshes[left.subMeshIndex]).blendMode;
						const BlendMode rightSource = ResolveMaterial<ModelInstance>(model, m_subMeshes[right.subMeshIndex]).blendMode;
						if ((leftSource == BlendMode::Opaque) != (rightSource == BlendMode::Opaque)) {

							return leftSource == BlendMode::Opaque;

						}

					}
					return left.subMeshIndex < right.subMeshIndex;

				});

				for (const ModelSubMeshDrawItem& drawItem : m_nonOpaqueModelDrawItems) {

					const ModelInstance& model = m_modelInstances[drawItem.modelIndex];
					if (!model.enabled || model.visual.renderLayer != renderLayer) {

						continue;

					}
				m_commandList->SetGraphicsRootConstantBufferView(
					0,
					model.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
				if (model.useSkinning) {

					m_commandList->SetGraphicsRootConstantBufferView(
						8,
						model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

				}
				const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];
				DrawSubMesh(
					subMesh,
					ResolveMaterial(model, subMesh),
					model.useSkinning,
					false,
					model.morphTargetNames,
					model.morphPlayback);

			}

		}

		if (renderLayer == CoreRenderLayer_Scene) {

			DrawNonOpaqueInstancedModelPass();

		}

	}

	/// <summary>
	/// Morph Target Constantsを設定する。
	/// </summary>
	/// <param name="subMesh">Material解決対象SubMesh</param>
	/// <param name="morphTargetNames">Modelが保持するMorph Target名一覧</param>
	/// <param name="morphPlayback">保持・復元するMorph Playback状態</param>
	void SetMorphTargetConstants(
		const SubMesh& subMesh,
		const std::vector<std::string>& morphTargetNames,
		const MorphPlaybackState& morphPlayback) {

		MorphConstants morphConstants{};
		if (morphPlayback.independent && subMesh.morphVertexCount > 0) {

			for (UINT i = 0; i < morphPlayback.independentCount; ++i) {

				size_t sourceIndex = morphPlayback.independentIndices[i];
				if (sourceIndex >= morphTargetNames.size()) {

					continue;

				}
				auto found = std::find(subMesh.morphTargetNames.begin(), subMesh.morphTargetNames.end(), morphTargetNames[sourceIndex]);
				if (found == subMesh.morphTargetNames.end()) {

					continue;

				}
				UINT slot = morphConstants.activeTargetCount++;
				UINT index = static_cast<UINT>(std::distance(subMesh.morphTargetNames.begin(), found));
				morphConstants.targetDataOffsets[slot] = subMesh.morphTargetDataOffset + index * subMesh.morphVertexCount;
				morphConstants.weights[slot] = morphPlayback.independentWeights[i];

			}
			morphConstants.vertexOffset = subMesh.morphVertexOffset;
			morphConstants.vertexCount = subMesh.morphVertexCount;
			m_commandList->SetGraphicsRoot32BitConstants(10, static_cast<UINT>(sizeof(MorphConstants) / sizeof(UINT)), &morphConstants, 0);
			return;

		}
		if (subMesh.morphVertexCount > 0) {

			for (const MorphCategoryPlaybackState& categoryState : morphPlayback.categories) {

				for (UINT categoryTargetIndex = 0;
					categoryTargetIndex < categoryState.targetCount;
					++categoryTargetIndex) {

					if (morphConstants.activeTargetCount >= MorphTargetSlotCount) {

						break;

					}

					const size_t sourceTargetIndex =
						categoryState.targetIndices[categoryTargetIndex];
					if (sourceTargetIndex >= morphTargetNames.size()) {

						continue;

					}

					const auto targetIterator = std::find(
						subMesh.morphTargetNames.begin(),
						subMesh.morphTargetNames.end(),
						morphTargetNames[sourceTargetIndex]);
					if (targetIterator == subMesh.morphTargetNames.end()) {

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

			if (morphConstants.activeTargetCount > 0) {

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

	/// <summary>
	/// Sub Meshを描画する。
	/// </summary>
	/// <param name="subMesh">Material解決対象SubMesh</param>
	/// <param name="material">割り当てまたは更新するMaterial Resource</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
	/// <param name="morphTargetNames">Modelが保持するMorph Target名一覧</param>
	/// <param name="morphPlayback">保持・復元するMorph Playback状態</param>
	void DrawSubMesh(
		const SubMesh& subMesh,
		const Material& material,
		bool useSkinning,
		bool useInstancing,
		const std::vector<std::string>& morphTargetNames,
		const MorphPlaybackState& morphPlayback) {

		const BlendMode drawBlendMode = m_renderMode == RenderMode::Normal ? BlendMode::Opaque : material.blendMode;
		ID3D12PipelineState* pipelineState = ResolveModelPipelineState(
			material,
			useSkinning,
			useInstancing,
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
		m_materialConstants.Bind(m_commandList.Get(), material.constants);
		if (useSkinning) {

			SetMorphTargetConstants(subMesh, morphTargetNames, morphPlayback);

		}

		m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

	}

	/// <summary>
	/// 固定MeshのGroupをPassの近い側から並べ、画面外だけのGroupを外す。
	/// </summary>
	/// <param name="shadow">Lightの範囲を使うか</param>
	/// <returns>描くGroupのIndex一覧</returns>
	std::vector<UINT> VisibleInstanceGroups(bool shadow) const {

		std::vector<UINT> result;
		for (UINT index = 0; index < m_instancedModelGroups.size(); ++index) {

			const auto& group = m_instancedModelGroups[index];
			if (!group.instances.empty() && (!group.visibility.IsPrepared() || !group.visibility.Ranges(shadow, m_shadowCascadeIndex).empty())) {

				result.push_back(index);

			}

		}
		const auto depth = [&](UINT index) {

			const auto& visibility = m_instancedModelGroups[index].visibility;
			return visibility.IsPrepared() ? visibility.Ranges(shadow, m_shadowCascadeIndex).front().depth : -std::numeric_limits<float>::max();

		};
		std::sort(result.begin(), result.end(), [&](UINT left, UINT right) {

			return depth(left) != depth(right) ? depth(left) < depth(right) : left < right;

		});
		return result;

	}
	/// <summary>
	/// 可視個体の連続範囲だけを固定Instance Bufferから描く。
	/// </summary>
	/// <param name="group">描画条件と可視範囲</param>
	/// <param name="subMesh">描くMesh</param>
	/// <param name="shadow">Lightの可視範囲を使うか</param>
	void DrawVisibleInstances(const InstancedModelGroup& group, const SubMesh& subMesh, bool shadow) {

		if (!group.visibility.IsPrepared()) {

			m_commandList->DrawIndexedInstanced(subMesh.indexCount, static_cast<UINT>(group.instances.size()), subMesh.startIndex, 0, 0);
			return;

		}
		for (const auto& range : group.visibility.Ranges(shadow, m_shadowCascadeIndex)) {

			m_commandList->DrawIndexedInstanced(subMesh.indexCount, range.count, subMesh.startIndex, 0, range.first);

		}

	}
	/// <summary>
	/// Instanced Shadow Passを描画する。
	/// </summary>
	void DrawInstancedShadowPass() {

		if (m_instancedModelGroups.empty()) {

			return;

		}

		if (!m_gpuInstancingEnabled) {

			DrawNonInstancedShadowPass();
			return;

		}

		for (UINT groupIndex : VisibleInstanceGroups(true)) {

			const InstancedModelGroup& group = m_instancedModelGroups[groupIndex];
			if (group.instances.empty()) {

				continue;

			}

			D3D12_VERTEX_BUFFER_VIEW vertexBufferViews[] = {
				m_vertexBufferView,
				group.hasNonOpaqueSubMeshes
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
			if (group.useSkinning) {

				m_commandList->SetGraphicsRootConstantBufferView(
					8,
					group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			m_commandList->IASetVertexBuffers(0, _countof(vertexBufferViews), vertexBufferViews);

			for (const InstancedSubMeshDrawItem& drawItem : m_shadowInstancedDrawItems) {

				if (drawItem.groupIndex != groupIndex) {

					continue;

				}

				const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];
				BindShadowMaterial(ResolveMaterial(group, subMesh), group.useSkinning, true);
				if (group.useSkinning) {

					SetMorphTargetConstants(
						subMesh,
						group.morphTargetNames,
						group.morphPlayback);

				}
				DrawVisibleInstances(group, subMesh, true);

			}

		}

		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

	}

	/// <summary>
	/// 通常描画と同じAlpha閾値とTextureを影の切り抜きへ渡す。
	/// </summary>
	/// <param name="material">解決済みの描画Material</param>
	/// <param name="skinning">骨変形を使うか</param>
	/// <param name="instancing">Instance用の頂点入力を使うか</param>
	void BindShadowMaterial(const Material& material, bool skinning, bool instancing) {

		// 固定Meshは通常描画と同じ前面だけを使い、葉だけAlphaを切り抜く。
		const bool alphaCutout = material.constants.alphaCutoff > 0;
		ID3D12PipelineState* pipeline = skinning
			? (instancing ? m_pipelineStateManager.GetSkinnedInstancedShadowPipelineState(alphaCutout) : m_pipelineStateManager.GetSkinnedShadowPipelineState(alphaCutout))
			: (instancing ? m_pipelineStateManager.GetInstancedShadowPipelineState(alphaCutout) : m_pipelineStateManager.GetShadowPipelineState(alphaCutout));
		m_commandList->SetPipelineState(pipeline);

		m_commandList->SetGraphicsRootDescriptorTable(1, m_textures[material.baseTextureIndex].srvGpuHandle);
		m_materialConstants.Bind(m_commandList.Get(), material.constants);

	}

	/// <summary>
	/// Instanced Model Passを描画する。
	/// </summary>
	/// <param name="receivesDecals">投影を受ける配置群を描くか</param>
	void DrawInstancedModelPass(bool receivesDecals) {

		if (m_instancedModelGroups.empty()) {

			return;

		}

		if (!m_gpuInstancingEnabled) {

			DrawNonInstancedModelPass(BlendMode::Opaque, receivesDecals);
			return;

		}

		for (UINT groupIndex : VisibleInstanceGroups(false)) {

			const InstancedModelGroup& group = m_instancedModelGroups[groupIndex];
			if (group.instances.empty() || group.receivesDecals != receivesDecals) {

				continue;

			}

			D3D12_VERTEX_BUFFER_VIEW vertexBufferViews[] = {
				m_vertexBufferView,
				group.hasNonOpaqueSubMeshes
					? group.instanceBufferViews[m_frameIndex]
					: group.instanceBufferView
			};

			m_commandList->SetGraphicsRootConstantBufferView(
				0,
				group.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
			if (group.useSkinning) {

				m_commandList->SetGraphicsRootConstantBufferView(
					8,
					group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			m_commandList->IASetVertexBuffers(0, _countof(vertexBufferViews), vertexBufferViews);

			for (const InstancedSubMeshDrawItem& drawItem : m_opaqueInstancedDrawItems) {

				if (drawItem.groupIndex != groupIndex) {

					continue;

				}

				const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];
				const Material& material = ResolveMaterial(group, subMesh);
				const BlendMode drawBlendMode = m_renderMode == RenderMode::Normal ? BlendMode::Opaque : material.blendMode;
				ID3D12PipelineState* pipelineState = ResolveModelPipelineState(
					material,
					group.useSkinning,
					true,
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
				m_materialConstants.Bind(m_commandList.Get(), material.constants);
				if (group.useSkinning) {

					SetMorphTargetConstants(
						subMesh,
						group.morphTargetNames,
						group.morphPlayback);

				}
				DrawVisibleInstances(group, subMesh, false);

			}

		}

		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

	}

	/// <summary>
	/// Non Opaque Instanced Model Passを描画する。
	/// </summary>
	void DrawNonOpaqueInstancedModelPass() {

		if (m_nonOpaqueInstancedDrawItems.empty()) {

			return;

		}

		if (!m_gpuInstancingEnabled) {

			DrawNonInstancedModelPass(BlendMode::Transparent);
			return;

		}

		for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex) {

			const InstancedModelGroup& group = m_instancedModelGroups[groupIndex];
			if (group.instances.empty() || !group.hasNonOpaqueSubMeshes) {

				continue;

			}

			D3D12_VERTEX_BUFFER_VIEW vertexBufferViews[] = {
				m_vertexBufferView,
				group.instanceBufferViews[m_frameIndex]
			};

			m_commandList->SetGraphicsRootConstantBufferView(
				0,
				group.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
			if (group.useSkinning) {

				m_commandList->SetGraphicsRootConstantBufferView(
					8,
					group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			m_commandList->IASetVertexBuffers(0, _countof(vertexBufferViews), vertexBufferViews);

			for (const InstancedSubMeshDrawItem& drawItem : m_nonOpaqueInstancedDrawItems) {

				if (drawItem.groupIndex != groupIndex) {

					continue;

				}

				const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];
				const Material& material = ResolveMaterial(group, subMesh);
				const BlendMode drawBlendMode =
					m_renderMode == RenderMode::Normal ? BlendMode::Opaque : material.blendMode;
				ID3D12PipelineState* pipelineState = ResolveModelPipelineState(
					material,
					group.useSkinning,
					true,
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
				m_materialConstants.Bind(m_commandList.Get(), material.constants);
				if (group.useSkinning) {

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

	/// <summary>
	/// Non Instanced Shadow Passを描画する。
	/// </summary>
	void DrawNonInstancedShadowPass() {

		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

		for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex) {

			const InstancedModelGroup& group = m_instancedModelGroups[groupIndex];
			ID3D12PipelineState* pipelineState = group.useSkinning
				? m_pipelineStateManager.GetSkinnedShadowPipelineState()
				: m_pipelineStateManager.GetShadowPipelineState();
			m_commandList->SetPipelineState(pipelineState);

			for (size_t instanceIndex = 0; instanceIndex < group.instances.size(); ++instanceIndex) {

				if (!group.visibility.Contains(instanceIndex, true, m_shadowCascadeIndex)) {

					continue;

				}

				m_commandList->SetGraphicsRootConstantBufferView(
					0,
					group.nonInstancedConstantBuffers[instanceIndex][m_frameIndex]->GetGPUVirtualAddress());
				if (group.useSkinning) {

					m_commandList->SetGraphicsRootConstantBufferView(
						8,
						group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

				}

				for (const InstancedSubMeshDrawItem& drawItem : m_shadowInstancedDrawItems) {

					if (drawItem.groupIndex != groupIndex) {

						continue;

					}

					const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];
					BindShadowMaterial(ResolveMaterial(group, subMesh), group.useSkinning, false);
					if (group.useSkinning) {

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

	/// <summary>
	/// Non Instanced Model Passを描画する。
	/// </summary>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <param name="receivesDecals">不透明面の受信設定。透過面では使わない</param>
	void DrawNonInstancedModelPass(BlendMode blendMode, bool receivesDecals = true) {

		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
		const std::vector<InstancedSubMeshDrawItem>& drawItems =
			blendMode == BlendMode::Opaque
			? m_opaqueInstancedDrawItems
			: m_nonOpaqueInstancedDrawItems;

		for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex) {

			const InstancedModelGroup& group = m_instancedModelGroups[groupIndex];
			if (blendMode == BlendMode::Opaque && group.receivesDecals != receivesDecals) {

				continue;

			}

			for (size_t instanceIndex = 0; instanceIndex < group.instances.size(); ++instanceIndex) {

				if (!group.visibility.Contains(instanceIndex, false)) {

					continue;

				}

				m_commandList->SetGraphicsRootConstantBufferView(
					0,
					group.nonInstancedConstantBuffers[instanceIndex][m_frameIndex]->GetGPUVirtualAddress());
				if (group.useSkinning) {

					m_commandList->SetGraphicsRootConstantBufferView(
						8,
						group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

				}

				for (const InstancedSubMeshDrawItem& drawItem : drawItems) {

					if (drawItem.groupIndex != groupIndex) {

						continue;

					}

					const SubMesh& subMesh = m_subMeshes[drawItem.subMeshIndex];

					DrawSubMesh(
						subMesh,
						ResolveMaterial(group, subMesh),
						group.useSkinning,
						true,
						group.morphTargetNames,
						group.morphPlayback);

				}

			}

		}

	}

	/// <summary>
	/// Fullscreen Passを描画する。
	/// </summary>
	void DrawFullscreenPass() {

		MaterialConstants fullscreenConstants{};
		if (!m_bloomEnabled) {

			m_commandList->SetPipelineState(m_pipelineStateManager.GetFullscreenPipelineState());
			m_commandList->SetGraphicsRootDescriptorTable(1, m_sceneColorSrvGpuHandle);
			m_materialConstants.Bind(m_commandList.Get(), fullscreenConstants);
			DrawFullscreenQuad();
			return;

		}

		fullscreenConstants.diffuseColor[0] = m_bloomStrength;
		m_commandList->SetPipelineState(m_pipelineStateManager.GetBloomCompositePipelineState());
		m_commandList->SetGraphicsRootDescriptorTable(1, m_sceneColorSrvGpuHandle);
		m_commandList->SetGraphicsRootDescriptorTable(2, m_bloomVerticalBlurSrvGpuHandle);
		m_materialConstants.Bind(m_commandList.Get(), fullscreenConstants);
		DrawFullscreenQuad();

	}

	/// <summary>
	/// Post Process Stackを描画する。
	/// </summary>
	void DrawPostProcessStack() {

		MaterialConstants compositeConstants{};
		ID3D12PipelineState* compositePipelineState =
			m_pipelineStateManager.GetFullscreenPipelineState();
		D3D12_GPU_DESCRIPTOR_HANDLE secondSource{};
		if (m_bloomEnabled) {

			compositeConstants.diffuseColor[0] = m_bloomStrength;
			compositePipelineState =
				m_pipelineStateManager.GetBloomCompositePipelineState();
			secondSource = m_bloomVerticalBlurSrvGpuHandle;

		}
		DrawPostEffectPass(
			m_postProcessFirstTexture.Get(),
			m_postProcessFirstRtvHandle,
			compositePipelineState,
			m_sceneColorSrvGpuHandle,
			secondSource,
			compositeConstants);

		bool sourceIsFirst = true;
		for (const PostProcessRuntime& postProcess : m_postProcess) {

			ID3D12Resource* target = sourceIsFirst
				? m_postProcessSecondTexture.Get()
				: m_postProcessFirstTexture.Get();
			const D3D12_CPU_DESCRIPTOR_HANDLE targetRtv = sourceIsFirst
				? m_postProcessSecondRtvHandle
				: m_postProcessFirstRtvHandle;
			const D3D12_GPU_DESCRIPTOR_HANDLE sourceSrv = sourceIsFirst
				? m_postProcessFirstSrvGpuHandle
				: m_postProcessSecondSrvGpuHandle;
			DrawPostEffectPass(
				target,
				targetRtv,
				postProcess.pipelineState.Get(),
				sourceSrv,
				{},
				postProcess.constants);
			sourceIsFirst = !sourceIsFirst;

		}

			const D3D12_GPU_DESCRIPTOR_HANDLE finalSourceSrv = sourceIsFirst
				? m_postProcessFirstSrvGpuHandle
				: m_postProcessSecondSrvGpuHandle;
			// DrawPostEffectPassは出力先をPostProcess Textureへ切り替える。
			// 最終結果をBackBufferへ戻す前にRTVを明示的にBindし直す。
			D3D12_CPU_DESCRIPTOR_HANDLE backBufferRtvHandle = GetCurrentBackBufferRtvHandle();
			m_commandList->OMSetRenderTargets(1, &backBufferRtvHandle, FALSE, nullptr);
			MaterialConstants copyConstants{};
			m_commandList->SetPipelineState(m_pipelineStateManager.GetFullscreenPipelineState());
		m_commandList->SetGraphicsRootDescriptorTable(1, finalSourceSrv);
		m_materialConstants.Bind(m_commandList.Get(), copyConstants);
		DrawFullscreenQuad();

	}

	/// <summary>
	/// Fullscreen Quadを描画する。
	/// </summary>
	/// <param name="scissor">部分描画の矩形。nullは全画面</param>
	void DrawFullscreenQuad(const D3D12_RECT* scissor = nullptr) {

		m_commandList->IASetVertexBuffers(0, 0, nullptr);
		m_commandList->IASetIndexBuffer(nullptr);
		m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
		m_commandList->RSSetViewports(1, &m_viewport);
		m_commandList->RSSetScissorRects(1, scissor != nullptr ? scissor : &m_scissorRect);
		m_commandList->DrawInstanced(6, 1, 0, 0);

	}

	/// <summary>
	/// 同一Import Modelの表示Poseを固定先へ複写する。
	/// </summary>
	/// <param name="destinationId">SwayとInstancingを使用しない固定先</param>
	/// <param name="sourceId">取得元のRuntime ID</param>
	void CopyModelPoseFrom(std::uint64_t destinationId, std::uint64_t sourceId) {

		RuntimeModelDefinition& destination = FindRuntimeModelDefinition(destinationId);
		const RuntimeModelDefinition& source = FindRuntimeModelDefinition(sourceId);
		if (destinationId == sourceId || destination.settings.modelKey != source.settings.modelKey ||
			destination.settings.useInstancing || source.settings.useInstancing ||
			!destination.settings.useSkinning || !source.settings.useSkinning ||
			destination.settings.useSway || destination.settings.physics.bodyType != PhysicsBodyType::None) {

			throw std::invalid_argument("Pose copy requires matching skinned models and a distinct non-physical, non-instanced destination without sway.");

		}
		// 初回生成・再構築を済ませてから、物理を反映済みの表示Bone行列を取得する。
		RebuildModelResourcesIfNeeded();
		auto findInstance = [this](std::uint64_t id) -> ModelInstance& {

			const auto iterator = std::find_if(m_modelInstances.begin(), m_modelInstances.end(),
				[id](const ModelInstance& model) {

					return model.runtimeId == id;

				});
			if (iterator == m_modelInstances.end()) {

				throw std::invalid_argument("Pose copy model instance was not found.");

			}
			return *iterator;

		};
		const ModelInstance& sourceModel = findInstance(sourceId);
		ModelInstance& destinationModel = findInstance(destinationId);
		if (sourceModel.visual.poseFrozen) {

			destination.visual.frozenPose = sourceModel.visual.frozenPose;

		}
		else {

			BuildSkinningConstantBuffer(sourceModel, destination.visual.frozenPose);

		}
		destination.visual.poseFrozen = true;
		destinationModel.visual = destination.visual;
		// Morphも固定し、再構築後も同じShapeを維持する。
		destination.morphRequests = source.morphRequests;
		destination.independentMorphs = source.independentMorphs;
		destinationModel.morphPlayback = sourceModel.morphPlayback;

	}
	/// <summary>
	/// 全SlotのMaterialをResource再構築なしで設定する。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="materialId">Material ID。0で解除</param>
	void SetModelMaterialForAllSlots(std::uint64_t modelId, std::uint64_t materialId) {

		RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
		if (definition.settings.useInstancing) {

			throw std::invalid_argument("All-slot Material override requires a non-instanced model.");

		}
		if (materialId != 0) {

			const RuntimeMaterialResource& material = FindRuntimeMaterial(materialId);
			if (!material.customShader && CoreUtilities::ToLowerAscii(material.builtinShader) != "phong") {

				throw std::invalid_argument("Model Material requires Phong or a custom Model PixelShader.");

			}

		}
		definition.visual.allSlotsMaterialId = materialId;
		for (ModelInstance& model : m_modelInstances) {

			if (model.runtimeId == modelId) {

				model.visual.allSlotsMaterialId = materialId;

			}

		}
		if (!m_modelInstances.empty()) {

			CreateDrawItemLists();

		}

	}
	/// <summary>
	/// 指定した元SlotをこのModel Instanceだけ非表示にする。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="slots">非表示にする元Slot名</param>
	void SetModelHiddenSourceSlots(std::uint64_t modelId, const std::vector<std::string>& slots) {

		RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
		if (definition.settings.useInstancing) {

			throw std::invalid_argument("Hidden source slots require a non-instanced model.");

		}
		definition.visual.hiddenSourceSlots.clear();
		for (const std::string& slot : slots) {

			definition.visual.hiddenSourceSlots.insert(CoreUtilities::ToLowerAscii(slot));

		}
		for (ModelInstance& model : m_modelInstances) {

			if (model.runtimeId == modelId) {

				model.visual.hiddenSourceSlots = definition.visual.hiddenSourceSlots;

			}

		}
		if (!m_modelInstances.empty()) {

			CreateDrawItemLists();

		}

	}
	/// <summary>
	/// 非Instanced Modelの描画層を設定する。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="renderLayer">Sceneまたは画面効果後</param>
	void SetModelRenderLayer(std::uint64_t modelId, CoreRenderLayer renderLayer) {

		RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
		if (definition.settings.useInstancing) {

			throw std::invalid_argument("Render layer requires a non-instanced model.");

		}
		definition.visual.renderLayer = renderLayer;
		for (ModelInstance& model : m_modelInstances) {

			if (model.runtimeId == modelId) {

				model.visual.renderLayer = renderLayer;

			}

		}
		if (!m_modelInstances.empty()) {

			CreateDrawItemLists();

		}

	}
	/// <summary>
	/// 受信設定を保持し、通常Modelは即時、Instanced Modelは次の再構築で描画群を分ける。
	/// </summary>
	/// <param name="modelId">対象Model ID</param>
	/// <param name="receivesDecals">投影を受けるか</param>
	void SetModelReceivesDecals(std::uint64_t modelId, bool receivesDecals) {

		RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
		if (definition.visual.receivesDecals == receivesDecals) {

			return;

		}
		definition.visual.receivesDecals = receivesDecals;
		for (ModelInstance& model : m_modelInstances) {

			if (model.runtimeId == modelId) {

				model.visual.receivesDecals = receivesDecals;

			}

		}
		if (definition.settings.useInstancing) {

			// 異なる受信設定を同じDrawへ混ぜない。毎Frameでなく設定変更時だけ再構築する。
			m_modelResourcesDirty = true;

		}

	}
	/// <summary>
	/// 共有Materialを触らずInstance固有の色・Alpha・合成を設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="tint">RGB倍率とAlpha倍率</param>
	/// <param name="blendMode">Instance固有の合成方法</param>
	void SetModelTintOverride(std::uint64_t modelId, const DirectX::XMFLOAT4& tint, CoreBlendMode blendMode) {

		RuntimeModelDefinition& definition = FindRuntimeModelDefinition(modelId);
		if (definition.settings.useInstancing) {

			throw std::invalid_argument("Per-model tint requires a non-instanced model.");

		}
		const bool changePass = !definition.visual.tintEnabled ||
			definition.visual.blendMode != static_cast<BlendMode>(blendMode);
		definition.visual.tintEnabled = true;
		definition.visual.tint = tint;
		definition.visual.blendMode = static_cast<BlendMode>(blendMode);
		for (ModelInstance& model : m_modelInstances) {

			if (model.runtimeId == modelId) {

				model.visual.tintEnabled = true;
				model.visual.tint = tint;
				model.visual.blendMode = definition.visual.blendMode;

			}

		}
		if (changePass && !m_modelInstances.empty()) {

			CreateDrawItemLists();

		}

	}

	/// <summary>
	/// 固定Pose以外のAnimationを進める。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateAnimations(double deltaSeconds) {

		for (ModelInstance& model : m_modelInstances) {

			if (!model.visual.poseFrozen) {

				UpdateAnimationPlayback(model, deltaSeconds);

			}

		}

		for (InstancedModelGroup& group : m_instancedModelGroups) {

			UpdateAnimationPlayback(group, deltaSeconds);

		}

	}

		/// <summary>
		/// Tearing Enabledかどうかを確認する。
	/// </summary>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsTearingEnabled() const{

		return !m_vsyncEnabled && m_tearingSupported;

	}

		/// <summary>
		/// 所有するResourceを終了処理して解放する。
	/// </summary>
	void Shutdown() {

		if (m_commandQueue != nullptr && m_fence != nullptr && m_fenceEvent != nullptr &&
			SUCCEEDED(m_device->GetDeviceRemovedReason())) {

			WaitForGpu();

		}

			// GPUが使い終わった後で、Effekseerが持つTexture・Pipelineを解放する。
			m_effekseer.Shutdown();
			m_debugUi.Shutdown();
			m_spriteRenderer.Shutdown();
			UnmapConstantBuffers();
			ReleaseModelPhysics();

		if (m_fenceEvent != nullptr) {

			CloseHandle(m_fenceEvent);
			m_fenceEvent = nullptr;

		}

	}

	/// <summary>
	/// Effekseer Systemを参照する。所有権はRendererに残る。
	/// </summary>
	/// <returns>Effekseer Systemへの参照</returns>
	EffekseerSystem& Effekseer() {

		return m_effekseer;

	}

private:
	/// <summary>
	/// Runtime Model Definitionを検索する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <returns>検索したRuntime Model Definitionを返す。</returns>
	RuntimeModelDefinition& FindRuntimeModelDefinition(std::uint64_t modelId) {

		const auto iterator = std::find_if(
			m_runtimeModelDefinitions.begin(),
			m_runtimeModelDefinitions.end(),
			[modelId](const RuntimeModelDefinition& definition) {

				return definition.id == modelId;

			});
		if (iterator == m_runtimeModelDefinitions.end()) {

			throw std::runtime_error("Model resource was not found.");

		}
		return *iterator;

	}

	/// <summary>
	/// Runtime Materialを検索する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <returns>検索したRuntime Materialを返す。</returns>
	RuntimeMaterialResource& FindRuntimeMaterial(std::uint64_t materialId) {

		const auto iterator = std::find_if(
			m_runtimeMaterials.begin(),
			m_runtimeMaterials.end(),
			[materialId](const RuntimeMaterialResource& material) {

				return material.id == materialId;

			});
		if (iterator == m_runtimeMaterials.end()) {

			throw std::runtime_error("Material resource was not found.");

		}
		return *iterator;

	}

	/// <summary>
	/// Runtime Materialを検索する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <returns>検索したRuntime Materialを返す。</returns>
	const RuntimeMaterialResource& FindRuntimeMaterial(std::uint64_t materialId) const{

		const auto iterator = std::find_if(
			m_runtimeMaterials.begin(),
			m_runtimeMaterials.end(),
			[materialId](const RuntimeMaterialResource& material) {

				return material.id == materialId;

			});
		if (iterator == m_runtimeMaterials.end()) {

			throw std::runtime_error("Material resource was not found.");

		}
		return *iterator;

	}

	/// <summary>
	/// Materialを設定値や登録情報から解決する。
	/// </summary>
	/// <param name="source">変換または再生元となるSource Resource</param>
	/// <param name="subMesh">Material解決対象SubMesh</param>
	/// <returns>解決したMaterialを返す。</returns>
	template<typename RenderSource>
	const Material& ResolveMaterial(
		const RenderSource& source,
		const SubMesh& subMesh) const{

		if (subMesh.materialIndex < source.materialStart ||
			subMesh.materialIndex >= source.materialStart + source.materialCount) {

			throw std::runtime_error("SubMesh Material Slot is out of range.");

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

	/// <summary>
	/// Instance固有の色・Alpha・合成を描画用のMaterialコピーへ適用する。
	/// </summary>
	/// <param name="model">描画対象Instance</param>
	/// <param name="subMesh">Material Slotを持つSubMesh</param>
	/// <returns>共有Assetを変更しない描画用Material</returns>
	Material ResolveMaterial(const ModelInstance& model, const SubMesh& subMesh) const {

		Material material = model.visual.allSlotsMaterialId != 0
			? FindRuntimeMaterial(model.visual.allSlotsMaterialId).material
			: ResolveMaterial<ModelInstance>(model, subMesh);
		// 元のSlotを判定し、透明面や指定された発光・顔の部位へ演出を重ねない。
		const Material& surface = model.visual.allSlotsMaterialId != 0
			? ResolveMaterial<ModelInstance>(model, subMesh)
			: m_materials[subMesh.materialIndex];
		if ((material.inheritSurface && !surface.visible)
			|| (material.opaqueSurfaceOnly && surface.blendMode != BlendMode::Opaque)
			|| material.excludedSourceSlots.contains(m_materials[subMesh.materialIndex].sourceSlotName)
			|| model.visual.hiddenSourceSlots.contains(m_materials[subMesh.materialIndex].sourceSlotName)) {

			material.visible = false;

		}
		if (material.inheritSurface) {

			// 全Slotの演出は下位Slot指定を引き継ぎ、Slot単独の演出はImport値を引き継ぐ。
			const Material& source = model.visual.allSlotsMaterialId != 0
				? ResolveMaterial<ModelInstance>(model, subMesh)
				: m_materials[subMesh.materialIndex];
			material.baseTexturePath = source.baseTexturePath;
			material.baseTextureIndex = source.baseTextureIndex;
			for (UINT index = 0; index < 4; ++index) {

				material.constants.diffuseColor[index] *= source.constants.diffuseColor[index];

			}

		}
		if (model.visual.tintEnabled) {

			const auto& tint = model.visual.tint;
			const float components[] = { tint.x, tint.y, tint.z };
			for (UINT index = 0; index < 3; ++index) {

				material.constants.diffuseColor[index] *= components[index];
				material.constants.shadeColor[index] *= components[index];
				material.constants.emissiveColor[index] *= components[index];

			}
			material.constants.diffuseColor[3] *= tint.w;
			material.blendMode = model.visual.blendMode;

		}
		if (model.visual.renderLayer == CoreRenderLayer_AfterPostProcess && material.blendMode == BlendMode::Opaque) {

			material.blendMode = BlendMode::Transparent;

		}
		return material;

	}

	/// <summary>
	/// Model Pipeline Stateを設定値や登録情報から解決する。
	/// </summary>
	/// <param name="material">割り当てまたは更新するMaterial Resource</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
	/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
	/// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
	ID3D12PipelineState* ResolveModelPipelineState(
		const Material& material,
		bool useSkinning,
		bool useInstancing,
		BlendMode blendMode) {

		if (material.customShaderPath.empty()) {

			if (useSkinning && useInstancing) {

				return m_pipelineStateManager.GetSkinnedInstancedPipelineState(
					m_renderMode,
					blendMode);

			}
			if (useSkinning) {

				return m_pipelineStateManager.GetSkinnedPipelineState(m_renderMode, blendMode);

			}
			if (useInstancing) {

				return m_pipelineStateManager.GetInstancedPipelineState(m_renderMode, blendMode);

			}
			return m_pipelineStateManager.GetPipelineState(m_renderMode, blendMode);

		}

		const std::string cacheKey =
			CoreUtilities::PathToUtf8(material.customShaderPath) +
			"|" + (useSkinning ? "S" : "N") +
			"|" + (useInstancing ? "I" : "N") +
			"|" + std::to_string(static_cast<int>(blendMode));
		const auto cached = m_customModelPipelineStates.find(cacheKey);
		if (cached != m_customModelPipelineStates.end()) {

			return cached->second.Get();

		}

		const std::vector<std::uint8_t> pixelShader =
			FileLoader::LoadBinaryFile(material.customShaderPath);
		ComPtr<ID3D12PipelineState> pipelineState =
			m_pipelineStateManager.CreateCustomModelPipelineState(
				pixelShader.data(),
				pixelShader.size(),
				useSkinning,
				useInstancing,
				blendMode);
		ID3D12PipelineState* result = pipelineState.Get();
		m_customModelPipelineStates.emplace(cacheKey, std::move(pipelineState));
		return result;

	}


	/// <summary>
	/// FullscreenのPSOを初回だけ作り、以降はCacheから返す。
	/// </summary>
	/// <param name="material">対象Material</param>
	/// <param name="decal">MaterialのAlpha / 加算合成で投影するか</param>
	/// <param name="hdrTarget">投影のHDR / LDR出力形式</param>
	/// <returns>Cacheが所有するPSO</returns>
	ComPtr<ID3D12PipelineState> ResolveFullscreenPipelineState(const RuntimeMaterialResource& material, bool decal = false, bool hdrTarget = false) {

		if (!material.customShader) {

			if (CoreUtilities::ToLowerAscii(material.builtinShader) != "fullscreen") {

				throw std::invalid_argument("Fullscreen preparation requires Fullscreen or custom PixelShader.");

			}
			ComPtr<ID3D12PipelineState> pipeline;
			pipeline = m_pipelineStateManager.GetFullscreenPipelineState();
			return pipeline;

		}
		const std::string key = CoreUtilities::PathToUtf8(material.customShaderPath) + (decal ? ":decal:" + std::to_string(static_cast<int>(material.material.blendMode)) + (hdrTarget ? ":hdr" : ":ldr") : ":opaque");
		const auto cached = m_customFullscreenPipelineStates.find(key);
		if (cached != m_customFullscreenPipelineStates.end()) {

			return cached->second;

		}
		ComPtr<ID3D12PipelineState> pipeline = m_pipelineStateManager.CreateCustomFullscreenPipelineState(
			material.customPixelShader.data(), material.customPixelShader.size(), decal && hdrTarget, decal ? material.material.blendMode : BlendMode::Opaque);
		m_customFullscreenPipelineStates.emplace(key, pipeline);
		return pipeline;

	}

	/// <summary>
	/// PostProcess Stackを再構築する。
	/// </summary>
	void RebuildPostProcessStack() {

		m_postProcess.clear();
		m_postProcess.reserve(m_postProcessMaterialIds.size());
		for (std::uint64_t materialId : m_postProcessMaterialIds) {

			const RuntimeMaterialResource& material = FindRuntimeMaterial(materialId);
			PostProcessRuntime runtime;
			runtime.constants = material.material.constants;
			runtime.pixelShader = material.customPixelShader;
			runtime.pipelineState = ResolveFullscreenPipelineState(material);
			m_postProcess.push_back(std::move(runtime));

		}

	}

	/// <summary>
	/// Post Process If Usedを再構築する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	void RebuildPostProcessIfUsed(std::uint64_t materialId) {

		if (std::find(
			m_postProcessMaterialIds.begin(),
			m_postProcessMaterialIds.end(),
			materialId) != m_postProcessMaterialIds.end()) {

			RebuildPostProcessStack();

		}

	}

		/// <summary>
		/// Runtime Spriteを検索する。
		/// </summary>
		/// <param name="spriteId">対象SpriteのRuntime ID</param>
		/// <returns>検索したRuntime Spriteを返す。</returns>
		RuntimeSprite& FindRuntimeSprite(std::uint64_t spriteId) {

		const auto iterator = std::find_if(
			m_runtimeSprites.begin(),
			m_runtimeSprites.end(),
			[spriteId](const RuntimeSprite& sprite) { return sprite.id == spriteId; });
		if (iterator == m_runtimeSprites.end()) {

			throw std::runtime_error("Sprite resource was not found.");

		}
		return *iterator;

		}

		/// <summary>
		/// Runtime Fontを検索する。
		/// </summary>
		/// <param name="fontId">対象FontのRuntime ID</param>
		/// <returns>検索したRuntime Fontを返す。</returns>
		const RuntimeFont& FindRuntimeFont(std::uint64_t fontId) const{

			const auto iterator = std::find_if(
				m_runtimeFonts.begin(),
				m_runtimeFonts.end(),
				[fontId](const RuntimeFont& font) { return font.id == fontId; });
			if (iterator == m_runtimeFonts.end()) {

				throw std::runtime_error("Font resource was not found.");

			}
			return *iterator;

		}

		/// <summary>
		/// Runtime Textを検索する。
		/// </summary>
		/// <param name="textId">対象TextのRuntime ID</param>
		/// <returns>検索したRuntime Textを返す。</returns>
		RuntimeText& FindRuntimeText(std::uint64_t textId) {

			const auto iterator = std::find_if(
				m_runtimeTexts.begin(),
				m_runtimeTexts.end(),
				[textId](const RuntimeText& text) { return text.id == textId; });
			if (iterator == m_runtimeTexts.end()) {

				throw std::runtime_error("Text resource was not found.");

			}
			return *iterator;

		}

			/// <summary>
			/// Text Dataを検証する。
			/// </summary>
			/// <param name="textData">Textへ適用する描画Data</param>
			static void ValidateTextData(const CoreTextData& textData) {

			const std::array<float, 8> values = {
				textData.position[0],
				textData.position[1],
				textData.color[0],
				textData.color[1],
				textData.color[2],
				textData.color[3],
				textData.fontSize,
				textData.layer
			};
			if (std::any_of(values.begin(), values.end(), [](float value) {

				return !std::isfinite(value);

			}) ||
				textData.fontSize <= 0.0f ||
				textData.alignment < CoreTextHorizontalAlignment_Left ||
				textData.alignment > CoreTextHorizontalAlignment_Right) {

				throw std::invalid_argument("Text settings are invalid.");

			}

		}

		/// <summary>
		/// GPU Model再構築前にAnimation時刻などRuntime Playback状態を定義Mapへ退避する。
		/// </summary>
		void CaptureModelRuntimeState() {

			// Animationの経過時間は毎Frame ModelInstance側で進むため、
			// Runtime IDでDefinitionへ戻してからGPU Resourceを破棄する。
			for (const ModelInstance& model : m_modelInstances) {

				auto definitionIterator = std::find_if(
					m_runtimeModelDefinitions.begin(),
					m_runtimeModelDefinitions.end(),
					[&model](const RuntimeModelDefinition& definition) {

						return definition.id == model.runtimeId;

					});
				if (definitionIterator != m_runtimeModelDefinitions.end()) {

					definitionIterator->animationPlayback = model.animationPlayback;

				}

			}

		}

		/// <summary>
		/// Model Resources If Neededを再構築する。
		/// </summary>
		void RebuildModelResourcesIfNeeded() {

		// DirtyでないFrameはGPU待機を発生させず、そのまま描画を継続する。
		if (!m_modelResourcesDirty) {

			return;

			}
			CaptureModelRuntimeState();
			WaitForGpu();
			// Modelの非同期Load完了時はModel / Instance用Bufferだけを作り直す。
			// Particle Vertex / Constant BufferはFrame Resourceとして使い続ける。
			UnmapConstantBuffers(false);
			ReleaseModelPhysics();
			BeginResourceUploadBatch();
			CreateMeshBuffers(m_runtimeModelDefinitions);
			CreateDrawItemLists();
			CreateInstanceBuffers();
			CreateConstantBuffer();
			EndResourceUploadBatch();
			// 旧FrameのFenceは完了済みなので、現在のRuntime Resourceから参照されない
			// Path Textureを解放し、SRV Descriptor Slotを次回生成へ再利用する。
			CollectUnusedPathTexturesAfterGpuWait();
			InitializeModelPhysics();
			m_modelResourcesDirty = false;

	}

	/// <summary>
	/// Debug BuildでD3D12 Debug Layerを有効化する。
	/// </summary>
	void EnableDebugLayer() {

#ifdef _DEBUG
		ComPtr<ID3D12Debug> debugController;
		if (SUCCEEDED(D3D12GetDebugInterface(IID_PPV_ARGS(&debugController)))) {

			debugController->EnableDebugLayer();

		}
#endif

	}

	/// <summary>
	/// Factoryを生成する。
	/// </summary>
	void CreateFactory() {

#ifdef _DEBUG
		// DXGIのDebug版は「グラフィックス ツール」が入っていないPCでは作れないため、
		// 失敗した場合は通常のFactoryで続行し、Debug BuildでもGraphics Toolsを必須にしない。
		if (SUCCEEDED(CreateDXGIFactory2(DXGI_CREATE_FACTORY_DEBUG, IID_PPV_ARGS(&m_factory)))) {

			return;

		}
#endif

		ThrowIfFailed(CreateDXGIFactory2(0, IID_PPV_ARGS(&m_factory)), "CreateDXGIFactory2");

	}

	/// <summary>
	/// DXGI FactoryからVariable Refresh Rate Tearing対応可否を取得する。
	/// </summary>
	void CheckTearingSupport() {

		BOOL allowTearing = FALSE;

		if (SUCCEEDED(m_factory->CheckFeatureSupport(
			DXGI_FEATURE_PRESENT_ALLOW_TEARING,
			&allowTearing,
			sizeof(allowTearing)))) {

			m_tearingSupported = allowTearing == TRUE;

		}

	}

	/// <summary>
	/// Deviceを生成する。
	/// </summary>
	void CreateDevice() {

		for (UINT adapterIndex = 0; ; ++adapterIndex) {

			ComPtr<IDXGIAdapter4> adapter;
			if (FAILED(m_factory->EnumAdapterByGpuPreference(
				adapterIndex,
				DXGI_GPU_PREFERENCE_HIGH_PERFORMANCE,
				IID_PPV_ARGS(&adapter)))) {

				break;

			}

			DXGI_ADAPTER_DESC3 adapterDesc{};
			adapter->GetDesc3(&adapterDesc);

			if ((adapterDesc.Flags & DXGI_ADAPTER_FLAG3_SOFTWARE) != 0) {

				continue;

			}

			for (D3D_FEATURE_LEVEL featureLevel : FeatureLevels) {

				if (SUCCEEDED(D3D12CreateDevice(adapter.Get(), featureLevel, IID_PPV_ARGS(&m_device)))) {

					m_featureLevel = featureLevel;
					break;

				}

			}

			if (m_device != nullptr) {

				break;

			}

		}

		if (m_device == nullptr) {

			ComPtr<IDXGIAdapter> warpAdapter;
			ThrowIfFailed(m_factory->EnumWarpAdapter(IID_PPV_ARGS(&warpAdapter)), "EnumWarpAdapter");

			for (D3D_FEATURE_LEVEL featureLevel : FeatureLevels) {

				if (SUCCEEDED(D3D12CreateDevice(warpAdapter.Get(), featureLevel, IID_PPV_ARGS(&m_device)))) {

					m_featureLevel = featureLevel;
					break;

				}

			}

		}

		if (m_device == nullptr) {

			throw std::runtime_error("D3D12CreateDevice failed.");

		}

	}

	/// <summary>
	/// Command Queueを生成する。
	/// </summary>
	void CreateCommandQueue() {

		D3D12_COMMAND_QUEUE_DESC commandQueueDesc{};
		commandQueueDesc.Type = D3D12_COMMAND_LIST_TYPE_DIRECT;

		ThrowIfFailed(m_device->CreateCommandQueue(&commandQueueDesc, IID_PPV_ARGS(&m_commandQueue)), "CreateCommandQueue");

	}

	/// <summary>
	/// Swap Chainを生成する。
	/// </summary>
	/// <param name="hwnd">描画対象Win32 WindowのHWND</param>
	void CreateSwapChain(HWND hwnd) {

		DXGI_SWAP_CHAIN_DESC1 swapChainDesc{};
		swapChainDesc.Width = m_clientWidth;
		swapChainDesc.Height = m_clientHeight;
		swapChainDesc.Format = ColorBufferFormat;
		swapChainDesc.SampleDesc.Count = 1;
		swapChainDesc.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT;
		swapChainDesc.BufferCount = m_frameBufferCount;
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

	/// <summary>
	/// Render Target Viewsを生成する。
	/// </summary>
	void CreateRenderTargetViews() {

		D3D12_DESCRIPTOR_HEAP_DESC rtvHeapDesc{};
		rtvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_RTV;
		rtvHeapDesc.NumDescriptors = MaximumFrameBufferCount + 7;

		ThrowIfFailed(m_device->CreateDescriptorHeap(&rtvHeapDesc, IID_PPV_ARGS(&m_rtvHeap)), "CreateDescriptorHeap RTV");

		m_rtvDescriptorSize = m_device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_RTV);

		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();

		for (UINT i = 0; i < m_frameBufferCount; ++i) {

			ThrowIfFailed(m_swapChain->GetBuffer(i, IID_PPV_ARGS(&m_renderTargets[i])), "SwapChain GetBuffer");

			m_device->CreateRenderTargetView(m_renderTargets[i].Get(), nullptr, rtvHandle);
			rtvHandle.ptr += m_rtvDescriptorSize;

		}

	}

	/// <summary>
	/// Scene Color Textureを生成する。
	/// </summary>
	void CreateSceneColorTexture() {

		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		D3D12_RESOURCE_DESC resourceDesc{};
		resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
		resourceDesc.Alignment = 0;
		resourceDesc.Width = m_clientWidth;
		resourceDesc.Height = m_clientHeight;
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

	/// <summary>
	/// Bloom Texturesを生成する。
	/// </summary>
	void CreateBloomTextures() {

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

	/// <summary>
	/// Post Process Texturesを生成する。
	/// </summary>
	void CreatePostProcessTextures() {

		CreatePostEffectTexture(
			m_postProcessFirstTexture,
			m_postProcessFirstRtvHandle,
			m_postProcessFirstSrvGpuHandle,
			PostProcessFirstRtvIndex,
			PostProcessFirstSrvIndex,
			"CreateCommittedResource PostProcessFirstTexture",
			ColorBufferFormat);

		CreatePostEffectTexture(
			m_postProcessSecondTexture,
			m_postProcessSecondRtvHandle,
			m_postProcessSecondSrvGpuHandle,
			PostProcessSecondRtvIndex,
			PostProcessSecondSrvIndex,
			"CreateCommittedResource PostProcessSecondTexture",
			ColorBufferFormat);

	}

	/// <summary>
	/// SceneColorと同じHDR FormatのFog合成先を作る。
	/// </summary>
	void CreateFogColorTexture() {

		CreatePostEffectTexture(m_fogColorTexture, m_fogColorRtvHandle, m_fogColorSrvGpuHandle,
			FogColorRtvIndex, FogColorSrvIndex, "CreateCommittedResource FogColorTexture", SceneColorFormat);

	}

	/// <summary>
	/// Post Process Pipelinesを生成する。
	/// </summary>
	void CreatePostProcessPipelines() {

		m_postProcess.clear();

	}

	/// <summary>
	/// Post Effect Textureを生成する。
	/// </summary>
	/// <param name="texture">参照または描画対象Texture Resource</param>
	/// <param name="rtvHandle">操作対象rtvのOpaque Handle</param>
	/// <param name="srvGpuHandle">操作対象srvGpuのOpaque Handle</param>
	/// <param name="rtvIndex">rtvの0始まりIndex</param>
	/// <param name="srvIndex">srvの0始まりIndex</param>
	/// <param name="createResourceLabel">Resource生成失敗時に表示する診断名</param>
	/// <param name="format">変換または生成するDXGI / Pixel Format</param>
	void CreatePostEffectTexture(
		ComPtr<ID3D12Resource>& texture,
		D3D12_CPU_DESCRIPTOR_HANDLE& rtvHandle,
		D3D12_GPU_DESCRIPTOR_HANDLE& srvGpuHandle,
		UINT rtvIndex,
		UINT srvIndex,
		const char* createResourceLabel,
		DXGI_FORMAT format = SceneColorFormat) {

		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		D3D12_RESOURCE_DESC resourceDesc{};
		resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
		resourceDesc.Alignment = 0;
		resourceDesc.Width = m_clientWidth;
		resourceDesc.Height = m_clientHeight;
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

	/// <summary>
	/// Depth Bufferを生成する。
	/// </summary>
	void CreateDepthBuffer() {

		// DSVはDepthStencilViewのこと。
		// DepthBufferを描画時に使うためのViewを置くDescriptorHeapを作る。
		D3D12_DESCRIPTOR_HEAP_DESC dsvHeapDesc{};
		dsvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_DSV;
		dsvHeapDesc.NumDescriptors = 1;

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
		resourceDesc.Width = m_clientWidth;
		resourceDesc.Height = m_clientHeight;
		resourceDesc.DepthOrArraySize = 1;
		resourceDesc.MipLevels = 1;
		resourceDesc.Format = DXGI_FORMAT_R32_TYPELESS;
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
		D3D12_SHADER_RESOURCE_VIEW_DESC depthSrv{};
		depthSrv.Format = DXGI_FORMAT_R32_FLOAT;
		depthSrv.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
		depthSrv.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
		depthSrv.Texture2D.MipLevels = 1;
		auto depthCpu = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		depthCpu.ptr += static_cast<SIZE_T>(SceneDepthSrvIndex) * m_srvDescriptorSize;
		m_sceneDepthSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		m_sceneDepthSrvGpuHandle.ptr += static_cast<UINT64>(SceneDepthSrvIndex) * m_srvDescriptorSize;
		m_device->CreateShaderResourceView(m_depthBuffer.Get(), &depthSrv, depthCpu);
		// 後描画の投影が人物へ付かないよう、受信面の深度だけを同じ精度で保存する。
		resourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;
		ThrowIfFailed(m_device->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE, &resourceDesc,
			D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE, nullptr, IID_PPV_ARGS(&m_decalReceiverDepth)), "Create decal receiver depth");
		auto receiverCpu = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		receiverCpu.ptr += static_cast<SIZE_T>(DecalReceiverDepthSrvIndex) * m_srvDescriptorSize;
		m_decalReceiverDepthSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		m_decalReceiverDepthSrvGpuHandle.ptr += static_cast<UINT64>(DecalReceiverDepthSrvIndex) * m_srvDescriptorSize;
		m_device->CreateShaderResourceView(m_decalReceiverDepth.Get(), &depthSrv, receiverCpu);

	}

	/// <summary>
	/// Command Objectsを生成する。
	/// </summary>
	void CreateCommandObjects() {

		for (FrameContext& frameContext : m_frameContexts) {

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

		for (ResourceUploadContext& uploadContext : m_resourceUploadContexts) {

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

	/// <summary>
	/// Fenceを生成する。
	/// </summary>
	void CreateFence() {

		ThrowIfFailed(m_device->CreateFence(0, D3D12_FENCE_FLAG_NONE, IID_PPV_ARGS(&m_fence)), "CreateFence");

		m_nextFenceValue = 1;
		m_fenceEvent = CreateEvent(nullptr, FALSE, FALSE, nullptr);

		if (m_fenceEvent == nullptr) {

			throw std::runtime_error("CreateEvent failed.");

		}

	}

	/// <summary>
	/// Texture Descriptor Heapを生成する。
	/// </summary>
	void CreateTextureDescriptorHeap() {

		D3D12_DESCRIPTOR_HEAP_DESC srvHeapDesc{};
		srvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV;
		srvHeapDesc.NumDescriptors = MaxTextureCount;
		srvHeapDesc.Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE;

		ThrowIfFailed(m_device->CreateDescriptorHeap(&srvHeapDesc, IID_PPV_ARGS(&m_srvHeap)), "CreateDescriptorHeap SRV");

		m_srvDescriptorSize = m_device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV);

	}

	/// <summary>
	/// Shadow Mapを生成する。
	/// </summary>
	void CreateShadowMap() {

		auto srv = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		srv.ptr += static_cast<SIZE_T>(ShadowMapSrvIndex) * m_srvDescriptorSize;
		m_shadowMapSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		m_shadowMapSrvGpuHandle.ptr += static_cast<UINT64>(ShadowMapSrvIndex) * m_srvDescriptorSize;
		m_cascadedShadowMap.Initialize(m_device.Get(), m_shadowMapSize, srv);

	}

		/// <summary>
		/// Texture Descriptor Indexを未使用Poolから確保する。
		/// </summary>
		/// <returns>確保したTexture Descriptor Indexを返す。</returns>
		UINT AllocateTextureDescriptorIndex() {

			// Fence待機後に回収したSlotを優先し、Vectorの添字とDescriptor Indexを一致させる。
			if (!m_freeTextureIndices.empty()) {

				const UINT textureIndex = m_freeTextureIndices.back();
				m_freeTextureIndices.pop_back();
				return textureIndex;

			}
			if (m_textures.size() < DecalReceiverDepthSrvIndex) {

				return static_cast<UINT>(m_textures.size());

			}

			// 通常のSprite/Font生成中ならGPU完了を待って未参照Path Textureを回収する。
			// Model Resource Upload Batch中はRebuild開始時に既に回収済みなので、ここでQueueを待たない。
			if (!m_resourceUploadBatchActive) {

				WaitForGpu();
				CollectUnusedPathTexturesAfterGpuWait();
				if (!m_freeTextureIndices.empty()) {

					const UINT textureIndex = m_freeTextureIndices.back();
					m_freeTextureIndices.pop_back();
					return textureIndex;

				}

			}

			throw std::runtime_error("Texture descriptor heap is full.");

		}
		/// <summary>
		/// Texture Descriptor Indexを解放する。
		/// </summary>
		/// <param name="textureIndex">textureの0始まりIndex</param>
		void ReleaseTextureDescriptorIndex(UINT textureIndex) {

			if (textureIndex >= m_textures.size() ||
				textureIndex == m_whiteTextureIndex ||
				textureIndex == m_blackTextureIndex ||
				textureIndex == m_flatNormalTextureIndex ||
				m_textures[textureIndex].resource == nullptr) {

				return;

			}

			// 呼出し側はFence完了後だけここへ到達するため、ResourceをResetして同じSRV Slotを再利用できる。
			m_textures[textureIndex] = TextureResource{};
			m_freeTextureIndices.push_back(textureIndex);

		}
		/// <summary>
		/// Unused Path Textures After Gpu Waitを収集する。
		/// </summary>
		void CollectUnusedPathTexturesAfterGpuWait() {

			// Model再構築で確定したPathに加え、Model外で生存しているRuntime Resourceの参照を収集する。
			std::unordered_set<std::wstring> liveTextureKeys = m_modelTextureCacheKeys;
			if (!m_skyboxTextureCacheKey.empty()) {

				liveTextureKeys.insert(m_skyboxTextureCacheKey);

			}
			for (const RuntimeSprite& sprite : m_runtimeSprites) {

				if (!sprite.textureCacheKey.empty()) {

					liveTextureKeys.insert(sprite.textureCacheKey);

				}

			}
			for (const auto& particleTexture : m_particleTextureIndices) {

				liveTextureKeys.insert(particleTexture.first);

			}
			const auto includeMaterialPath = [&liveTextureKeys](const std::filesystem::path& path) {

				if (!path.empty()) {

					liveTextureKeys.insert(NormalizeTextureCacheKey(path));

				}

			};
			for (const RuntimeMaterialResource& runtimeMaterial : m_runtimeMaterials) {

				includeMaterialPath(runtimeMaterial.material.baseTexturePath);
				includeMaterialPath(runtimeMaterial.material.shadowTexturePath);
				includeMaterialPath(runtimeMaterial.material.specularTexturePath);
				includeMaterialPath(runtimeMaterial.material.emissionTexturePath);
				includeMaterialPath(runtimeMaterial.material.normalTexturePath);

			}

			// Cache Entryを消す前にDescriptor Slotを解放し、次のTexture生成で同じIndexを使えるようにする。
			for (auto iterator = m_texturePathIndices.begin();
				iterator != m_texturePathIndices.end();) {

				if (liveTextureKeys.contains(iterator->first)) {

					++iterator;
					continue;

				}
				ReleaseTextureDescriptorIndex(iterator->second);
				iterator = m_texturePathIndices.erase(iterator);

			}

		}
			/// <summary>
			/// Texture From Fileを生成する。
			/// </summary>
			/// <param name="path">対象ResourceのPath</param>
			/// <returns>生成したTexture From Fileを返す。</returns>
			UINT CreateTextureFromFile(const std::filesystem::path& path) {

					const std::wstring cacheKey = NormalizeTextureCacheKey(path);
					const auto cachedTexture = m_texturePathIndices.find(cacheKey);
					if (cachedTexture != m_texturePathIndices.end()) {

						return cachedTexture->second;

					}

					// WorkerでDecode済みならCPU Decodeを繰り返さず、GPU Resourceだけ初回生成する。
					if (const std::shared_ptr<const ImageData> preparedImage =
						m_preparedAssets == nullptr ? nullptr : m_preparedAssets->FindImage(path)) {

					const UINT textureIndex = CreateTextureFromImage(*preparedImage);
					m_texturePathIndices.emplace(cacheKey, textureIndex);
					return textureIndex;

			}

			const bool finishUploadBatch = !m_resourceUploadBatchActive;
		if (finishUploadBatch) {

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
		try {

			ImageLoader::DecodeImageFile(
				path,
				imageInfo,
				preparedUpload.layout.Footprint.RowPitch,
				static_cast<size_t>(preparedUpload.uploadBufferSize),
				preparedUpload.mappedData);

		}
		catch (...) {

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

		if (finishUploadBatch) {

			EndResourceUploadBatch();

		}

			m_texturePathIndices.emplace(cacheKey, textureIndex);
			return textureIndex;

	}

	/// <summary>
	/// White Textureを生成する。
	/// </summary>
	/// <returns>生成したWhite Textureを返す。</returns>
	UINT CreateWhiteTexture() {

		ImageData image;
		image.width = 1;
		image.height = 1;
		image.pixels = { 255, 255, 255, 255 };

		return CreateTextureFromImage(image);

	}

	/// <summary>
	/// Black Textureを生成する。
	/// </summary>
	/// <returns>生成したBlack Textureを返す。</returns>
	UINT CreateBlackTexture() {

		ImageData image;
		image.width = 1;
		image.height = 1;
		image.pixels = { 0, 0, 0, 255 };

		return CreateTextureFromImage(image);

	}

	/// <summary>
	/// Flat Normal Textureを生成する。
	/// </summary>
	/// <returns>生成したFlat Normal Textureを返す。</returns>
	UINT CreateFlatNormalTexture() {

		ImageData image;
		image.width = 1;
		image.height = 1;
		image.pixels = { 128, 128, 255, 255 };

		return CreateTextureFromImage(image);

	}

	/// <summary>
	/// Texture From Imageを生成する。
	/// </summary>
	/// <param name="image">GPU Upload対象のDecode済みImage</param>
	/// <returns>生成したTexture From Imageを返す。</returns>
	UINT CreateTextureFromImage(const ImageData& image) {

			// 解放済みDescriptor Slotを優先して再利用し、Texture生成回数とHeap使用量を分離する。
			const auto textureResourceStartTime = std::chrono::steady_clock::now();
			const UINT textureIndex = AllocateTextureDescriptorIndex();

		const bool finishUploadBatch = !m_resourceUploadBatchActive;
		if (finishUploadBatch) {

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
		for (UINT y = 0; y < numRows; ++y) {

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
			if (textureIndex == m_textures.size()) {

				m_textures.push_back(std::move(texture));

			}
			else {

				m_textures[textureIndex] = std::move(texture);

			}
		m_textureResourceTimeMilliseconds +=
			std::chrono::duration<float, std::milli>(
				std::chrono::steady_clock::now() - textureResourceStartTime).count();

		if (finishUploadBatch) {

			EndResourceUploadBatch();

		}

		return textureIndex;

	}

	/// <summary>
	/// Texture Uploadを事前準備する。
	/// </summary>
	/// <param name="width">対象の横幅</param>
	/// <param name="height">対象の縦幅</param>
	/// <returns>準備したTexture Uploadを返す。</returns>
	PreparedTextureUpload PrepareTextureUpload(UINT width, UINT height) {

		if (width == 0 || height == 0) {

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
		if (preparedUpload.uploadBufferSize > std::numeric_limits<UINT>::max()) {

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

	/// <summary>
	/// Prepared Texture UploadのMapped BufferをUnmapしてCPU Pointerを無効化する。
	/// </summary>
	/// <param name="preparedUpload">GPU Copyに必要なUpload Resourceと最終State</param>
	void UnmapPreparedTextureUpload(PreparedTextureUpload& preparedUpload) {

		if (preparedUpload.uploadResource == nullptr || preparedUpload.mappedData == nullptr) {

			return;

		}

		const SIZE_T writtenStart = static_cast<SIZE_T>(preparedUpload.layout.Offset);
		const SIZE_T writtenEnd = static_cast<SIZE_T>(preparedUpload.uploadBufferSize);
		const D3D12_RANGE writtenRange{ writtenStart, writtenEnd };
		preparedUpload.uploadResource->Unmap(0, &writtenRange);
		preparedUpload.mappedData = nullptr;

	}

	/// <summary>
	/// Prepared Image DataからTexture ResourceとCopy CommandをUpload Contextへ記録する。
	/// </summary>
	/// <param name="preparedUpload">GPU Copyに必要なUpload Resourceと最終State</param>
		/// <returns>登録したTextureのDescriptor Indexを返す。</returns>
		UINT RecordPreparedTextureUpload(PreparedTextureUpload&& preparedUpload) {

			// 並列Decode済みUploadでも通常Textureと同じFree Slotを使用する。
			const UINT textureIndex = AllocateTextureDescriptorIndex();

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
			if (textureIndex == m_textures.size()) {

				m_textures.push_back(std::move(preparedUpload.texture));

			}
			else {

				m_textures[textureIndex] = std::move(preparedUpload.texture);

			}
			return textureIndex;

	}

	/// <summary>
	/// Mesh Pipelineを生成する。
	/// </summary>
	void CreateMeshPipeline() {

		// ビルド時に作ったCSOを、相対パスでShadersフォルダから読む。
		// Visual Studio実行時はプロジェクト側、exe直接実行時は出力先側のShadersを見る想定。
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

		D3D12_DESCRIPTOR_RANGE srvRanges[7]{};
		for (UINT rangeIndex = 0; rangeIndex < _countof(srvRanges); ++rangeIndex) {

			srvRanges[rangeIndex].RangeType = D3D12_DESCRIPTOR_RANGE_TYPE_SRV;
			srvRanges[rangeIndex].NumDescriptors = 1;
			srvRanges[rangeIndex].BaseShaderRegister = rangeIndex;
			srvRanges[rangeIndex].RegisterSpace = 0;
			srvRanges[rangeIndex].OffsetInDescriptorsFromTableStart = D3D12_DESCRIPTOR_RANGE_OFFSET_APPEND;

		}

		D3D12_ROOT_PARAMETER rootParameters[14]{};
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
		rootParameters[7].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
		rootParameters[7].Descriptor.ShaderRegister = 1;
		rootParameters[7].Descriptor.RegisterSpace = 0;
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

		D3D12_STATIC_SAMPLER_DESC samplerDescs[4]{};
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

		// RootSignatureには、シェーダーへ渡すリソースの受け口を登録する。
		// b0からb6、t0からt6、s0からs3を設定する。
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

		if (FAILED(serializeResult)) {

			// シリアライズ失敗時は、DirectX側が出した説明文を優先して表示する。
			if (errorBlob != nullptr) {

				throw std::runtime_error(static_cast<const char*>(errorBlob->GetBufferPointer()));

			}

			CheckHResult(serializeResult, "D3D12SerializeRootSignature");

		}

		// シリアライズ済みRootSignatureから、実際にGPUで使うRootSignatureを作る。
		const HRESULT createRootSignatureResult = m_device->CreateRootSignature(
			0,
			rootSignatureBlob->GetBufferPointer(),
			rootSignatureBlob->GetBufferSize(),
			IID_PPV_ARGS(&m_rootSignature));
		if (FAILED(createRootSignatureResult)) {

			std::stringstream errorStream;
			errorStream << "CreateRootSignature: HRESULT = 0x"
				<< std::hex << std::uppercase
				<< static_cast<unsigned long>(createRootSignatureResult);

#ifdef _DEBUG
			ComPtr<ID3D12InfoQueue> infoQueue;
			if (SUCCEEDED(m_device->QueryInterface(IID_PPV_ARGS(&infoQueue)))) {

				const UINT64 messageCount = infoQueue->GetNumStoredMessages();
				if (messageCount > 0) {

					SIZE_T messageLength = 0;
					if (SUCCEEDED(infoQueue->GetMessage(
						messageCount - 1,
						nullptr,
						&messageLength))) {

						std::vector<std::uint8_t> messageData(messageLength);
						D3D12_MESSAGE* message =
							reinterpret_cast<D3D12_MESSAGE*>(messageData.data());
						if (SUCCEEDED(infoQueue->GetMessage(
							messageCount - 1,
							message,
							&messageLength))) {

							errorStream << "\n" << message->pDescription;

						}

					}

				}

			}
#endif

			throw std::runtime_error(errorStream.str());

		}

		// Vertex構造体の中身を、頂点シェーダーの入力セマンティクスへ対応させる。
		D3D12_INPUT_ELEMENT_DESC inputElements[] = {

			{ "POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, position)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, color)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "NORMAL", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, normal)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TANGENT", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, tangent)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, texcoord)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 }

		};

		D3D12_INPUT_ELEMENT_DESC instancedInputElements[] = {

			{ "POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, position)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, color)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "NORMAL", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, normal)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TANGENT", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, tangent)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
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
			{ "TANGENT", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, tangent)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, texcoord)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "BONEINDICES", 0, DXGI_FORMAT_R32G32B32A32_UINT, 0, static_cast<UINT>(offsetof(Vertex, boneIndices)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "BONEWEIGHTS", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, boneWeights)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 }

		};

		D3D12_INPUT_ELEMENT_DESC skinnedInstancedInputElements[] = {

			{ "POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, position)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, color)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "NORMAL", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, normal)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TANGENT", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, tangent)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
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
		pipelineSettings.shadowPixelShaderData = m_shadowPixelShader.data();
		pipelineSettings.shadowPixelShaderSize = m_shadowPixelShader.size();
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
		m_viewport.Width = static_cast<float>(m_clientWidth);
		m_viewport.Height = static_cast<float>(m_clientHeight);
		m_viewport.MinDepth = 0.0f;
		m_viewport.MaxDepth = 1.0f;

		// ScissorRectは、実際に描画してよい範囲を決める。
		// Viewportが変換先、ScissorRectが切り抜き範囲というイメージ。
		m_scissorRect.left = 0;
		m_scissorRect.top = 0;
		m_scissorRect.right = m_clientWidth;
		m_scissorRect.bottom = m_clientHeight;

	}

		/// <summary>
		/// Model Texture Cacheを生成する。
		/// </summary>
		/// <param name="texturePaths">MaterialまたはModelから収集したLogical Texture Path一覧</param>
		/// <param name="textureCache">共有GPU Texture Cache</param>
		void CreateModelTextureCache(
			const std::vector<std::filesystem::path>& texturePaths,
			std::unordered_map<std::wstring, UINT>& textureCache) {

		// 既にSpriteや過去のModel Rebuildで生成済みのPath Textureを先に共有し、
		// 未生成PathだけCPU Decode / GPU Uploadへ送る。
		std::vector<std::filesystem::path> pendingTexturePaths;
		pendingTexturePaths.reserve(texturePaths.size());
		for (const std::filesystem::path& texturePath : texturePaths) {

			const std::wstring cacheKey = NormalizeTextureCacheKey(texturePath);
				if (textureCache.contains(cacheKey)) {

					continue;

				}
				const auto sharedTexture = m_texturePathIndices.find(cacheKey);
				if (sharedTexture != m_texturePathIndices.end()) {

					textureCache.emplace(cacheKey, sharedTexture->second);
					continue;

				}
					if (const std::shared_ptr<const ImageData> preparedImage =
						m_preparedAssets == nullptr ? nullptr : m_preparedAssets->FindImage(texturePath)) {

					const UINT textureIndex = CreateTextureFromImage(*preparedImage);
					m_texturePathIndices.emplace(cacheKey, textureIndex);
					textureCache.emplace(cacheKey, textureIndex);

				}
				else {

					pendingTexturePaths.push_back(texturePath);

				}

		}

		textureCache.reserve(textureCache.size() + pendingTexturePaths.size());
		for (size_t batchStart = 0;
			batchStart < pendingTexturePaths.size();
			batchStart += ModelTextureDecodeBatchSize) {

			const size_t batchEnd = std::min(
				batchStart + ModelTextureDecodeBatchSize,
				pendingTexturePaths.size());
			const size_t batchTextureCount = batchEnd - batchStart;

			const auto infoStartTime = std::chrono::steady_clock::now();
			std::vector<ImageFileInfo> imageInfos(batchTextureCount);
			std::vector<std::exception_ptr> infoExceptions(batchTextureCount);
			std::vector<std::thread> infoThreads;
			infoThreads.reserve(batchTextureCount);
			try {

				for (size_t batchTextureIndex = 0;
					batchTextureIndex < batchTextureCount;
					++batchTextureIndex) {

					infoThreads.emplace_back(
						[&, batchTextureIndex,
						texturePath = pendingTexturePaths[batchStart + batchTextureIndex]]() {

						try {

							imageInfos[batchTextureIndex] =
								ImageLoader::ReadImageFileInfo(texturePath);

						}
						catch (...) {

							infoExceptions[batchTextureIndex] = std::current_exception();

						}

					});

				}

			}
			catch (...) {

				for (std::thread& infoThread : infoThreads) {

					infoThread.join();

				}
				throw;

			}

			for (std::thread& infoThread : infoThreads) {

				infoThread.join();

			}
			for (const std::exception_ptr& infoException : infoExceptions) {

				if (infoException) {

					std::rethrow_exception(infoException);

				}

			}
			m_textureDecodeTimeMilliseconds +=
				std::chrono::duration<float, std::milli>(
					std::chrono::steady_clock::now() - infoStartTime).count();

			const auto prepareStartTime = std::chrono::steady_clock::now();
			std::vector<PreparedTextureUpload> preparedUploads;
			preparedUploads.reserve(batchTextureCount);
			try {

				for (const ImageFileInfo& imageInfo : imageInfos) {

					preparedUploads.push_back(PrepareTextureUpload(
						imageInfo.width,
						imageInfo.height));

				}

			}
			catch (...) {

				for (PreparedTextureUpload& preparedUpload : preparedUploads) {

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
			try {

				for (size_t batchTextureIndex = 0;
					batchTextureIndex < batchTextureCount;
					++batchTextureIndex) {

					decodeThreads.emplace_back(
						[&, batchTextureIndex,
						texturePath = pendingTexturePaths[batchStart + batchTextureIndex]]() {

						PreparedTextureUpload& preparedUpload =
							preparedUploads[batchTextureIndex];
						try {

							ImageLoader::DecodeImageFile(
								texturePath,
								imageInfos[batchTextureIndex],
								preparedUpload.layout.Footprint.RowPitch,
								static_cast<size_t>(preparedUpload.uploadBufferSize),
								preparedUpload.mappedData);

						}
						catch (...) {

							decodeExceptions[batchTextureIndex] = std::current_exception();

						}

					});

				}

			}
			catch (...) {

				for (std::thread& decodeThread : decodeThreads) {

					decodeThread.join();

				}
				for (PreparedTextureUpload& preparedUpload : preparedUploads) {

					UnmapPreparedTextureUpload(preparedUpload);

				}
				throw;

			}

			for (std::thread& decodeThread : decodeThreads) {

				decodeThread.join();

			}
			m_textureDecodeTimeMilliseconds +=
				std::chrono::duration<float, std::milli>(
					std::chrono::steady_clock::now() - decodeStartTime).count();

			for (const std::exception_ptr& decodeException : decodeExceptions) {

				if (decodeException) {

					for (PreparedTextureUpload& preparedUpload : preparedUploads) {

						UnmapPreparedTextureUpload(preparedUpload);

					}
					std::rethrow_exception(decodeException);

				}

			}

			const auto recordStartTime = std::chrono::steady_clock::now();
			for (size_t batchTextureIndex = 0;
				batchTextureIndex < preparedUploads.size();
				++batchTextureIndex) {

				const size_t texturePathIndex = batchStart + batchTextureIndex;
					const std::wstring cacheKey = NormalizeTextureCacheKey(
						pendingTexturePaths[texturePathIndex]);
				UnmapPreparedTextureUpload(preparedUploads[batchTextureIndex]);
				const UINT textureIndex = RecordPreparedTextureUpload(
					std::move(preparedUploads[batchTextureIndex]));
					m_texturePathIndices.emplace(cacheKey, textureIndex);
					textureCache.emplace(cacheKey, textureIndex);

			}
			SubmitResourceUploadContext();
			m_textureResourceTimeMilliseconds +=
				std::chrono::duration<float, std::milli>(
					std::chrono::steady_clock::now() - recordStartTime).count();

		}

	}

	/// <summary>
	/// Override Texture Pathsを収集する。
	/// </summary>
	/// <param name="modelSettings">modelへ適用する設定</param>
	/// <returns>収集したOverride Texture Pathsを返す。</returns>
	std::vector<std::filesystem::path> CollectOverrideTexturePaths(
		const std::vector<ModelLoadSettings>& modelSettings) {

		std::vector<std::filesystem::path> texturePaths;
		std::unordered_map<std::wstring, bool> collectedTexturePaths;
		const auto appendTexturePath = [&texturePaths, &collectedTexturePaths](
			const std::filesystem::path& texturePath) {

			if (texturePath.empty()) {

				return;

			}

				const std::wstring cacheKey = NormalizeTextureCacheKey(texturePath);
			if (collectedTexturePaths.emplace(cacheKey, true).second) {

				texturePaths.push_back(texturePath);

			}

		};

		for (const ModelLoadSettings& setting : modelSettings) {

			for (const auto& materialOverrideEntry : setting.materialOverrides) {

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

	/// <summary>
	/// Mesh Buffersを生成する。
	/// </summary>
	/// <param name="runtimeDefinitions">Runtime Model IDごとの状態定義Map</param>
	void CreateMeshBuffers(
		const std::vector<RuntimeModelDefinition>& runtimeDefinitions) {

		std::vector<ModelLoadSettings> modelSettings;
		modelSettings.reserve(runtimeDefinitions.size());
		for (const RuntimeModelDefinition& definition : runtimeDefinitions) {

			modelSettings.push_back(definition.settings);

		}

		std::unordered_map<std::string, size_t> uniqueModelIndices;
		uniqueModelIndices.reserve(modelSettings.size());
		std::vector<const ModelLoadSettings*> uniqueModelSettings;
		uniqueModelSettings.reserve(modelSettings.size());
		for (const ModelLoadSettings& setting : modelSettings) {

			const bool inserted = uniqueModelIndices.emplace(
				setting.modelKey,
				uniqueModelSettings.size()).second;
			if (inserted) {

				uniqueModelSettings.push_back(&setting);

			}

		}

		std::vector<MeshData> importedModelData(uniqueModelSettings.size());
		std::vector<float> modelImportTimes(uniqueModelSettings.size(), 0.0f);
		std::vector<std::exception_ptr> modelImportExceptions(uniqueModelSettings.size());
		std::vector<std::thread> modelImportThreads;
		modelImportThreads.reserve(uniqueModelSettings.size());
		// Modelごとに独立したAssimp::Importerを使うLoadModelを並列実行する。
		try {

			for (size_t modelIndex = 0;
				modelIndex < uniqueModelSettings.size();
				++modelIndex) {

				modelImportThreads.emplace_back([&, modelIndex]() {

					const auto modelImportStartTime = std::chrono::steady_clock::now();
					try {

							const ModelLoadSettings& modelSettings =
								*uniqueModelSettings[modelIndex];
								if (const std::shared_ptr<const MeshData> preparedModel =
									m_preparedAssets == nullptr
										? nullptr
										: m_preparedAssets->FindModel(modelSettings.modelKey)) {

								importedModelData[modelIndex] = *preparedModel;

							}
							else {

								importedModelData[modelIndex] = ModelLoader::LoadModel(modelSettings);

							}

					}
					catch (...) {

						modelImportExceptions[modelIndex] = std::current_exception();

					}
					modelImportTimes[modelIndex] =
						std::chrono::duration<float, std::milli>(
							std::chrono::steady_clock::now() - modelImportStartTime).count();

				});

			}

		}
		catch (...) {

			for (std::thread& modelImportThread : modelImportThreads) {

				modelImportThread.join();

			}

			throw;

		}

		std::unordered_map<std::wstring, UINT> textureCache;
		try {

			// JSONから確定するTextureを、Assimpの読み込みと同時に準備する。
			CreateModelTextureCache(
				CollectOverrideTexturePaths(modelSettings),
				textureCache);

		}
		catch (...) {

			for (std::thread& modelImportThread : modelImportThreads) {

				modelImportThread.join();

			}

			throw;

		}

		for (std::thread& modelImportThread : modelImportThreads) {

			modelImportThread.join();

		}
		for (const std::exception_ptr& modelImportException : modelImportExceptions) {

			if (modelImportException) {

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
		for (size_t modelIndex = 0; modelIndex < uniqueModelSettings.size(); ++modelIndex) {

			importedModels.emplace(
				uniqueModelSettings[modelIndex]->modelKey,
				std::move(importedModelData[modelIndex]));

		}

				// Fallback TextureはModel Resource再構築のたびに作り直さず、Rendererが存在する間共有する。
				if (m_whiteTextureIndex == InvalidTextureIndex) {

					m_whiteTextureIndex = CreateWhiteTexture();

				}
				if (m_blackTextureIndex == InvalidTextureIndex) {

					m_blackTextureIndex = CreateBlackTexture();

				}
				if (m_flatNormalTextureIndex == InvalidTextureIndex) {

					m_flatNormalTextureIndex = CreateFlatNormalTexture();

				}
			const UINT whiteTextureIndex = m_whiteTextureIndex;
			const UINT blackTextureIndex = m_blackTextureIndex;
			const UINT flatNormalTextureIndex = m_flatNormalTextureIndex;

		size_t totalVertexCount = 0;
		size_t totalIndexCount = 0;
		size_t totalMaterialCount = 0;
		size_t totalSubMeshCount = 0;
		size_t totalMorphVertexCount = 0;
		for (const auto& importedModel : importedModels) {

			const MeshData& meshData = importedModel.second;

			totalVertexCount += meshData.vertices.size();
			totalIndexCount += meshData.indices.size();
			totalMaterialCount += meshData.materials.size();
			totalSubMeshCount += meshData.subMeshes.size();
			for (const MorphTargetSet& morphTargetSet : meshData.morphTargetSets) {

				for (const MorphTarget& morphTarget : morphTargetSet.targets) {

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
			[&modelTexturePaths, &texturePathIndices](const std::filesystem::path& texturePath) {

			if (texturePath.empty()) {

				return;

			}

				const std::wstring cacheKey = NormalizeTextureCacheKey(texturePath);
			if (texturePathIndices.emplace(cacheKey, modelTexturePaths.size()).second) {

				modelTexturePaths.push_back(texturePath);

			}

		};
		std::unordered_map<std::string, bool> collectedModelTextures;
		collectedModelTextures.reserve(uniqueModelSettings.size());
		for (const ModelLoadSettings& setting : modelSettings) {

			if (!collectedModelTextures.emplace(setting.modelKey, true).second) {

				continue;

			}

			const MeshData& meshData = importedModels.at(setting.modelKey);
			for (const Material& material : meshData.materials) {

				appendTexturePath(material.baseTexturePath);
				appendTexturePath(material.shadowTexturePath);
				appendTexturePath(material.specularTexturePath);
				appendTexturePath(material.emissionTexturePath);
				appendTexturePath(material.normalTexturePath);

			}

		}

		for (const RuntimeMaterialResource& runtimeMaterial : m_runtimeMaterials) {

			appendTexturePath(runtimeMaterial.material.baseTexturePath);
			appendTexturePath(runtimeMaterial.material.shadowTexturePath);
			appendTexturePath(runtimeMaterial.material.specularTexturePath);
			appendTexturePath(runtimeMaterial.material.emissionTexturePath);
			appendTexturePath(runtimeMaterial.material.normalTexturePath);

		}

			CreateModelTextureCache(modelTexturePaths, textureCache);
			m_modelTextureCacheKeys.clear();
			for (const auto& textureEntry : textureCache) {

				m_modelTextureCacheKeys.insert(textureEntry.first);

			}

		const auto loadTexture = [&](const std::filesystem::path& texturePath, UINT fallbackTextureIndex) {

			if (texturePath.empty()) {

				return fallbackTextureIndex;

			}

				const std::wstring cacheKey = NormalizeTextureCacheKey(texturePath);
			const auto iterator = textureCache.find(cacheKey);
			if (iterator == textureCache.end()) {

				throw std::runtime_error("Predecoded model texture was not found.");

			}

			return iterator->second;

		};

		for (RuntimeMaterialResource& runtimeMaterial : m_runtimeMaterials) {

			Material& material = runtimeMaterial.material;
			material.baseTextureIndex = loadTexture(material.baseTexturePath, whiteTextureIndex);
			material.shadowTextureIndex = loadTexture(material.shadowTexturePath, material.baseTextureIndex);
			material.specularTextureIndex = loadTexture(material.specularTexturePath, whiteTextureIndex);
			material.emissionTextureIndex = loadTexture(material.emissionTexturePath, blackTextureIndex);
			material.normalTextureIndex = loadTexture(material.normalTexturePath, flatNormalTextureIndex);

		}

		for (const ModelLoadSettings& setting : modelSettings) {

			if (setting.physics.bodyType != PhysicsBodyType::None && setting.useInstancing) {

				throw std::runtime_error("PhysX bodies must be non-instanced.");

			}

			if (setting.physics.bodyType != PhysicsBodyType::None &&
				setting.physics.shapeType == PhysicsShapeType::Box &&
				setting.defaultModel != DefaultModelType::Cube) {

				throw std::runtime_error("PhysX box bodies require a default cube.");

			}

			if (setting.physics.bodyType != PhysicsBodyType::None &&
				setting.physics.shapeType == PhysicsShapeType::Capsule &&
				setting.defaultModel != DefaultModelType::Capsule) {

				throw std::runtime_error("PhysX capsule bodies require a default capsule.");

			}

			auto loadedModelIterator = loadedModels.find(setting.modelKey);
			if (loadedModelIterator == loadedModels.end()) {

				MeshData meshData = std::move(importedModels.at(setting.modelKey));
				const uint32_t baseVertex = static_cast<uint32_t>(vertices.size());
				const UINT baseIndex = static_cast<UINT>(indices.size());
				const UINT materialBase = static_cast<UINT>(m_materials.size());
				const UINT subMeshStart = static_cast<UINT>(m_subMeshes.size());
				std::vector<UINT> morphTargetDataOffsets(meshData.morphTargetSets.size(), 0);

				vertices.insert(vertices.end(), meshData.vertices.begin(), meshData.vertices.end());
				for (const uint32_t index : meshData.indices) {

					indices.push_back(baseVertex + index);

				}

				for (Material& material : meshData.materials) {

					material.baseTextureIndex = loadTexture(material.baseTexturePath, whiteTextureIndex);
					material.shadowTextureIndex = loadTexture(material.shadowTexturePath, material.baseTextureIndex);
					material.specularTextureIndex = loadTexture(material.specularTexturePath, whiteTextureIndex);
					material.emissionTextureIndex = loadTexture(material.emissionTexturePath, blackTextureIndex);
					material.normalTextureIndex = loadTexture(material.normalTexturePath, flatNormalTextureIndex);
					m_materials.push_back(std::move(material));

				}

				for (size_t morphTargetSetIndex = 0;
					morphTargetSetIndex < meshData.morphTargetSets.size();
					++morphTargetSetIndex) {

					const MorphTargetSet& morphTargetSet =
						meshData.morphTargetSets[morphTargetSetIndex];
					morphTargetDataOffsets[morphTargetSetIndex] =
						static_cast<UINT>(morphVertexDeltas.size());

					for (const MorphTarget& morphTarget : morphTargetSet.targets) {

						morphVertexDeltas.insert(
							morphVertexDeltas.end(),
							morphTarget.vertexDeltas.begin(),
							morphTarget.vertexDeltas.end());

					}

				}

				for (SubMesh subMesh : meshData.subMeshes) {

					subMesh.startIndex += baseIndex;
					subMesh.materialIndex += materialBase;
					if (subMesh.morphTargetSetIndex >= 0) {

						const size_t morphTargetSetIndex =
							static_cast<size_t>(subMesh.morphTargetSetIndex);
						const MorphTargetSet& morphTargetSet =
							meshData.morphTargetSets[morphTargetSetIndex];
						subMesh.morphTargetDataOffset =
							morphTargetDataOffsets[morphTargetSetIndex];
						subMesh.morphVertexOffset = baseVertex + morphTargetSet.vertexOffset;
						subMesh.morphVertexCount = morphTargetSet.vertexCount;
						for (const MorphTarget& morphTarget : morphTargetSet.targets) {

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
				model.runtimeId = setting.runtimeId;
				model.name = setting.name;
			model.transform = setting.transform;
			model.physics = setting.physics;
			if (setting.useSway) {

				model.swayChainSettings = setting.swayChains;
				model.swayColliderSettings = setting.swayColliders;
				model.swayResetAnimations = setting.swayResetAnimations;

			}
			if (loadedModel.defaultModel == DefaultModelType::None) {

				model.transform.position.y -= loadedModel.boundsMinY * setting.transform.scale.y;

			}
			model.subMeshStart = loadedModel.subMeshStart;
			model.subMeshCount = loadedModel.subMeshCount;
			model.materialStart = loadedModel.materialStart;
			model.materialCount = loadedModel.materialCount;
				const auto runtimeDefinitionIterator = std::find_if(
					runtimeDefinitions.begin(),
					runtimeDefinitions.end(),
					[&setting](const RuntimeModelDefinition& definition) {

						return definition.id == setting.runtimeId;

				});
				if (runtimeDefinitionIterator != runtimeDefinitions.end()) {

					model.enabled = runtimeDefinitionIterator->enabled;
					model.visual = runtimeDefinitionIterator->visual;
					model.materialOverrides = runtimeDefinitionIterator->materialOverrides;
					for (size_t materialSlot = model.materialCount;
						materialSlot < model.materialOverrides.size();
						++materialSlot) {

						if (model.materialOverrides[materialSlot] != 0) {

							throw std::invalid_argument(
								"Model Material Slot is out of range: " +
								std::to_string(materialSlot));

						}

					}

				}
			model.boneCount = loadedModel.boneCount;
			model.useSkinning = loadedModel.useSkinning;
			model.useMorphTargets = loadedModel.useMorphTargets;
				model.bones = loadedModel.bones;
				model.skeletonNodes = loadedModel.skeletonNodes;
				model.animationClips = loadedModel.animationClips;

				// swayResetAnimationsの名前違いは再同期されないだけで気付きにくいため、読み込み時に検出する。
				for (const std::string& resetAnimationName : model.swayResetAnimations) {

					const bool clipExists = std::any_of(
						model.animationClips.begin(),
						model.animationClips.end(),
						[&resetAnimationName](const AnimationClip& clip) {

							return MatchesAnimationClipName(clip.name, resetAnimationName);

						});
					if (!clipExists) {

						throw std::runtime_error(
							"swayResetAnimations contains an unknown animation clip: " + resetAnimationName);

					}

				}
				if (runtimeDefinitionIterator != runtimeDefinitions.end()) {

					// Animationの再生時間・Loop・SpeedはRuntime IDに紐付く状態として
					// GPU Model Instance再生成後も引き継ぐ。
					model.animationPlayback = runtimeDefinitionIterator->animationPlayback;

				}
				if (!setting.initialAnimationName.empty()) {

				const auto animationIterator = std::find_if(
					model.animationClips.begin(),
					model.animationClips.end(),
					[&setting](const AnimationClip& clip) {

						return MatchesAnimationClipName(
							clip.name,
							setting.initialAnimationName);

					});
				if (animationIterator == model.animationClips.end()) {

					throw std::runtime_error(
						"Animation clip was not found: " + setting.initialAnimationName);

				}
				model.animationPlayback.activeClipIndex = static_cast<size_t>(
					std::distance(model.animationClips.begin(), animationIterator));

				}
				model.morphTargetNames = loadedModel.morphTargetNames;
				if (runtimeDefinitionIterator != runtimeDefinitions.end()) {

					// MorphはTarget Indexではなく要求時の名前で保存しているため、
					// Importし直したModelのTarget一覧へ再解決して同じ状態を復元する。
					for (const auto& request : runtimeDefinitionIterator->morphRequests) {

						ApplyMorphTargetRequest(model, request.first, request.second);

					}
					if (runtimeDefinitionIterator->independentMorphs) {

						ApplyIndependentMorphs(model, runtimeDefinitionIterator->morphRequests);

					}

				}
				model.rootInverseTransform = loadedModel.rootInverseTransform;
			model.normalizationTransform = loadedModel.normalizationTransform;

				if (setting.useInstancing) {

				if (setting.useSway) {

					throw std::runtime_error(
						"Sway chains and colliders require a non-instanced skinned model.");

				}

					if (model.enabled) {

						AddInstancedModelInstance(setting, model, loadedModel.localBounds);

					}

			}
			else {

				m_modelInstances.push_back(model);

			}

		}
		if (vertices.empty()) {

			vertices.push_back(Vertex{});
			indices.push_back(0);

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

	/// <summary>
	/// Morph Target Bufferを生成する。
	/// </summary>
	/// <param name="morphVertexDeltas">Morph Targetごとの頂点Position差分</param>
	void CreateMorphTargetBuffer(std::vector<MorphVertexDelta> morphVertexDeltas) {

		if (morphVertexDeltas.empty()) {

			morphVertexDeltas.push_back(MorphVertexDelta{});

		}

		const size_t bufferSize = morphVertexDeltas.size() * sizeof(MorphVertexDelta);
		if (bufferSize > std::numeric_limits<UINT>::max()) {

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

	/// <summary>
	/// Draw Item Listsを生成する。
	/// </summary>
	void CreateDrawItemLists() {

		m_shadowModelDrawItems.clear();
		m_opaqueModelDrawItems.clear();
		m_nonOpaqueModelDrawItems.clear();
		m_shadowInstancedDrawItems.clear();
		m_opaqueInstancedDrawItems.clear();
		m_nonOpaqueInstancedDrawItems.clear();

		for (UINT modelIndex = 0; modelIndex < m_modelInstances.size(); ++modelIndex) {

			const ModelInstance& model = m_modelInstances[modelIndex];
			for (UINT subMeshOffset = 0; subMeshOffset < model.subMeshCount; ++subMeshOffset) {

				const UINT subMeshIndex = model.subMeshStart + subMeshOffset;
				const SubMesh& subMesh = m_subMeshes[subMeshIndex];
				const Material& material = ResolveMaterial(model, subMesh);
				if (!material.visible) {

					continue;

				}

				if (material.blendMode == BlendMode::Opaque) {

					m_shadowModelDrawItems.push_back({ modelIndex, subMeshIndex, 0.0f });
					m_opaqueModelDrawItems.push_back({ modelIndex, subMeshIndex, 0.0f });

				}
				else {

					m_nonOpaqueModelDrawItems.push_back({ modelIndex, subMeshIndex, 0.0f });

				}

			}

		}

		for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex) {

			InstancedModelGroup& group = m_instancedModelGroups[groupIndex];
			group.hasNonOpaqueSubMeshes = false;
			for (UINT subMeshOffset = 0; subMeshOffset < group.subMeshCount; ++subMeshOffset) {

				const UINT subMeshIndex = group.subMeshStart + subMeshOffset;
				const SubMesh& subMesh = m_subMeshes[subMeshIndex];
				const Material& material = ResolveMaterial(group, subMesh);
				if (!material.visible) {

					continue;

				}

				if (material.blendMode == BlendMode::Opaque) {

					m_shadowInstancedDrawItems.push_back({ groupIndex, subMeshIndex });
					m_opaqueInstancedDrawItems.push_back({ groupIndex, subMeshIndex });

				}
				else {

					group.hasNonOpaqueSubMeshes = true;
					m_nonOpaqueInstancedDrawItems.push_back({ groupIndex, subMeshIndex });

				}

			}

		}

	}

	/// <summary>
	/// Instanced Model Instanceを追加する。
	/// </summary>
	/// <param name="setting">適用対象1件の設定値</param>
	/// <param name="model">更新または描画対象Model</param>
	/// <param name="bounds">Import後のMesh境界</param>
	void AddInstancedModelInstance(
		const ModelLoadSettings& setting,
		const ModelInstance& model, const VisibilityBounds& bounds) {

		if (model.subMeshCount == 0) {

			return;

		}

		InstancedModelGroup* targetGroup = nullptr;
		for (InstancedModelGroup& group : m_instancedModelGroups) {

			if (group.modelKey == setting.modelKey &&
				group.useSkinning == model.useSkinning &&
				group.receivesDecals == model.visual.receivesDecals &&
				group.materialOverrides == model.materialOverrides) {

				targetGroup = &group;
				break;

			}

		}

		if (targetGroup == nullptr) {

			InstancedModelGroup group;
			group.receivesDecals = model.visual.receivesDecals;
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

	}

	/// <summary>
	/// Instance Buffersを生成する。
	/// </summary>
	void CreateInstanceBuffers() {

		for (InstancedModelGroup& group : m_instancedModelGroups) {

			CreateInstanceBuffer(group);

		}

	}

	/// <summary>
	/// Instance Bufferを生成する。
	/// </summary>
	/// <param name="group">同一描画条件でまとめたModel Instance Group</param>
	void CreateInstanceBuffer(InstancedModelGroup& group) {

		const UINT instanceBufferSize =
			static_cast<UINT>(group.instances.size() * sizeof(InstanceData));
		if (!group.hasNonOpaqueSubMeshes) {

			// 頂点が変形するModelは静止Meshの境界で除外しない。
			if (!group.useSkinning && !group.useMorphTargets && group.animationClips.empty()) {

				group.visibility.Prepare(group.localBounds, group.instances);

			}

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

		for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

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

	/// <summary>
	/// Constant Bufferを生成する。
	/// </summary>
	void CreateConstantBuffer() {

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

		for (ModelInstance& model : m_modelInstances) {

			model.constantBuffers.resize(m_frameBufferCount);
			model.constantBufferMappedData.resize(m_frameBufferCount, nullptr);
			for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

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

			if (model.useSkinning) {

				model.skinningConstantBuffers.resize(m_frameBufferCount);
				model.skinningConstantBufferMappedData.resize(m_frameBufferCount, nullptr);
				for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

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

		for (InstancedModelGroup& group : m_instancedModelGroups) {

			group.constantBuffers.resize(m_frameBufferCount);
			group.constantBufferMappedData.resize(m_frameBufferCount, nullptr);
			group.nonInstancedConstantBuffers.resize(group.instances.size());
			group.nonInstancedConstantBufferMappedData.resize(group.instances.size());

			for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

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

			if (group.useSkinning) {

				group.skinningConstantBuffers.resize(m_frameBufferCount);
				group.skinningConstantBufferMappedData.resize(m_frameBufferCount, nullptr);
				for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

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
				++constantBufferIndex) {

				group.nonInstancedConstantBuffers[constantBufferIndex].resize(m_frameBufferCount);
				group.nonInstancedConstantBufferMappedData[constantBufferIndex].resize(
					m_frameBufferCount,
					nullptr);

				for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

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

	/// <summary>
	/// Particle Buffersを生成する。
	/// </summary>
	void CreateParticleBuffers() {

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

		for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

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

		for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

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

	/// <summary>
	/// Resource Upload Batchを開始する。
	/// </summary>
	void BeginResourceUploadBatch() {

		if (m_resourceUploadBatchActive) {

			return;

		}
		m_resourceUploadBatchActive = true;
		BeginResourceUploadContext();

	}

	/// <summary>
	/// Resource Upload Contextを開始する。
	/// </summary>
	void BeginResourceUploadContext() {

		if (m_activeResourceUploadContextIndex < ResourceUploadContextCount) {

			return;

		}

		ResourceUploadContext& uploadContext =
			m_resourceUploadContexts[m_nextResourceUploadContextIndex];
		if (uploadContext.fenceValue != 0) {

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

	/// <summary>
	/// Resource Upload Command Listを取得する。
	/// </summary>
	/// <returns>取得したResource Upload Command Listを返す。</returns>
	ID3D12GraphicsCommandList* GetResourceUploadCommandList() {

		if (!m_resourceUploadBatchActive) {

			BeginResourceUploadBatch();

		}
		else {

			BeginResourceUploadContext();

		}
		return m_resourceUploadContexts[m_activeResourceUploadContextIndex].commandList.Get();

	}

	/// <summary>
	/// GPU Copy完了まで必要なUpload Bufferを現在Upload Contextへ保持する。
	/// </summary>
	/// <param name="uploadBuffer">CPUから書き込むUpload Buffer Resource</param>
	void KeepResourceUploadBuffer(const ComPtr<ID3D12Resource>& uploadBuffer) {

		GetResourceUploadCommandList();
		m_resourceUploadContexts[m_activeResourceUploadContextIndex]
			.uploadBuffers.push_back(uploadBuffer);

	}

	/// <summary>
	/// 記録済みUpload Command ListをSubmitし、完了Fence値をContextへ保存する。
	/// </summary>
	void SubmitResourceUploadContext() {

		if (m_activeResourceUploadContextIndex >= ResourceUploadContextCount) {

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

	/// <summary>
	/// Resource Upload Batchを終了する。
	/// </summary>
	void EndResourceUploadBatch() {

		if (!m_resourceUploadBatchActive) {

			return;

		}

		SubmitResourceUploadContext();
		for (ResourceUploadContext& uploadContext : m_resourceUploadContexts) {

			if (uploadContext.fenceValue != 0) {

				WaitForFenceValue(uploadContext.fenceValue);
				uploadContext.fenceValue = 0;

			}
			uploadContext.uploadBuffers.clear();

		}
		m_resourceUploadBatchActive = false;

	}

	/// <summary>
	/// Static Bufferを生成する。
	/// </summary>
	/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
	/// <param name="bufferSize">bufferのSize</param>
	/// <param name="finalState">Upload完了後のD3D12 Resource State</param>
	/// <param name="destinationBuffer">Copy先Buffer Resource</param>
	/// <param name="debugName">対象を識別するdebug名</param>
	void CreateStaticBuffer(
		const void* sourceData,
		UINT bufferSize,
		D3D12_RESOURCE_STATES finalState,
		ComPtr<ID3D12Resource>& destinationBuffer,
		const char* debugName) {

		if (bufferSize == 0) {

			return;

		}

		const bool finishUploadBatch = !m_resourceUploadBatchActive;
		if (finishUploadBatch) {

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

		if (finishUploadBatch) {

			EndResourceUploadBatch();

		}

	}

		/// <summary>
		/// Model Physicsを初期化する。
		/// </summary>
		void InitializeModelPhysics() {

			if (m_physicsSystem == nullptr) {

				throw std::runtime_error("PhysicsSystem is not bound.");

			}

			for (UINT modelIndex = 0;
			modelIndex < static_cast<UINT>(m_modelInstances.size());
			++modelIndex) {

				ModelInstance& model = m_modelInstances[modelIndex];
				model.physicsBodyHandle =
					m_physicsSystem->AddBody(model.transform, model.physics);

			}

			InitializeSwayChains();

		}

		/// <summary>
		/// Model Physicsを解放する。
		/// </summary>
		void ReleaseModelPhysics() {

			if (m_physicsSystem == nullptr) {

				return;

			}

			for (ModelInstance& model : m_modelInstances) {

				for (SwayChainRuntime& chain : model.swayChains) {

					for (SwayBoneRuntime& swayBone : chain.bones) {

						if (swayBone.jointHandle != PhysicsSystem::InvalidJointHandle) {

							m_physicsSystem->RemoveJoint(swayBone.jointHandle);
							swayBone.jointHandle = PhysicsSystem::InvalidJointHandle;

						}

					}

				}

				for (SwayColliderRuntime& collider : model.swayColliders) {

					if (collider.physicsBodyHandle != PhysicsSystem::InvalidBodyHandle) {

						m_physicsSystem->RemoveBody(collider.physicsBodyHandle);
						collider.physicsBodyHandle = PhysicsSystem::InvalidBodyHandle;

					}

				}

				for (SwayChainRuntime& chain : model.swayChains) {

					for (SwayBoneRuntime& swayBone : chain.bones) {

						if (swayBone.physicsBodyHandle != PhysicsSystem::InvalidBodyHandle) {

							m_physicsSystem->RemoveBody(swayBone.physicsBodyHandle);
							swayBone.physicsBodyHandle = PhysicsSystem::InvalidBodyHandle;

						}

					}
					if (chain.attachBodyHandle != PhysicsSystem::InvalidBodyHandle) {

						m_physicsSystem->RemoveBody(chain.attachBodyHandle);
						chain.attachBodyHandle = PhysicsSystem::InvalidBodyHandle;

					}

				}

				if (model.physicsBodyHandle != PhysicsSystem::InvalidBodyHandle) {

					m_physicsSystem->RemoveBody(model.physicsBodyHandle);
					model.physicsBodyHandle = PhysicsSystem::InvalidBodyHandle;

				}

			}

		}

	/// <summary>
	/// Bone Model Matrixを生成する。
	/// </summary>
	/// <param name="model">更新または描画対象Model</param>
	/// <param name="globalNodeTransform">Assimp Node階層から累積したTransform</param>
	/// <returns>対象Resourceの現在Transformを返す。</returns>
	DirectX::XMMATRIX CreateBoneModelMatrix(
		const ModelInstance& model,
		const DirectX::XMMATRIX& globalNodeTransform) const{

		const DirectX::XMMATRIX rootInverseTransform =
			DirectX::XMLoadFloat4x4(&model.rootInverseTransform);
		const DirectX::XMMATRIX normalizationTransform =
			DirectX::XMLoadFloat4x4(&model.normalizationTransform);
		return globalNodeTransform * rootInverseTransform * normalizationTransform;

	}

	/// <summary>
	/// Bone World Matrixを生成する。
	/// </summary>
	/// <param name="model">更新または描画対象Model</param>
	/// <param name="globalNodeTransform">Assimp Node階層から累積したTransform</param>
	/// <returns>対象Resourceの現在Transformを返す。</returns>
	DirectX::XMMATRIX CreateBoneWorldMatrix(
		const ModelInstance& model,
		const DirectX::XMMATRIX& globalNodeTransform) const{

		return CreateBoneModelMatrix(model, globalNodeTransform) *
			CreateWorldMatrix(model.transform);

	}

	/// <summary>
	/// Sway Collider Transformを生成する。
	/// </summary>
	/// <param name="model">更新または描画対象Model</param>
	/// <param name="globalNodeTransform">Assimp Node階層から累積したTransform</param>
	/// <param name="localPosition">親座標系のPosition</param>
	/// <returns>対象Resourceの現在Transformを返す。</returns>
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

	/// <summary>
	/// Character Rootの位置・回転変化をSway Physics全体へ剛体的に適用し、
	/// 不安定な座標ずれを発生させず相対PoseとVelocityを維持する。
	/// </summary>
	/// <param name="model">更新対象Sway Model</param>
	/// <param name="newTransform">同期する新しいModel Root Transform</param>
	void RebaseSwayRootTransform(
		ModelInstance& model,
		const Transform& newTransform) {

		if (m_physicsSystem == nullptr ||
			(model.swayChains.empty() && model.swayColliders.empty())) {

			return;

		}

		const bool positionUnchanged =
			model.transform.position.x == newTransform.position.x &&
			model.transform.position.y == newTransform.position.y &&
			model.transform.position.z == newTransform.position.z;
		const bool rotationUnchanged = model.transform.useQuaternion == newTransform.useQuaternion &&
			(model.transform.useQuaternion
				? model.transform.rotationQuaternion.x == newTransform.rotationQuaternion.x &&
					model.transform.rotationQuaternion.y == newTransform.rotationQuaternion.y &&
					model.transform.rotationQuaternion.z == newTransform.rotationQuaternion.z &&
					model.transform.rotationQuaternion.w == newTransform.rotationQuaternion.w
				: model.transform.rotation.x == newTransform.rotation.x &&
					model.transform.rotation.y == newTransform.rotation.y &&
					model.transform.rotation.z == newTransform.rotation.z);
		if (positionUnchanged && rotationUnchanged) {

			return;

		}
		for (SwayChainRuntime& chain : model.swayChains) {

			m_physicsSystem->RebaseBody(
				chain.attachBodyHandle,
				model.transform,
				newTransform);
			for (SwayBoneRuntime& swayBone : chain.bones) {

				m_physicsSystem->RebaseBody(
					swayBone.physicsBodyHandle,
					model.transform,
					newTransform);

			}

		}
		for (SwayColliderRuntime& collider : model.swayColliders) {

			m_physicsSystem->RebaseBody(
				collider.physicsBodyHandle,
				model.transform,
				newTransform);

		}

	}

	/// <summary>
	/// Character Rootの加減速と旋回を安全に制限した角速度としてSway Boneへ戻す。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void ApplySwayRootInertia(double deltaSeconds) {

		if (m_physicsSystem == nullptr) {

			return;

		}

		const float frameDeltaSeconds = static_cast<float>(std::clamp(
			deltaSeconds,
			1.0 / 1000.0,
			0.1));
		const auto loadRootRotationQuaternion = [](const Transform& transform) {

			if (transform.useQuaternion) {

				return DirectX::XMQuaternionNormalize(
					DirectX::XMLoadFloat4(&transform.rotationQuaternion));

			}
			return DirectX::XMQuaternionRotationRollPitchYaw(
				transform.rotation.x,
				transform.rotation.y,
				transform.rotation.z);

		};
		const auto clampVectorLength = [](
			DirectX::XMVECTOR value,
			float maximumLength) {

			const float length = DirectX::XMVectorGetX(
				DirectX::XMVector3Length(value));
			if (length > maximumLength && length > 0.000001f) {

				return DirectX::XMVectorScale(value, maximumLength / length);

			}
			return value;

		};
		for (ModelInstance& model : m_modelInstances) {

			if (model.swayChains.empty()) {

				model.previousSwayRootVelocity = { 0.0f, 0.0f, 0.0f };
				model.previousSwayRootAngularVelocity = { 0.0f, 0.0f, 0.0f };
				model.swayRootMotionInitialized = false;
				continue;

			}
			if (!m_swayEnabled) {

				model.previousSwayRootVelocity = { 0.0f, 0.0f, 0.0f };
				model.previousSwayRootAngularVelocity = { 0.0f, 0.0f, 0.0f };
				model.swayRootMotionInitialized = false;
				continue;

			}
			if (!model.swayRootMotionInitialized) {

				model.previousSwayRootTransform = model.transform;
				model.previousSwayRootVelocity = { 0.0f, 0.0f, 0.0f };
				model.previousSwayRootAngularVelocity = { 0.0f, 0.0f, 0.0f };
				model.swayRootMotionInitialized = true;
				continue;

			}

			const DirectX::XMVECTOR previousRootPosition =
				DirectX::XMLoadFloat3(&model.previousSwayRootTransform.position);
			const DirectX::XMVECTOR currentRootPosition =
				DirectX::XMLoadFloat3(&model.transform.position);
			const DirectX::XMVECTOR rootTranslation = DirectX::XMVectorSubtract(
				currentRootPosition,
				previousRootPosition);
			const float rootTranslationLength = DirectX::XMVectorGetX(
				DirectX::XMVector3Length(rootTranslation));

			const DirectX::XMVECTOR previousRootRotation =
				loadRootRotationQuaternion(model.previousSwayRootTransform);
			const DirectX::XMVECTOR currentRootRotation =
				loadRootRotationQuaternion(model.transform);
			DirectX::XMVECTOR rootRotationDelta = DirectX::XMQuaternionNormalize(
				DirectX::XMQuaternionMultiply(
					DirectX::XMQuaternionInverse(previousRootRotation),
					currentRootRotation));
			if (DirectX::XMVectorGetW(rootRotationDelta) < 0.0f) {

				rootRotationDelta = DirectX::XMVectorNegate(rootRotationDelta);

			}
			DirectX::XMVECTOR rootRotationAxis;
			float rootRotationAngle = 0.0f;
			DirectX::XMQuaternionToAxisAngle(
				&rootRotationAxis,
				&rootRotationAngle,
				rootRotationDelta);
			rootRotationAxis = DirectX::XMVectorSetW(rootRotationAxis, 0.0f);
			const float rootRotationAxisLengthSquared = DirectX::XMVectorGetX(
				DirectX::XMVector3LengthSq(rootRotationAxis));
			if (rootRotationAxisLengthSquared > 0.000001f) {

				rootRotationAxis = DirectX::XMVector3Normalize(rootRotationAxis);

			}
			else {

				rootRotationAxis = DirectX::XMVectorZero();

			}
			if (rootTranslationLength > SwayRootInertiaMaximumTranslationDiscontinuity ||
				rootRotationAngle > SwayRootInertiaMaximumRotationDiscontinuity) {

				model.previousSwayRootTransform = model.transform;
				model.previousSwayRootVelocity = { 0.0f, 0.0f, 0.0f };
				model.previousSwayRootAngularVelocity = { 0.0f, 0.0f, 0.0f };
				continue;

			}

			const DirectX::XMVECTOR rootVelocityVector = DirectX::XMVectorScale(
				rootTranslation,
				1.0f / frameDeltaSeconds);
			const DirectX::XMVECTOR rootAngularVelocityVector = DirectX::XMVectorScale(
				rootRotationAxis,
				rootRotationAngle / frameDeltaSeconds);

			const DirectX::XMVECTOR previousRootVelocityVector =
				DirectX::XMLoadFloat3(&model.previousSwayRootVelocity);
			const DirectX::XMVECTOR previousRootAngularVelocityVector =
				DirectX::XMLoadFloat3(&model.previousSwayRootAngularVelocity);
			const DirectX::XMVECTOR rootVelocityChange = clampVectorLength(
				DirectX::XMVectorSubtract(
					rootVelocityVector,
					previousRootVelocityVector),
				SwayRootInertiaMaximumLinearVelocityChange);
			const DirectX::XMVECTOR rootAngularVelocityChange = clampVectorLength(
				DirectX::XMVectorSubtract(
					rootAngularVelocityVector,
					previousRootAngularVelocityVector),
				SwayRootInertiaMaximumAngularVelocityChange);
			model.previousSwayRootTransform = model.transform;
			DirectX::XMStoreFloat3(
				&model.previousSwayRootVelocity,
				rootVelocityVector);
			DirectX::XMStoreFloat3(
				&model.previousSwayRootAngularVelocity,
				rootAngularVelocityVector);

			const std::size_t chainCount = std::min(
				model.swayChains.size(),
				model.swayChainSettings.size());
			for (std::size_t chainIndex = 0; chainIndex < chainCount; ++chainIndex) {

				SwayChainRuntime& chain = model.swayChains[chainIndex];
				const SwayChainSettings& chainSettings =
					model.swayChainSettings[chainIndex];
				DirectX::XMVECTOR parentPosition =
					DirectX::XMLoadFloat3(&chain.attachTransform.position);
				for (SwayBoneRuntime& swayBone : chain.bones) {

					const DirectX::XMVECTOR childPosition =
						DirectX::XMLoadFloat3(&swayBone.bodyTransform.position);
					const DirectX::XMVECTOR parentToChild = DirectX::XMVectorSubtract(
						childPosition,
						parentPosition);
					const float parentToChildLengthSquared = std::max(
						DirectX::XMVectorGetX(DirectX::XMVector3LengthSq(parentToChild)),
						SwayRootInertiaMinimumBoneLength * SwayRootInertiaMinimumBoneLength);
					const DirectX::XMVECTOR inertialLinearVelocity =
						DirectX::XMVectorScale(
							rootVelocityChange,
							-chainSettings.rootTranslationInertia);
					const DirectX::XMVECTOR translationAngularKick =
						DirectX::XMVectorScale(
							DirectX::XMVector3Cross(
								parentToChild,
								inertialLinearVelocity),
							1.0f / parentToChildLengthSquared);
					const DirectX::XMVECTOR rotationAngularKick =
						DirectX::XMVectorScale(
							rootAngularVelocityChange,
							-chainSettings.rootRotationInertia);
					const DirectX::XMVECTOR angularKick = clampVectorLength(
						DirectX::XMVectorAdd(
							translationAngularKick,
							rotationAngularKick),
						SwayRootInertiaMaximumAngularKick);

					DirectX::XMFLOAT3 currentAngularVelocity;
					currentAngularVelocity = m_physicsSystem->GetAngularVelocity(
						swayBone.physicsBodyHandle);
					DirectX::XMVECTOR resultingAngularVelocity = DirectX::XMVectorAdd(
						DirectX::XMLoadFloat3(&currentAngularVelocity),
						angularKick);
					resultingAngularVelocity = clampVectorLength(
						resultingAngularVelocity,
						SwayRootInertiaMaximumAngularSpeed);
					DirectX::XMFLOAT3 resultingAngularVelocityValue;
					DirectX::XMStoreFloat3(
						&resultingAngularVelocityValue,
						resultingAngularVelocity);
					m_physicsSystem->SetAngularVelocity(
						swayBone.physicsBodyHandle,
						resultingAngularVelocityValue);
					parentPosition = childPosition;

				}

			}

		}

	}

	/// <summary>
	/// Sway Chainsを初期化する。
	/// </summary>
	void InitializeSwayChains() {

		UINT nextSwayColliderId = 0;
		for (ModelInstance& model : m_modelInstances) {

			if (model.swayChainSettings.empty() &&
				model.swayColliderSettings.empty()) {

				continue;

			}

			if (!model.useSkinning) {

				throw std::runtime_error("Sway chains require a skinned model.");

			}

			model.swayLocalOverrideEnabled.assign(model.skeletonNodes.size(), 0);
			model.swayLocalOverrides.resize(model.skeletonNodes.size());
			for (DirectX::XMFLOAT4X4& overrideMatrix : model.swayLocalOverrides) {

				DirectX::XMStoreFloat4x4(&overrideMatrix, DirectX::XMMatrixIdentity());

			}

			const std::vector<DirectX::XMMATRIX> localNodeTransforms =
				EvaluateAnimatedLocalTransforms(model);
			const std::vector<DirectX::XMMATRIX> globalNodeTransforms =
				BuildGlobalNodeTransforms(model, localNodeTransforms);
			if (nextSwayColliderId + model.swayColliderSettings.size() >
				SwayColliderMaximumCount) {

				throw std::runtime_error("Too many sway colliders for collision filtering.");

			}

			std::unordered_map<std::string, std::uint32_t> swayColliderIds;
			for (UINT colliderIndex = 0;
				colliderIndex < static_cast<UINT>(model.swayColliderSettings.size());
				++colliderIndex) {

				const std::string& colliderName =
					model.swayColliderSettings[colliderIndex].name;
				const bool inserted = swayColliderIds.emplace(
					colliderName,
					1u << nextSwayColliderId).second;
				if (!inserted) {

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

			for (const SwayChainSettings& chainSettings : model.swayChainSettings) {

				model.swayChains.push_back(SwayChainRuntime{});
				SwayChainRuntime& chain = model.swayChains.back();
				chain.attachNodeIndex = FindSkeletonNodeIndex(
					model.skeletonNodes,
					chainSettings.attachBoneName);
				if (chain.attachNodeIndex < 0) {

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
						m_physicsSystem->AddBody(chain.attachTransform, attachPhysics);

				PhysicsSystem::BodyHandle previousBodyHandle = chain.attachBodyHandle;
				int expectedParentNodeIndex = chain.attachNodeIndex;
				chain.bones.reserve(chainSettings.bones.size());
				for (const SwayBoneSettings& boneSettings : chainSettings.bones) {

					SwayBoneRuntime& swayBone = chain.bones.emplace_back();
					swayBone.nodeIndex = FindSkeletonNodeIndex(
						model.skeletonNodes,
						boneSettings.boneName);
					if (swayBone.nodeIndex < 0) {

						throw std::runtime_error(
							"Sway bone was not found: " + boneSettings.boneName);

					}
					if (model.skeletonNodes[swayBone.nodeIndex].parentIndex !=
						expectedParentNodeIndex) {

						throw std::runtime_error(
							"Sway bones must be listed in direct parent-child order: " +
							boneSettings.boneName);

					}
					if (configuredSwayNodes[swayBone.nodeIndex]) {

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
					// Root移動はSway全体をRebaseするため、Sway Boneは離散Collisionで解決する。
					// Speculative CCDは今回のRebase構成でPhysX Bounds Assertの経路になったため使用しない。
					bonePhysics.enableSpeculativeCcd = false;
					bonePhysics.solverPositionIterations =
						SwaySolverPositionIterationCount;
					bonePhysics.solverVelocityIterations =
						SwaySolverVelocityIterationCount;
					bonePhysics.maximumDepenetrationVelocity =
						SwayMaximumDepenetrationVelocity;
					std::uint32_t collisionMask = 0;
					if (chainSettings.collideWithHeadCollider) {

						collisionMask |= PhysicsCollisionLayerSwayHeadCollider;

					}
					if (chainSettings.collideWithBodyCollider) {

						collisionMask |= PhysicsCollisionLayerSwayBodyCollider;

					}
					bonePhysics.disableCollision = collisionMask == 0;
					if (collisionMask != 0) {

						bonePhysics.collisionLayer = PhysicsCollisionLayerSway;
						bonePhysics.collisionMask = collisionMask;

					}
					for (const std::string& ignoredColliderName :
						boneSettings.ignoredColliderNames) {

						const auto colliderIterator =
							swayColliderIds.find(ignoredColliderName);
						if (colliderIterator == swayColliderIds.end()) {

							throw std::runtime_error(
								"Ignored sway collider was not found: " +
								ignoredColliderName);

						}

						bonePhysics.ignoredCollisionIds |= colliderIterator->second;

					}
					swayBone.physicsBodyHandle =
						m_physicsSystem->AddBody(swayBone.bodyTransform, bonePhysics);
					m_physicsSystem->SetBodyDamping(
						swayBone.physicsBodyHandle,
						chainSettings.linearDamping,
						chainSettings.angularDamping);
					swayBone.jointHandle = m_physicsSystem->CreateD6SwayJoint(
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
				++colliderIndex) {

				const SwayColliderSettings& colliderSettings =
					model.swayColliderSettings[colliderIndex];

				const int nodeIndex = FindSkeletonNodeIndex(
					model.skeletonNodes,
					colliderSettings.boneName);
				if (nodeIndex < 0) {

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
				// Kinematic Sway Colliderも同じ理由でSpeculative CCDを使用しない。
				colliderPhysics.enableSpeculativeCcd = false;
				colliderPhysics.collisionLayer =
					colliderSettings.group == SwayColliderGroup::Head
						? PhysicsCollisionLayerSwayHeadCollider
						: PhysicsCollisionLayerSwayBodyCollider;
				colliderPhysics.collisionMask = PhysicsCollisionLayerSway;
				colliderPhysics.collisionId = swayColliderIds.at(
					colliderSettings.name);
				collider.physicsBodyHandle =
					m_physicsSystem->AddBody(collider.bodyTransform, colliderPhysics);

			}

		}

	}

	/// <summary>
	/// Sway Chainsを更新する。
	/// </summary>
	void UpdateSwayChains() {

		for (ModelInstance& model : m_modelInstances) {

			if (model.swayChains.empty()) {

				continue;

			}

			std::vector<DirectX::XMMATRIX> localNodeTransforms =
				EvaluateAnimatedLocalTransforms(model);
			const std::size_t chainSettingsCount = std::min(
				model.swayChains.size(),
				model.swayChainSettings.size());
			for (std::size_t chainIndex = 0; chainIndex < chainSettingsCount; ++chainIndex) {

				SwayChainRuntime& chain = model.swayChains[chainIndex];
				const SwayChainSettings& chainSettings = model.swayChainSettings[chainIndex];
				// animationFollowは60FPS換算の1Frameあたりの割合。Frame時間が変わっても同じ追従速度になるよう変換する。
				const float animationFollowFactor = chainSettings.animationFollow <= 0.0f
					? 0.0f
					: 1.0f - std::pow(
						1.0f - std::min(chainSettings.animationFollow, 0.999f),
						m_swayFrameDeltaSeconds * 60.0f);
				// 平滑化の時定数(秒)から、このFrameで目標へ近づける割合を求める。
				const float smoothingFactor = chainSettings.displaySmoothingSeconds <= 0.0f
					? 1.0f
					: 1.0f - std::exp(-m_swayFrameDeltaSeconds / chainSettings.displaySmoothingSeconds);
				DirectX::XMMATRIX parentWorld = CreateWorldMatrix(chain.attachTransform);

				for (SwayBoneRuntime& swayBone : chain.bones) {

					const DirectX::XMMATRIX boneWorld =
						CreateWorldMatrix(swayBone.bodyTransform);
					DirectX::XMVECTOR parentDeterminant{};
					const DirectX::XMMATRIX simulatedLocalTransform =
						boneWorld * DirectX::XMMatrixInverse(&parentDeterminant, parentWorld);
					bool clamped = false;
					const DirectX::XMMATRIX localTransform = CreateSwayLocalTransform(
						localNodeTransforms[swayBone.nodeIndex],
						simulatedLocalTransform,
						animationFollowFactor,
						chainSettings.maxAngleFromAnimation,
						smoothingFactor,
						swayBone.displayRotation,
						swayBone.hasDisplayRotation,
						clamped);
					// 描画だけ制限しても物理Bodyが暴れ続けるため、制限に当たったBodyは角速度を半分へ落として制限内へ収まりやすくする。
					if (clamped) {

						const DirectX::XMFLOAT3 angularVelocity = m_physicsSystem->GetAngularVelocity(swayBone.physicsBodyHandle);
						m_physicsSystem->SetAngularVelocity(
							swayBone.physicsBodyHandle,
							{ angularVelocity.x * 0.5f, angularVelocity.y * 0.5f, angularVelocity.z * 0.5f });

					}
					DirectX::XMStoreFloat4x4(
						&model.swayLocalOverrides[swayBone.nodeIndex],
						localTransform);
					model.swayLocalOverrideEnabled[swayBone.nodeIndex] = 1;
					localNodeTransforms[swayBone.nodeIndex] = localTransform;
					parentWorld = boneWorld;

				}

			}

		}

	}

	/// <summary>
	/// Animation Clipの不連続切替後にSway Physicsを新しいAnimation Poseへ再同期する。
	/// </summary>
	void ResetDiscontinuousSwayPoses() {

		if (m_physicsSystem == nullptr) {

			return;

		}
		for (ModelInstance& model : m_modelInstances) {

			if (!model.swayPoseResetPending) {

				continue;

			}
			model.swayPoseResetPending = false;
			std::fill(
				model.swayLocalOverrideEnabled.begin(),
				model.swayLocalOverrideEnabled.end(),
				0);
			const std::vector<DirectX::XMMATRIX> animatedLocalTransforms =
				EvaluateAnimatedLocalTransforms(model);
			const std::vector<DirectX::XMMATRIX> animatedGlobalTransforms =
				BuildGlobalNodeTransforms(model, animatedLocalTransforms);

			// 旧Clipの速度やConstraint誤差を新Clipへ持ち越さないよう、
			// Chain全体を同じAnimation Poseへ移してDynamic Bodyの運動を消す。
			for (SwayChainRuntime& chain : model.swayChains) {

				chain.attachTransform = CreateTransformFromMatrix(
					CreateBoneWorldMatrix(
						model,
						animatedGlobalTransforms[chain.attachNodeIndex]));
				chain.attachTransform.scale = { 1.0f, 1.0f, 1.0f };
				m_physicsSystem->SetBodyTransform(
					chain.attachBodyHandle,
					chain.attachTransform);
				PhysicsSystem::BodyHandle previousBodyHandle = chain.attachBodyHandle;

				for (SwayBoneRuntime& swayBone : chain.bones) {

					swayBone.bodyTransform = CreateTransformFromMatrix(
						CreateBoneWorldMatrix(
							model,
							animatedGlobalTransforms[swayBone.nodeIndex]));
					swayBone.bodyTransform.scale = { 1.0f, 1.0f, 1.0f };
					swayBone.hasDisplayRotation = false;
					m_physicsSystem->ResetDynamicBody(
						swayBone.physicsBodyHandle,
						swayBone.bodyTransform);
					m_physicsSystem->ResetSwayJointFrames(
						swayBone.jointHandle,
						previousBodyHandle,
						swayBone.physicsBodyHandle);
					previousBodyHandle = swayBone.physicsBodyHandle;

				}

			}
			for (SwayColliderRuntime& collider : model.swayColliders) {

				collider.bodyTransform = CreateSwayColliderTransform(
					model,
					animatedGlobalTransforms[collider.nodeIndex],
					collider.localPosition);
				m_physicsSystem->SetBodyTransform(
					collider.physicsBodyHandle,
					collider.bodyTransform);

			}
			model.previousSwayRootVelocity = { 0.0f, 0.0f, 0.0f };
			model.previousSwayRootAngularVelocity = { 0.0f, 0.0f, 0.0f };
			model.swayRootMotionInitialized = false;
			for (SwayChainRuntime& chain : model.swayChains) {

				chain.hasPreviousAttachModel = false;

			}

		}

	}

	/// <summary>
	/// Attach Boneの前FrameからのModel空間の動きのうち、慣性として残さない分だけ揺れ物を剛体的に運ぶ。
	/// 攻撃などで頭が素早く動いても、揺れ物へ伝わる加速を一部に抑え、Joint Driveが急に引っ張られるのを防ぐ。
	/// </summary>
	/// <param name="chain">運ぶSway Chain</param>
	/// <param name="settings">Chainの物理設定</param>
	/// <param name="currentAttachModel">今FrameのAttach BoneのModel空間Matrix</param>
	/// <param name="modelWorld">ModelのWorld Matrix</param>
	void CarrySwayChainWithAttach(
		SwayChainRuntime& chain,
		const SwayChainSettings& settings,
		const DirectX::XMMATRIX& currentAttachModel,
		const DirectX::XMMATRIX& modelWorld) {

		DirectX::XMVECTOR previousScale{};
		DirectX::XMVECTOR previousRotation{};
		DirectX::XMVECTOR previousTranslation{};
		DirectX::XMVECTOR currentScale{};
		DirectX::XMVECTOR currentRotation{};
		DirectX::XMVECTOR currentTranslation{};
		if (!DirectX::XMMatrixDecompose(
				&previousScale,
				&previousRotation,
				&previousTranslation,
				DirectX::XMLoadFloat4x4(&chain.previousAttachModel)) ||
			!DirectX::XMMatrixDecompose(
				&currentScale,
				&currentRotation,
				&currentTranslation,
				currentAttachModel)) {

			return;

		}

		// 慣性として残す割合以外を運ぶ。Teleportのような大きな動きは全量運び、揺れ物が置いて行かれないようにする。
		float carry = 1.0f - settings.attachInertia;
		const float distance = DirectX::XMVectorGetX(DirectX::XMVector3Length(
			DirectX::XMVectorSubtract(currentTranslation, previousTranslation)));
		const float cosine = std::clamp(
			std::fabs(DirectX::XMVectorGetX(DirectX::XMQuaternionDot(previousRotation, currentRotation))),
			0.0f,
			1.0f);
		const float angle = 2.0f * std::acos(cosine);
		if (distance > SwayAttachTeleportDistance || angle > SwayAttachTeleportAngle) {

			carry = 1.0f;

		}
		if (carry <= 0.0f) {

			return;

		}

		const DirectX::XMMATRIX fromModel =
			DirectX::XMMatrixRotationQuaternion(previousRotation) *
			DirectX::XMMatrixTranslationFromVector(previousTranslation);
		const DirectX::XMMATRIX toModel =
			DirectX::XMMatrixRotationQuaternion(DirectX::XMQuaternionSlerp(previousRotation, currentRotation, carry)) *
			DirectX::XMMatrixTranslationFromVector(DirectX::XMVectorLerp(previousTranslation, currentTranslation, carry));
		Transform fromWorld = CreateTransformFromMatrix(fromModel * modelWorld);
		Transform toWorld = CreateTransformFromMatrix(toModel * modelWorld);
		fromWorld.scale = { 1.0f, 1.0f, 1.0f };
		toWorld.scale = { 1.0f, 1.0f, 1.0f };
		for (SwayBoneRuntime& swayBone : chain.bones) {

			m_physicsSystem->RebaseBody(swayBone.physicsBodyHandle, fromWorld, toWorld);

			// 残った慣性でも暴れすぎないよう、移動速度に上限を設ける。
			if (settings.maxLinearSpeed > 0.0f) {

				const DirectX::XMFLOAT3 velocity = m_physicsSystem->GetLinearVelocity(swayBone.physicsBodyHandle);
				const DirectX::XMVECTOR velocityVector = DirectX::XMLoadFloat3(&velocity);
				const float speed = DirectX::XMVectorGetX(DirectX::XMVector3Length(velocityVector));
				if (speed > settings.maxLinearSpeed) {

					DirectX::XMFLOAT3 clamped{};
					DirectX::XMStoreFloat3(&clamped, DirectX::XMVectorScale(velocityVector, settings.maxLinearSpeed / speed));
					m_physicsSystem->SetLinearVelocity(swayBone.physicsBodyHandle, clamped);

				}

			}

		}

	}

		/// <summary>
		/// Sway Kinematic Targetsを更新する。
		/// </summary>
		void UpdateSwayKinematicTargets() {

		for (ModelInstance& model : m_modelInstances) {

			if (model.swayChains.empty() && model.swayColliders.empty()) {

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

			const DirectX::XMMATRIX modelWorld = CreateWorldMatrix(model.transform);
			const std::size_t chainCount = std::min(model.swayChains.size(), model.swayChainSettings.size());
			for (std::size_t chainIndex = 0; chainIndex < chainCount; ++chainIndex) {

				SwayChainRuntime& chain = model.swayChains[chainIndex];
				const SwayChainSettings& chainSettings = model.swayChainSettings[chainIndex];

				// Attach Boneの動きの大半を揺れ物ごと運び、慣性として残す分だけJoint Driveに追わせる。
				const DirectX::XMMATRIX attachModel =
					CreateBoneModelMatrix(model, animatedGlobalTransforms[chain.attachNodeIndex]);
				if (m_swayEnabled && chain.hasPreviousAttachModel && chainSettings.attachInertia < 1.0f) {

					CarrySwayChainWithAttach(chain, chainSettings, attachModel, modelWorld);

				}
				DirectX::XMStoreFloat4x4(&chain.previousAttachModel, attachModel);
				chain.hasPreviousAttachModel = true;

				chain.attachTransform = CreateTransformFromMatrix(
					CreateBoneWorldMatrix(
						model,
						animatedGlobalTransforms[chain.attachNodeIndex]));
				chain.attachTransform.scale = { 1.0f, 1.0f, 1.0f };
					m_physicsSystem->SetKinematicTarget(
					chain.attachBodyHandle,
					chain.attachTransform);

			}

			for (SwayColliderRuntime& collider : model.swayColliders) {

				collider.bodyTransform = CreateSwayColliderTransform(
					model,
					animatedGlobalTransforms[collider.nodeIndex],
					collider.localPosition);
					m_physicsSystem->SetKinematicTarget(
					collider.physicsBodyHandle,
					collider.bodyTransform);

			}

		}

		}

	/// <summary>
	/// World Matrixを生成する。
	/// </summary>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <returns>対象Resourceの現在Transformを返す。</returns>
	DirectX::XMMATRIX CreateWorldMatrix(const Transform& transform) const{

		// Transformのscale、rotation、positionをWorld行列にまとめる。
		const DirectX::XMMATRIX scale = DirectX::XMMatrixScaling(
			transform.scale.x,
			transform.scale.y,
			transform.scale.z);

		DirectX::XMMATRIX rotation;
		if (transform.useQuaternion) {

			const DirectX::XMVECTOR rotationQuaternion =
				DirectX::XMLoadFloat4(&transform.rotationQuaternion);
			rotation = DirectX::XMMatrixRotationQuaternion(
				DirectX::XMQuaternionNormalize(rotationQuaternion));

		}
		else {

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

	/// <summary>
	/// View Matrixを生成する。
	/// </summary>
	/// <returns>生成したView Matrixを返す。</returns>
	DirectX::XMMATRIX CreateViewMatrix() const{

		// Cameraの位置、注視点、上方向からView行列を作る。
		// LookAtなので、eyeを動かしてもtargetを見続ける。
		const DirectX::XMVECTOR eye = DirectX::XMLoadFloat3(&m_camera.eye);
		const DirectX::XMVECTOR target = DirectX::XMLoadFloat3(&m_camera.target);
		const DirectX::XMVECTOR up = DirectX::XMLoadFloat3(&m_camera.up);

		return DirectX::XMMatrixLookAtLH(eye, target, up);

	}

	/// <summary>
	/// Projection Matrixを生成する。
	/// </summary>
	/// <returns>生成したProjection Matrixを返す。</returns>
	DirectX::XMMATRIX CreateProjectionMatrix() const{

		// 画面の縦横比に合わせて透視投影行列を作る。
		const float aspectRatio = static_cast<float>(m_clientWidth) / static_cast<float>(m_clientHeight);

		return DirectX::XMMatrixPerspectiveFovLH(
			DirectX::XMConvertToRadians(m_camera.fovY),
			aspectRatio,
			m_camera.nearZ,
			m_camera.farZ);

	}


	/// <summary>
	/// Screen Uiを構築する。
	/// </summary>
	void BuildScreenUi() {

		m_spriteRenderer.BeginFrame(
			static_cast<float>(m_clientWidth),
			static_cast<float>(m_clientHeight));

			for (const RuntimeSprite& runtimeSprite : m_runtimeSprites) {

			if (runtimeSprite.data.visible == 0) {

				continue;

			}
			SpriteDrawData sprite;
			sprite.textureIndex = runtimeSprite.textureIndex;
			sprite.position = {
				runtimeSprite.data.position[0],
				runtimeSprite.data.position[1]
			};
			sprite.size = {
				runtimeSprite.data.size[0],
				runtimeSprite.data.size[1]
			};
			sprite.color = {
				runtimeSprite.data.color[0],
				runtimeSprite.data.color[1],
				runtimeSprite.data.color[2],
				runtimeSprite.data.color[3]
			};
			sprite.layer = runtimeSprite.data.layer;
			sprite.usesRadialFill = runtimeSprite.data.radialFillEnabled != 0;
			sprite.radialFill = runtimeSprite.data.radialFill;
				m_spriteRenderer.DrawSprite(sprite);

			}

			for (const RuntimeText& runtimeText : m_runtimeTexts) {

				if (runtimeText.data.visible == 0 ||
					runtimeText.font == nullptr ||
					runtimeText.fontTextureIndex == InvalidTextureIndex) {

					continue;

				}
				TextDrawData text;
				text.text = runtimeText.text;
				text.position = {
					runtimeText.data.position[0],
					runtimeText.data.position[1]
				};
				text.color = {
					runtimeText.data.color[0],
					runtimeText.data.color[1],
					runtimeText.data.color[2],
					runtimeText.data.color[3]
				};
				text.fontSize = runtimeText.data.fontSize;
				text.layer = runtimeText.data.layer;
				text.alignment = static_cast<TextHorizontalAlignment>(runtimeText.data.alignment);
				m_spriteRenderer.DrawText(
					*runtimeText.font,
					runtimeText.fontTextureIndex,
					text);

			}

		}

		/// <summary>
		/// Particle Verticesを構築する。
		/// </summary>
		void BuildParticleVertices() {

		if (m_particleVertexMappedData[m_frameIndex] == nullptr) {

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

			if (m_particleEffectManager == nullptr) {

				return;

			}
			const std::vector<ParticleDrawData>& drawParticles =
				m_particleEffectManager->GetDrawParticles();
		for (const ParticleDrawData& particle : drawParticles) {

				const UINT textureIndex = ResolveParticleTextureIndex(particle.texture);
				const UINT batchStartVertex = m_particleVertexCount;

			if (m_particleTrailEnabled &&
				particle.trailEnabled &&
				particle.trailSampleCount > 0) {

				const UINT trailSampleCount =
					std::min(particle.trailSampleCount, ParticleEffectTrailSampleCount);
				for (int trailIndex = static_cast<int>(trailSampleCount) - 1;
					trailIndex >= 0;
					--trailIndex) {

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

					if (particle.trailRibbon) {

						const DirectX::XMFLOAT3& newer = trailIndex == 0
							? particle.position : particle.trailPositions[trailIndex - 1];
						AppendParticleRibbon(particle.trailPositions[trailIndex], newer, color,
							particle.trailSize * fade, particle.trailSize * std::min(fade + 1.0f / static_cast<float>(trailSampleCount), 1.0f), forward, right);

					}
					else {

						AppendParticleQuad(particle.trailPositions[trailIndex], color, size, right, up);

					}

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
			if (batchVertexCount > 0) {

				m_particleDrawBatches.push_back({
					textureIndex,
					batchStartVertex,
					batchVertexCount,
					particle.blend == ParticleBlendMode::Alpha });

			}

		}

		BuildPhysicsDebugVertices();

	}

	/// <summary>
	/// Physics Debug Verticesを構築する。
	/// </summary>
	void BuildPhysicsDebugVertices() {

		m_physicsDebugStartVertex = m_particleVertexCount;
		m_physicsDebugVertexCount = 0;
		if (!m_physicsDebugDrawEnabled) {

			return;

		}

			if (m_physicsSystem == nullptr) {

				return;

			}
			m_physicsSystem->GetDebugShapes(m_physicsDebugShapes);
		for (const PhysicsDebugShape& debugShape : m_physicsDebugShapes) {

			if (debugShape.shapeType == PhysicsShapeType::Box) {

				AppendPhysicsDebugBox(debugShape);

			}
			else if (debugShape.shapeType == PhysicsShapeType::Capsule) {

				AppendPhysicsDebugCapsule(debugShape);

			}
			else {

				AppendPhysicsDebugRoundShape(debugShape);

			}

		}

		m_physicsDebugVertexCount =
			m_particleVertexCount - m_physicsDebugStartVertex;

	}

	/// <summary>
	/// Physics Debug Boxを追加する。
	/// </summary>
	/// <param name="debugShape">1件のPhysics Debug Shape</param>
	void AppendPhysicsDebugBox(const PhysicsDebugShape& debugShape) {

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
		for (const std::array<UINT, 2>& edge : edges) {

			AppendPhysicsDebugLine(
				corners[edge[0]],
				corners[edge[1]],
				world,
				color);

		}

	}

	/// <summary>
	/// Physics Debug Capsuleを追加する。
	/// </summary>
	/// <param name="debugShape">1件のPhysics Debug Shape</param>
	void AppendPhysicsDebugCapsule(const PhysicsDebugShape& debugShape) {

		const float radius = debugShape.capsuleRadius;
		const float halfHeight = debugShape.capsuleHalfHeight;
		const float segmentCount = static_cast<float>(PhysicsDebugCurveSegmentCount);
		const DirectX::XMMATRIX world = CreateWorldMatrix(debugShape.transform);
		const DirectX::XMFLOAT4 color = debugShape.isTrigger
			? DirectX::XMFLOAT4{ 1.0f, 1.0f, 0.0f, 1.0f }
			: DirectX::XMFLOAT4{ 0.0f, 1.0f, 0.0f, 1.0f };

		for (UINT segmentIndex = 0;
			segmentIndex < PhysicsDebugCurveSegmentCount;
			++segmentIndex) {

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

	/// <summary>
	/// SphereとCylinderの実際の外周を線で描く。
	/// </summary>
	/// <param name="shape">描画するShape</param>
	void AppendPhysicsDebugRoundShape(const PhysicsDebugShape& shape) {

		const bool sphere = shape.shapeType == PhysicsShapeType::Sphere;
		const float radius = shape.capsuleRadius;
		const float half = shape.capsuleHalfHeight;
		const auto world = CreateWorldMatrix(shape.transform);
		const DirectX::XMFLOAT4 color = shape.isTrigger
			? DirectX::XMFLOAT4{ 1, 1, 0, 1 } : DirectX::XMFLOAT4{ 0, 1, 0, 1 };
		for (UINT index = 0; index < PhysicsDebugCurveSegmentCount; ++index) {

			const float a = DirectX::XM_2PI * static_cast<float>(index) / PhysicsDebugCurveSegmentCount;
			const float b = DirectX::XM_2PI * static_cast<float>(index + 1) / PhysicsDebugCurveSegmentCount;
			if (sphere) {

				AppendPhysicsDebugLine({ radius * std::cos(a), 0, radius * std::sin(a) }, { radius * std::cos(b), 0, radius * std::sin(b) }, world, color);
				AppendPhysicsDebugLine({ radius * std::cos(a), radius * std::sin(a), 0 }, { radius * std::cos(b), radius * std::sin(b), 0 }, world, color);
				AppendPhysicsDebugLine({ 0, radius * std::cos(a), radius * std::sin(a) }, { 0, radius * std::cos(b), radius * std::sin(b) }, world, color);

			}
			else {

				AppendPhysicsDebugLine({ radius * std::cos(a), half, radius * std::sin(a) }, { radius * std::cos(b), half, radius * std::sin(b) }, world, color);
				AppendPhysicsDebugLine({ radius * std::cos(a), -half, radius * std::sin(a) }, { radius * std::cos(b), -half, radius * std::sin(b) }, world, color);
				if (index % (PhysicsDebugCurveSegmentCount / 4) == 0) {

					AppendPhysicsDebugLine({ radius * std::cos(a), -half, radius * std::sin(a) }, { radius * std::cos(a), half, radius * std::sin(a) }, world, color);

				}

			}

		}

	}

	/// <summary>
	/// Physics Debug Lineを追加する。
	/// </summary>
	/// <param name="localStart">補間開始Local Position</param>
	/// <param name="localEnd">補間終了Local Position</param>
	/// <param name="world">描画またはPhysicsへ適用するWorld Matrix</param>
	/// <param name="color">RGBA Color 4成分</param>
	void AppendPhysicsDebugLine(
		const DirectX::XMFLOAT3& localStart,
		const DirectX::XMFLOAT3& localEnd,
		const DirectX::XMMATRIX& world,
		const DirectX::XMFLOAT4& color) {

		if (m_particleVertexCount + 2 > ParticleVertexBufferMaxVertexCount) {

			return;

		}

		const DirectX::XMVECTOR start =
			DirectX::XMVector3TransformCoord(DirectX::XMLoadFloat3(&localStart), world);
		const DirectX::XMVECTOR end =
			DirectX::XMVector3TransformCoord(DirectX::XMLoadFloat3(&localEnd), world);
		const std::array<DirectX::XMVECTOR, 2> positions = { start, end };
		for (DirectX::XMVECTOR position : positions) {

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

	/// <summary>
	/// Particle Texture Indexを設定値や登録情報から解決する。
	/// </summary>
	/// <param name="textureName">MaterialまたはModelが参照するTexture名</param>
	/// <returns>解決したParticle Texture Indexを返す。</returns>
	UINT ResolveParticleTextureIndex(const std::string& textureName) {

		if (textureName.empty()) {

			return m_whiteTextureIndex;

		}

		std::filesystem::path texturePath = std::filesystem::path(textureName);
		const std::wstring cacheKey = NormalizeTextureCacheKey(texturePath);
		const auto iterator = m_particleTextureIndices.find(cacheKey);
		if (iterator != m_particleTextureIndices.end()) {

			return iterator->second;

		}

		const UINT textureIndex = CreateTextureFromFile(texturePath);
		m_particleTextureIndices.emplace(cacheKey, textureIndex);

		return textureIndex;

	}

	/// <summary>
	/// 隣接するTrail Sample間へCameraを向く帯の四角形を追加する。
	/// </summary>
	/// <param name="older">古いSampleのWorld位置</param>
	/// <param name="newer">新しいSampleのWorld位置</param>
	/// <param name="color">フェードを反映したRGBA</param>
	/// <param name="olderWidth">古い端の半幅</param>
	/// <param name="newerWidth">新しい端の半幅</param>
	/// <param name="cameraForward">Cameraの前方向</param>
	/// <param name="cameraRight">Cameraと平行な線に使う幅方向</param>
	void AppendParticleRibbon(const DirectX::XMFLOAT3& older, const DirectX::XMFLOAT3& newer,
		const DirectX::XMFLOAT4& color, float olderWidth, float newerWidth,
		DirectX::FXMVECTOR cameraForward, DirectX::FXMVECTOR cameraRight) {

		if (m_particleVertexCount + 6 > ParticleVertexBufferMaxVertexCount) {

			return;

		}
		const DirectX::XMVECTOR start = DirectX::XMLoadFloat3(&older);
		const DirectX::XMVECTOR end = DirectX::XMLoadFloat3(&newer);
		const DirectX::XMVECTOR tangent = DirectX::XMVectorSubtract(end, start);
		if (DirectX::XMVectorGetX(DirectX::XMVector3LengthSq(tangent)) < 1.0e-8f) {

			return;

		}
		// Cameraの視線と線分に直交する方向へ幅を持たせ、遠近の向きに依存しない帯にする。
		DirectX::XMVECTOR side = DirectX::XMVector3Cross(cameraForward, tangent);
		side = DirectX::XMVectorGetX(DirectX::XMVector3LengthSq(side)) < 1.0e-8f
			? cameraRight : DirectX::XMVector3Normalize(side);
		const DirectX::XMVECTOR startSide = DirectX::XMVectorScale(side, olderWidth);
		const DirectX::XMVECTOR endSide = DirectX::XMVectorScale(side, newerWidth);
		const std::array<DirectX::XMVECTOR, 4> corners = {
			DirectX::XMVectorAdd(start, startSide), DirectX::XMVectorSubtract(start, startSide),
			DirectX::XMVectorAdd(end, endSide), DirectX::XMVectorSubtract(end, endSide)
		};
		const std::array<UINT, 6> indices = { 0, 2, 1, 1, 2, 3 };
		// RibbonのUV.xを負にし、Pixel Shaderへ幅方向の減衰を指定する。
		const std::array<DirectX::XMFLOAT2, 4> texcoords = { DirectX::XMFLOAT2{-1, 0}, {-1, 1}, {-1, 0}, {-1, 1} };
		for (UINT index : indices) {

			ParticleVertex& vertex = m_particleVertexMappedData[m_frameIndex][m_particleVertexCount++];
			DirectX::XMFLOAT3 position;
			DirectX::XMStoreFloat3(&position, corners[index]);
			vertex.position[0] = position.x;
			vertex.position[1] = position.y;
			vertex.position[2] = position.z;
			vertex.color[0] = color.x;
			vertex.color[1] = color.y;
			vertex.color[2] = color.z;
			vertex.color[3] = color.w;
			vertex.texcoord[0] = texcoords[index].x;
			vertex.texcoord[1] = texcoords[index].y;

		}

	}
	/// <summary>
	/// Particle Quadを追加する。
	/// </summary>
	/// <param name="center">BoundsまたはCollider中心</param>
	/// <param name="color">RGBA Color 4成分</param>
	/// <param name="size">Buffer / Image / Resourceの要素数またはByte数</param>
	/// <param name="right">UI / Camera計算に使う右方向Vector</param>
	/// <param name="up">CameraまたはListenerの上方向Vector</param>
	void AppendParticleQuad(
		const DirectX::XMFLOAT3& center,
		const DirectX::XMFLOAT4& color,
		float size,
		DirectX::XMVECTOR right,
		DirectX::XMVECTOR up) {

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

		if (m_particleVertexCount + static_cast<UINT>(positions.size()) > ParticleMaxVertexCount) {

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

		for (size_t vertexIndex = 0; vertexIndex < positions.size(); ++vertexIndex) {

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

	/// <summary>
	/// Constant Bufferを更新する。
	/// </summary>
	void UpdateConstantBuffer() {

		const DirectX::XMMATRIX view = CreateViewMatrix();
		const DirectX::XMMATRIX projection = CreateProjectionMatrix();
		const DirectionalShadowSettings shadowSettings{ m_shadowViewDistance, m_shadowCameraSize,
			m_shadowCameraDistance, m_shadowCameraNearZ, m_shadowCameraFarZ, m_shadowMapSize,
			m_shadowNearSplit, m_shadowMiddleSplit, m_shadowBlendFraction };
		const float aspect = static_cast<float>(m_clientWidth) / static_cast<float>(m_clientHeight);
		m_shadowFrame = DirectionalShadowProjection::Create(m_camera, m_sceneLightManager.GetDirectionalLightDirection(), aspect, shadowSettings);
		// 既存Custom ShaderのScene定数配置は変えず、従来の投影欄には遠景の行列を残す。
		const auto lightViewProjection = m_shadowFrame.projections.back();
		const float shadowDepthBias = m_shadowFrame.constants.biases.z;

		for (ModelInstance& model : m_modelInstances) {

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
			constantBuffer.lightDirection.w = shadowDepthBias;
			constantBuffer.lightParams.z = m_normalTextureEnabled ? 1.0f : 0.0f;
			constantBuffer.lightParams.w = m_directionalShadowStrength;

			std::memcpy(
				model.constantBufferMappedData[m_frameIndex],
				&constantBuffer,
				sizeof(constantBuffer));

			if (model.useSkinning && model.skinningConstantBufferMappedData[m_frameIndex] != nullptr) {

				SkinningConstantBuffer skinningConstantBuffer{};
				if (model.visual.poseFrozen) {

					skinningConstantBuffer = model.visual.frozenPose;

				}
				else {

					BuildSkinningConstantBuffer(model, skinningConstantBuffer);

				}

				std::memcpy(
					model.skinningConstantBufferMappedData[m_frameIndex],
					&skinningConstantBuffer,
					sizeof(skinningConstantBuffer));

			}

		}

		for (InstancedModelGroup& group : m_instancedModelGroups) {

			SceneConstantBuffer constantBuffer{};
			if (group.visibility.IsPrepared()) {

				group.visibility.Update(view * projection, m_shadowFrame.projections);

			}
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
			constantBuffer.lightDirection.w = shadowDepthBias;
			constantBuffer.lightParams.z = m_normalTextureEnabled ? 1.0f : 0.0f;
			constantBuffer.lightParams.w = m_directionalShadowStrength;

			std::memcpy(
				group.constantBufferMappedData[m_frameIndex],
				&constantBuffer,
				sizeof(constantBuffer));

			if (group.useSkinning &&
				group.skinningConstantBufferMappedData[m_frameIndex] != nullptr) {

				SkinningConstantBuffer skinningConstantBuffer{};
				BuildSkinningConstantBuffer(
					group,
					skinningConstantBuffer);
				std::memcpy(
					group.skinningConstantBufferMappedData[m_frameIndex],
					&skinningConstantBuffer,
					sizeof(skinningConstantBuffer));

			}

			if (group.hasNonOpaqueSubMeshes &&
				group.instanceBufferMappedData[m_frameIndex] != nullptr) {

				group.drawInstances = group.instances;
				std::sort(
					group.drawInstances.begin(),
					group.drawInstances.end(),
					[&](const InstanceData& left, const InstanceData& right) {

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

			if (m_gpuInstancingEnabled) {

				continue;

			}

			const std::vector<InstanceData>& nonInstancedDrawInstances =
				group.hasNonOpaqueSubMeshes ? group.drawInstances : group.instances;
			for (size_t instanceIndex = 0; instanceIndex < nonInstancedDrawInstances.size(); ++instanceIndex) {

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
				nonInstancedConstantBuffer.lightDirection.w = shadowDepthBias;
				nonInstancedConstantBuffer.lightParams.z = m_normalTextureEnabled ? 1.0f : 0.0f;
				nonInstancedConstantBuffer.lightParams.w = m_directionalShadowStrength;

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

		if (m_particleConstantBufferMappedData[m_frameIndex] != nullptr) {

			std::memcpy(
				m_particleConstantBufferMappedData[m_frameIndex],
				&particleConstantBuffer,
				sizeof(particleConstantBuffer));

		}

	}

		/// <summary>
		/// Mapped Constant / Instance BufferをUnmapし、再生成可能な状態へ戻す。
		/// </summary>
		/// <param name="unmapParticleBuffers">Model再構築時にParticle用Mapped Bufferも解除する場合はtrue</param>
		void UnmapConstantBuffers(bool unmapParticleBuffers = true) {

		for (ModelInstance& model : m_modelInstances) {

			for (size_t frameIndex = 0; frameIndex < model.constantBuffers.size(); ++frameIndex) {

				if (model.constantBuffers[frameIndex] != nullptr &&
					model.constantBufferMappedData[frameIndex] != nullptr) {

					model.constantBuffers[frameIndex]->Unmap(0, nullptr);
					model.constantBufferMappedData[frameIndex] = nullptr;

				}

			}

			for (size_t frameIndex = 0; frameIndex < model.skinningConstantBuffers.size(); ++frameIndex) {

				if (model.skinningConstantBuffers[frameIndex] != nullptr &&
					model.skinningConstantBufferMappedData[frameIndex] != nullptr) {

					model.skinningConstantBuffers[frameIndex]->Unmap(0, nullptr);
					model.skinningConstantBufferMappedData[frameIndex] = nullptr;

				}

			}

		}

			for (InstancedModelGroup& group : m_instancedModelGroups) {

				for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

				if (group.instanceBuffers[frameIndex] != nullptr &&
					group.instanceBufferMappedData[frameIndex] != nullptr) {

					group.instanceBuffers[frameIndex]->Unmap(0, nullptr);
					group.instanceBufferMappedData[frameIndex] = nullptr;

				}

			}

			for (size_t frameIndex = 0; frameIndex < group.constantBuffers.size(); ++frameIndex) {

				if (group.constantBuffers[frameIndex] != nullptr &&
					group.constantBufferMappedData[frameIndex] != nullptr) {

					group.constantBuffers[frameIndex]->Unmap(0, nullptr);
					group.constantBufferMappedData[frameIndex] = nullptr;

				}

			}

			for (size_t frameIndex = 0; frameIndex < group.skinningConstantBuffers.size(); ++frameIndex) {

				if (group.skinningConstantBuffers[frameIndex] != nullptr &&
					group.skinningConstantBufferMappedData[frameIndex] != nullptr) {

					group.skinningConstantBuffers[frameIndex]->Unmap(0, nullptr);
					group.skinningConstantBufferMappedData[frameIndex] = nullptr;

				}

			}

			for (size_t constantBufferIndex = 0;
				constantBufferIndex < group.nonInstancedConstantBuffers.size();
				++constantBufferIndex) {

				for (size_t frameIndex = 0;
					frameIndex < group.nonInstancedConstantBuffers[constantBufferIndex].size();
					++frameIndex) {

					if (group.nonInstancedConstantBuffers[constantBufferIndex][frameIndex] != nullptr &&
						group.nonInstancedConstantBufferMappedData[constantBufferIndex][frameIndex] != nullptr) {

						group.nonInstancedConstantBuffers[constantBufferIndex][frameIndex]->Unmap(0, nullptr);
						group.nonInstancedConstantBufferMappedData[constantBufferIndex][frameIndex] = nullptr;

					}

				}

				}

			}
			if (!unmapParticleBuffers) {

				return;

			}

			for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

			if (m_particleVertexBuffers[frameIndex] != nullptr &&
				m_particleVertexMappedData[frameIndex] != nullptr) {

				m_particleVertexBuffers[frameIndex]->Unmap(0, nullptr);
				m_particleVertexMappedData[frameIndex] = nullptr;

			}

			if (m_particleConstantBuffers[frameIndex] != nullptr &&
				m_particleConstantBufferMappedData[frameIndex] != nullptr) {

				m_particleConstantBuffers[frameIndex]->Unmap(0, nullptr);
				m_particleConstantBufferMappedData[frameIndex] = nullptr;

			}

		}

	}

	/// <summary>
	/// For Gpuの完了を待つ。
	/// </summary>
	void WaitForGpu() {

		const uint64_t fenceValue = Signal();
		WaitForFenceValue(fenceValue);

	}

	/// <summary>
	/// Command QueueへFence Signalを発行し、今回のFence値を返す。
	/// </summary>
	/// <returns>SignalしたFence値を返す。</returns>
	uint64_t Signal() {

		const uint64_t fenceValue = m_nextFenceValue;
		ThrowIfFailed(m_commandQueue->Signal(m_fence.Get(), fenceValue), "CommandQueue Signal");

		++m_nextFenceValue;

		return fenceValue;

	}

	/// <summary>
	/// For Frameの完了を待つ。
	/// </summary>
	/// <param name="frameContext">現在FrameのCommand AllocatorとFence状態</param>
	void WaitForFrame(const FrameContext& frameContext) {

		if (frameContext.fenceValue == 0) {

			return;

		}

		WaitForFenceValue(frameContext.fenceValue);

	}

	/// <summary>
	/// Message処理とDevice切断の確認を続けながらFence完了を待つ。
	/// </summary>
	/// <param name="fenceValue">GPU完了待ちの対象Fence値</param>
	void WaitForFenceValue(uint64_t fenceValue) {

		uint64_t completedValue = m_fence->GetCompletedValue();
		if (completedValue == std::numeric_limits<uint64_t>::max()) {

			// Device切断時のUINT64_MAXを、GPUが全作業を完了した値と扱わない。
			ThrowIfFailed(m_device->GetDeviceRemovedReason(), "GPU fence device removed");
			throw std::runtime_error("GPU fence returned an invalid completed value.");

		}
		if (completedValue >= fenceValue) {

			return;

		}

		ThrowIfFailed(m_fence->SetEventOnCompletion(fenceValue, m_fenceEvent), "Fence SetEventOnCompletion");
		while (completedValue < fenceValue) {

			// Frame待ち・Upload・Resize・終了処理で同じ待ち方を使う。
			// TimeoutはAllocatorの再利用許可ではなく、Device確認のためだけに使う。
			m_windowSystem->WaitForEvent(m_fenceEvent, GpuWaitCheckMilliseconds);
			ThrowIfFailed(m_device->GetDeviceRemovedReason(), "GPU fence wait device removed");
			completedValue = m_fence->GetCompletedValue();

		}

	}

	// Rendererより長く生存し、GPU待ち中のWindow Messageを処理する管理元を保持する。
	WindowSystem* m_windowSystem = nullptr;
	// factoryを保持する。
	ComPtr<IDXGIFactory6> m_factory;
	// deviceを保持する。
	ComPtr<ID3D12Device> m_device;
	// command Queueを保持する。
	ComPtr<ID3D12CommandQueue> m_commandQueue;
	// swap Chainを保持する。
	ComPtr<IDXGISwapChain3> m_swapChain;
	// rtv Heapを保持する。
	ComPtr<ID3D12DescriptorHeap> m_rtvHeap;
	// dsv Heapを保持する。
	ComPtr<ID3D12DescriptorHeap> m_dsvHeap;
	// srv Heapを保持する。
	ComPtr<ID3D12DescriptorHeap> m_srvHeap;
	// render Targetsを保持する。
	std::array<ComPtr<ID3D12Resource>, MaximumFrameBufferCount> m_renderTargets;
	// frame Contextsを保持する。
	std::array<FrameContext, MaximumFrameBufferCount> m_frameContexts;
	// resource Upload Contextsを保持する。
	std::array<ResourceUploadContext, ResourceUploadContextCount> m_resourceUploadContexts;
	// depth Bufferを保持する。
	ComPtr<ID3D12Resource> m_depthBuffer;
	// 対象外の面を描く前の受信面深度を保持する。
	ComPtr<ID3D12Resource> m_decalReceiverDepth;
	// 保存した受信面深度のSRVを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_decalReceiverDepthSrvGpuHandle{};
	// 環境描画の設定とPSOを保持する。
	EnvironmentRenderer m_environment;
	// 投影箱の一覧と共有描画PSOを保持する。
	DecalRenderer m_decals;
	// Drawごとに固定し、FrameのFenceに従って再利用するMaterial定数を保持する。
	MaterialConstantArena m_materialConstants;
	// Cameraの移動に依存しないSkybox Textureの共有Indexを保持する。
	UINT m_skyboxTextureIndex = InvalidTextureIndex;
	// Model再構築でもSkybox Textureを生存させる参照Keyを保持する。
	std::wstring m_skyboxTextureCacheKey;
	// Fogが参照するScene DepthのSRVを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_sceneDepthSrvGpuHandle{};
	// HDRの発光を保持するFog合成先を保持する。
	ComPtr<ID3D12Resource> m_fogColorTexture;
	// Fog合成先のRTVを保持する。
	D3D12_CPU_DESCRIPTOR_HANDLE m_fogColorRtvHandle{};
	// Fog合成先のSRVを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_fogColorSrvGpuHandle{};
	// command Listを保持する。
	ComPtr<ID3D12GraphicsCommandList> m_commandList;
	// fenceを保持する。
	ComPtr<ID3D12Fence> m_fence;
	// root Signatureを保持する。
	ComPtr<ID3D12RootSignature> m_rootSignature;
	// pipeline State Managerを保持する。
	PipelineStateManager m_pipelineStateManager;
	// vertex Bufferを保持する。
	ComPtr<ID3D12Resource> m_vertexBuffer;
	// index Bufferを保持する。
	ComPtr<ID3D12Resource> m_indexBuffer;
	// morph Target Bufferを保持する。
	ComPtr<ID3D12Resource> m_morphTargetBuffer;
	// particle Vertex Buffersを保持する。
	std::array<ComPtr<ID3D12Resource>, MaximumFrameBufferCount> m_particleVertexBuffers;
	// particle Constant Buffersを保持する。
	std::array<ComPtr<ID3D12Resource>, MaximumFrameBufferCount> m_particleConstantBuffers;
	// scene Color Textureを保持する。
	ComPtr<ID3D12Resource> m_sceneColorTexture;
	// bloom Extract Textureを保持する。
	ComPtr<ID3D12Resource> m_bloomExtractTexture;
	// bloom Horizontal Blur Textureを保持する。
	ComPtr<ID3D12Resource> m_bloomHorizontalBlurTexture;
	// bloom Vertical Blur Textureを保持する。
	ComPtr<ID3D12Resource> m_bloomVerticalBlurTexture;
	// post Process First Textureを保持する。
	ComPtr<ID3D12Resource> m_postProcessFirstTexture;
	// post Process Second Textureを保持する。
	ComPtr<ID3D12Resource> m_postProcessSecondTexture;
	// 距離別の影Texture・深度Viewを保持する。
	CascadedShadowMap m_cascadedShadowMap;
	// 今Frameで共用する影の投影とGPU定数を保持する。
	DirectionalShadowFrame m_shadowFrame{};
	// 現在描く影の距離段を保持する。
	UINT m_shadowCascadeIndex = 0;
	// vertex Shaderを保持する。
	std::vector<uint8_t> m_vertexShader;
	// instanced Vertex Shaderを保持する。
	std::vector<uint8_t> m_instancedVertexShader;
	// skinned Vertex Shaderを保持する。
	std::vector<uint8_t> m_skinnedVertexShader;
	// skinned Instanced Vertex Shaderを保持する。
	std::vector<uint8_t> m_skinnedInstancedVertexShader;
	// shadow Vertex Shaderを保持する。
	std::vector<uint8_t> m_shadowVertexShader;
	// Alpha切り抜きも扱うDepth専用Pixel Shaderを保持する。
	std::vector<uint8_t> m_shadowPixelShader;
	// instanced Shadow Vertex Shaderを保持する。
	std::vector<uint8_t> m_instancedShadowVertexShader;
	// skinned Shadow Vertex Shaderを保持する。
	std::vector<uint8_t> m_skinnedShadowVertexShader;
	// skinned Instanced Shadow Vertex Shaderを保持する。
	std::vector<uint8_t> m_skinnedInstancedShadowVertexShader;
	// fullscreen Vertex Shaderを保持する。
	std::vector<uint8_t> m_fullscreenVertexShader;
	// phong Pixel Shaderを保持する。
	std::vector<uint8_t> m_phongPixelShader;
	// normal Pixel Shaderを保持する。
	std::vector<uint8_t> m_normalPixelShader;
	// fullscreen Pixel Shaderを保持する。
	std::vector<uint8_t> m_fullscreenPixelShader;
	// particle Vertex Shaderを保持する。
	std::vector<uint8_t> m_particleVertexShader;
	// particle Pixel Shaderを保持する。
	std::vector<uint8_t> m_particlePixelShader;
	// bloom Extract Pixel Shaderを保持する。
	std::vector<uint8_t> m_bloomExtractPixelShader;
	// bloom Blur Pixel Shaderを保持する。
	std::vector<uint8_t> m_bloomBlurPixelShader;
	// bloom Composite Pixel Shaderを保持する。
	std::vector<uint8_t> m_bloomCompositePixelShader;
	// vertex Buffer Viewを保持する。
	D3D12_VERTEX_BUFFER_VIEW m_vertexBufferView{};
	// particle Vertex Buffer Viewsを保持する。
	std::array<D3D12_VERTEX_BUFFER_VIEW, MaximumFrameBufferCount> m_particleVertexBufferViews{};
	// index Buffer Viewを保持する。
	D3D12_INDEX_BUFFER_VIEW m_indexBufferView{};
	// index Countを保持する。
	UINT m_indexCount = 0;
	// particle Vertex Countを保持する。
	UINT m_particleVertexCount = 0;
	// physics Debug Start Vertexを保持する。
	UINT m_physicsDebugStartVertex = 0;
	// physics Debug Vertex Countを保持する。
	UINT m_physicsDebugVertexCount = 0;
	// particle Draw Batchesを保持する。
	std::vector<ParticleDrawBatch> m_particleDrawBatches;
	// physics Debug Shapesを保持する。
	std::vector<PhysicsDebugShape> m_physicsDebugShapes;
	// post Processを保持する。
	std::vector<PostProcessRuntime> m_postProcess;
	// post Process Material Idsを保持する。
	std::vector<std::uint64_t> m_postProcessMaterialIds;
	// custom Model Pipeline Statesを保持する。
	std::unordered_map<std::string, ComPtr<ID3D12PipelineState>> m_customModelPipelineStates;
	// custom Fullscreen Pipeline Statesを保持する。
	std::unordered_map<std::string, ComPtr<ID3D12PipelineState>> m_customFullscreenPipelineStates;
	// viewportを保持する。
	D3D12_VIEWPORT m_viewport{};
	// scissor Rectを保持する。
	D3D12_RECT m_scissorRect{};
	// scene Color Rtv Handleを保持する。
	D3D12_CPU_DESCRIPTOR_HANDLE m_sceneColorRtvHandle{};
	// bloom Extract Rtv Handleを保持する。
	D3D12_CPU_DESCRIPTOR_HANDLE m_bloomExtractRtvHandle{};
	// bloom Horizontal Blur Rtv Handleを保持する。
	D3D12_CPU_DESCRIPTOR_HANDLE m_bloomHorizontalBlurRtvHandle{};
	// bloom Vertical Blur Rtv Handleを保持する。
	D3D12_CPU_DESCRIPTOR_HANDLE m_bloomVerticalBlurRtvHandle{};
	// post Process First Rtv Handleを保持する。
	D3D12_CPU_DESCRIPTOR_HANDLE m_postProcessFirstRtvHandle{};
	// post Process Second Rtv Handleを保持する。
	D3D12_CPU_DESCRIPTOR_HANDLE m_postProcessSecondRtvHandle{};
	// scene Color Srv Gpu Handleを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_sceneColorSrvGpuHandle{};
	// bloom Extract Srv Gpu Handleを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_bloomExtractSrvGpuHandle{};
	// bloom Horizontal Blur Srv Gpu Handleを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_bloomHorizontalBlurSrvGpuHandle{};
	// bloom Vertical Blur Srv Gpu Handleを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_bloomVerticalBlurSrvGpuHandle{};
	// post Process First Srv Gpu Handleを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_postProcessFirstSrvGpuHandle{};
	// post Process Second Srv Gpu Handleを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_postProcessSecondSrvGpuHandle{};
	// shadow Map Srv Gpu Handleを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_shadowMapSrvGpuHandle{};
	// morph Target Srv Gpu Handleを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE m_morphTargetSrvGpuHandle{};
		// SRV Descriptor Indexと同じ添字でTexture Resourceを保持する。解放済みSlotはResourceがnullになる。
		std::vector<TextureResource> m_textures;
		// 解放済みTexture Descriptor Slotを再利用するためのIndexを保持する。
		std::vector<UINT> m_freeTextureIndices;
		// Logical Path単位でGPU Textureを共有するCacheを保持する。
		std::unordered_map<std::wstring, UINT> m_texturePathIndices;
		// 現在のModel / Runtime Materialが参照するTexture Cache Keyを保持する。
		std::unordered_set<std::wstring> m_modelTextureCacheKeys;
		// Base / Specular Texture未指定時に使う1x1 White Texture Indexを保持する。
		UINT m_whiteTextureIndex = InvalidTextureIndex;
		// Emission未指定時に使う1x1 Black Texture Indexを保持する。
		UINT m_blackTextureIndex = InvalidTextureIndex;
		// Normal Map未指定時に使うFlat Normal Texture Indexを保持する。
		UINT m_flatNormalTextureIndex = InvalidTextureIndex;
		// Particle JSONから参照したTextureの共有Cache KeyとDescriptor Indexを保持する。
		std::unordered_map<std::wstring, UINT> m_particleTextureIndices;
	// materialsを保持する。
	std::vector<Material> m_materials;
	// sub Meshesを保持する。
	std::vector<SubMesh> m_subMeshes;
		// model Instancesを保持する。
		std::vector<ModelInstance> m_modelInstances;
		// instanced Model Groupsを保持する。
		std::vector<InstancedModelGroup> m_instancedModelGroups;
		// runtime Model Definitionsを保持する。
		std::vector<RuntimeModelDefinition> m_runtimeModelDefinitions;
		// runtime Materialsを保持する。
		std::vector<RuntimeMaterialResource> m_runtimeMaterials;
		// runtime Spritesを保持する。
		std::vector<RuntimeSprite> m_runtimeSprites;
		// runtime Fontsを保持する。
		std::vector<RuntimeFont> m_runtimeFonts;
		// runtime Textsを保持する。
		std::vector<RuntimeText> m_runtimeTexts;
		// shadow Model Draw Itemsを保持する。
		std::vector<ModelSubMeshDrawItem> m_shadowModelDrawItems;
	// opaque Model Draw Itemsを保持する。
	std::vector<ModelSubMeshDrawItem> m_opaqueModelDrawItems;
	// transparent Model Draw Itemsを保持する。
	std::vector<ModelSubMeshDrawItem> m_nonOpaqueModelDrawItems;
	// shadow Instanced Draw Itemsを保持する。
	std::vector<InstancedSubMeshDrawItem> m_shadowInstancedDrawItems;
	// opaque Instanced Draw Itemsを保持する。
	std::vector<InstancedSubMeshDrawItem> m_opaqueInstancedDrawItems;
	// transparent Instanced Draw Itemsを保持する。
	std::vector<InstancedSubMeshDrawItem> m_nonOpaqueInstancedDrawItems;
		// particle Constant Buffer Mapped Dataを保持する。
		std::array<uint8_t*, MaximumFrameBufferCount> m_particleConstantBufferMappedData{};
		// particle Vertex Mapped Dataを保持する。
		std::array<ParticleVertex*, MaximumFrameBufferCount> m_particleVertexMappedData{};
		// cameraを保持する。
		Camera m_camera;
		// prepared Assetsを保持する。
		PreparedAssetCache* m_preparedAssets = nullptr;
		// physics Systemを保持する。
		PhysicsSystem* m_physicsSystem = nullptr;
		// particle Effect Managerを保持する。
		const ParticleEffectManager* m_particleEffectManager = nullptr;
		// Effekseer Effectの再生管理と描画を保持する。
		EffekseerSystem m_effekseer;
		// scene Light Managerを保持する。
		SceneLightManager m_sceneLightManager;
		// sprite Rendererを保持する。
		SpriteRenderer m_spriteRenderer;
		// debug Uiを保持する。
		DebugUi m_debugUi;
		// startup Timingsを保持する。
		std::vector<StartupTiming> m_startupTimings;
		// fence Eventを保持する。
		HANDLE m_fenceEvent = nullptr;
	// feature Levelを保持する。
	D3D_FEATURE_LEVEL m_featureLevel = D3D_FEATURE_LEVEL_11_0;
	// rtv Descriptor Sizeを保持する。
	UINT m_rtvDescriptorSize = 0;
		// srv Descriptor Sizeを保持する。
		UINT m_srvDescriptorSize = 0;
		// frame Indexを保持する。
		UINT m_frameIndex = 0;
		// external Frame Contextを保持する。
		FrameContext* m_externalFrameContext = nullptr;
		// active Resource Upload Context Indexを保持する。
		UINT m_activeResourceUploadContextIndex = ResourceUploadContextCount;
		// next Resource Upload Context Indexを保持する。
		UINT m_nextResourceUploadContextIndex = 0;
		// next Fence Valueを保持する。
		uint64_t m_nextFenceValue = 1;
		// startup Time Millisecondsを保持する。
		float m_startupTimeMilliseconds = 0.0f;
		// model Import Time Millisecondsを保持する。
		float m_modelImportTimeMilliseconds = 0.0f;
		// texture Decode Time Millisecondsを保持する。
		float m_textureDecodeTimeMilliseconds = 0.0f;
		// texture Resource Time Millisecondsを保持する。
		float m_textureResourceTimeMilliseconds = 0.0f;
		// clear Colorを保持する。
		std::array<float, 4> m_clearColor{};
		// bloom Thresholdを保持する。
		float m_bloomThreshold = 0.0f;
		// bloom Kneeを保持する。
		float m_bloomKnee = 0.0f;
		// bloom Strengthを保持する。
		float m_bloomStrength = 0.0f;
		// bloom Blur Scaleを保持する。
		float m_bloomBlurScale = 0.0f;
		// shadow Camera Distanceを保持する。
		float m_shadowCameraDistance = 0.0f;
		// shadow Camera Sizeを保持する。
		float m_shadowCameraSize = 0.0f;
		// shadow Camera Near Zを保持する。
		float m_shadowCameraNearZ = 0.0f;
		// shadow Camera Far Zを保持する。
		float m_shadowCameraFarZ = 0.0f;
		// 実際のCameraから影を受ける視錐台の奥行きを保持する。
		float m_shadowViewDistance = 0.0f;
		// 近景の終了距離を保持する。
		float m_shadowNearSplit = 0.0f;
		// 中景の終了距離を保持する。
		float m_shadowMiddleSplit = 0.0f;
		// 各段末尾の補間割合を保持する。
		float m_shadowBlendFraction = 0.0f;
		// directional Shadow Strengthを保持する。
		float m_directionalShadowStrength = 0.9f;
		// render Modeを保持する。
		RenderMode m_renderMode = RenderMode::Phong;
		// normal Texture Enabledかどうかを保持する。
		bool m_normalTextureEnabled = false;
		// gpu Instancing Enabledかどうかを保持する。
		bool m_gpuInstancingEnabled = false;
		// bloom Enabledかどうかを保持する。
		bool m_bloomEnabled = false;
		// particle Trail Enabledかどうかを保持する。
		bool m_particleTrailEnabled = false;
		// Debug UI Enabled flag.
		bool m_debugUiEnabled = false;
		// Physics Debug Draw Enabled flag.
		bool m_physicsDebugDrawEnabled = false;
		// sway Enabledかどうかを保持する。
		bool m_swayEnabled = false;
		// Sway Boneの描画回転をAnimationへ戻す計算に使う、直近Frameの経過秒数を保持する。
		float m_swayFrameDeltaSeconds = 1.0f / 60.0f;
		// vsync Enabledかどうかを保持する。
		bool m_vsyncEnabled = false;
	// tearing Supportedかどうかを保持する。
	bool m_tearingSupported = false;
	// resource Upload Batch Activeかどうかを保持する。
	bool m_resourceUploadBatchActive = false;
	// model Resources Dirtyかどうかを保持する。
	bool m_modelResourcesDirty = false;
	// next Runtime Resource Idを保持する。
	std::uint64_t m_nextRuntimeResourceId = 1;
		// client Widthを保持する。
		UINT m_clientWidth = 0;
		// client Heightを保持する。
		UINT m_clientHeight = 0;
		// frame Buffer Countを保持する。
		UINT m_frameBufferCount = 0;
		// shadow Map Sizeを保持する。
		UINT m_shadowMapSize = 0;

};

/// <summary>
/// RenderingSystemで受け渡すDataをまとめる構造体。
/// </summary>
struct RenderingSystem::Implementation {

	// rendererを保持する。
	std::unique_ptr<D3D12Renderer> renderer;

};

/// <summary>
/// Rendering Systemを初期化する。
/// </summary>
RenderingSystem::RenderingSystem()
	: m_implementation(std::make_unique<Implementation>()) {

}

/// <summary>
/// Rendering Systemを破棄する。
/// </summary>
RenderingSystem::~RenderingSystem() {

	try {

		Shutdown();

	}
	catch (...) {

	}

}

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
/// <param name="window">描画対象WindowとMessageを処理する管理元</param>
/// <param name="settings">Initializeへ適用する設定Data</param>
/// <param name="preparedAssets">Workerで準備済みCPU Asset Cache</param>
/// <param name="physicsSystem">Bone Sway連携に参照するPhysicsSystem</param>
/// <param name="particleEffects">描画対象Particle一覧</param>
/// <param name="audioInitializationTimeMilliseconds">Audio Subsystem初期化に要した時間（ms）</param>
void RenderingSystem::Initialize(
	WindowSystem& window,
	const CoreBuildSettings& settings,
	PreparedAssetCache& preparedAssets,
	PhysicsSystem& physicsSystem,
	const ParticleEffectManager& particleEffects,
	float audioInitializationTimeMilliseconds) {

	if (m_implementation->renderer != nullptr) {

		throw std::runtime_error("RenderingSystem is already initialized.");

	}
	m_implementation->renderer = std::make_unique<D3D12Renderer>();
	try {

		m_implementation->renderer->Configure(settings);
		m_implementation->renderer->BindDependencies(
			preparedAssets,
			physicsSystem,
			particleEffects);
		m_implementation->renderer->Initialize(
			window,
			audioInitializationTimeMilliseconds);

	}
	catch (...) {

		// Partial InitializeでもD3D12/Model Physicsを同じ管理元から回収する。
		m_implementation->renderer->Shutdown();
		m_implementation->renderer.reset();
		throw;

	}

}

/// <summary>
/// Effekseer Systemを参照する。所有権はRenderingSystemに残る。
/// </summary>
/// <returns>Effekseer Systemへの参照</returns>
EffekseerSystem& RenderingSystem::Effekseer() {

	if (m_implementation->renderer == nullptr) {

		throw std::runtime_error("RenderingSystem is not initialized.");

	}
	return m_implementation->renderer->Effekseer();

}

/// <summary>
/// 所有するResourceを終了処理して解放する。
/// </summary>
void RenderingSystem::Shutdown() {

	if (m_implementation->renderer == nullptr) {

		return;

	}
	m_implementation->renderer->Shutdown();
	m_implementation->renderer.reset();

}

/// <summary>
/// Animationsを更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void RenderingSystem::UpdateAnimations(double deltaSeconds) {

	m_implementation->renderer->AdvanceAnimations(deltaSeconds);

}

/// <summary>
/// Physics Frameを事前準備する。
/// </summary>
void RenderingSystem::PreparePhysicsFrame() {

	m_implementation->renderer->PreparePhysicsFrame();

}

/// <summary>
/// Physics Frameを適用する。
/// </summary>
void RenderingSystem::ApplyPhysicsFrame() {

	m_implementation->renderer->ApplyPhysicsFrame();

}

/// <summary>
/// Debug Uiを更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
/// <param name="fps">計測したFrames Per Second</param>
/// <param name="toggleVisibility">Debug UI表示切替要求</param>
/// <param name="audioDebugData">audioDebugへ適用するData</param>
/// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
int RenderingSystem::UpdateDebugUi(
	double deltaSeconds,
	double fps,
	bool toggleVisibility,
	const RenderingAudioDebugData& audioDebugData) {

	return m_implementation->renderer->UpdateDebugUi(
		deltaSeconds,
		fps,
		toggleVisibility,
		audioDebugData);

}

/// <summary>
/// Debug UIが表示中か返す。
/// </summary>
/// <returns>表示中ならtrue</returns>
bool RenderingSystem::IsDebugUiVisible() const{

	return m_implementation->renderer->IsDebugUiVisible();

}

/// <summary>
/// Frameを開始する。
/// </summary>
void RenderingSystem::BeginFrame() {

	m_implementation->renderer->BeginExternalFrame();

}

/// <summary>
/// Frameを終了する。
/// </summary>
void RenderingSystem::EndFrame() {

	m_implementation->renderer->EndExternalFrame();

}

/// <summary>
/// 対象のSizeを変更する。
/// </summary>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
void RenderingSystem::Resize(std::uint32_t width, std::uint32_t height) {

	m_implementation->renderer->Resize(width, height);

}

/// <summary>
/// Fullscreenを設定する。
/// </summary>
/// <param name="fullscreenEnabled">Exclusive Fullscreenを要求する場合はtrue</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool RenderingSystem::SetFullscreen(bool fullscreenEnabled) {

	return m_implementation->renderer->SetFullscreen(fullscreenEnabled);

}

/// <summary>
/// Exclusive Fullscreenかどうかを確認する。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool RenderingSystem::IsExclusiveFullscreen() const{

	return m_implementation->renderer->IsExclusiveFullscreen();

}

/// <summary>
/// Cameraを設定する。
/// </summary>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
void RenderingSystem::SetCamera(const CoreCameraData& camera) {

	m_implementation->renderer->SetCamera(camera);

}

/// <summary>
/// Skyboxと距離Fogの設定を描画本体へ渡す。
/// </summary>
/// <param name="environment">適用する環境設定</param>
void RenderingSystem::SetEnvironment(const CoreEnvironmentData& environment) {

	m_implementation->renderer->SetEnvironment(environment);

}

/// <summary>
/// デカール一覧を描画担当へ配送する。
/// </summary>
/// <param name="decals">投影箱の一覧</param>
void RenderingSystem::SetDecals(const std::vector<DecalDrawData>& decals) {

	m_implementation->renderer->SetDecals(decals);

}

/// <summary>
/// Render Settingsを設定する。
/// </summary>
/// <param name="settings">SetRenderSettingsへ適用する設定Data</param>
void RenderingSystem::SetRenderSettings(const CoreRenderSettingsData& settings) {

	m_implementation->renderer->SetRenderSettings(settings);

}

/// <summary>
/// Modelを生成する。
/// </summary>
/// <param name="createData">createへ適用するData</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>生成したModelを返す。</returns>
std::uint64_t RenderingSystem::CreateModel(
	const CoreModelCreateData& createData,
	const Transform& transform) {

	return m_implementation->renderer->CreateModel(createData, transform);

}

/// <summary>
/// Modelを破棄する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void RenderingSystem::DestroyModel(std::uint64_t modelId) {

	m_implementation->renderer->DestroyModel(modelId);

}

/// <summary>
/// Model Transformを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void RenderingSystem::SetModelTransform(std::uint64_t modelId, const Transform& transform) {

	m_implementation->renderer->SetModelTransform(modelId, transform);

}

/// <summary>
/// Model Materialを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void RenderingSystem::SetModelMaterial(
	std::uint64_t modelId,
	std::uint32_t materialSlot,
	std::uint64_t materialId) {

	m_implementation->renderer->SetModelMaterial(modelId, materialSlot, materialId);

}

/// <summary>
/// Model Materialを初期状態へ戻す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
void RenderingSystem::ResetModelMaterial(
	std::uint64_t modelId,
	std::uint32_t materialSlot) {

	m_implementation->renderer->ResetModelMaterial(modelId, materialSlot);

}

/// <summary>
/// Model Enabledを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void RenderingSystem::SetModelEnabled(std::uint64_t modelId, bool enabled) {

	m_implementation->renderer->SetModelEnabled(modelId, enabled);

}

/// <summary>
/// Model Animationを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="clipName">再生するAnimation Clip名</param>
/// <param name="restart">先頭から再開する場合はtrue</param>
void RenderingSystem::SetModelAnimation(
	std::uint64_t modelId,
	std::string_view clipName,
	bool restart) {

	m_implementation->renderer->SetModelAnimation(modelId, clipName, restart);

}

/// <summary>
/// Model Animation Playbackを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="loop">Loop再生する場合はtrue</param>
/// <param name="speed">再生または移動に使用するSpeed</param>
void RenderingSystem::SetModelAnimationPlayback(
	std::uint64_t modelId,
	bool loop,
	float speed) {

	m_implementation->renderer->SetModelAnimationPlayback(modelId, loop, speed);

}

/// <summary>
/// 現在Clipの指定秒へ移り、切替中の補間と揺れ物を再同期する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="seconds">0以上の有限秒。準備済みClipの終端を超える値は終端へ収める</param>
void RenderingSystem::SetModelAnimationTime(std::uint64_t modelId, float seconds) {

	m_implementation->renderer->SetModelAnimationTime(modelId, seconds);

}

/// <summary>
/// Model Animation Finishedかどうかを確認する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool RenderingSystem::IsModelAnimationFinished(std::uint64_t modelId) const{

	return m_implementation->renderer->IsModelAnimationFinished(modelId);

}

/// <summary>
/// 現在のAnimation時刻でのSkeleton NodeのModel空間位置を取得する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="nodeName">Skeleton Node名</param>
/// <param name="outPosition">見つかった場合のModel空間位置</param>
/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
bool RenderingSystem::TryGetModelNodePosition(
	std::uint64_t modelId,
	std::string_view nodeName,
	DirectX::XMFLOAT3& outPosition) const{

	return m_implementation->renderer->TryGetModelNodePosition(modelId, nodeName, outPosition);

}

/// <summary>
/// Skeleton NodeのLocal回転へ、Animationの上から重ねる回転Offsetを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="nodeName">Skeleton Node名</param>
/// <param name="rotation">重ねる回転（Quaternion）</param>
/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
bool RenderingSystem::SetModelNodeRotationOffset(
	std::uint64_t modelId,
	std::string_view nodeName,
	const DirectX::XMFLOAT4& rotation) {

	return m_implementation->renderer->SetModelNodeRotationOffset(modelId, nodeName, rotation);

}

/// <summary>
/// Animationの上から重ねた回転Offsetをすべて外す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void RenderingSystem::ClearModelNodeRotationOffsets(std::uint64_t modelId) {

	m_implementation->renderer->ClearModelNodeRotationOffsets(modelId);

}

/// <summary>
/// 次のClip切り替えから使うCrossfadeの秒数を設定する。0ならカットで切り替える。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="seconds">補間にかける秒数</param>
void RenderingSystem::SetModelAnimationCrossfade(std::uint64_t modelId, float seconds) {

	m_implementation->renderer->SetModelAnimationCrossfade(modelId, seconds);

}

/// <summary>
/// 同一Modelの表示Poseを複写し、AnimationとSwayを固定する。
/// </summary>
/// <param name="destinationId">固定表示先のRuntime ID</param>
/// <param name="sourceId">表示Poseの取得元Runtime ID</param>
void RenderingSystem::CopyModelPoseFrom(std::uint64_t destinationId, std::uint64_t sourceId) {

	m_implementation->renderer->CopyModelPoseFrom(destinationId, sourceId);

}

/// <summary>
/// Instanceだけの色・Alpha・合成方法を設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="tint">RGB倍率とAlpha倍率</param>
/// <param name="blendMode">Instance固有の合成方法</param>
void RenderingSystem::SetModelTintOverride(std::uint64_t modelId, const DirectX::XMFLOAT4& tint, CoreBlendMode blendMode) {

	m_implementation->renderer->SetModelTintOverride(modelId, tint, blendMode);

}

/// <summary>
/// 非Instanced Modelの描画層を設定する。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="renderLayer">Sceneまたは画面効果後</param>
void RenderingSystem::SetModelRenderLayer(std::uint64_t modelId, CoreRenderLayer renderLayer) {

	m_implementation->renderer->SetModelRenderLayer(modelId, renderLayer);

}

/// <summary>
/// Modelのデカール受信をRendererへ渡す。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="receivesDecals">投影を受けるか</param>
void RenderingSystem::SetModelReceivesDecals(std::uint64_t modelId, bool receivesDecals) {

	m_implementation->renderer->SetModelReceivesDecals(modelId, receivesDecals);

}

/// <summary>
/// 指定した元SlotをこのModel Instanceだけ非表示にする。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="slots">非表示にする元Slot名</param>
void RenderingSystem::SetModelHiddenSourceSlots(std::uint64_t modelId, const std::vector<std::string>& slots) {

	m_implementation->renderer->SetModelHiddenSourceSlots(modelId, slots);

}

/// <summary>
/// 非Instanced Modelの全SlotのMaterialを上書きする。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="materialId">共有Material ID。0で解除</param>
void RenderingSystem::SetModelMaterialForAllSlots(std::uint64_t modelId, std::uint64_t materialId) {

	m_implementation->renderer->SetModelMaterialForAllSlots(modelId, materialId);

}

/// <summary>
/// 独立したMorph Weightを置き換える。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="requests">名前とWeight</param>
void RenderingSystem::SetModelMorphWeights(std::uint64_t modelId, const std::vector<std::pair<std::string, float>>& requests) {

	m_implementation->renderer->SetModelMorphWeights(modelId, requests);

}

/// <summary>
/// 読み込み済みModelのMorph名を取得する。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <returns>改行区切りのUTF-8名</returns>
std::string RenderingSystem::GetModelMorphNames(std::uint64_t modelId) {

	return m_implementation->renderer->GetModelMorphNames(modelId);

}

/// <summary>
/// Model Morphを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="targetName">AnimationまたはMorphの対象名</param>
/// <param name="weight">Morph Targetへ適用するWeight</param>
void RenderingSystem::SetModelMorph(
	std::uint64_t modelId,
	std::string_view targetName,
	float weight) {

	m_implementation->renderer->SetModelMorph(modelId, targetName, weight);

}

/// <summary>
/// Model Morphsをクリアする。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void RenderingSystem::ClearModelMorphs(std::uint64_t modelId) {

	m_implementation->renderer->ClearModelMorphs(modelId);

}

/// <summary>
/// Materialを生成する。
/// </summary>
/// <returns>生成したMaterialを返す。</returns>
std::uint64_t RenderingSystem::CreateMaterial() {

	return m_implementation->renderer->CreateMaterial();

}

/// <summary>
/// Materialを破棄する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void RenderingSystem::DestroyMaterial(std::uint64_t materialId) {

	m_implementation->renderer->DestroyMaterial(materialId);

}

/// <summary>
/// Material Builtin Shaderを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderName">BuiltinまたはCustom Shader名</param>
void RenderingSystem::SetMaterialBuiltinShader(
	std::uint64_t materialId,
	std::string_view shaderName) {

	m_implementation->renderer->SetMaterialBuiltinShader(materialId, shaderName);

}

/// <summary>
/// Material Custom Shaderを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderAssetPath">shaderAssetのLogical PathまたはFile Path</param>
void RenderingSystem::SetMaterialCustomShader(
	std::uint64_t materialId,
	std::string_view shaderAssetPath) {

	m_implementation->renderer->SetMaterialCustomShader(materialId, shaderAssetPath);

}

/// <summary>
/// Material Floatを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="parameterName">Material Parameter名</param>
/// <param name="value">Material float Parameterへ設定する値</param>
void RenderingSystem::SetMaterialFloat(
	std::uint64_t materialId,
	std::string_view parameterName,
	float value) {

	m_implementation->renderer->SetMaterialFloat(materialId, parameterName, value);

}

/// <summary>
/// Material Vector4を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="parameterName">Material Parameter名</param>
/// <param name="value">SetMaterialVector4へ適用する値</param>
void RenderingSystem::SetMaterialVector4(
	std::uint64_t materialId,
	std::string_view parameterName,
	const std::array<float, 4>& value) {

	m_implementation->renderer->SetMaterialVector4(materialId, parameterName, value);

}

/// <summary>
/// Material Textureを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="textureName">MaterialまたはModelが参照するTexture名</param>
/// <param name="texturePath">Texture AssetのPath</param>
void RenderingSystem::SetMaterialTexture(
	std::uint64_t materialId,
	std::string_view textureName,
	const std::filesystem::path& texturePath) {

	m_implementation->renderer->SetMaterialTexture(materialId, textureName, texturePath);

}

/// <summary>
/// Material Visibleを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="visible">描画対象にする場合はtrue</param>
void RenderingSystem::SetMaterialVisible(std::uint64_t materialId, bool visible) {

	m_implementation->renderer->SetMaterialVisible(materialId, visible);

}


/// <summary>
/// 元の合成方法とSlot名で演出の描画対象を制限する。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="opaqueOnly">元SlotがOpaqueの時だけ表示するか</param>
/// <param name="excludedSlots">除外する元Slot名</param>
void RenderingSystem::SetMaterialSurfaceSelection(std::uint64_t materialId, bool opaqueOnly, const std::vector<std::string>& excludedSlots) {

	m_implementation->renderer->SetMaterialSurfaceSelection(materialId, opaqueOnly, excludedSlots);

}

/// <summary>
/// Slotの元TextureとDiffuse色を演出Materialへ引き継ぐかを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="enabled">継承する場合はtrue</param>
void RenderingSystem::SetMaterialSurfaceInheritance(std::uint64_t materialId, bool enabled) {

	m_implementation->renderer->SetMaterialSurfaceInheritance(materialId, enabled);

}

/// <summary>
/// 描画用途に対応するPSOを再生前にCacheへ用意する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="useSkinning">SkinningのModel描画</param>
/// <param name="usage">Model・Fullscreen・Decalの準備用途</param>
void RenderingSystem::PrepareMaterial(std::uint64_t materialId, bool useSkinning, CoreMaterialUsage usage) {

	m_implementation->renderer->PrepareMaterial(materialId, useSkinning, usage);

}

/// <summary>
/// Materialの合成方法を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="blendMode">合成方法</param>
void RenderingSystem::SetMaterialBlendMode(
	std::uint64_t materialId,
	CoreBlendMode blendMode) {

	m_implementation->renderer->SetMaterialBlendMode(materialId, blendMode);

}

/// <summary>
/// Post Processをクリアする。
/// </summary>
void RenderingSystem::ClearPostProcess() {

	m_implementation->renderer->ClearPostProcess();

}

/// <summary>
/// Post Processを追加する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void RenderingSystem::AddPostProcess(std::uint64_t materialId) {

	m_implementation->renderer->AddPostProcess(materialId);

}

/// <summary>
/// Spriteを生成する。
/// </summary>
/// <param name="texturePath">Texture AssetのPath</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
/// <returns>生成したSpriteを返す。</returns>
std::uint64_t RenderingSystem::CreateSprite(
	const std::filesystem::path& texturePath,
	const CoreSpriteData& spriteData) {

	return m_implementation->renderer->CreateSprite(texturePath, spriteData);

}

/// <summary>
/// Sprite Dataを設定する。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
void RenderingSystem::SetSpriteData(
	std::uint64_t spriteId,
	const CoreSpriteData& spriteData) {

	m_implementation->renderer->SetSpriteData(spriteId, spriteData);

}

/// <summary>
/// Spriteを破棄する。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
void RenderingSystem::DestroySprite(std::uint64_t spriteId) {

	m_implementation->renderer->DestroySprite(spriteId);

}

/// <summary>
/// Font Resourceを生成する。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
/// <returns>生成したFont Resourceを返す。</returns>
std::uint64_t RenderingSystem::CreateFontResource(const CoreFontCreateData& fontData) {

	return m_implementation->renderer->CreateFontResource(fontData);

}

/// <summary>
/// Fontを破棄する。
/// </summary>
/// <param name="fontId">対象FontのRuntime ID</param>
void RenderingSystem::DestroyFont(std::uint64_t fontId) {

	m_implementation->renderer->DestroyFont(fontId);

}

/// <summary>
/// Textを生成する。
/// </summary>
/// <param name="fontId">対象FontのRuntime ID</param>
/// <param name="text">設定または変換する文字列</param>
/// <param name="textData">Textへ適用する描画Data</param>
/// <returns>生成したTextを返す。</returns>
std::uint64_t RenderingSystem::CreateText(
	std::uint64_t fontId,
	std::string_view text,
	const CoreTextData& textData) {

	return m_implementation->renderer->CreateText(fontId, text, textData);

}

/// <summary>
/// Text Contentを設定する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
/// <param name="text">設定または変換する文字列</param>
void RenderingSystem::SetTextContent(std::uint64_t textId, std::string_view text) {

	m_implementation->renderer->SetTextContent(textId, text);

}

/// <summary>
/// Text Dataを設定する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
/// <param name="textData">Textへ適用する描画Data</param>
void RenderingSystem::SetTextData(std::uint64_t textId, const CoreTextData& textData) {

	m_implementation->renderer->SetTextData(textId, textData);

}

/// <summary>
/// Textを破棄する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
void RenderingSystem::DestroyText(std::uint64_t textId) {

	m_implementation->renderer->DestroyText(textId);

}

/// <summary>
/// Lightを生成する。
/// </summary>
/// <param name="lightData">Lightへ適用する描画Data</param>
/// <returns>生成したLightを返す。</returns>
std::uint64_t RenderingSystem::CreateLight(const CoreLightData& lightData) {

	return m_implementation->renderer->CreateLight(lightData);

}

/// <summary>
/// Light Dataを設定する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="lightData">Lightへ適用する描画Data</param>
void RenderingSystem::SetLightData(std::uint64_t lightId, const CoreLightData& lightData) {

	m_implementation->renderer->SetLightData(lightId, lightData);

}

/// <summary>
/// Light Enabledを設定する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void RenderingSystem::SetLightEnabled(std::uint64_t lightId, bool enabled) {

	m_implementation->renderer->SetLightEnabled(lightId, enabled);

}

/// <summary>
/// Lightを破棄する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
void RenderingSystem::DestroyLight(std::uint64_t lightId) {

	m_implementation->renderer->DestroyLight(lightId);

}
