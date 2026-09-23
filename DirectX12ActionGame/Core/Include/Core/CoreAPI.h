#pragma once

#include <stdint.h>

#ifdef CORE_EXPORTS
#define CORE_API __declspec(dllexport)
#else
#define CORE_API __declspec(dllimport)
#endif

#define CORE_CALL __cdecl

#ifdef __cplusplus
extern "C"{
#endif

// CoreBuilder InstanceをC ABI越しに識別するHandle型。
typedef void* CoreBuilderHandle;
// Core Runtime InstanceをC ABI越しに識別するHandle型。
typedef void* CoreHandle;
// Model ResourceをC ABI越しに識別するHandle型。
typedef void* ModelHandle;
// Material ResourceをC ABI越しに識別するHandle型。
typedef void* MaterialHandle;
// Sprite ResourceをC ABI越しに識別するHandle型。
typedef void* SpriteHandle;
// Font ResourceをC ABI越しに識別するHandle型。
typedef void* CoreFontHandle;
// Text ResourceをC ABI越しに識別するHandle型。
typedef void* CoreTextHandle;
// Audio SourceをC ABI越しに識別するHandle型。
typedef void* CoreAudioSourceHandle;
// Light ResourceをC ABI越しに識別するHandle型。
typedef void* CoreLightHandle;
// Physics BodyをC ABI越しに識別するHandle型。
typedef void* CorePhysicsBodyHandle;
// Particle EffectをC ABI越しに識別するHandle型。
typedef void* CoreParticleEffectHandle;

typedef struct CoreTransformData {

	// Positionを保持する。
	float position[3];
	// Rotationを保持する。
	float rotation[3];
	// Scaleを保持する。
	float scale[3];

} CoreTransformData;

typedef struct CoreCameraData {

	// Positionを保持する。
	float position[3];
	// Forwardを保持する。
	float forward[3];
	// Upを保持する。
	float up[3];
	// Fov YDegreesを保持する。
	float fovYDegrees;
	// Near Zを保持する。
	float nearZ;
	// Far Zを保持する。
	float farZ;

} CoreCameraData;

typedef struct CoreRenderSettingsData {

	// Clear Colorを保持する。
	float clearColor[4];
	// Normal Mapping Enabledを保持する。
	int32_t normalMappingEnabled;
	// Gpu Instancing Enabledを保持する。
	int32_t gpuInstancingEnabled;
	// Bloom Enabledを保持する。
	int32_t bloomEnabled;
	// Particle Trail Enabledを保持する。
	int32_t particleTrailEnabled;
	// Sway Enabledを保持する。
	int32_t swayEnabled;
	// Bloom Thresholdを保持する。
	float bloomThreshold;
	// Bloom Kneeを保持する。
	float bloomKnee;
	// Bloom Strengthを保持する。
	float bloomStrength;
	// Bloom Blur Scaleを保持する。
	float bloomBlurScale;
	// Directional Shadow Distanceを保持する。
	float directionalShadowDistance;
	// Directional Shadow Sizeを保持する。
	float directionalShadowSize;
	// Directional Shadow Near Zを保持する。
	float directionalShadowNearZ;
	// Directional Shadow Far Zを保持する。
	float directionalShadowFarZ;
	// Directional Shadow Strengthを保持する。
	float directionalShadowStrength;

} CoreRenderSettingsData;

typedef struct CoreModelCreateData {

	// Config Asset Path Utf8を保持する。
	const char* configAssetPathUtf8;
	// Instance Name Utf8を保持する。
	const char* instanceNameUtf8;
	// Transformを保持する。
	CoreTransformData transform;
	// Initial Animation Utf8を保持する。
	const char* initialAnimationUtf8;
	// Use Instancingを保持する。
	int32_t useInstancing;
	// Use Skinningを保持する。
	int32_t useSkinning;
	// Use Morph Targetsを保持する。
	int32_t useMorphTargets;
	// Use Swayを保持する。
	int32_t useSway;

} CoreModelCreateData;

typedef struct CoreSpriteData {

	// Positionを保持する。
	float position[2];
	// Sizeを保持する。
	float size[2];
	// Colorを保持する。
	float color[4];
	// Layerを保持する。
	float layer;
	// Visibleを保持する。
	int32_t visible;

} CoreSpriteData;

typedef enum CoreTextHorizontalAlignment {

	CoreTextHorizontalAlignment_Left = 0,
	CoreTextHorizontalAlignment_Center = 1,
	CoreTextHorizontalAlignment_Right = 2

} CoreTextHorizontalAlignment;

typedef struct CoreFontCreateData {

	// Font Asset Path Utf8を保持する。
	const char* fontAssetPathUtf8;
	// Registered Characters Utf8を保持する。
	const char* registeredCharactersUtf8;
	// Source Pixel Heightを保持する。
	float sourcePixelHeight;
	// Atlas Widthを保持する。
	uint32_t atlasWidth;
	// Atlas Heightを保持する。
	uint32_t atlasHeight;
	// Glyph Paddingを保持する。
	uint32_t glyphPadding;

} CoreFontCreateData;

typedef struct CoreTextData {

	// Positionを保持する。
	float position[2];
	// Colorを保持する。
	float color[4];
	// Font Sizeを保持する。
	float fontSize;
	// Layerを保持する。
	float layer;
	// Alignmentを保持する。
	CoreTextHorizontalAlignment alignment;
	// Visibleを保持する。
	int32_t visible;

} CoreTextData;

typedef struct CoreAudioSourceData {

	// Positionを保持する。
	float position[3];
	// Gainを保持する。
	float gain;
	// Pitchを保持する。
	float pitch;
	// Reference Distanceを保持する。
	float referenceDistance;
	// Maximum Distanceを保持する。
	float maximumDistance;
	// Rolloff Factorを保持する。
	float rolloffFactor;
	// Spatialを保持する。
	int32_t spatial;
	// Loopを保持する。
	int32_t loop;
	// Play On Startを保持する。
	int32_t playOnStart;

} CoreAudioSourceData;

typedef enum CoreLightType {

	CoreLightType_Directional = 0,
	CoreLightType_Point = 1,
	CoreLightType_Spot = 2

} CoreLightType;

typedef struct CoreLightData {

	// Typeを保持する。
	CoreLightType type;
	// Positionを保持する。
	float position[3];
	// Directionを保持する。
	float direction[3];
	// Colorを保持する。
	float color[4];
	// Ambient Colorを保持する。
	float ambientColor[4];
	// Rangeを保持する。
	float range;
	// Inner Cone Angle Degreesを保持する。
	float innerConeAngleDegrees;
	// Outer Cone Angle Degreesを保持する。
	float outerConeAngleDegrees;

} CoreLightData;

typedef enum CorePhysicsBodyType {

	CorePhysicsBodyType_Static = 0,
	CorePhysicsBodyType_Dynamic = 1,
	CorePhysicsBodyType_Kinematic = 2

} CorePhysicsBodyType;

typedef enum CorePhysicsShapeType {

	CorePhysicsShapeType_Box = 0,
	CorePhysicsShapeType_Capsule = 1

} CorePhysicsShapeType;

typedef struct CorePhysicsBodyData {

	// Body Typeを保持する。
	CorePhysicsBodyType bodyType;
	// Shape Typeを保持する。
	CorePhysicsShapeType shapeType;
	// Sizeを保持する。
	float size[3];
	// Densityを保持する。
	float density;
	// Gravity Scaleを保持する。
	float gravityScale;
	// Linear Dampingを保持する。
	float linearDamping;
	// Angular Dampingを保持する。
	float angularDamping;
	// Static Frictionを保持する。
	float staticFriction;
	// Dynamic Frictionを保持する。
	float dynamicFriction;
	// Restitutionを保持する。
	float restitution;
	// Is Triggerかどうかを保持する。
	int32_t isTrigger;
	// Debug Drawを保持する。
	int32_t debugDraw;
	// Disable Gravityを保持する。
	int32_t disableGravity;
	// Disable Collisionを保持する。
	int32_t disableCollision;
	// Enable Speculative Ccdを保持する。
	int32_t enableSpeculativeCcd;
	// Solver Position Iterationsを保持する。
	uint32_t solverPositionIterations;
	// Solver Velocity Iterationsを保持する。
	uint32_t solverVelocityIterations;
	// Maximum Depenetration Velocityを保持する。
	float maximumDepenetrationVelocity;
	// Collision Layerを保持する。
	uint32_t collisionLayer;
	// Collision Maskを保持する。
	uint32_t collisionMask;
	// Collision Idを保持する。
	uint32_t collisionId;
	// Ignored Collision Idsを保持する。
	uint32_t ignoredCollisionIds;

} CorePhysicsBodyData;

typedef struct CoreParticleEffectData {

	// Positionを保持する。
	float position[3];

} CoreParticleEffectData;

typedef enum CoreResult {

	CoreResult_Success = 0,
	CoreResult_InvalidArgument = 1,
	CoreResult_InvalidHandle = 2,
	CoreResult_IncompatibleApi = 3,
	CoreResult_FileNotFound = 4,
	CoreResult_InvalidData = 5,
	CoreResult_AlreadyInitialized = 6,
	CoreResult_NotInitialized = 7,
	CoreResult_NativeError = 8

} CoreResult;

typedef enum CoreWindowMode {

	CoreWindowMode_Windowed = 0,
	CoreWindowMode_Fullscreen = 1

} CoreWindowMode;

typedef enum CoreBlendMode {

	CoreBlendMode_Opaque = 0,
	CoreBlendMode_Transparent = 1

} CoreBlendMode;

/*
Thread rule:
- Core_AssetPrepareModel / Core_AssetPrepareTexture / Core_AssetPrepareAudio / Core_AssetPrepareFont may run on worker threads.
- Asset read-only queries may run while the Core is alive.
- Window, frame, input, camera, resource handle create/update/destroy, and Core_Destroy are main-thread operations.
- The owner must finish/join asset workers before Core_Destroy.

The API intentionally documents thread affinity instead of making every handle operation
arbitrarily concurrent. This keeps the runtime ownership model simple for the game client.
*/

/// <summary>
/// CoreのVersion Majorを取得する。
/// </summary>
/// <returns>取得したVersion Majorを返す。</returns>
CORE_API uint32_t CORE_CALL Core_GetVersionMajor(void);
/// <summary>
/// CoreのVersion Minorを取得する。
/// </summary>
/// <returns>取得したVersion Minorを返す。</returns>
CORE_API uint32_t CORE_CALL Core_GetVersionMinor(void);
/// <summary>
/// CoreのVersion Patchを取得する。
/// </summary>
/// <returns>取得したVersion Patchを返す。</returns>
CORE_API uint32_t CORE_CALL Core_GetVersionPatch(void);
/// <summary>
/// CoreのApi Versionを取得する。
/// </summary>
/// <returns>取得したApi Versionを返す。</returns>
CORE_API uint32_t CORE_CALL Core_GetApiVersion(void);
/// <summary>
/// CoreのApi Compatibleかどうかを確認する。
/// </summary>
/// <param name="requestedApiVersion">Main側が要求するC ABI Version</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
CORE_API int32_t CORE_CALL Core_IsApiCompatible(
	uint32_t requestedApiVersion);
/// <summary>
/// CoreのLast Errorを取得する。
/// </summary>
/// <param name="destination">読込結果を書き込む領域</param>
/// <param name="destinationSize">書込先領域のByte Size</param>
/// <returns>Null終端を含めてLast Errorを格納するために必要なByte数を返す。</returns>
CORE_API uint32_t CORE_CALL Core_GetLastError(
	char* destination,
	uint32_t destinationSize);
/// <summary>
/// Core Builderの対象を生成する。
/// </summary>
/// <param name="outBuilderHandle">BuilderHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_Create(
	CoreBuilderHandle* outBuilderHandle);
