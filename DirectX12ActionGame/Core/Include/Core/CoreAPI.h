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

/// <summary>
/// 横4×縦3のCross Cubemapと距離Fogの描画設定を渡す。
/// </summary>
typedef struct CoreEnvironmentData {

	// 空文字またはnullならSkyboxを無効にするPack内Texture Path。
	const char* skyboxTexturePathUtf8;
	// Skyboxの水平回転角を保持する。
	float skyboxYawDegrees;
	// Skyboxの明るさ倍率を保持する。
	float skyboxExposure;
	// 距離Fogの有効状態を保持する。
	int32_t fogEnabled;
	// Fogが始まるCameraからの距離を保持する。
	float fogStart;
	// Fogが最大になるCameraからの距離を保持する。
	float fogEnd;
	// FogのRGB色を保持する。
	float fogColor[3];
	// Fogの最大不透明度を保持する。
	float fogMaximumOpacity;
	// Directional Lightの影を混ぜる強さを保持する。0は影なし、1は元の影。
	float directionalShadowStrength;

} CoreEnvironmentData;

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
// Effekseer Effect AssetをC ABI越しに識別するHandle型。
typedef void* CoreEffekseerEffectHandle;
// Effekseerで再生したInstanceの操作用HandleをC ABI越しに識別する型。
typedef void* CoreEffekseerInstanceHandle;

/// <summary>
/// Nativeで評価中のClip内時刻と全長秒を返す。
/// </summary>
typedef struct CoreAnimationClock {

	// 現在のClip内秒を保持する。Loopの終端で先頭へ戻る。
	double timeSeconds;
	// 現在Clipの全長秒を保持する。
	double durationSeconds;

} CoreAnimationClock;

typedef struct CoreTransformData {

	// Positionを保持する。
	float position[3];
	// Rotationを保持する。
	float rotation[3];
	// Scaleを保持する。
	float scale[3];

} CoreTransformData;

/// <summary>
/// MaterialのPSOを準備する描画用途を定義する。
/// </summary>
typedef enum CoreMaterialUsage {

	CoreMaterialUsage_Model = 0,
	CoreMaterialUsage_Fullscreen = 1,
	CoreMaterialUsage_Decal = 2

} CoreMaterialUsage;

/// <summary>
/// ModelとDecalを通常Sceneまたは画面効果後へ分類する。
/// </summary>
typedef enum CoreRenderLayer {

	CoreRenderLayer_Scene = 0,
	CoreRenderLayer_AfterPostProcess = 1

} CoreRenderLayer;

/// <summary>
/// 投影画像全体または角度による切り出しを選ぶ種類を定義する。
/// </summary>
typedef enum CoreDecalShape {

	CoreDecalShape_Texture = 0,
	CoreDecalShape_Sector = 1

} CoreDecalShape;

/// <summary>
/// 共有Materialと投影箱、画像の切り出し方を渡す。
/// </summary>
typedef struct CoreDecalData {

	// 同じCoreが所有するDecal Materialを保持する。
	MaterialHandle material;
	// 投影箱の中心・回転角・各辺の長さを保持する。TextureはローカルXZへ貼る。
	CoreTransformData transform;
	// MaterialのAlphaへ掛ける不透明度を保持する。
	float opacity;
	// 投影箱の上方向と受け面法線の内積の下限を保持する。
	float normalThreshold;
	// 画像投影全体または角度による切り出しを保持する。
	CoreDecalShape shape;
	// 扇形の開き角を0〜360度で保持する。
	float sectorAngleDegrees;
	// ローカル+Zから時計回りの中心方向角を保持する。
	float sectorDirectionDegrees;
	// Sceneの投影または画面効果後の投影を保持する。
	CoreRenderLayer renderLayer;

} CoreDecalData;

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
	// エンジンのデバッグ画面を表示するかを保持する。
	int32_t debugUiEnabled;
	// 物理の当たり判定などを描画するかを保持する。
	int32_t physicsDebugDrawEnabled;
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
	// 受信範囲より光源側へ含める遮蔽物の距離を保持する。
	float directionalShadowDistance;
	// 視錐台へ合わせる正射影の最小幅・高さを保持する。
	float directionalShadowSize;
	// Directional Shadow Near Zを保持する。
	float directionalShadowNearZ;
	// Light Cameraの最小Farを保持する。受信範囲に合わせて拡大する。
	float directionalShadowFarZ;
	// 実際のCameraから影を表示する視錐台の奥行きを保持する。
	float directionalShadowViewDistance;
	// 近景Cascadeの終了距離（Cameraからのm）を保持する。
	float directionalShadowNearSplit;
	// 中景Cascadeの終了距離（Cameraからのm）を保持する。
	float directionalShadowMiddleSplit;
	// 各Cascade末尾で次の段へ補間する区間の割合を保持する。
	float directionalShadowBlendFraction;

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
	// 0ならAsset設定、正値なら元座標を保持してこの倍率でmへ変換する。
	float sourceUnitScale;

} CoreModelCreateData;

