#pragma once

#ifndef NOMINMAX
#define NOMINMAX
#endif

#include <Windows.h>

#include <DirectXMath.h>
#include <d3d12.h>
#include <wrl/client.h>

#include <array>
#include <cstdint>
#include <filesystem>
#include <limits>
#include <string>
#include <unordered_map>
#include <vector>

using Microsoft::WRL::ComPtr;

inline constexpr float DefaultShininess = 32.0f;
inline constexpr float DefaultShadowThreshold = 0.45f;
inline constexpr float DefaultShadowSmoothness = 0.08f;
inline constexpr float DefaultSpecularStrength = 0.35f;
inline constexpr UINT InvalidTextureIndex = UINT_MAX;
inline constexpr UINT SceneLightCount = 9;
inline constexpr UINT DemoGridLightCount = 6;
inline constexpr UINT DemoCenterLightCount = 3;
inline constexpr UINT DemoPointLightCount = SceneLightCount;
inline constexpr UINT DemoSpotLightCount = 1;
inline constexpr UINT MaxSkinInfluenceCount = 4;
inline constexpr UINT MaxSkinBoneCount = 512;
inline constexpr size_t InvalidMorphTargetIndex = std::numeric_limits<size_t>::max();
inline constexpr UINT MaxMorphTargetsPerCategory = 2;
inline constexpr UINT MorphTargetSlotCount = 8;

enum class BlendMode{

	Opaque,
	Transparent

};

enum class RenderMode{

	Phong,
	Normal

};

enum class LightType : UINT{

	Directional,
	Point,
	Spot,
	None

};

enum class DefaultModelType{

	None,
	Cube,
	Capsule

};

enum class PhysicsBodyType{

	None,
	Static,
	Dynamic,
	Kinematic

};

enum class PhysicsShapeType{

	Box,
	Capsule

};

enum class SwayColliderGroup{

	Head,
	Body

};

constexpr std::uint32_t PhysicsCollisionLayerDefault = 1u << 0;
constexpr std::uint32_t PhysicsCollisionLayerSway = 1u << 1;
constexpr std::uint32_t PhysicsCollisionLayerSwayHeadCollider = 1u << 2;
constexpr std::uint32_t PhysicsCollisionLayerSwayBodyCollider = 1u << 3;
constexpr std::uint32_t PhysicsCollisionMaskAll = ~std::uint32_t{ 0 };
constexpr UINT SwayColliderMaximumCount = 32;

struct Light{

	LightType type = LightType::Directional;
	DirectX::XMFLOAT3 direction = { 0.0f, -1.0f, 0.0f };
	DirectX::XMFLOAT3 position = { 0.0f, 4.0f, 0.0f };
	DirectX::XMFLOAT4 color = { 1.0f, 1.0f, 1.0f, 1.0f };
	DirectX::XMFLOAT4 ambientColor = { 0.3f, 0.3f, 0.3f, 1.0f };
	float range = 10.0f;
	float innerConeAngleDegrees = 20.0f;
	float outerConeAngleDegrees = 35.0f;

};

struct Vertex{

	float position[3];
	float color[4];
	float normal[3];
	float tangent[3];
	float texcoord[2];
	std::uint32_t boneIndices[MaxSkinInfluenceCount];
	float boneWeights[MaxSkinInfluenceCount];

};

struct ParticleVertex{

	float position[3];
	float color[4];
	float texcoord[2];

};

struct InstanceData{

	DirectX::XMFLOAT4X4 world;

};

struct TextureResource{

	ComPtr<ID3D12Resource> resource;
	D3D12_GPU_DESCRIPTOR_HANDLE srvGpuHandle{};

};

struct MaterialConstants{

	float diffuseColor[4] = { 1.0f, 1.0f, 1.0f, 1.0f };
	float ambientColor[4] = { 0.25f, 0.25f, 0.25f, 1.0f };
	float specularColor[4] = { 0.0f, 0.0f, 0.0f, 1.0f };
	float emissiveColor[4] = { 0.0f, 0.0f, 0.0f, 1.0f };
	float shadeColor[4] = { 1.0f, 1.0f, 1.0f, 1.0f };
	float options[4] = { DefaultShininess, DefaultShadowThreshold, DefaultShadowSmoothness, DefaultSpecularStrength };

};

struct Material{