/// <summary>
/// Core BuilderのWindow Titleを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="titleUtf8">UTF-8で渡すWindow Title</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetWindowTitle(
	CoreBuilderHandle builderHandle,
	const char* titleUtf8);
/// <summary>
/// Core BuilderのWindow Sizeを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetWindowSize(
	CoreBuilderHandle builderHandle,
	uint32_t width,
	uint32_t height);
/// <summary>
/// Core BuilderのWindow Modeを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetWindowMode(
	CoreBuilderHandle builderHandle,
	CoreWindowMode windowMode);
/// <summary>
/// Core BuilderのVSyncを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="enabled">有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetVSync(
	CoreBuilderHandle builderHandle,
	int32_t enabled);
/// <summary>
/// Core BuilderのBack Buffer Countを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="backBufferCount">backBufferの要素数</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetBackBufferCount(
	CoreBuilderHandle builderHandle,
	uint32_t backBufferCount);
/// <summary>
/// Core BuilderのShadow Map Sizeを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="shadowMapSize">shadowMapのSize</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetShadowMapSize(
	CoreBuilderHandle builderHandle,
	uint32_t shadowMapSize);
/// <summary>
/// Core BuilderのPhysics Settingsを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="gravityX">World GravityのX成分</param>
/// <param name="gravityY">World GravityのY成分</param>
/// <param name="gravityZ">World GravityのZ成分</param>
/// <param name="fixedDeltaSeconds">Physics Simulationの固定更新間隔（秒）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetPhysicsSettings(
	CoreBuilderHandle builderHandle,
	float gravityX,
	float gravityY,
	float gravityZ,
	float fixedDeltaSeconds);