// 機種ごとのボタン表記を選ぶための配置種別を定義する。
typedef enum CoreGamepadLayout {

	CoreGamepadLayout_Generic = 0,
	CoreGamepadLayout_Xbox = 1,
	CoreGamepadLayout_PlayStation = 2,
	CoreGamepadLayout_Nintendo = 3

} CoreGamepadLayout;

// 接続順とは独立した機器の名前と識別子を返す。
typedef struct CoreGamepadInfo {

	// 現在接続されているかを保持する。
	int32_t connected;
	// ボタンの刻印を決める機種を保持する。
	CoreGamepadLayout layout;
	// シリアル番号またはデバイスパスを含むUTF-8識別子を保持する。
	char identity[1024];
	// OS/SDLから取得した表示名をUTF-8で保持する。
	char name[256];

} CoreGamepadInfo;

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
	// 扇形の切り取りを有効にするかを保持する。0なら全体を表示する。1のみ有効。
	int32_t radialFillEnabled;
	// 扇形の切り取りで表示する割合（0から1）を保持する。12時を0として時計回りに測り、この割合の角度の内側だけを表示する。
	float radialFill;
	// 9分割描画を有効にするかを保持する。0か1を指定し、扇形とは併用しない。
	int32_t sliced;
	// 元画像の左・上・右・下の固定領域をPixel単位で保持する。
	float sliceBorders[4];
	// 元画像1 Pixelを画面上の何Pixelで描くかを縦横別に保持する。
	float sliceScale[2];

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
	CorePhysicsShapeType_Capsule = 1,
	CorePhysicsShapeType_Sphere = 2,
	CorePhysicsShapeType_Cylinder = 3,
	CorePhysicsShapeType_TriangleMesh = 4

} CorePhysicsShapeType;

typedef enum CorePhysicsCollisionLayers {

	// Gameplay Physicsで既定使用するCollision Layer。
	CorePhysicsCollisionLayers_Default = 1u,
	// Gameplay Physicsで使用可能な下位29bitのCollision Layer Mask。
	CorePhysicsCollisionLayers_All = 0x1FFFFFFFu

} CorePhysicsCollisionLayers;

typedef struct CorePhysicsBodyData {

	// Body Typeを保持する。
	CorePhysicsBodyType bodyType;
	// Shape Typeを保持する。
	CorePhysicsShapeType shapeType;
	// Boxは全寸法、Capsule / CylinderはXZ直径とY円柱高、Sphereは最小成分を直径、TriangleMeshは各軸の倍率として保持する。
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
	// Gameplay用下位29bitのCollision Layerを保持する。
	uint32_t collisionLayer;
	// Gameplay用下位29bitのCollision Maskを保持する。
	uint32_t collisionMask;
	// Collision Idを保持する。
	uint32_t collisionId;
	// Ignored Collision Idsを保持する。
	uint32_t ignoredCollisionIds;
	// TriangleMeshで三角形をそのまま使うModel設定JSONのPack内UTF-8 Path。他の形状ではnull。
	const char* meshAssetPathUtf8;
	// 呼出側が所有者を識別する番号。作成時に固定し、Raycastの結果へ返す。0は未指定。
	uint64_t userId;

} CorePhysicsBodyData;

typedef struct CorePhysicsRaycastData {

	// レイの始点を保持する。
	float origin[3];
	// Ray Directionを保持する。
	float direction[3];
	// レイが届く最大距離を保持する。
	float distance;
	// Queryで使用するGameplay用下位29bitのCollision Layerを保持する。
	uint32_t collisionLayer;
	// Queryで使用するGameplay用下位29bitのCollision Maskを保持する。
	uint32_t collisionMask;
	// Query Collision Idを保持する。
	uint32_t collisionId;
	// Queryで無視するCollision Id bit列を保持する。
	uint32_t ignoredCollisionIds;
	// Trigger ShapeをHit対象に含める場合は1。
	int32_t hitTriggers;
	// Static ActorをHit対象に含める場合は1。
	int32_t hitStatic;
	// Dynamic / Kinematic ActorをHit対象に含める場合は1。
	int32_t hitDynamic;

} CorePhysicsRaycastData;

typedef struct CorePhysicsRaycastHit {

	// Hitした場合は1。
	int32_t hit;
	// Hit Positionを保持する。
	float position[3];
	// Hit Surface Normalを保持する。
	float normal[3];
	// レイの始点からHit Pointまでの距離を保持する。
	float distance;
	// Hit ShapeのCollision Idを保持する。
	uint32_t collisionId;

	// 命中したBodyの作成時に指定された所有者の識別番号を保持する。
	uint64_t userId;

} CorePhysicsRaycastHit;

