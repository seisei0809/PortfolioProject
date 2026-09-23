#pragma once

// Materialの既定Shininess値。
inline constexpr float DefaultShininess = 32.0f;
// Toon Shadow判定に使う既定Threshold値。
inline constexpr float DefaultShadowThreshold = 0.45f;
// Toon Shadow境界を補間する既定Smoothness値。
inline constexpr float DefaultShadowSmoothness = 0.08f;
// Specular反射へ掛ける既定Strength値。
inline constexpr float DefaultSpecularStrength = 0.35f;
// Textureが未設定であることを表すIndex値。
inline constexpr UINT InvalidTextureIndex = UINT_MAX;
// Sceneへ同時に渡せるLight数。
inline constexpr UINT SceneLightCount = 9;
// 1頂点へ保持する最大Bone Influence数。
inline constexpr UINT MaxSkinInfluenceCount = 4;
// Skinning Constant Bufferへ保持する最大Bone数。
inline constexpr UINT MaxSkinBoneCount = 512;
// Morph Targetが未選択であることを表すIndex値。
inline constexpr size_t InvalidMorphTargetIndex = std::numeric_limits<size_t>::max();
// 1Categoryへ同時適用できるMorph Target数。
inline constexpr UINT MaxMorphTargetsPerCategory = 2;
// Shaderへ渡すMorph Target Slot総数。
inline constexpr UINT MorphTargetSlotCount = 8;

/// <summary>
/// BlendModeで使用する列挙値を定義する。
/// </summary>
enum class BlendMode {

	Opaque,
	Transparent

};

/// <summary>
/// RenderModeで使用する列挙値を定義する。
/// </summary>
enum class RenderMode {

	Phong,
	Normal

};

/// <summary>
/// LightTypeで使用する列挙値を定義する。
/// </summary>
enum class LightType : UINT {

	Directional,
	Point,
	Spot,
	None

};

/// <summary>
/// DefaultModelTypeで使用する列挙値を定義する。
/// </summary>
enum class DefaultModelType {

	None,
	Cube,
	Capsule

};

/// <summary>
/// PhysicsBodyTypeで使用する列挙値を定義する。
/// </summary>
enum class PhysicsBodyType {

	None,
	Static,
	Dynamic,
	Kinematic

};

/// <summary>
/// PhysicsShapeTypeで使用する列挙値を定義する。
/// </summary>
enum class PhysicsShapeType {

	Box,
	Capsule

};

/// <summary>
/// SwayColliderGroupで使用する列挙値を定義する。
/// </summary>
enum class SwayColliderGroup {

	Head,
	Body

};

// 通常Gameplay Physicsへ割り当てるCollision Layer。
constexpr std::uint32_t PhysicsCollisionLayerDefault = 1u << 0;
// Sway Physicsへ割り当てるCollision Layer。
constexpr std::uint32_t PhysicsCollisionLayerSway = 1u << 1;
// Sway Head Colliderへ割り当てるCollision Layer。
constexpr std::uint32_t PhysicsCollisionLayerSwayHeadCollider = 1u << 2;
// Sway Body Colliderへ割り当てるCollision Layer。
constexpr std::uint32_t PhysicsCollisionLayerSwayBodyCollider = 1u << 3;
// すべてのCollision Layerを対象にするMask。
constexpr std::uint32_t PhysicsCollisionMaskAll = ~std::uint32_t{ 0 };
// 1Modelへ登録できるSway Collider最大数。
constexpr UINT SwayColliderMaximumCount = 32;

/// <summary>
/// Lightで受け渡すDataをまとめる構造体。
/// </summary>
struct Light {

	// Typeを保持する。
	LightType type = LightType::Directional;
	// Directionを保持する。
	DirectX::XMFLOAT3 direction = { 0.0f, -1.0f, 0.0f };
	// Positionを保持する。
	DirectX::XMFLOAT3 position = { 0.0f, 4.0f, 0.0f };
	// Colorを保持する。
	DirectX::XMFLOAT4 color = { 1.0f, 1.0f, 1.0f, 1.0f };
	// Ambient Colorを保持する。
	DirectX::XMFLOAT4 ambientColor = { 0.3f, 0.3f, 0.3f, 1.0f };
	// Rangeを保持する。
	float range = 10.0f;
	// Inner Cone Angle Degreesを保持する。
	float innerConeAngleDegrees = 20.0f;
	// Outer Cone Angle Degreesを保持する。
	float outerConeAngleDegrees = 35.0f;

};