/// <summary>
/// Core BuilderのRender Settingsを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="renderSettings">描画へ反映する設定Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetRenderSettings(
	CoreBuilderHandle builderHandle,
	const CoreRenderSettingsData* renderSettings);
/// <summary>
/// Core BuilderのAsset Pack Pathを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="assetPackPathUtf8">UTF-8で渡すassetPackのLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetAssetPackPath(
	CoreBuilderHandle builderHandle,
	const char* assetPackPathUtf8);
/// <summary>
/// Core Builderの現在設定からCore Runtimeを構築する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="requestedApiVersion">Main側が要求するC ABI Version</param>
/// <param name="outCoreHandle">CoreHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_Build(
	CoreBuilderHandle builderHandle,
	uint32_t requestedApiVersion,
	CoreHandle* outCoreHandle);
/// <summary>
/// Core Builderの対象を破棄する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
CORE_API void CORE_CALL CoreBuilder_Destroy(
	CoreBuilderHandle builderHandle);
/// <summary>
/// CoreのEventsを処理する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outShouldContinue">ShouldContinueの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_PumpEvents(
	CoreHandle coreHandle,
	int32_t* outShouldContinue);
/// <summary>
/// Coreの対象を更新する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_Update(
	CoreHandle coreHandle,
	float deltaSeconds);