// カプセルを構成する球の中心2点と、問い合わせの衝突条件。
typedef struct CorePhysicsCapsuleQuery {

    // 一方の端の球のWorld中心。
    float point0[3];
    // もう一方の端の球のWorld中心。同じ点なら球として調べる。
    float point1[3];
    // 球と円柱に共通の半径（m）。
    float radius;
    // 問い合わせ側の衝突レイヤー。
    uint32_t collisionLayer;
    // 調べる相手の衝突レイヤー。
    uint32_t collisionMask;
    // 問い合わせ側の個体ビット。
    uint32_t collisionId;
    // 除外する個体ビット。
    uint32_t ignoredCollisionIds;
    // Triggerも含める場合は1。
    int32_t hitTriggers;
    // 静止物を含める場合は1。
    int32_t hitStatic;
    // DynamicとKinematicを含める場合は1。
    int32_t hitDynamic;

} CorePhysicsCapsuleQuery;

// カプセルと相手の重なりを解消する方向と距離。
typedef struct CorePhysicsPenetration {

    // カプセルを相手から離すWorld方向。長さ1。
    float direction[3];
    // この方向へ移動すれば重なりを解消できる距離（m）。
    float depth;
    // 接触面上のWorld位置。薄い縁や張り出しの高さを確かめる時に使う。
    float position[3];
    // 相手の個体ビット。
    uint32_t collisionId;
    // 形状全体の最小解消量なら1、個別の接触面なら0。
    uint32_t minimumTranslation;
    // 相手の作成時に指定された所有者の識別番号。
    uint64_t userId;

} CorePhysicsPenetration;

typedef struct CoreParticleEffectData {

	// Positionを保持する。
	float position[3];

} CoreParticleEffectData;

typedef struct CoreEffekseerPlayData {

	// World空間の再生位置を保持する。
	float position[3];
	// X・Y・Z軸のEuler角（度）を保持する。
	float rotationDegrees[3];
	// X・Y・Zの拡大率を保持する。0より大きい値。
	float scale[3];
	// 再生速度を保持する。0以上で1が通常速度。
	float speed;

} CoreEffekseerPlayData;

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
	CoreBlendMode_Transparent = 1,
	CoreBlendMode_Additive = 2

} CoreBlendMode;

/// <summary>
/// 演出Materialが元Slotの質感をどこまで引き継ぐかを表す。
/// </summary>
typedef enum CoreSurfaceInheritance {

	// 引き継がない
	CoreSurfaceInheritance_None = 0,
	// Base TextureとDiffuse色だけを引き継ぐ
	CoreSurfaceInheritance_BaseColor = 1,
	// Base Colorに加え、影色・反射・発光・Normal MapのTextureと照明定数も引き継ぐ。Custom Shaderの値はCustomVectorだけを使う
	CoreSurfaceInheritance_Lighting = 2

} CoreSurfaceInheritance;

typedef enum CoreGamepadButton {

	CoreGamepadButton_None = 0,
	CoreGamepadButton_DPadUp = 1 << 0,
	CoreGamepadButton_DPadDown = 1 << 1,
	CoreGamepadButton_DPadLeft = 1 << 2,
	CoreGamepadButton_DPadRight = 1 << 3,
	CoreGamepadButton_Menu = 1 << 4,
	CoreGamepadButton_View = 1 << 5,
	CoreGamepadButton_LeftStick = 1 << 6,
	CoreGamepadButton_RightStick = 1 << 7,
	CoreGamepadButton_LeftShoulder = 1 << 8,
	CoreGamepadButton_RightShoulder = 1 << 9,
	CoreGamepadButton_ButtonSouth = 1 << 10,
	CoreGamepadButton_ButtonEast = 1 << 11,
	CoreGamepadButton_ButtonWest = 1 << 12,
	CoreGamepadButton_ButtonNorth = 1 << 13

} CoreGamepadButton;