	MaterialConstants constants;
	std::filesystem::path baseTexturePath;
	std::filesystem::path shadowTexturePath;
	std::filesystem::path specularTexturePath;
	std::filesystem::path emissionTexturePath;
	std::filesystem::path normalTexturePath;
	UINT baseTextureIndex = InvalidTextureIndex;
	UINT shadowTextureIndex = InvalidTextureIndex;
	UINT specularTextureIndex = InvalidTextureIndex;
	UINT emissionTextureIndex = InvalidTextureIndex;
	UINT normalTextureIndex = InvalidTextureIndex;
	bool visible = true;
	BlendMode blendMode = BlendMode::Opaque;

};

struct SubMesh{

	UINT startIndex = 0;
	UINT indexCount = 0;
	UINT materialIndex = 0;
	int morphTargetSetIndex = -1;
	UINT morphTargetDataOffset = 0;
	UINT morphVertexOffset = 0;
	UINT morphVertexCount = 0;
	std::vector<std::string> morphTargetNames;

};

struct MorphVertexDelta{

	DirectX::XMFLOAT3 position;
	DirectX::XMFLOAT3 normal;

};

struct MorphTarget{

	std::string name;
	std::vector<MorphVertexDelta> vertexDeltas;

};

struct MorphTargetSet{

	UINT vertexOffset = 0;
	UINT vertexCount = 0;
	std::vector<MorphTarget> targets;

};

struct BoneInfo{

	std::string name;
	int parentIndex = -1;
	int nodeIndex = -1;
	DirectX::XMFLOAT4X4 offsetMatrix;

};

struct SkeletonNode{

	std::string name;
	int parentIndex = -1;
	DirectX::XMFLOAT4X4 localTransform;

};

struct AnimationVectorKey{

	double time = 0.0;
	DirectX::XMFLOAT3 value = { 0.0f, 0.0f, 0.0f };

};

struct AnimationQuaternionKey{

	double time = 0.0;
	DirectX::XMFLOAT4 value = { 0.0f, 0.0f, 0.0f, 1.0f };

};

struct AnimationNodeChannel{

	int nodeIndex = -1;
	std::vector<AnimationVectorKey> positionKeys;
	std::vector<AnimationQuaternionKey> rotationKeys;
	std::vector<AnimationVectorKey> scalingKeys;

};

struct AnimationClip{

	std::string name;
	double durationTicks = 0.0;
	double ticksPerSecond = 0.0;
	std::vector<AnimationNodeChannel> channels;

};

struct AnimationPlaybackState{

	size_t activeClipIndex = 0;
	double timeSeconds = 0.0;
	bool loop = true;

};

enum class MorphTargetCategory : UINT{

	Mouth,
	Eye,
	Brow,
	Tongue,
	Count

};

inline constexpr UINT MorphTargetCategoryCount =
	static_cast<UINT>(MorphTargetCategory::Count);

struct MorphCategoryPlaybackState{

	size_t activeVariantIndex = InvalidMorphTargetIndex;
	std::array<size_t, MaxMorphTargetsPerCategory> targetIndices = {
		InvalidMorphTargetIndex,
		InvalidMorphTargetIndex
	};
	UINT targetCount = 0;
	float weight = 1.0f;

};

struct MorphPlaybackState{

	std::array<MorphCategoryPlaybackState, MorphTargetCategoryCount> categories;
	MorphTargetCategory selectedCategory = MorphTargetCategory::Mouth;
	bool mouthOpenedForTongue = false;

};

struct MeshData{

	std::vector<Vertex> vertices;
	std::vector<std::uint32_t> indices;
	std::vector<SubMesh> subMeshes;
	std::vector<Material> materials;
	std::vector<BoneInfo> bones;
	std::vector<SkeletonNode> skeletonNodes;
	std::vector<AnimationClip> animationClips;
	std::vector<MorphTargetSet> morphTargetSets;
	std::vector<std::string> morphTargetNames;
	DirectX::XMFLOAT4X4 rootInverseTransform = {
		1.0f, 0.0f, 0.0f, 0.0f,
		0.0f, 1.0f, 0.0f, 0.0f,
		0.0f, 0.0f, 1.0f, 0.0f,
		0.0f, 0.0f, 0.0f, 1.0f
	};
	DirectX::XMFLOAT4X4 normalizationTransform = {
		1.0f, 0.0f, 0.0f, 0.0f,
		0.0f, 1.0f, 0.0f, 0.0f,
		0.0f, 0.0f, 1.0f, 0.0f,
		0.0f, 0.0f, 0.0f, 1.0f
	};
	float boundsMinY = 0.0f;

};

struct ImageData{

	UINT width = 0;
	UINT height = 0;
	std::vector<std::uint8_t> pixels;

};

struct SceneLightSetup{