/// <summary>
/// CoreのFrameを開始する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_BeginFrame(
	CoreHandle coreHandle);
/// <summary>
/// CoreのFrameを終了する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_EndFrame(
	CoreHandle coreHandle);
/// <summary>
/// CoreのWindow Modeを設定する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_SetWindowMode(
	CoreHandle coreHandle,
	CoreWindowMode windowMode);
/// <summary>
/// CoreのClient Sizeを取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outWidth">Widthの取得結果を書き込む出力先</param>
/// <param name="outHeight">Heightの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_GetClientSize(
	CoreHandle coreHandle,
	uint32_t* outWidth,
	uint32_t* outHeight);
/// <summary>
/// Coreが計測しているFrames Per Secondを取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outFps">Frames Per Secondの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_GetFps(
	CoreHandle coreHandle,
	double* outFps);
/// <summary>
/// CoreのCameraを設定する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_SetCamera(
	CoreHandle coreHandle,
	const CoreCameraData* camera);
/// <summary>
/// CoreのRender Settingsを設定する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="renderSettings">描画へ反映する設定Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_SetRenderSettings(
	CoreHandle coreHandle,
	const CoreRenderSettingsData* renderSettings);
/// <summary>
/// C ABIから指定したPack内PathのAsset存在確認をCoreRuntimeへ転送する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="assetPathUtf8">AssetPack内のPath</param>
/// <param name="outExists">Existsの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_AssetExists(
	CoreHandle coreHandle,
	const char* assetPathUtf8,
	int32_t* outExists);
/// <summary>
/// C ABIからPack内AssetのByte数を問い合わせ、呼出側Buffer確保に使えるSizeを返す。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="assetPathUtf8">AssetPack内のPath</param>
/// <param name="outSize">取得したByte数を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_AssetGetSize(
	CoreHandle coreHandle,
	const char* assetPathUtf8,
	uint64_t* outSize);