typedef struct CoreGamepadState {

	int32_t connected;
	uint32_t buttons;
	uint32_t pressedButtons;
	uint32_t releasedButtons;
	float leftTrigger;
	float rightTrigger;
	float leftStickX;
	float leftStickY;
	float rightStickX;
	float rightStickY;

} CoreGamepadState;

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
/// 接続順のSlotから、現在の機器名と持続する識別子を取得する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="gamepadIndex">0から3の物理Slot</param>
/// <param name="outInfo">未接続時も初期化して返す機器情報</param>
/// <returns>処理結果</returns>
CORE_API CoreResult CORE_CALL Core_InputGetGamepadInfo(CoreHandle coreHandle, int32_t gamepadIndex, CoreGamepadInfo* outInfo);
/// <summary>
/// 使用する機器を識別子で指定し、未接続の間も選択を保持する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="identityUtf8">UTF-8識別子。空文字ならKeyboard/Mouse</param>
/// <returns>処理結果</returns>
CORE_API CoreResult CORE_CALL Core_InputSelectGamepad(CoreHandle coreHandle, const char* identityUtf8);
/// <summary>
/// 選択中の同一機器が接続されているSlotを取得する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="outIndex">接続時は物理Slot、それ以外は-1</param>
/// <returns>処理結果</returns>
CORE_API CoreResult CORE_CALL Core_InputGetSelectedGamepadIndex(CoreHandle coreHandle, int32_t* outIndex);
/// <summary>
/// 実行中の垂直同期を切り替える。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="enabled">0か1</param>
/// <returns>処理結果</returns>
CORE_API CoreResult CORE_CALL Core_SetVSync(CoreHandle coreHandle, int32_t enabled);
/// <summary>
/// 実行中の垂直同期の設定を取得する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="outEnabled">有効なら1</param>
/// <returns>処理結果</returns>
CORE_API CoreResult CORE_CALL Core_GetVSync(CoreHandle coreHandle, int32_t* outEnabled);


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
/// Window Iconに使うPack内PNGを指定する。空文字なら既定表示を使う。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="logicalPathUtf8">Pack内のPNG Path。nullptrは不可</param>
/// <returns>成功時はSuccess、不正Handle/Pathなら対応するError</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetWindowIcon(
	CoreBuilderHandle builderHandle,
	const char* logicalPathUtf8);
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
/// CoreのEventsを処理し、非Active・最小化中はMessageを処理しながらFrameを休止する。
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
/// Windowedの描画領域の大きさを変更し、SwapChainを同期する。
/// </summary>
/// <param name="coreHandle">操作するCore</param>
/// <param name="width">Client領域の横幅</param>
/// <param name="height">Client領域の縦幅</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_SetWindowSize(
	CoreHandle coreHandle,
	uint32_t width,
	uint32_t height);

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
/// Cursor Lock状態を設定する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="locked">Window内へ固定して非表示にする場合は1</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_SetCursorLocked(
	CoreHandle coreHandle,
	int32_t locked);
/// <summary>
/// Cursor Lock要求中か取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outLocked">Cursor Lock要求中なら1を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_IsCursorLocked(
	CoreHandle coreHandle,
	int32_t* outLocked);
/// <summary>
/// Debug UIが表示中か取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outVisible">Debug UIが表示中なら1を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_IsDebugUiVisible(
	CoreHandle coreHandle,
	int32_t* outVisible);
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
/// Skyboxと距離Fogを設定する。Texture Pathは呼出し中に複写する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="environment">検証する環境設定</param>
/// <returns>成功時はCoreResult_Success。</returns>
CORE_API CoreResult CORE_CALL Core_SetEnvironment(CoreHandle coreHandle, const CoreEnvironmentData* environment);
/// <summary>
/// デカール一覧を複写して置き換える。0件なら表示をすべて解除する。
/// </summary>
/// <param name="coreHandle">描画先Core</param>
/// <param name="decals">呼出し中だけ有効な配列</param>
/// <param name="count">最大128件の要素数</param>
/// <returns>成功時はCoreResult_Success。</returns>
CORE_API CoreResult CORE_CALL Core_SetDecals(CoreHandle coreHandle, const CoreDecalData* decals, uint32_t count);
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
/// 指定フォルダ以下のPath一覧をUTF-8のNUL区切りで返す。空Buffer指定で必要Byte数を問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="directoryUtf8">UTF-8の基準フォルダ。空ならPack全体</param>
/// <param name="destination">Path一覧の書込先。Size問い合わせ時はnull</param>
/// <param name="capacity">書込先のByte数。Size問い合わせ時は0</param>
/// <param name="outSize">末尾のNULを含む必要Byte数</param>
/// <returns>成功時はSuccess、引数・Buffer不足時はInvalidArgument</returns>
CORE_API CoreResult CORE_CALL Core_AssetList(
	CoreHandle coreHandle,
	const char* directoryUtf8,
	uint8_t* destination,
	uint64_t capacity,
	uint64_t* outSize);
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
/// <param name="virtualKey">Win32の仮想キーコード</param>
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
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <param name="outIsPressed">IsPressedの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_InputIsKeyPressed(
	CoreHandle coreHandle,
	int32_t virtualKey,
	int32_t* outIsPressed);