/// <summary>
/// Vertexで受け渡すDataをまとめる構造体。
/// </summary>
struct Vertex {

	// Positionを保持する。
	float position[3];
	// Colorを保持する。
	float color[4];
	// Normalを保持する。
	float normal[3];
	// Tangentを保持する。
	float tangent[3];
	// Texcoordを保持する。
	float texcoord[2];
	// Bone Indicesを保持する。
	std::uint32_t boneIndices[MaxSkinInfluenceCount];
	// Bone Weightsを保持する。
	float boneWeights[MaxSkinInfluenceCount];

};

/// <summary>
/// ParticleVertexで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleVertex {

	// Positionを保持する。
	float position[3];
	// Colorを保持する。
	float color[4];
	// Texcoordを保持する。
	float texcoord[2];

};

/// <summary>
/// InstanceDataで受け渡すDataをまとめる構造体。
/// </summary>
struct InstanceData {

	// Worldを保持する。
	DirectX::XMFLOAT4X4 world;

};

/// <summary>
/// TextureResourceで受け渡すDataをまとめる構造体。
/// </summary>
struct TextureResource {

	// Resourceを保持する。
	ComPtr<ID3D12Resource> resource;
	// Srv Gpu Handleを保持する。
	D3D12_GPU_DESCRIPTOR_HANDLE srvGpuHandle{};

};

/// <summary>
/// MaterialConstantsで受け渡すDataをまとめる構造体。
/// </summary>
struct MaterialConstants {

	// Diffuse Colorを保持する。
	float diffuseColor[4] = { 1.0f, 1.0f, 1.0f, 1.0f };
	// Ambient Colorを保持する。
	float ambientColor[4] = { 0.25f, 0.25f, 0.25f, 1.0f };
	// Specular Colorを保持する。
	float specularColor[4] = { 0.0f, 0.0f, 0.0f, 1.0f };
	// Emissive Colorを保持する。
	float emissiveColor[4] = { 0.0f, 0.0f, 0.0f, 1.0f };
	// Shade Colorを保持する。
	float shadeColor[4] = { 1.0f, 1.0f, 1.0f, 1.0f };
	// Optionsを保持する。
	float options[4] = { DefaultShininess, DefaultShadowThreshold, DefaultShadowSmoothness, DefaultSpecularStrength };
	// Root Signature全体を64 DWORD以内に収めるため、Custom Parameterは
	// Float4を2組までRoot Constantsとして保持する。
	float customParameters[8] = {};

};

/// <summary>
/// Materialで受け渡すDataをまとめる構造体。
/// </summary>
struct Material {

	// Constantsを保持する。
	MaterialConstants constants;
	// Base Texture Pathを保持する。
	std::filesystem::path baseTexturePath;
	// Shadow Texture Pathを保持する。
	std::filesystem::path shadowTexturePath;
	// Specular Texture Pathを保持する。
	std::filesystem::path specularTexturePath;
	// Emission Texture Pathを保持する。
	std::filesystem::path emissionTexturePath;
	// Normal Texture Pathを保持する。
	std::filesystem::path normalTexturePath;
	// Custom Shader Pathを保持する。
	std::filesystem::path customShaderPath;
	// Base Texture Indexを保持する。
	UINT baseTextureIndex = InvalidTextureIndex;
	// Shadow Texture Indexを保持する。
	UINT shadowTextureIndex = InvalidTextureIndex;
	// Specular Texture Indexを保持する。
	UINT specularTextureIndex = InvalidTextureIndex;
	// Emission Texture Indexを保持する。
	UINT emissionTextureIndex = InvalidTextureIndex;
	// Normal Texture Indexを保持する。
	UINT normalTextureIndex = InvalidTextureIndex;
	// Visibleかどうかを保持する。
	bool visible = true;
	// Blend Modeを保持する。
	BlendMode blendMode = BlendMode::Opaque;

};

/// <summary>
/// SubMeshで受け渡すDataをまとめる構造体。
/// </summary>
struct SubMesh {