/// <summary>
/// C ABIからPack内Assetを呼出側BufferへCopyする。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="assetPathUtf8">AssetPack内のPath</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <param name="destinationSize">書込先領域のByte Size</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_AssetRead(
	CoreHandle coreHandle,
	const char* assetPathUtf8,
	uint8_t* destination,
	uint64_t destinationSize);
/// <summary>
/// C ABIからModel ImportのCPU準備要求をPreparedAssetCacheへ転送する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="configAssetPathUtf8">UTF-8で渡すModel設定JSONのLogical Asset Path</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_AssetPrepareModel(
	CoreHandle coreHandle,
	const char* configAssetPathUtf8,
	int32_t useSkinning,
	int32_t useMorphTargets);
/// <summary>
/// C ABIからTexture DecodeのCPU準備要求をPreparedAssetCacheへ転送する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="textureAssetPathUtf8">UTF-8で渡すtextureAssetのLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_AssetPrepareTexture(
	CoreHandle coreHandle,
	const char* textureAssetPathUtf8);
/// <summary>
/// C ABIからAudio DecodeのCPU準備要求をAudioSystemへ転送する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="audioAssetPathUtf8">UTF-8で渡すaudioAssetのLogical Path</param>
/// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_AssetPrepareAudio(
	CoreHandle coreHandle,
	const char* audioAssetPathUtf8,
	int32_t spatial);
/// <summary>
/// C ABIからTTF解析とSDF Atlas生成のCPU準備要求をPreparedAssetCacheへ転送する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="fontData">Font生成に使用する設定Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_AssetPrepareFont(
	CoreHandle coreHandle,
	const CoreFontCreateData* fontData);
/// <summary>
/// C ABIから現在のKeyboard押下状態をInputManagerへ問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="virtualKey">Win32 Virtual-Key Code</param>
/// <param name="outIsDown">IsDownの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_InputIsKeyDown(
	CoreHandle coreHandle,
	int32_t virtualKey,
	int32_t* outIsDown);
/// <summary>
/// C ABIからこのFrameのKeyboard押下開始をInputManagerへ問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="virtualKey">Win32 Virtual-Key Code</param>
/// <param name="outIsPressed">IsPressedの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_InputIsKeyPressed(
	CoreHandle coreHandle,
	int32_t virtualKey,
	int32_t* outIsPressed);
/// <summary>
/// C ABIから前Frame比のMouse移動量をInputManagerへ問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outDeltaX">DeltaXの取得結果を書き込む出力先</param>
/// <param name="outDeltaY">DeltaYの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_InputGetMouseDelta(
	CoreHandle coreHandle,
	float* outDeltaX,
	float* outDeltaY);
/// <summary>
/// Modelの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="createData">createへ適用するData</param>
/// <param name="outModelHandle">ModelHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_Create(
	CoreHandle coreHandle,
	const CoreModelCreateData* createData,
	ModelHandle* outModelHandle);
/// <summary>
/// ModelのTransformを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_SetTransform(
	ModelHandle modelHandle,
	const CoreTransformData* transform);
/// <summary>
/// ModelのMaterialを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_SetMaterial(
	ModelHandle modelHandle,
	uint32_t materialSlot,
	MaterialHandle materialHandle);
/// <summary>
/// ModelのMaterialを初期状態へ戻す。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_ResetMaterial(
	ModelHandle modelHandle,
	uint32_t materialSlot);
/// <summary>
/// ModelのEnabledを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="enabled">有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_SetEnabled(
	ModelHandle modelHandle,
	int32_t enabled);
/// <summary>
/// ModelのAnimationを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="clipNameUtf8">UTF-8で渡すAnimation Clip名</param>
/// <param name="restart">先頭から再開する場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_SetAnimation(
	ModelHandle modelHandle,
	const char* clipNameUtf8,
	int32_t restart);
/// <summary>
/// ModelのAnimation Playbackを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="loop">Loop再生する場合はtrue</param>
/// <param name="speed">再生または移動に使用するSpeed</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_SetAnimationPlayback(
	ModelHandle modelHandle,
	int32_t loop,
	float speed);
/// <summary>
/// ModelのAnimation Finishedかどうかを確認する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="outFinished">Finishedの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_IsAnimationFinished(
	ModelHandle modelHandle,
	int32_t* outFinished);