	DirectX::XMFLOAT3 position = { 0.0f, 6.0f, 0.0f };
	float range = 10.0f;
	DirectX::XMFLOAT3 direction = { 0.0f, -1.0f, 0.0f };
	float innerConeAngleDegrees = 20.0f;
	DirectX::XMFLOAT4 color = { 1.0f, 1.0f, 1.0f, 1.0f };
	float outerConeAngleDegrees = 35.0f;

};

struct GpuSceneLight{

	DirectX::XMFLOAT4 positionRange;
	DirectX::XMFLOAT4 directionInner;
	DirectX::XMFLOAT4 colorOuter;

};

struct SceneConstantBuffer{

	DirectX::XMFLOAT4X4 worldViewProjection;
	DirectX::XMFLOAT4X4 lightWorldViewProjection;
	DirectX::XMFLOAT4X4 viewProjection;
	DirectX::XMFLOAT4X4 lightViewProjection;
	DirectX::XMFLOAT4X4 world;
	DirectX::XMFLOAT4 cameraPosition;
	DirectX::XMFLOAT4 lightPosition;
	DirectX::XMFLOAT4 lightDirection;
	DirectX::XMFLOAT4 lightColor;
	DirectX::XMFLOAT4 ambientLight;
	DirectX::XMFLOAT4 lightParams;
	GpuSceneLight sceneLights[SceneLightCount];

};

struct SkinningConstantBuffer{

	DirectX::XMFLOAT4X4 boneMatrices[MaxSkinBoneCount];

};

struct MorphConstants{

	UINT targetDataOffsets[MorphTargetSlotCount]{};
	float weights[MorphTargetSlotCount]{};
	UINT vertexOffset = 0;
	UINT vertexCount = 0;
	UINT activeTargetCount = 0;
	UINT padding = 0;

};

struct Transform{

	DirectX::XMFLOAT3 position = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 rotation = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT4 rotationQuaternion = { 0.0f, 0.0f, 0.0f, 1.0f };
	DirectX::XMFLOAT3 scale = { 1.0f, 1.0f, 1.0f };
	bool useQuaternion = false;

};

struct PhysicsSettings{

	PhysicsBodyType bodyType = PhysicsBodyType::None;
	PhysicsShapeType shapeType = PhysicsShapeType::Box;
	DirectX::XMFLOAT3 size = { 1.0f, 1.0f, 1.0f };
	float density = 1.0f;
	float gravityScale = 1.0f;
	bool isTrigger = false;
	bool debugDraw = false;
	bool disableGravity = false;
	bool disableCollision = false;
	bool enableSpeculativeCcd = false;
	std::uint32_t solverPositionIterations = 4;
	std::uint32_t solverVelocityIterations = 1;
	float maximumDepenetrationVelocity = 0.0f;
	std::uint32_t collisionLayer = PhysicsCollisionLayerDefault;
	std::uint32_t collisionMask = PhysicsCollisionMaskAll;
	std::uint32_t collisionId = 0;
	std::uint32_t ignoredCollisionIds = 0;

};

struct SwayBoneSettings{

	std::string boneName;
	std::vector<std::string> ignoredColliderNames;

};

struct SwayChainSettings{

	std::string attachBoneName;
	std::vector<SwayBoneSettings> bones;
	PhysicsShapeType shapeType = PhysicsShapeType::Capsule;
	DirectX::XMFLOAT3 size = { 0.04f, 0.1f, 0.04f };
	float density = 1.0f;
	float driveStiffness = 80.0f;
	float driveDamping = 8.0f;
	float linearDamping = 2.0f;
	float angularDamping = 2.0f;
	float gravityScale = 1.0f;
	float twistLimit = 0.5f;
	float swingLimit = 0.7f;
	bool collideWithHeadCollider = false;
	bool collideWithBodyCollider = false;
	bool debugDraw = true;

};

struct SwayColliderSettings{

	std::string name;
	std::string boneName;
	SwayColliderGroup group = SwayColliderGroup::Head;
	PhysicsShapeType shapeType = PhysicsShapeType::Capsule;
	DirectX::XMFLOAT3 localPosition = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 size = { 0.16f, 0.1f, 0.16f };
	bool debugDraw = true;

};

struct SwayColliderRuntime{

	int nodeIndex = -1;
	int physicsBodyHandle = -1;
	DirectX::XMFLOAT3 localPosition = { 0.0f, 0.0f, 0.0f };
	Transform bodyTransform;

};

struct SwayBoneRuntime{

	int nodeIndex = -1;
	int physicsBodyHandle = -1;
	Transform bodyTransform;

};