/// <summary>
/// C ABIからこのFrameのKeyboard押下終了をInputManagerへ問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <param name="outIsReleased">IsReleasedの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_InputIsKeyReleased(
	CoreHandle coreHandle,
	int32_t virtualKey,
	int32_t* outIsReleased);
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
/// 指定Gamepad Slotの現在状態とこのFrameのButton変化を取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="gamepadIndex">0始まりのGamepad Slot</param>
/// <param name="outState">Gamepad状態を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_InputGetGamepadState(
	CoreHandle coreHandle,
	int32_t gamepadIndex,
	CoreGamepadState* outState);
/// <summary>
/// 接続中の全Gamepadを指定の強さで振動させる。強さ0で止まる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="lowFrequency">低周波モーターの強さ。0から1までの有限値</param>
/// <param name="highFrequency">高周波モーターの強さ。0から1までの有限値</param>
/// <param name="durationMilliseconds">振動の持続時間（ミリ秒）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_InputSetGamepadRumble(
	CoreHandle coreHandle,
	float lowFrequency,
	float highFrequency,
	uint32_t durationMilliseconds);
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
/// 現在Clipの指定秒へ移り、補間と揺れ物を再同期する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="seconds">0以上の有限秒。Clip終端を超える値は終端へ収める</param>
/// <returns>成功またはHandle・入力の検証結果</returns>
CORE_API CoreResult CORE_CALL Model_SetAnimationTime(ModelHandle modelHandle, float seconds);
/// <summary>
/// 再生中Clipの現在秒と全長を取得する。
/// </summary>
/// <param name="modelHandle">対象ModelのOpaque Handle</param>
/// <param name="outClock">時刻と尺を書き込む出力先</param>
/// <returns>Handleと出力先の検証結果</returns>
CORE_API CoreResult CORE_CALL Model_GetAnimationClock(ModelHandle modelHandle, CoreAnimationClock* outClock);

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
/// 現在のAnimation時刻でのSkeleton NodeのModel空間位置を取得する。
/// Model空間はModel読み込み時の正規化後の座標で、World変換（Transform）は含まない。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="nodeNameUtf8">UTF-8で渡すSkeleton Node名</param>
/// <param name="outPosition">X / Y / Zの3要素を書き込む出力先</param>
/// <param name="outFound">Model Instanceが生成済みでNodeが見つかった場合は1、それ以外は0を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_TryGetNodePosition(
	ModelHandle modelHandle,
	const char* nodeNameUtf8,
	float* outPosition,
	int32_t* outFound);
/// <summary>
/// Skeleton NodeのLocal回転へ、Animationの上から重ねる回転Offset（Quaternion）を設定する。
/// Gameplay側でAnimationの姿勢を手続き的に変えるために使い、設定は外すまで残る。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="nodeNameUtf8">UTF-8で渡すSkeleton Node名</param>
/// <param name="x">QuaternionのX成分</param>
/// <param name="y">QuaternionのY成分</param>
/// <param name="z">QuaternionのZ成分</param>
/// <param name="w">QuaternionのW成分</param>
/// <param name="outFound">Model Instanceが生成済みでNodeが見つかった場合は1、それ以外は0を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_SetNodeRotationOffset(
	ModelHandle modelHandle,
	const char* nodeNameUtf8,
	float x,
	float y,
	float z,
	float w,
	int32_t* outFound);
/// <summary>
/// Animationの上から重ねた回転Offsetをすべて外す。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_ClearNodeRotationOffsets(
	ModelHandle modelHandle);
/// <summary>
/// 次のClip切り替えから使うCrossfadeの秒数を設定する。0ならカットで切り替える。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="seconds">補間にかける秒数</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Model_SetAnimationCrossfade(
	ModelHandle modelHandle,
	float seconds);