/// <summary>
/// ModelのMorphを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="targetNameUtf8">UTF-8で渡すMorph Target名</param>
/// <param name="weight">Morph Targetへ適用するWeight</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_SetMorph(
	ModelHandle modelHandle,
	const char* targetNameUtf8,
	float weight);
/// <summary>
/// ModelのMorphsをクリアする。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_ClearMorphs(ModelHandle modelHandle);
/// <summary>
/// Modelの対象を破棄する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
CORE_API void CORE_CALL Model_Destroy(ModelHandle modelHandle);
/// <summary>
/// Materialの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outMaterialHandle">MaterialHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Material_Create(
	CoreHandle coreHandle,
	MaterialHandle* outMaterialHandle);
/// <summary>
/// MaterialのBuiltin Shaderを設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="shaderNameUtf8">UTF-8で渡すShader名</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Material_SetBuiltinShader(
	MaterialHandle materialHandle,
	const char* shaderNameUtf8);
/// <summary>
/// MaterialのCustom Shaderを設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="shaderAssetPathUtf8">UTF-8で渡すshaderAssetのLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Material_SetCustomShader(
	MaterialHandle materialHandle,
	const char* shaderAssetPathUtf8);
/// <summary>
/// MaterialのFloatを設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="parameterNameUtf8">UTF-8で渡すMaterial Parameter名</param>
/// <param name="value">Material float Parameterへ設定する値</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Material_SetFloat(
	MaterialHandle materialHandle,
	const char* parameterNameUtf8,
	float value);
/// <summary>
/// MaterialのVector4を設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="parameterNameUtf8">UTF-8で渡すMaterial Parameter名</param>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <param name="w">float4 ParameterのW成分</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Material_SetVector4(
	MaterialHandle materialHandle,
	const char* parameterNameUtf8,
	float x,
	float y,
	float z,
	float w);
/// <summary>
/// MaterialのTextureを設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="textureNameUtf8">UTF-8で渡すTexture Slot名</param>
/// <param name="textureAssetPathUtf8">UTF-8で渡すtextureAssetのLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Material_SetTexture(
	MaterialHandle materialHandle,
	const char* textureNameUtf8,
	const char* textureAssetPathUtf8);
/// <summary>
/// MaterialのVisibleを設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="visible">描画対象にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Material_SetVisible(
	MaterialHandle materialHandle,
	int32_t visible);
/// <summary>
/// MaterialのBlend Modeを設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="blendMode">適用するOpaque / Transparent Blend Mode</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Material_SetBlendMode(
	MaterialHandle materialHandle,
	CoreBlendMode blendMode);
/// <summary>
/// Materialの対象を破棄する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
CORE_API void CORE_CALL Material_Destroy(MaterialHandle materialHandle);
/// <summary>
/// C ABIから現在のPostProcess Material Stackを空にする。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_PostProcessClear(CoreHandle coreHandle);
/// <summary>
/// C ABIからFullscreen MaterialをPostProcess Stack末尾へ追加する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_PostProcessAdd(
	CoreHandle coreHandle,
	MaterialHandle materialHandle);
/// <summary>
/// Spriteの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="textureAssetPathUtf8">UTF-8で渡すtextureAssetのLogical Path</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
/// <param name="outSpriteHandle">SpriteHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Sprite_Create(
	CoreHandle coreHandle,
	const char* textureAssetPathUtf8,
	const CoreSpriteData* spriteData,
	SpriteHandle* outSpriteHandle);
/// <summary>
/// SpriteのDataを設定する。
/// </summary>
/// <param name="spriteHandle">操作対象SpriteのOpaque Handle</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Sprite_SetData(
	SpriteHandle spriteHandle,
	const CoreSpriteData* spriteData);
/// <summary>
/// Spriteの対象を破棄する。
/// </summary>
/// <param name="spriteHandle">操作対象SpriteのOpaque Handle</param>
CORE_API void CORE_CALL Sprite_Destroy(SpriteHandle spriteHandle);
/// <summary>
/// Fontの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="fontData">Font生成に使用する設定Data</param>
/// <param name="outFontHandle">FontHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Font_Create(
	CoreHandle coreHandle,
	const CoreFontCreateData* fontData,
	CoreFontHandle* outFontHandle);