struct SwayChainRuntime{

	int attachNodeIndex = -1;
	int attachBodyHandle = -1;
	Transform attachTransform;
	std::vector<SwayBoneRuntime> bones;

};

struct PhysicsDebugShape{

	Transform transform;
	PhysicsShapeType shapeType = PhysicsShapeType::Box;
	DirectX::XMFLOAT3 boxHalfExtents = { 0.5f, 0.5f, 0.5f };
	float capsuleRadius = 0.5f;
	float capsuleHalfHeight = 0.5f;
	bool isTrigger = false;

};

struct Camera{

	DirectX::XMFLOAT3 eye = { 0.0f, 3.0f, -6.0f };
	DirectX::XMFLOAT3 target = { 0.0f, 0.5f, 0.0f };
	DirectX::XMFLOAT3 up = { 0.0f, 1.0f, 0.0f };
	float fovY = 60.0f;
	float nearZ = 0.1f;
	float farZ = 100.0f;

};

struct MaterialOverride{

	bool hasDiffuseColor = false;
	bool hasAmbientColor = false;
	bool hasSpecularColor = false;
	bool hasEmissiveColor = false;
	bool hasShadeColor = false;
	bool hasShininess = false;
	bool hasShadowThreshold = false;
	bool hasShadowSmoothness = false;
	bool hasSpecularStrength = false;
	bool hasVisible = false;
	bool hasBlendMode = false;
	float diffuseColor[4]{};
	float ambientColor[4]{};
	float specularColor[4]{};
	float emissiveColor[4]{};
	float shadeColor[4]{};
	float shininess = DefaultShininess;
	float shadowThreshold = DefaultShadowThreshold;
	float shadowSmoothness = DefaultShadowSmoothness;
	float specularStrength = DefaultSpecularStrength;
	bool visible = true;
	BlendMode blendMode = BlendMode::Opaque;
	std::filesystem::path baseTexturePath;
	std::filesystem::path shadowTexturePath;
	std::filesystem::path specularTexturePath;
	std::filesystem::path emissionTexturePath;
	std::filesystem::path normalTexturePath;

};

struct ModelLoadSettings{

	std::string name;
	DefaultModelType defaultModel = DefaultModelType::None;
	std::filesystem::path modelPath;
	Transform transform;
	std::unordered_map<std::string, MaterialOverride> materialOverrides;
	std::string modelKey;
	PhysicsSettings physics;
	std::vector<SwayChainSettings> swayChains;
	std::vector<SwayColliderSettings> swayColliders;
	bool useInstancing = false;
	bool useSkinning = false;
	bool useMorphTargets = false;
	bool useSway = false;

};

struct ModelInstance{

	std::string name;
	Transform transform;
	PhysicsSettings physics;
	int physicsBodyHandle = -1;
	UINT subMeshStart = 0;
	UINT subMeshCount = 0;
	UINT boneCount = 0;
	bool useSkinning = false;
	bool useMorphTargets = false;
	std::vector<BoneInfo> bones;
	std::vector<SkeletonNode> skeletonNodes;
	std::vector<AnimationClip> animationClips;
	AnimationPlaybackState animationPlayback;
	std::vector<std::string> morphTargetNames;
	MorphPlaybackState morphPlayback;
	std::vector<SwayChainSettings> swayChainSettings;
	std::vector<SwayColliderSettings> swayColliderSettings;
	std::vector<SwayChainRuntime> swayChains;
	std::vector<SwayColliderRuntime> swayColliders;
	std::vector<char> swayLocalOverrideEnabled;
	std::vector<DirectX::XMFLOAT4X4> swayLocalOverrides;
	DirectX::XMFLOAT4X4 rootInverseTransform = {
		1.0f, 0.0f, 0.0f, 0.0f,
		0.0f, 1.0f, 0.0f, 0.0f,
		0.0f, 0.0f, 1.0f, 0.0f,
		0.0f, 0.0f, 0.0f, 1.0f
	};
	DirectX::XMFLOAT4X4 normalizationTransform = {
		1.0f, 0.0f, 0.0f, 0.0f,
		0.0f, 1.0f, 0.0f, 0.0f,
		0.0f, 0.0f, 1.0f, 0.0f,
		0.0f, 0.0f, 0.0f, 1.0f
	};
	std::vector<ComPtr<ID3D12Resource>> constantBuffers;
	std::vector<uint8_t*> constantBufferMappedData;
	std::vector<ComPtr<ID3D12Resource>> skinningConstantBuffers;
	std::vector<uint8_t*> skinningConstantBufferMappedData;

};