	// Start Indexを保持する。
	UINT startIndex = 0;
	// Index Countを保持する。
	UINT indexCount = 0;
	// Material Indexを保持する。
	UINT materialIndex = 0;
	// Morph Target Set Indexを保持する。
	int morphTargetSetIndex = -1;
	// Morph Target Data Offsetを保持する。
	UINT morphTargetDataOffset = 0;
	// Morph Vertex Offsetを保持する。
	UINT morphVertexOffset = 0;
	// Morph Vertex Countを保持する。
	UINT morphVertexCount = 0;
	// Morph Target Namesを保持する。
	std::vector<std::string> morphTargetNames;

};

/// <summary>
/// MorphVertexDeltaで受け渡すDataをまとめる構造体。
/// </summary>
struct MorphVertexDelta {

	// Positionを保持する。
	DirectX::XMFLOAT3 position;
	// Normalを保持する。
	DirectX::XMFLOAT3 normal;

};

/// <summary>
/// MorphTargetで受け渡すDataをまとめる構造体。
/// </summary>
struct MorphTarget {

	// Nameを保持する。
	std::string name;
	// Vertex Deltasを保持する。
	std::vector<MorphVertexDelta> vertexDeltas;

};

/// <summary>
/// MorphTargetSetで受け渡すDataをまとめる構造体。
/// </summary>
struct MorphTargetSet {

	// Vertex Offsetを保持する。
	UINT vertexOffset = 0;
	// Vertex Countを保持する。
	UINT vertexCount = 0;
	// Targetsを保持する。
	std::vector<MorphTarget> targets;

};

/// <summary>
/// BoneInfoで受け渡すDataをまとめる構造体。
/// </summary>
struct BoneInfo {

	// Nameを保持する。
	std::string name;
	// Parent Indexを保持する。
	int parentIndex = -1;
	// Node Indexを保持する。
	int nodeIndex = -1;
	// Offset Matrixを保持する。
	DirectX::XMFLOAT4X4 offsetMatrix;

};

/// <summary>
/// SkeletonNodeで受け渡すDataをまとめる構造体。
/// </summary>
struct SkeletonNode {

	// Nameを保持する。
	std::string name;
	// Parent Indexを保持する。
	int parentIndex = -1;
	// Local Transformを保持する。
	DirectX::XMFLOAT4X4 localTransform;

};

/// <summary>
/// AnimationVectorKeyで受け渡すDataをまとめる構造体。
/// </summary>
struct AnimationVectorKey {

	// Timeを保持する。
	double time = 0.0;
	// Valueを保持する。
	DirectX::XMFLOAT3 value = { 0.0f, 0.0f, 0.0f };

};

/// <summary>
/// AnimationQuaternionKeyで受け渡すDataをまとめる構造体。
/// </summary>
struct AnimationQuaternionKey {

	// Timeを保持する。
	double time = 0.0;
	// Valueを保持する。
	DirectX::XMFLOAT4 value = { 0.0f, 0.0f, 0.0f, 1.0f };

};

/// <summary>
/// AnimationNodeChannelで受け渡すDataをまとめる構造体。
/// </summary>
struct AnimationNodeChannel {

	// Node Indexを保持する。
	int nodeIndex = -1;
	// Position Keysを保持する。
	std::vector<AnimationVectorKey> positionKeys;
	// Rotation Keysを保持する。
	std::vector<AnimationQuaternionKey> rotationKeys;
	// Scaling Keysを保持する。
	std::vector<AnimationVectorKey> scalingKeys;

};

/// <summary>
/// AnimationClipで受け渡すDataをまとめる構造体。
/// </summary>
struct AnimationClip {

	// Nameを保持する。
	std::string name;
	// Duration Ticksを保持する。
	double durationTicks = 0.0;
	// Ticks Per Secondを保持する。
	double ticksPerSecond = 0.0;
	// Channelsを保持する。
	std::vector<AnimationNodeChannel> channels;

};

/// <summary>
/// AnimationPlaybackStateで受け渡すDataをまとめる構造体。
/// </summary>
struct AnimationPlaybackState {

	// Active Clip Indexを保持する。
	size_t activeClipIndex = 0;
	// Time Secondsを保持する。
	double timeSeconds = 0.0;
	// Speedを保持する。
	float speed = 1.0f;
	// Loopかどうかを保持する。
	bool loop = true;

};

/// <summary>
/// MorphTargetCategoryで使用する列挙値を定義する。
/// </summary>
enum class MorphTargetCategory : UINT {