/// <summary>
/// Fontの対象を破棄する。
/// </summary>
/// <param name="fontHandle">操作対象FontのOpaque Handle</param>
CORE_API void CORE_CALL Font_Destroy(CoreFontHandle fontHandle);
/// <summary>
/// Textの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="fontHandle">操作対象FontのOpaque Handle</param>
/// <param name="textUtf8">UTF-8で渡すText文字列</param>
/// <param name="textData">Textへ適用する描画Data</param>
/// <param name="outTextHandle">TextHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Text_Create(
	CoreHandle coreHandle,
	CoreFontHandle fontHandle,
	const char* textUtf8,
	const CoreTextData* textData,
	CoreTextHandle* outTextHandle);
/// <summary>
/// TextのTextを設定する。
/// </summary>
/// <param name="textHandle">操作対象TextのOpaque Handle</param>
/// <param name="textUtf8">UTF-8で渡すText文字列</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Text_SetText(
	CoreTextHandle textHandle,
	const char* textUtf8);
/// <summary>
/// TextのDataを設定する。
/// </summary>
/// <param name="textHandle">操作対象TextのOpaque Handle</param>
/// <param name="textData">Textへ適用する描画Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Text_SetData(
	CoreTextHandle textHandle,
	const CoreTextData* textData);
/// <summary>
/// Textの対象を破棄する。
/// </summary>
/// <param name="textHandle">操作対象TextのOpaque Handle</param>
CORE_API void CORE_CALL Text_Destroy(CoreTextHandle textHandle);
/// <summary>
/// Audio Sourceの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="audioAssetPathUtf8">UTF-8で渡すaudioAssetのLogical Path</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
/// <param name="outAudioSourceHandle">AudioSourceHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL AudioSource_Create(
	CoreHandle coreHandle,
	const char* audioAssetPathUtf8,
	const CoreAudioSourceData* sourceData,
	CoreAudioSourceHandle* outAudioSourceHandle);
/// <summary>
/// Audio Sourceの対象を再生する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL AudioSource_Play(CoreAudioSourceHandle sourceHandle);
/// <summary>
/// Audio Sourceの対象を一時停止する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL AudioSource_Pause(CoreAudioSourceHandle sourceHandle);
/// <summary>
/// Audio Sourceの対象を停止する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL AudioSource_Stop(CoreAudioSourceHandle sourceHandle);
/// <summary>
/// Audio SourceのDataを設定する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL AudioSource_SetData(
	CoreAudioSourceHandle sourceHandle,
	const CoreAudioSourceData* sourceData);
/// <summary>
/// Audio Sourceの対象を破棄する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
CORE_API void CORE_CALL AudioSource_Destroy(CoreAudioSourceHandle sourceHandle);
/// <summary>
/// Lightの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="lightData">Lightへ適用する描画Data</param>
/// <param name="outLightHandle">LightHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Light_Create(
	CoreHandle coreHandle,
	const CoreLightData* lightData,
	CoreLightHandle* outLightHandle);
/// <summary>
/// LightのDataを設定する。
/// </summary>
/// <param name="lightHandle">操作対象LightのOpaque Handle</param>
/// <param name="lightData">Lightへ適用する描画Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Light_SetData(
	CoreLightHandle lightHandle,
	const CoreLightData* lightData);
/// <summary>
/// LightのEnabledを設定する。
/// </summary>
/// <param name="lightHandle">操作対象LightのOpaque Handle</param>
/// <param name="enabled">有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Light_SetEnabled(
	CoreLightHandle lightHandle,
	int32_t enabled);
/// <summary>
/// Lightの対象を破棄する。
/// </summary>
/// <param name="lightHandle">操作対象LightのOpaque Handle</param>
CORE_API void CORE_CALL Light_Destroy(CoreLightHandle lightHandle);
/// <summary>
/// Physics Bodyの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
/// <param name="outBodyHandle">生成したPhysics Body Handleを書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_Create(
	CoreHandle coreHandle,
	const CoreTransformData* transform,
	const CorePhysicsBodyData* bodyData,
	CorePhysicsBodyHandle* outBodyHandle);