/// <summary>
/// 同一Modelの表示Poseを別Instanceへ複写して固定する。
/// </summary>
/// <param name="destinationHandle">Sway・Physics・Instancingなしの固定先</param>
/// <param name="sourceHandle">同じCore・Import Modelの取得元</param>
/// <returns>成功または引数・Handle・Thread違反の結果</returns>
CORE_API CoreResult CORE_CALL Model_CopyPoseFrom(ModelHandle destinationHandle, ModelHandle sourceHandle);
/// <summary>
/// 共有Materialを変更せずModel Instanceの色・Alpha・合成を上書きする。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="r">有限で0以上の赤倍率</param>
/// <param name="g">有限で0以上の緑倍率</param>
/// <param name="b">有限で0以上の青倍率</param>
/// <param name="a">0〜1のAlpha倍率</param>
/// <param name="blendMode">Opaque・Transparent・Additive</param>
/// <returns>成功または引数・Handle・Thread違反の結果</returns>
CORE_API CoreResult CORE_CALL Model_SetTintOverride(ModelHandle modelHandle, float r, float g, float b, float a, CoreBlendMode blendMode);
/// <summary>
/// Modelの描画層を変更する。画面効果後は深度を読むだけで影を描かない。
/// </summary>
/// <param name="modelHandle">非Instancedの対象Model</param>
/// <param name="renderLayer">SceneまたはAfterPostProcess</param>
/// <returns>引数・Handle・Main Thread検証の結果</returns>
CORE_API CoreResult CORE_CALL Model_SetRenderLayer(ModelHandle modelHandle, CoreRenderLayer renderLayer);
/// <summary>
/// Modelの不透明面にデカールを重ねるかを設定する。
/// </summary>
/// <param name="modelHandle">通常・骨変形・Instanced共通の対象Model</param>
/// <param name="receivesDecals">受ける場合1、除外する場合0</param>
/// <returns>引数・Handle・Main Thread検証の結果</returns>
CORE_API CoreResult CORE_CALL Model_SetReceivesDecals(ModelHandle modelHandle, int32_t receivesDecals);
/// <summary>
/// 非Instanced Modelの全Slotを共有Materialで上書きする。nullで解除する。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="materialHandle">同じCoreのMaterialまたはnull</param>
/// <returns>引数・Handle・Main Thread検証の結果</returns>
CORE_API CoreResult CORE_CALL Model_SetMaterialForAllSlots(ModelHandle modelHandle, MaterialHandle materialHandle);
/// <summary>
/// 指定した元Slotをこの非Instanced Modelだけ非表示にする。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="slotsJsonUtf8">非表示にするSlot名のUTF-8 JSON配列。空配列で解除</param>
/// <returns>成功または検証Error</returns>
CORE_API CoreResult CORE_CALL Model_SetHiddenSourceSlots(ModelHandle modelHandle, const char* slotsJsonUtf8);
/// <summary>
/// 独立して合成するMorphの名前とWeight。
/// </summary>
typedef struct CoreMorphWeightData {

	// UTF-8のTarget名を保持する。
	const char* targetNameUtf8;
	// 0〜1の有限Weightを保持する。
	float weight;

} CoreMorphWeightData;

/// <summary>
/// 最大8個のMorphの独立Weightを一括で置き換える。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="weights">名前とWeightの配列。0件ではnull可</param>
/// <param name="count">配列の要素数（0〜8）</param>
/// <returns>Handle・Thread・名前・数値・Slot数の検証結果</returns>
CORE_API CoreResult CORE_CALL Model_SetMorphWeights(ModelHandle modelHandle, const CoreMorphWeightData* weights, uint32_t count);
/// <summary>
/// 読み込み済みのMorph名を改行区切りUTF-8で取得する。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="buffer">呼出元のBuffer。容量0ではnull可</param>
/// <param name="capacity">BufferのByte数</param>
/// <param name="requiredBytes">終端nullを含む必要Byte数</param>
/// <returns>検証結果。容量0の問い合わせは成功</returns>
CORE_API CoreResult CORE_CALL Model_GetMorphNames(ModelHandle modelHandle, char* buffer, uint32_t capacity, uint32_t* requiredBytes);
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
/// Materialの影を描く時に使うCustom Pixel Shaderを設定する。影用Vertex ShaderはSV_POSITION・TEXCOORD・TEXCOORD1（World位置）を渡し、
/// Material定数はb1、Base Textureはt0で読める。clipした画素は影を落とさない。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="shaderAssetPathUtf8">UTF-8で渡す影用shaderAssetのLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Material_SetCustomShadowShader(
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
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Material_SetBlendMode(
	MaterialHandle materialHandle,
	CoreBlendMode blendMode);

/// <summary>
/// 元Slotの質感をどこまで引き継ぐかを設定する。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="inheritance">引き継ぐ範囲</param>
/// <returns>成功または検証Error</returns>
CORE_API CoreResult CORE_CALL Material_SetSurfaceInheritance(MaterialHandle materialHandle, CoreSurfaceInheritance inheritance);