	Mouth,
	Eye,
	Brow,
	Tongue,
	Count

};

// Morph Target Categoryの有効な総数。
inline constexpr UINT MorphTargetCategoryCount =
	static_cast<UINT>(MorphTargetCategory::Count);

/// <summary>
/// MorphCategoryPlaybackStateで受け渡すDataをまとめる構造体。
/// </summary>
struct MorphCategoryPlaybackState {

	// Active Variant Indexを保持する。
	size_t activeVariantIndex = InvalidMorphTargetIndex;
	// Target Indicesを保持する。
	std::array<size_t, MaxMorphTargetsPerCategory> targetIndices = {
		InvalidMorphTargetIndex,
		InvalidMorphTargetIndex
	};

	// Target Countを保持する。
	UINT targetCount = 0;
	// Weightを保持する。
	float weight = 1.0f;

};

/// <summary>
/// MorphPlaybackStateで受け渡すDataをまとめる構造体。
/// </summary>
struct MorphPlaybackState {

	// Categoriesを保持する。
	std::array<MorphCategoryPlaybackState, MorphTargetCategoryCount> categories;
	// Selected Categoryを保持する。
	MorphTargetCategory selectedCategory = MorphTargetCategory::Mouth;
	// Mouth Opened For Tongueかどうかを保持する。
	bool mouthOpenedForTongue = false;

};

/// <summary>
/// MeshDataで受け渡すDataをまとめる構造体。
/// </summary>
struct MeshData {

	// Verticesを保持する。
	std::vector<Vertex> vertices;
	// Indicesを保持する。
	std::vector<std::uint32_t> indices;
	// Sub Meshesを保持する。
	std::vector<SubMesh> subMeshes;
	// Materialsを保持する。
	std::vector<Material> materials;
	// Bonesを保持する。
	std::vector<BoneInfo> bones;
	// Skeleton Nodesを保持する。
	std::vector<SkeletonNode> skeletonNodes;
	// Animation Clipsを保持する。
	std::vector<AnimationClip> animationClips;
	// Morph Target Setsを保持する。
	std::vector<MorphTargetSet> morphTargetSets;
	// Morph Target Namesを保持する。
	std::vector<std::string> morphTargetNames;
	// Root Inverse Transformを保持する。
	DirectX::XMFLOAT4X4 rootInverseTransform = {
		1.0f, 0.0f, 0.0f, 0.0f,
		0.0f, 1.0f, 0.0f, 0.0f,
		0.0f, 0.0f, 1.0f, 0.0f,
		0.0f, 0.0f, 0.0f, 1.0f
	};

	// Normalization Transformを保持する。
	DirectX::XMFLOAT4X4 normalizationTransform = {
		1.0f, 0.0f, 0.0f, 0.0f,
		0.0f, 1.0f, 0.0f, 0.0f,
		0.0f, 0.0f, 1.0f, 0.0f,
		0.0f, 0.0f, 0.0f, 1.0f
	};

	// Bounds Min Yを保持する。
	float boundsMinY = 0.0f;

};

/// <summary>
/// ImageDataで受け渡すDataをまとめる構造体。
/// </summary>
struct ImageData {

	// Widthを保持する。
	UINT width = 0;
	// Heightを保持する。
	UINT height = 0;
	// Pixelsを保持する。
	std::vector<std::uint8_t> pixels;

};

/// <summary>
/// SceneLightSetupで受け渡すDataをまとめる構造体。
/// </summary>
struct SceneLightSetup {

	// Positionを保持する。
	DirectX::XMFLOAT3 position = { 0.0f, 6.0f, 0.0f };
	// Rangeを保持する。
	float range = 10.0f;
	// Directionを保持する。
	DirectX::XMFLOAT3 direction = { 0.0f, -1.0f, 0.0f };
	// Inner Cone Angle Degreesを保持する。
	float innerConeAngleDegrees = 20.0f;
	// Colorを保持する。
	DirectX::XMFLOAT4 color = { 1.0f, 1.0f, 1.0f, 1.0f };
	// Outer Cone Angle Degreesを保持する。
	float outerConeAngleDegrees = 35.0f;

};

/// <summary>
/// GpuSceneLightで受け渡すDataをまとめる構造体。
/// </summary>
struct GpuSceneLight {