/// <summary>
/// Physics BodyのTransformを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_SetTransform(
	CorePhysicsBodyHandle bodyHandle,
	const CoreTransformData* transform);
/// <summary>
/// Physics BodyのDataを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_SetData(
	CorePhysicsBodyHandle bodyHandle,
	const CorePhysicsBodyData* bodyData);
/// <summary>
/// Physics BodyのEnabledを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="enabled">有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_SetEnabled(
	CorePhysicsBodyHandle bodyHandle,
	int32_t enabled);
/// <summary>
/// Physics BodyのKinematic Targetを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_SetKinematicTarget(
	CorePhysicsBodyHandle bodyHandle,
	const CoreTransformData* transform);
/// <summary>
/// Physics BodyのDynamicを初期状態へ戻す。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_ResetDynamic(
	CorePhysicsBodyHandle bodyHandle,
	const CoreTransformData* transform);
/// <summary>
/// Physics BodyのLinear Velocityを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_SetLinearVelocity(
	CorePhysicsBodyHandle bodyHandle,
	float x,
	float y,
	float z);
/// <summary>
/// Physics BodyのLinear Velocityを取得する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="outX">Xの取得結果を書き込む出力先</param>
/// <param name="outY">Yの取得結果を書き込む出力先</param>
/// <param name="outZ">Zの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_GetLinearVelocity(
	CorePhysicsBodyHandle bodyHandle,
	float* outX,
	float* outY,
	float* outZ);
/// <summary>
/// Physics BodyのImpulseを追加する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_AddImpulse(
	CorePhysicsBodyHandle bodyHandle,
	float x,
	float y,
	float z);
/// <summary>
/// Physics BodyのTransformを取得する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="outTransform">Transformの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_GetTransform(
	CorePhysicsBodyHandle bodyHandle,
	CoreTransformData* outTransform);
/// <summary>
/// Physics BodyのTrigger Overlappingかどうかを確認する。
/// </summary>
/// <param name="triggerHandle">操作対象triggerのOpaque Handle</param>
/// <param name="otherHandle">操作対象otherのOpaque Handle</param>
/// <param name="outOverlapping">Overlap中なら1を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_IsTriggerOverlapping(
	CorePhysicsBodyHandle triggerHandle,
	CorePhysicsBodyHandle otherHandle,
	int32_t* outOverlapping);
/// <summary>
/// Physics Bodyの対象を破棄する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
CORE_API void CORE_CALL PhysicsBody_Destroy(CorePhysicsBodyHandle bodyHandle);
/// <summary>
/// Particle Effectの対象を再生する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="effectAssetPathUtf8">UTF-8で渡すParticle Effect JSONのLogical Asset Path</param>
/// <param name="effectData">effectへ適用するData</param>
/// <param name="outEffectHandle">生成したParticle Effect Handleを書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL ParticleEffect_Play(
	CoreHandle coreHandle,
	const char* effectAssetPathUtf8,
	const CoreParticleEffectData* effectData,
	CoreParticleEffectHandle* outEffectHandle);
/// <summary>
/// Particle EffectのPositionを設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL ParticleEffect_SetPosition(
	CoreParticleEffectHandle effectHandle,
	float x,
	float y,
	float z);
/// <summary>
/// Particle EffectのFlagを設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="flagNameUtf8">UTF-8で渡すParticle Flag名</param>
/// <param name="value">Particle Flagへ設定するbool値</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL ParticleEffect_SetFlag(
	CoreParticleEffectHandle effectHandle,
	const char* flagNameUtf8,
	int32_t value);
/// <summary>
/// Particle EffectのPlayingかどうかを確認する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="outIsPlaying">IsPlayingの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL ParticleEffect_IsPlaying(
	CoreParticleEffectHandle effectHandle,
	int32_t* outIsPlaying);
/// <summary>
/// Particle Effectの対象を停止する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL ParticleEffect_Stop(CoreParticleEffectHandle effectHandle);
/// <summary>
/// Particle Effectの対象を破棄する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
CORE_API void CORE_CALL ParticleEffect_Destroy(CoreParticleEffectHandle effectHandle);
/// <summary>
/// Coreの対象を破棄する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
CORE_API void CORE_CALL Core_Destroy(CoreHandle coreHandle);
#ifdef __cplusplus
}
#endif