/// <summary>
/// 元Slotの合成と名前で演出の対象を選別する。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="opaqueOnly">Opaqueだけを対象にする場合は1、全合成なら0</param>
/// <param name="excludedSlotsJsonUtf8">除外名のUTF-8 JSON配列。空配列で解除</param>
/// <returns>成功または検証Error</returns>
CORE_API CoreResult CORE_CALL Material_SetSurfaceSelection(MaterialHandle materialHandle, int32_t opaqueOnly, const char* excludedSlotsJsonUtf8);
/// <summary>
/// ModelまたはFullscreenのPSOを再生前にCacheへ用意する。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="useSkinning">Skinningありなら1、なしなら0</param>
/// <param name="usage">Model・Fullscreen・Decalの準備用途</param>
/// <returns>成功または検証Error</returns>
CORE_API CoreResult CORE_CALL Material_Prepare(MaterialHandle materialHandle, int32_t useSkinning, CoreMaterialUsage usage);
/// <summary>
/// Materialを解放する。
/// </summary>
/// <param name="materialHandle">対象Material</param>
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
/// Actorを作り直さず全寸法を更新する。
/// </summary>
/// <param name="bodyHandle">更新するBody</param>
/// <param name="x">X全寸法</param>
/// <param name="y">Y全寸法</param>
/// <param name="z">Z全寸法</param>
/// <returns>処理結果</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_SetSize(CorePhysicsBodyHandle bodyHandle, float x, float y, float z);
/// <summary>
/// Triggerを以前の中心から現在位置まで掃引する。向きは現在の向きで固定する。
/// </summary>
/// <param name="triggerHandle">移動するTrigger</param>
/// <param name="otherHandle">検査するBody</param>
/// <param name="x">以前の中心X</param>
/// <param name="y">以前の中心Y</param>
/// <param name="z">以前の中心Z</param>
/// <param name="outFraction">最初の接触割合</param>
/// <param name="outHit">接触時は1</param>
/// <returns>処理結果</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_Sweep(CorePhysicsBodyHandle triggerHandle, CorePhysicsBodyHandle otherHandle,
	float x, float y, float z, float* outFraction, int32_t* outHit);
/// <summary>
/// カプセルと重なる形状を調べ、各接触面から離れる方向と距離を返す。
/// </summary>
/// <param name="coreHandle">問い合わせるCore</param>
/// <param name="query">カプセルと衝突条件</param>
/// <param name="hits">呼出側が所有する結果配列。容量0ではnullを指定できる</param>
/// <param name="capacity">結果配列の要素数</param>
/// <param name="outCount">必要な要素数。容量を超えた場合は配列を拡張して再問い合わせする</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResult</returns>
CORE_API CoreResult CORE_CALL Core_PhysicsCapsulePenetrations(
    CoreHandle coreHandle, const CorePhysicsCapsuleQuery* query,
    CorePhysicsPenetration* hits, uint32_t capacity, uint32_t* outCount);

/// <summary>
/// PhysX SceneへRaycastし、最も近いBlocking Hitを取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="raycastData">RayとCollision Filter設定</param>
/// <param name="outHit">Hit結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_PhysicsRaycast(
	CoreHandle coreHandle,
	const CorePhysicsRaycastData* raycastData,
	CorePhysicsRaycastHit* outHit);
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
/// Particle Effectの広がりと粒の大きさへ掛ける倍率を設定する。Effect位置を中心に拡大・縮小する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="scale">倍率（0より大きい値）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL ParticleEffect_SetScale(
	CoreParticleEffectHandle effectHandle,
	float scale);
/// <summary>
/// Instance位置を中心にParticle本体とTrailを回転する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="xDegrees">X軸のEuler角、度</param>
/// <param name="yDegrees">Y軸のEuler角、度</param>
/// <param name="zDegrees">Z軸のEuler角、度</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL ParticleEffect_SetRotation(
	CoreParticleEffectHandle effectHandle,
	float xDegrees,
	float yDegrees,
	float zDegrees);
/// <summary>
/// Particle Effect Instance単位の時間倍率を設定する。0で停止し、1が通常速度。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="timeScale">時間倍率（有限で0以上）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL ParticleEffect_SetTimeScale(
	CoreParticleEffectHandle effectHandle,
	float timeScale);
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
/// Effekseer Effect Assetを読み込む。Pack内のFileだけを読み、同じPathとmagnificationはCacheを共有する。Main Threadで呼ぶ。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="effectAssetPathUtf8">UTF-8で渡すEffect FileのLogical Asset Path（.efkefcまたは.efk）</param>
/// <param name="magnification">読込時にEffect全体へ掛ける拡大率（0より大きい値）</param>
/// <param name="outEffectHandle">生成したEffect Asset Handleを書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL EffekseerEffect_Load(
	CoreHandle coreHandle,
	const char* effectAssetPathUtf8,
	float magnification,
	CoreEffekseerEffectHandle* outEffectHandle);
/// <summary>
/// 読み込み済みEffekseer Effectを再生し、操作用のInstance Handleを返す。Main Threadで呼ぶ。
/// </summary>
/// <param name="effectHandle">再生するEffect Asset Handle</param>
/// <param name="playData">再生位置・回転・拡大率・速度</param>
/// <param name="outInstanceHandle">再生Instance Handleを書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL EffekseerEffect_Play(
	CoreEffekseerEffectHandle effectHandle,
	const CoreEffekseerPlayData* playData,
	CoreEffekseerInstanceHandle* outInstanceHandle);