	// Position Rangeを保持する。
	DirectX::XMFLOAT4 positionRange;
	// Direction Innerを保持する。
	DirectX::XMFLOAT4 directionInner;
	// Color Outerを保持する。
	DirectX::XMFLOAT4 colorOuter;

};

/// <summary>
/// SceneConstantBufferで受け渡すDataをまとめる構造体。
/// </summary>
struct SceneConstantBuffer {

	// World View Projectionを保持する。
	DirectX::XMFLOAT4X4 worldViewProjection;
	// Light World View Projectionを保持する。
	DirectX::XMFLOAT4X4 lightWorldViewProjection;
	// View Projectionを保持する。
	DirectX::XMFLOAT4X4 viewProjection;
	// Light View Projectionを保持する。
	DirectX::XMFLOAT4X4 lightViewProjection;
	// Worldを保持する。
	DirectX::XMFLOAT4X4 world;
	// Camera Positionを保持する。
	DirectX::XMFLOAT4 cameraPosition;
	// Light Positionを保持する。
	DirectX::XMFLOAT4 lightPosition;
	// Light Directionを保持する。
	DirectX::XMFLOAT4 lightDirection;
	// Light Colorを保持する。
	DirectX::XMFLOAT4 lightColor;
	// Ambient Lightを保持する。
	DirectX::XMFLOAT4 ambientLight;
	// Light Paramsを保持する。
	DirectX::XMFLOAT4 lightParams;
	// Scene Lightsを保持する。
	GpuSceneLight sceneLights[SceneLightCount];

};

/// <summary>
/// SkinningConstantBufferで受け渡すDataをまとめる構造体。
/// </summary>
struct SkinningConstantBuffer {

	// Bone Matricesを保持する。
	DirectX::XMFLOAT4X4 boneMatrices[MaxSkinBoneCount];

};

/// <summary>
/// MorphConstantsで受け渡すDataをまとめる構造体。
/// </summary>
struct MorphConstants {

	// Target Data Offsetsを保持する。
	UINT targetDataOffsets[MorphTargetSlotCount]{};
	// Weightsを保持する。
	float weights[MorphTargetSlotCount]{};
	// Vertex Offsetを保持する。
	UINT vertexOffset = 0;
	// Vertex Countを保持する。
	UINT vertexCount = 0;
	// Active Target Countを保持する。
	UINT activeTargetCount = 0;
	// Paddingを保持する。
	UINT padding = 0;

};

/// <summary>
/// Transformで受け渡すDataをまとめる構造体。
/// </summary>
struct Transform {

	// Positionを保持する。
	DirectX::XMFLOAT3 position = { 0.0f, 0.0f, 0.0f };
	// Rotationを保持する。
	DirectX::XMFLOAT3 rotation = { 0.0f, 0.0f, 0.0f };
	// Rotation Quaternionを保持する。
	DirectX::XMFLOAT4 rotationQuaternion = { 0.0f, 0.0f, 0.0f, 1.0f };
	// Scaleを保持する。
	DirectX::XMFLOAT3 scale = { 1.0f, 1.0f, 1.0f };
	// Use Quaternionかどうかを保持する。
	bool useQuaternion = false;

};

/// <summary>
/// PhysicsSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct PhysicsSettings {

	// Body Typeを保持する。
	PhysicsBodyType bodyType = PhysicsBodyType::None;
	// Shape Typeを保持する。
	PhysicsShapeType shapeType = PhysicsShapeType::Box;
	// Sizeを保持する。
	DirectX::XMFLOAT3 size = { 1.0f, 1.0f, 1.0f };
	// Densityを保持する。
	float density = 1.0f;
	// Gravity Scaleを保持する。
	float gravityScale = 1.0f;
	// Static Frictionを保持する。
	float staticFriction = 0.5f;
	// Dynamic Frictionを保持する。
	float dynamicFriction = 0.5f;
	// Restitutionを保持する。
	float restitution = 0.1f;
	// Is Triggerかどうかを保持する。
	bool isTrigger = false;
	// Debug Drawかどうかを保持する。
	bool debugDraw = false;
	// Disable Gravityかどうかを保持する。
	bool disableGravity = false;
	// Disable Collisionかどうかを保持する。
	bool disableCollision = false;
	// Enable Speculative Ccdかどうかを保持する。
	bool enableSpeculativeCcd = false;
	// Solver Position Iterationsを保持する。
	std::uint32_t solverPositionIterations = 4;
	// Solver Velocity Iterationsを保持する。
	std::uint32_t solverVelocityIterations = 1;
	// Maximum Depenetration Velocityを保持する。
	float maximumDepenetrationVelocity = 0.0f;
	// Collision Layerを保持する。
	std::uint32_t collisionLayer = PhysicsCollisionLayerDefault;
	// Collision Maskを保持する。
	std::uint32_t collisionMask = PhysicsCollisionMaskAll;
	// Collision Idを保持する。
	std::uint32_t collisionId = 0;
	// Ignored Collision Idsを保持する。
	std::uint32_t ignoredCollisionIds = 0;

};

/// <summary>
/// SwayBoneSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct SwayBoneSettings {

	// Bone Nameを保持する。
	std::string boneName;
	// Ignored Collider Namesを保持する。
	std::vector<std::string> ignoredColliderNames;

};

/// <summary>
/// SwayChainSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct SwayChainSettings {

	// Attach Bone Nameを保持する。
	std::string attachBoneName;
	// Bonesを保持する。
	std::vector<SwayBoneSettings> bones;
	// Shape Typeを保持する。
	PhysicsShapeType shapeType = PhysicsShapeType::Capsule;
	// Sizeを保持する。
	DirectX::XMFLOAT3 size = { 0.04f, 0.1f, 0.04f };
	// Densityを保持する。
	float density = 1.0f;
	// Drive Stiffnessを保持する。
	float driveStiffness = 80.0f;
	// Drive Dampingを保持する。
	float driveDamping = 8.0f;
	// Linear Dampingを保持する。
	float linearDamping = 2.0f;
	// Angular Dampingを保持する。
	float angularDamping = 2.0f;
	// Gravity Scaleを保持する。
	float gravityScale = 1.0f;
	// Twist Limitを保持する。
	float twistLimit = 0.5f;
	// Swing Limitを保持する。
	float swingLimit = 0.7f;
	// Collide With Head Colliderかどうかを保持する。
	bool collideWithHeadCollider = false;
	// Collide With Body Colliderかどうかを保持する。
	bool collideWithBodyCollider = false;
	// Debug Drawかどうかを保持する。
	bool debugDraw = true;

};

/// <summary>
/// SwayColliderSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct SwayColliderSettings {

	// Nameを保持する。
	std::string name;
	// Bone Nameを保持する。
	std::string boneName;
	// Groupを保持する。
	SwayColliderGroup group = SwayColliderGroup::Head;
	// Shape Typeを保持する。
	PhysicsShapeType shapeType = PhysicsShapeType::Capsule;
	// Local Positionを保持する。
	DirectX::XMFLOAT3 localPosition = { 0.0f, 0.0f, 0.0f };
	// Sizeを保持する。
	DirectX::XMFLOAT3 size = { 0.16f, 0.1f, 0.16f };
	// Debug Drawかどうかを保持する。
	bool debugDraw = true;

};

/// <summary>
/// SwayColliderRuntimeで受け渡すDataをまとめる構造体。
/// </summary>
struct SwayColliderRuntime {

	// Node Indexを保持する。
	int nodeIndex = -1;
	// Physics Body Handleを保持する。
	int physicsBodyHandle = -1;
	// Local Positionを保持する。
	DirectX::XMFLOAT3 localPosition = { 0.0f, 0.0f, 0.0f };
	// Body Transformを保持する。
	Transform bodyTransform;

};

/// <summary>
/// SwayBoneRuntimeで受け渡すDataをまとめる構造体。
/// </summary>
struct SwayBoneRuntime {

	// Node Indexを保持する。
	int nodeIndex = -1;
	// Physics Body Handleを保持する。
	int physicsBodyHandle = -1;
	// Joint Handleを保持する。
	int jointHandle = -1;
	// Body Transformを保持する。
	Transform bodyTransform;

};

/// <summary>
/// SwayChainRuntimeで受け渡すDataをまとめる構造体。
/// </summary>
struct SwayChainRuntime {

	// Attach Node Indexを保持する。
	int attachNodeIndex = -1;
	// Attach Body Handleを保持する。
	int attachBodyHandle = -1;
	// Attach Transformを保持する。
	Transform attachTransform;
	// Bonesを保持する。
	std::vector<SwayBoneRuntime> bones;

};