/// <summary>
/// Effekseer Effect Assetの参照を手放す。再生中のInstanceは終了まで再生を続ける。
/// </summary>
/// <param name="effectHandle">対象Effect Asset Handle</param>
CORE_API void CORE_CALL EffekseerEffect_Destroy(CoreEffekseerEffectHandle effectHandle);
/// <summary>
/// Effekseer Instanceの位置を設定する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL EffekseerInstance_SetPosition(
	CoreEffekseerInstanceHandle instanceHandle,
	float x,
	float y,
	float z);
/// <summary>
/// Effekseer InstanceのEuler角を設定する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <param name="xDegrees">X軸のEuler角、度</param>
/// <param name="yDegrees">Y軸のEuler角、度</param>
/// <param name="zDegrees">Z軸のEuler角、度</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL EffekseerInstance_SetRotation(
	CoreEffekseerInstanceHandle instanceHandle,
	float xDegrees,
	float yDegrees,
	float zDegrees);
/// <summary>
/// Effekseer Instanceの拡大率を設定する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <param name="x">X方向の拡大率（0より大きい値）</param>
/// <param name="y">Y方向の拡大率（0より大きい値）</param>
/// <param name="z">Z方向の拡大率（0より大きい値）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL EffekseerInstance_SetScale(
	CoreEffekseerInstanceHandle instanceHandle,
	float x,
	float y,
	float z);
/// <summary>
/// Effekseer Instance単位の再生速度を設定する。0で停止し、1が通常速度。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <param name="speed">再生速度（有限で0以上）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL EffekseerInstance_SetSpeed(
	CoreEffekseerInstanceHandle instanceHandle,
	float speed);
/// <summary>
/// Effekseer Instanceが再生中かどうかを確認する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <param name="outIsPlaying">再生中なら1を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL EffekseerInstance_IsPlaying(
	CoreEffekseerInstanceHandle instanceHandle,
	int32_t* outIsPlaying);
/// <summary>
/// Effekseer Instanceを即座に停止する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL EffekseerInstance_Stop(CoreEffekseerInstanceHandle instanceHandle);
/// <summary>
/// Effekseer Instanceの操作用Handleを破棄する。再生は止めないため、終了まで流す演出ではStopを呼ばずに破棄する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
CORE_API void CORE_CALL EffekseerInstance_Destroy(CoreEffekseerInstanceHandle instanceHandle);
/// <summary>
/// Effekseerで再生中のInstanceをすべて停止する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Effekseer_StopAll(CoreHandle coreHandle);
/// <summary>
/// Effekseerで再生中のすべてのInstanceを一時停止または再開する（ヒットストップ用）。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="paused">一時停止する場合は1、再開する場合は0</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Effekseer_SetAllPaused(CoreHandle coreHandle, int32_t paused);
/// <summary>
/// Coreの対象を破棄する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
CORE_API void CORE_CALL Core_Destroy(CoreHandle coreHandle);
/// <summary>
/// Client領域の左上を基準にしたマウス位置を取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outX">X座標の書込先</param>
/// <param name="outY">Y座標の書込先</param>
/// <returns>成功時はSuccess、null出力時はInvalidArgument</returns>
CORE_API CoreResult CORE_CALL Core_InputGetMousePosition(CoreHandle coreHandle, float* outX, float* outY);

/// <summary>
/// 接続中の出力名一覧をNUL区切りUTF-8で取得する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="destination">書込先。必要Sizeの問い合わせではnull</param>
/// <param name="capacity">書込先のByte数。問い合わせでは0</param>
/// <param name="outSize">終端NULを含む必要Byte数。空の一覧なら0</param>
/// <returns>成功時はSuccess、引数やBuffer不足はInvalidArgument</returns>
CORE_API CoreResult CORE_CALL Core_AudioGetOutputDevices(CoreHandle coreHandle, uint8_t* destination, uint64_t capacity, uint64_t* outSize);
/// <summary>
/// 使用中の出力名をNUL終端UTF-8で取得する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="destination">書込先。必要Sizeの問い合わせではnull</param>
/// <param name="capacity">書込先のByte数。問い合わせでは0</param>
/// <param name="outSize">終端NULを含む必要Byte数。空の一覧なら0</param>
/// <returns>成功時はSuccess、引数やBuffer不足はInvalidArgument</returns>
CORE_API CoreResult CORE_CALL Core_AudioGetCurrentOutputDevice(CoreHandle coreHandle, uint8_t* destination, uint64_t capacity, uint64_t* outSize);
/// <summary>
/// 既存のSourceを保って出力先を切り替える。失敗時は旧出力を保つ。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="deviceNameUtf8">列挙されたUTF-8名。空ならシステム既定</param>
/// <returns>成功時はSuccess、未接続名はInvalidArgument、切替失敗は対応するエラー</returns>
CORE_API CoreResult CORE_CALL Core_AudioSetOutputDevice(CoreHandle coreHandle, const char* deviceNameUtf8);

#ifdef __cplusplus
}
#endif