/// <summary>
/// PhysicsDebugShapeで受け渡すDataをまとめる構造体。
/// </summary>
struct PhysicsDebugShape {

	// Transformを保持する。
	Transform transform;
	// Shape Typeを保持する。
	PhysicsShapeType shapeType = PhysicsShapeType::Box;
	// Box Half Extentsを保持する。
	DirectX::XMFLOAT3 boxHalfExtents = { 0.5f, 0.5f, 0.5f };
	// Capsule Radiusを保持する。
	float capsuleRadius = 0.5f;
	// Capsule Half Heightを保持する。
	float capsuleHalfHeight = 0.5f;
	// Is Triggerかどうかを保持する。
	bool isTrigger = false;

};

/// <summary>
/// Cameraで受け渡すDataをまとめる構造体。
/// </summary>
struct Camera {

	// Eyeを保持する。
	DirectX::XMFLOAT3 eye = { 0.0f, 1.4f, -2.5f };
	// Targetを保持する。
	DirectX::XMFLOAT3 target = { 0.0f, 0.9f, 0.0f };
	// Upを保持する。
	DirectX::XMFLOAT3 up = { 0.0f, 1.0f, 0.0f };
	// Fov Yを保持する。
	float fovY = 50.0f;
	// Near Zを保持する。
	float nearZ = 0.1f;
	// Far Zを保持する。
	float farZ = 100.0f;

};

/// <summary>
/// MaterialOverrideで受け渡すDataをまとめる構造体。
/// </summary>
struct MaterialOverride {

	// Has Diffuse Colorかどうかを保持する。
	bool hasDiffuseColor = false;
	// Has Ambient Colorかどうかを保持する。
	bool hasAmbientColor = false;
	// Has Specular Colorかどうかを保持する。
	bool hasSpecularColor = false;
	// Has Emissive Colorかどうかを保持する。
	bool hasEmissiveColor = false;
	// Has Shade Colorかどうかを保持する。
	bool hasShadeColor = false;
	// Has Shininessかどうかを保持する。
	bool hasShininess = false;
	// Has Shadow Thresholdかどうかを保持する。
	bool hasShadowThreshold = false;
	// Has Shadow Smoothnessかどうかを保持する。
	bool hasShadowSmoothness = false;
	// Has Specular Strengthかどうかを保持する。
	bool hasSpecularStrength = false;
	// Has Visibleかどうかを保持する。
	bool hasVisible = false;
	// Has Blend Modeかどうかを保持する。
	bool hasBlendMode = false;
	// Diffuse Colorを保持する。
	float diffuseColor[4]{};
	// Ambient Colorを保持する。
	float ambientColor[4]{};
	// Specular Colorを保持する。
	float specularColor[4]{};
	// Emissive Colorを保持する。
	float emissiveColor[4]{};
	// Shade Colorを保持する。
	float shadeColor[4]{};
	// Shininessを保持する。
	float shininess = DefaultShininess;
	// Shadow Thresholdを保持する。
	float shadowThreshold = DefaultShadowThreshold;
	// Shadow Smoothnessを保持する。
	float shadowSmoothness = DefaultShadowSmoothness;
	// Specular Strengthを保持する。
	float specularStrength = DefaultSpecularStrength;
	// Visibleかどうかを保持する。
	bool visible = true;
	// Blend Modeを保持する。
	BlendMode blendMode = BlendMode::Opaque;
	// Base Texture Pathを保持する。
	std::filesystem::path baseTexturePath;
	// Shadow Texture Pathを保持する。
	std::filesystem::path shadowTexturePath;
	// Specular Texture Pathを保持する。
	std::filesystem::path specularTexturePath;
	// Emission Texture Pathを保持する。
	std::filesystem::path emissionTexturePath;
	// Normal Texture Pathを保持する。
	std::filesystem::path normalTexturePath;

};

/// <summary>
/// ModelLoadSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct ModelLoadSettings {

	// Runtime Idを保持する。
	std::uint64_t runtimeId = 0;
	// Nameを保持する。
	std::string name;
	// Default Modelを保持する。
	DefaultModelType defaultModel = DefaultModelType::None;
	// Model Pathを保持する。
	std::filesystem::path modelPath;
	// Transformを保持する。
	Transform transform;
	// Material Overridesを保持する。
	std::unordered_map<std::string, MaterialOverride> materialOverrides;
	// Model Keyを保持する。
	std::string modelKey;
	// Physicsを保持する。
	PhysicsSettings physics;
	// Sway Chainsを保持する。
	std::vector<SwayChainSettings> swayChains;
	// Sway Collidersを保持する。
	std::vector<SwayColliderSettings> swayColliders;
	// Initial Animation Nameを保持する。
	std::string initialAnimationName;
	// Use Instancingかどうかを保持する。
	bool useInstancing = false;
	// Use Skinningかどうかを保持する。
	bool useSkinning = false;
	// Use Morph Targetsかどうかを保持する。
	bool useMorphTargets = false;
	// Use Swayかどうかを保持する。
	bool useSway = false;

};

/// <summary>
/// ModelInstanceで受け渡すDataをまとめる構造体。
/// </summary>
struct ModelInstance {

	// Runtime Idを保持する。
	std::uint64_t runtimeId = 0;
	// falseの間はRuntime状態を保持したまま描画対象から除外する。
	bool enabled = true;
	// Nameを保持する。
	std::string name;
	// Transformを保持する。
	Transform transform;
	// Physicsを保持する。
	PhysicsSettings physics;
	// Physics Body Handleを保持する。
	int physicsBodyHandle = -1;
	// Sub Mesh Startを保持する。
	UINT subMeshStart = 0;
	// Sub Mesh Countを保持する。
	UINT subMeshCount = 0;
	// Material Startを保持する。
	UINT materialStart = 0;
	// Material Countを保持する。
	UINT materialCount = 0;
	// Material Overridesを保持する。
	std::vector<std::uint64_t> materialOverrides;
	// Bone Countを保持する。
	UINT boneCount = 0;
	// Use Skinningかどうかを保持する。
	bool useSkinning = false;
	// Use Morph Targetsかどうかを保持する。
	bool useMorphTargets = false;
	// Bonesを保持する。
	std::vector<BoneInfo> bones;
	// Skeleton Nodesを保持する。
	std::vector<SkeletonNode> skeletonNodes;
	// Animation Clipsを保持する。
	std::vector<AnimationClip> animationClips;
	// Animation Playbackを保持する。
	AnimationPlaybackState animationPlayback;
	// Morph Target Namesを保持する。
	std::vector<std::string> morphTargetNames;
	// Morph Playbackを保持する。
	MorphPlaybackState morphPlayback;
	// Sway Chain Settingsを保持する。
	std::vector<SwayChainSettings> swayChainSettings;
	// Sway Collider Settingsを保持する。
	std::vector<SwayColliderSettings> swayColliderSettings;
	// Sway Chainsを保持する。
	std::vector<SwayChainRuntime> swayChains;
	// Sway Collidersを保持する。
	std::vector<SwayColliderRuntime> swayColliders;
	// Sway Local Override Enabledを保持する。
	std::vector<char> swayLocalOverrideEnabled;
	// Sway Local Overridesを保持する。
	std::vector<DirectX::XMFLOAT4X4> swayLocalOverrides;
	// Root Inverse Transformを保持する。
	DirectX::XMFLOAT4X4 rootInverseTransform = {
		1.0f, 0.0f, 0.0f, 0.0f,
		0.0f, 1.0f, 0.0f, 0.0f,
		0.0f, 0.0f, 1.0f, 0.0f,
		0.0f, 0.0f, 0.0f, 1.0f
	};

	// Normalization Transformを保持する。
	DirectX::XMFLOAT4X4 normalizationTransform = {
		1.0f, 0.0f, 0.0f, 0.0f,
		0.0f, 1.0f, 0.0f, 0.0f,
		0.0f, 0.0f, 1.0f, 0.0f,
		0.0f, 0.0f, 0.0f, 1.0f
	};

	// Constant Buffersを保持する。
	std::vector<ComPtr<ID3D12Resource>> constantBuffers;
	// Constant Buffer Mapped Dataを保持する。
	std::vector<uint8_t*> constantBufferMappedData;
	// Skinning Constant Buffersを保持する。
	std::vector<ComPtr<ID3D12Resource>> skinningConstantBuffers;
	// Skinning Constant Buffer Mapped Dataを保持する。
	std::vector<uint8_t*> skinningConstantBufferMappedData;

};
