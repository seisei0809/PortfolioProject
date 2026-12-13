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
// ゲーム側が作る描画先（RenderTexture）のOpaque Handle。
typedef void* CoreRenderTextureHandle;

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

	// World座標の位置（m）。
	float position[3];
	// X・Y・Z軸の回転（ラジアン）。
	float rotation[3];
	// 各軸の拡大率。
	float scale[3];

} CoreTransformData;

/// <summary>
/// MaterialのPSOを準備する描画用途を定義する。
/// </summary>
typedef enum CoreMaterialUsage {

	CoreMaterialUsage_Model = 0,
	CoreMaterialUsage_Fullscreen = 1,
	CoreMaterialUsage_Decal = 2,
	CoreMaterialUsage_ModelScreen = 3

} CoreMaterialUsage;

/// <summary>
/// ゲーム側の描画先（RenderTexture）の色の形式。
/// </summary>
typedef enum CoreRenderTextureFormat {

	// 8bitの色（画面と同じ形式）
	CoreRenderTextureFormat_RGBA8 = 0,
	// 16bit浮動小数の色（場面と同じHDRの形式）
	CoreRenderTextureFormat_RGBA16F = 1,
	// 32bit浮動小数の色
	CoreRenderTextureFormat_RGBA32F = 2,
	// 16bit浮動小数の2成分
	CoreRenderTextureFormat_RG16F = 3,
	// 16bit浮動小数の1成分
	CoreRenderTextureFormat_R16F = 4,
	// 32bit浮動小数の1成分
	CoreRenderTextureFormat_R32F = 5,
	// 8bitの1成分
	CoreRenderTextureFormat_R8 = 6

} CoreRenderTextureFormat;

/// <summary>
/// ゲーム側の描画先が持つ深度の形式。
/// </summary>
typedef enum CoreDepthFormat {

	// 深度を持たない
	CoreDepthFormat_None = 0,
	// 32bit浮動小数の深度と8bitのステンシル（場面と同じ形式）
	CoreDepthFormat_Depth32Stencil8 = 1

} CoreDepthFormat;

/// <summary>
/// ゲーム側の描画先を作る設定。
/// </summary>
typedef struct CoreRenderTextureDesc {

	// 横幅のPixel。0なら画面の横幅にscreenScaleを掛けた大きさにし、画面の大きさが変わると作り直す
	uint32_t width;
	// 縦幅のPixel。widthと一緒に0にする
	uint32_t height;
	// width・heightが0の時に画面の大きさへ掛ける倍率（0より大きく4以下）
	float screenScale;
	// 色の形式
	CoreRenderTextureFormat colorFormat;
	// 深度の形式
	CoreDepthFormat depthFormat;

} CoreRenderTextureDesc;

/// <summary>
/// ステンシルの比較の方法。
/// </summary>
typedef enum CoreCompareFunction {

	CoreCompareFunction_Never = 1,
	CoreCompareFunction_Less = 2,
	CoreCompareFunction_Equal = 3,
	CoreCompareFunction_LessEqual = 4,
	CoreCompareFunction_Greater = 5,
	CoreCompareFunction_NotEqual = 6,
	CoreCompareFunction_GreaterEqual = 7,
	CoreCompareFunction_Always = 8

} CoreCompareFunction;

/// <summary>
/// ステンシルの値の書き換え方。
/// </summary>
typedef enum CoreStencilOperation {

	CoreStencilOperation_Keep = 1,
	CoreStencilOperation_Zero = 2,
	CoreStencilOperation_Replace = 3,
	CoreStencilOperation_IncrementClamp = 4,
	CoreStencilOperation_DecrementClamp = 5,
	CoreStencilOperation_Invert = 6,
	CoreStencilOperation_IncrementWrap = 7,
	CoreStencilOperation_DecrementWrap = 8

} CoreStencilOperation;

/// <summary>
/// Materialのステンシルの設定。表裏で同じ設定を使う。
/// </summary>
typedef struct CoreStencilData {

	// ステンシルを使うなら1
	int32_t enabled;
	// 比べる・書く値（0〜255）
	uint32_t reference;
	// 比べる時に掛けるビット（0〜255）
	uint32_t readMask;
	// 書く時に掛けるビット（0〜255）
	uint32_t writeMask;
	// 比較の方法
	CoreCompareFunction compare;
	// 比較と深度テストに通った時
	CoreStencilOperation pass;
	// 比較に落ちた時
	CoreStencilOperation fail;
	// 比較に通り、深度テストに落ちた時
	CoreStencilOperation depthFail;

} CoreStencilData;

/// <summary>
/// 頂点の種類。Materialの頂点シェーダーは種類ごとに指定する。
/// </summary>
typedef enum CoreVertexKind {

	// 骨もInstancingも使わない
	CoreVertexKind_Static = 0,
	// 骨で変形する
	CoreVertexKind_Skinned = 1,
	// Instancingでまとめて描く
	CoreVertexKind_Instanced = 2,
	// 骨で変形し、Instancingでまとめて描く
	CoreVertexKind_SkinnedInstanced = 3

} CoreVertexKind;

/// <summary>
/// Modelを普通に描くか、照明の計算に使った値を色にして描くか。Debug / EditorのCoreだけで値が色になる。
/// </summary>
typedef enum CoreSceneView {

	CoreSceneView_Lit = 0,
	CoreSceneView_BaseColor = 1,
	CoreSceneView_Normal = 2,
	CoreSceneView_Depth = 3,
	CoreSceneView_Shadow = 4,
	CoreSceneView_ShadowCascade = 5

} CoreSceneView;

/// <summary>
/// 描画パイプラインを組み立てるパスの種類。ゲーム側がこの部品を並べた順に、Coreが1Frameを描く。
/// 場面のパスはBeginScene〜EndScene、画面のパスはBeginScreen〜EndScreenの間に置く。
/// </summary>
typedef enum CoreRenderPassType {

	// 平行光の影（カスケード）を、argumentのレイヤー（ビットの組）の物で描く。BeginSceneより前に置く。
	CoreRenderPass_Shadows = 0,
	// HDRの場面の描画先と深度を消して描画先にする。
	CoreRenderPass_BeginScene = 1,
	// 空（Skybox）を描く。
	CoreRenderPass_Sky = 2,
	// argumentのレイヤーに属し、まだ描いていない不透明のModelを描く。レイヤーで分けたパスは深度を写す段になる。
	// flagsのbit0が1なら段にせず、どの段にも入らない残りのうちargumentのレイヤーの物を描く。
	CoreRenderPass_OpaqueModels = 3,
	// ここまでの不透明面の深度を、argument番目のレイヤーの深度へ写す。MaterialはSlot0をt7、Slot1をt8で読む。
	CoreRenderPass_CaptureLayerDepth = 4,
	// argumentのレイヤーのデカールを、区間の既定の描画先（場面の色、画面ならBack Buffer）へ投影する。
	CoreRenderPass_Decals = 5,
	// 不透明面へ距離の霧を重ねる。
	CoreRenderPass_Fog = 6,
	// argumentのレイヤーの半透明・加算のModelを奥から順に描く。
	CoreRenderPass_TransparentModels = 7,
	// Effekseerのエフェクトを描く。
	CoreRenderPass_Effekseer = 8,
	// Coreの粒子を描く。
	CoreRenderPass_Particles = 9,
	// 場面の描画を終え、場面の色を読める状態にする。
	CoreRenderPass_EndScene = 10,
	// 場面の明るい所を抜き出してぼかす。合成はComposeSceneで行う。
	CoreRenderPass_Bloom = 11,
	// Back Bufferを消して描画先にする。
	CoreRenderPass_BeginScreen = 12,
	// 場面の色にBloomを重ねて、targets[0]（nullならBack Buffer）へ描く。
	CoreRenderPass_ComposeScene = 13,
	// 物理の当たり判定の線を描く。
	CoreRenderPass_PhysicsDebug = 14,
	// SpriteとTextを描く。
	CoreRenderPass_Sprites = 15,
	// Debug UI（ImGui）を描く。
	CoreRenderPass_DebugUi = 16,
	// 画面の描画を終え、表示できる状態にする。
	CoreRenderPass_EndScreen = 17,
	// 汎用の命令の描画先をtargets（最大4枚の色）とdepthTarget（nullならtargets[0]の深度）へ切り替える。
	// targetsが全てnullなら区間の既定（場面の色と深度、画面ならBack Bufferと場面の深度）。
	// flagsのbit0で色を、bit1で深度を、bit2でステンシルを消し、bit8〜15がステンシルを消す値。次に標準のパスが来ると既定へ戻る。
	CoreRenderPass_SetRenderTarget = 18,
	// materialの全画面Shaderを描画先へ掛ける。t0でsource（nullなら場面の色）、t1で場面の深度、space1で任意名のTextureを読める。
	// targets[0]がnullなら今の描画先。場面の色へ掛ける時は、場面の色を読み替える形になる。
	CoreRenderPass_Blit = 19,
	// argumentのレイヤーのModelを今の描画先へ描く。flagsのbit0で不透明、bit1で半透明・加算、bit2でInstancingの配置も描く。
	// cameraが0なら場面のCamera、1以上ならCore_SetRenderCamerasの番号のCamera。materialを渡すとそのShaderと値で描く（Textureは元のまま）。
	CoreRenderPass_DrawRenderers = 20

} CoreRenderPassType;

/// <summary>
/// 描画パイプラインの1つのパス。
/// </summary>
typedef struct CoreRenderPassData {

	// パスの種類
	CoreRenderPassType type;
	// 種類ごとの引数（レイヤーのビット・深度のSlot）。使わない種類は0
	uint32_t argument;
	// 種類ごとの指定のビット。使わない種類は0
	uint32_t flags;
	// DrawRenderersで使うCameraの番号。0なら場面のCamera
	uint32_t camera;
	// BlitとDrawRenderersで使うMaterial。使わない種類はnull
	MaterialHandle material;
	// Blitが読む描画先。nullなら場面の色
	CoreRenderTextureHandle source;
	// SetRenderTarget・Blit・ComposeSceneの描画先。nullなら既定
	CoreRenderTextureHandle targets[4];
	// SetRenderTargetの深度の描画先。nullならtargets[0]の深度
	CoreRenderTextureHandle depthTarget;

} CoreRenderPassData;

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
	// 属するレイヤー（ビットの組）を保持する。Decalsのパスが、このレイヤーのデカールを投影する。
	uint32_t layers;
	// 最後の段のレイヤーの深度（人物などを除いた面）へ投影するなら1、場面の深度へ投影するなら0。
	int32_t useLayerDepth;

} CoreDecalData;

typedef struct CoreCameraData {

	// CameraのWorldの位置。
	float position[3];
	// Cameraの前方向。
	float forward[3];
	// Cameraの上方向。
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
	// Modelを置く位置・向き・大きさ。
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

	// 画面の左上を原点にした位置（pixel）。
	float position[2];
	// 描く大きさ（pixel）。
	float size[2];
	// 画像に掛ける色（RGBA）。
	float color[4];
	// 描く順番。大きいほど手前に描く。
	float layer;
	// 0以外なら描く。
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

	// 画面の左上を原点にした位置（pixel）。
	float position[2];
	// 文字の色（RGBA）。
	float color[4];
	// Font Sizeを保持する。
	float fontSize;
	// 描く順番。大きいほど手前に描く。
	float layer;
	// positionを文字列の左・中央・右のどこに合わせるか。
	CoreTextHorizontalAlignment alignment;
	// 0以外なら描く。
	int32_t visible;

} CoreTextData;

typedef struct CoreAudioSourceData {

	// 音源のWorldの位置（m）。
	float position[3];
	// 音量の倍率。
	float gain;
	// 再生の速さと音の高さの倍率。
	float pitch;
	// Reference Distanceを保持する。
	float referenceDistance;
	// Maximum Distanceを保持する。
	float maximumDistance;
	// Rolloff Factorを保持する。
	float rolloffFactor;
	// 0以外なら位置から聞こえ方を変える3Dの音にする。
	int32_t spatial;
	// 0以外なら終わったら最初から繰り返す。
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

	// 光源の種類。
	CoreLightType type;
	// Point LightとSpot LightのWorldの位置（m）。
	float position[3];
	// 平行光とSpot Lightが照らす向き。
	float direction[3];
	// 光の色（RGBA）。
	float color[4];
	// Ambient Colorを保持する。
	float ambientColor[4];
	// Point LightとSpot Lightの光が届く距離（m）。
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
	// 質量の計算に使う密度。Dynamicの時だけ使う。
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
	// 跳ね返りの強さ（0〜1）。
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

	// 再生するWorldの位置。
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
/// Modelのパス（番号0が本体、1以降は同じ姿勢のまま重ねて描くパス）の設定。
/// </summary>
typedef struct CoreModelPassData {

	// 描くなら1。番号0（本体）はModelの有効・無効に従い、この値は使わない。
	int32_t enabled;
	// このパスが属するレイヤー（ビットの組）。0ならModelのレイヤー。
	uint32_t layers;
	// 深度を書くなら1。0なら不透明のMaterialでも半透明の経路（深度を書かず奥から順）で描く。
	int32_t writesDepth;
	// 不透明の段の後に描く順番。0が通常。0以外は全ての不透明面の後に小さい順に描き、半透明でも霧より前に描く。
	int32_t drawOrder;
	// 全Slotへ使うMaterial。nullならSlotごとの既定のMaterial。
	MaterialHandle material;
	// 色とAlphaを上書きするなら1。
	int32_t tintEnabled;
	// RGB倍率とAlpha倍率。
	float tint[4];
	// 色を上書きする時の合成方法。
	CoreBlendMode tintBlendMode;
	// World位置のずれ。
	float offset[3];
	// 基準点を中心にした拡大率。
	float scale;
	// 拡大の基準点（World位置）。
	float anchor[3];
	// 画面処理で体の周りに広げる幅（画面のPixel、0〜8）。0なら通常の描画、0より大きければ体だけの深度（t1）を作り、その周りの画面へMaterialのShaderを掛ける。
	float screenMarginPixels;

} CoreModelPassData;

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
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_InputGetGamepadInfo(CoreHandle coreHandle, int32_t gamepadIndex, CoreGamepadInfo* outInfo);
/// <summary>
/// 使用する機器を識別子で指定し、未接続の間も選択を保持する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="identityUtf8">UTF-8識別子。空文字ならKeyboard/Mouse</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_InputSelectGamepad(CoreHandle coreHandle, const char* identityUtf8);
/// <summary>
/// 選択中の同一機器が接続されているSlotを取得する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="outIndex">接続時は物理Slot、それ以外は-1</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_InputGetSelectedGamepadIndex(CoreHandle coreHandle, int32_t* outIndex);
/// <summary>
/// 実行中の垂直同期を切り替える。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="enabled">0か1</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_SetVSync(CoreHandle coreHandle, int32_t enabled);
/// <summary>
/// 描画パイプラインのパスの並びを設定する。次のCore_EndFrameから、この順にパスを実行して1Frameを描く。
/// 並びは設定時に検証し、場面・画面の区切りの外にあるパスや、2つ以上ある区切りは拒否する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="passes">パスの並び</param>
/// <param name="count">パスの数</param>
/// <returns>引数・Handle・Main Thread・並びの検証の結果</returns>
CORE_API CoreResult CORE_CALL Core_SetRenderPasses(CoreHandle coreHandle, const CoreRenderPassData* passes, uint32_t count);
/// <summary>
/// 実行中の垂直同期の設定を取得する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="outEnabled">有効なら1</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_GetVSync(CoreHandle coreHandle, int32_t* outEnabled);
/// <summary>
/// 場面の表示（通常・素材の色・法線・深度・影・影の段）を切り替える。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="view">表示</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_SetSceneView(CoreHandle coreHandle, CoreSceneView view);
/// <summary>
/// 今の場面の表示を取得する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="outView">表示</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_GetSceneView(CoreHandle coreHandle, CoreSceneView* outView);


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
/// Windowの題名を設定する。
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
/// Windowの描画領域の大きさを設定する。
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
/// 通常のWindowかFullscreenかを設定する。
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
/// Back Bufferの枚数を設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="backBufferCount">backBufferの要素数</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetBackBufferCount(
	CoreBuilderHandle builderHandle,
	uint32_t backBufferCount);
/// <summary>
/// 影のTextureの解像度を設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="shadowMapSize">shadowMapのSize</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetShadowMapSize(
	CoreBuilderHandle builderHandle,
	uint32_t shadowMapSize);
/// <summary>
/// 描画の容量（読み込めるTextureの数と、1Frameに描けるSpriteと文字の数）を設定する。
/// ゲームの規模に合わせて、Engineを作り直さずに上限を変えられる。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="textureCapacity">読み込めるTextureの数（16〜65536）</param>
/// <param name="spriteCapacity">1Frameに描けるSpriteと文字の数（16〜1048576）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetRenderCapacity(
	CoreBuilderHandle builderHandle,
	uint32_t textureCapacity,
	uint32_t spriteCapacity);
/// <summary>
/// 効果の容量（自前の粒子とEffekseer）を設定する。
/// ゲームの規模に合わせて、Engineを作り直さずに上限を変えられる。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="particleInstanceCapacity">同時に再生できる粒子の効果の数（1〜65536）</param>
/// <param name="particlesPerInstance">1つの粒子の効果が持てる粒の数（1〜65536）</param>
/// <param name="particleDrawCapacity">1Frameに描ける粒の数（16〜65536）</param>
/// <param name="effekseerInstanceCapacity">同時に再生できるEffekseerのInstance数（16〜100000）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetEffectCapacity(
	CoreBuilderHandle builderHandle,
	uint32_t particleInstanceCapacity,
	uint32_t particlesPerInstance,
	uint32_t particleDrawCapacity,
	uint32_t effekseerInstanceCapacity);
/// <summary>
/// 重力と物理の固定の更新間隔を設定する。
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
/// Core Builderの音声の全体設定を設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="dopplerFactor">音源・聞く位置の速さで音の高さを変える強さ。0で無効、1で現実と同じ強さ</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetAudioSettings(
	CoreBuilderHandle builderHandle,
	float dopplerFactor);
/// <summary>
/// Bloomなどの描画設定の初期値を設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="renderSettings">描画へ反映する設定Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetRenderSettings(
	CoreBuilderHandle builderHandle,
	const CoreRenderSettingsData* renderSettings);
/// <summary>
/// 読み込むPackのPathを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="assetPackPathUtf8">UTF-8で渡すassetPackのLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL CoreBuilder_SetAssetPackPath(
	CoreBuilderHandle builderHandle,
	const char* assetPackPathUtf8);
/// <summary>
/// 設定した内容からCoreを作る。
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
/// <param name="createData">作るModelの設定</param>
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
/// <param name="transform">新しい位置・向き・大きさ</param>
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
/// <param name="speed">再生の速さの倍率</param>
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
/// 非Instanced Modelのパスを設定する。番号0が本体、1〜16は同じ姿勢のまま別のMaterial・描画層・順番・位置のずれで重ねて描くパス。
/// 輪郭・強調・遮られた人物のシルエットなどを、写しのModelを作らずに描ける。点け消し・順番・位置のずれは毎Frame変えてよい。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="passIndex">パスの番号（0〜16）</param>
/// <param name="pass">パスの設定</param>
/// <returns>引数・Handle・Main Thread検証の結果</returns>
CORE_API CoreResult CORE_CALL Model_SetPass(ModelHandle modelHandle, uint32_t passIndex, const CoreModelPassData* pass);
/// <summary>
/// 非Instanced Modelのパスで描かない元Slotを設定する。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="passIndex">パスの番号（0〜16）</param>
/// <param name="slotsJsonUtf8">描かないSlot名のUTF-8 JSON配列。空配列で解除</param>
/// <returns>成功または検証Error</returns>
CORE_API CoreResult CORE_CALL Model_SetPassHiddenSourceSlots(ModelHandle modelHandle, uint32_t passIndex, const char* slotsJsonUtf8);
/// <summary>
/// Modelの属するレイヤー（ビットの組）を設定する。深度を写すレイヤーに入るModelはレイヤーの深度に含まれ、デカールを受ける。
/// </summary>
/// <param name="modelHandle">通常・骨変形・Instanced共通の対象Model</param>
/// <param name="layers">属するレイヤー（ビットの組）。既定は1</param>
/// <returns>Handle・Main Thread検証の結果</returns>
CORE_API CoreResult CORE_CALL Model_SetLayers(ModelHandle modelHandle, uint32_t layers);
/// <summary>
/// Modelが平行光源の影を落とすかを設定する。屋内を覆う屋根などを影から外す時に使う。
/// </summary>
/// <param name="modelHandle">通常・骨変形・Instanced共通の対象Model</param>
/// <param name="castsShadows">落とす場合1、落とさない場合0</param>
/// <returns>引数・Handle・Main Thread検証の結果</returns>
CORE_API CoreResult CORE_CALL Model_SetCastsShadows(ModelHandle modelHandle, int32_t castsShadows);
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
/// <param name="weight">Morphの重み</param>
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
/// <param name="value">設定する値</param>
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
/// MaterialのTexture枠へ、ゲーム側の描画先（RenderTexture）を割り当てる。
/// base / shadow / specular / emission / normal以外の名前は任意名の枠（最大8、register(t0〜t7, space1)、登録順）になる。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="textureNameUtf8">UTF-8で渡すTexture枠の名前</param>
/// <param name="renderTextureHandle">読む描画先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Material_SetRenderTexture(
	MaterialHandle materialHandle,
	const char* textureNameUtf8,
	CoreRenderTextureHandle renderTextureHandle);
/// <summary>
/// ゲーム側の描画先（RenderTexture）を作る。大きさが0なら画面の大きさに倍率を掛け、画面の大きさが変わると作り直す。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="desc">大きさと形式</param>
/// <param name="outRenderTextureHandle">作った描画先のHandleの出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL RenderTexture_Create(
	CoreHandle coreHandle,
	const CoreRenderTextureDesc* desc,
	CoreRenderTextureHandle* outRenderTextureHandle);
/// <summary>
/// ゲーム側の描画先を破棄する。
/// </summary>
/// <param name="renderTextureHandle">破棄する描画先</param>
CORE_API void CORE_CALL RenderTexture_Destroy(
	CoreRenderTextureHandle renderTextureHandle);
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
/// 深度テストをするかを設定する。独自PixelShaderのMaterialだけに効き、0なら手前の物に隠れた所にも描いて深度を書かない。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="enabled">深度テストをするなら1、しないなら0</param>
/// <returns>成功または検証Error</returns>
CORE_API CoreResult CORE_CALL Material_SetDepthTest(MaterialHandle materialHandle, int32_t enabled);

/// <summary>
/// Materialが読むレイヤーの深度（段の番号のビットの組、段0がt7）を設定する。読むMaterialで描くModelがあるFrameはその段の深度を写す。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="stages">読む段の番号のビットの組。0なら読まない</param>
/// <returns>成功または検証Error</returns>
CORE_API CoreResult CORE_CALL Material_SetLayerDepthReads(MaterialHandle materialHandle, uint32_t stages);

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
/// Materialのステンシルの比較と書き込みを設定する。ModelとBlitで描く時に効く（デカールは使わない）。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="stencil">ステンシルの設定。enabledが0なら使わない</param>
/// <returns>成功または検証Error</returns>
CORE_API CoreResult CORE_CALL Material_SetStencil(MaterialHandle materialHandle, const CoreStencilData* stencil);
/// <summary>
/// Materialの頂点シェーダーを、頂点の種類ごとに差し替える。指定の無い種類の頂点をこのMaterialで描くと検証Errorになる。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="kind">頂点の種類</param>
/// <param name="shaderAssetPathUtf8">Pack内の頂点シェーダー（.cso）のPath。空文字で標準へ戻す</param>
/// <returns>成功または検証Error</returns>
CORE_API CoreResult CORE_CALL Material_SetVertexShader(MaterialHandle materialHandle, CoreVertexKind kind,
                                                       const char* shaderAssetPathUtf8);
/// <summary>
/// DrawRenderersで場面以外のCameraから描くためのCameraの一覧を、毎Frame設定する。番号1が先頭。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="cameras">Cameraの一覧</param>
/// <param name="count">Cameraの数（0〜8）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Core_SetRenderCameras(
	CoreHandle coreHandle,
	const CoreCameraData* cameras,
	uint32_t count);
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
/// Spriteを描くピクセルシェーダーを差し替える。空文字なら標準のシェーダーへ戻す。
/// シェーダーはb1へfloat4を8個、t0へ画像を受け取り、頂点の値は標準のSpritePixelShaderと同じ形で受け取る。
/// </summary>
/// <param name="spriteHandle">操作対象SpriteのOpaque Handle</param>
/// <param name="shaderAssetPathUtf8">UTF-8で渡すPixel Shader（.cso）のLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Sprite_SetShader(
	SpriteHandle spriteHandle,
	const char* shaderAssetPathUtf8);
/// <summary>
/// Spriteの差し替えたピクセルシェーダーへ渡す値を設定する。
/// </summary>
/// <param name="spriteHandle">操作対象SpriteのOpaque Handle</param>
/// <param name="values">float4を並べた値（vectorCount × 4個）</param>
/// <param name="vectorCount">float4の数。1から8まで</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL Sprite_SetShaderParameters(
	SpriteHandle spriteHandle,
	const float* values,
	uint32_t vectorCount);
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
/// 音源の素材内の再生位置を取得する。
/// </summary>
/// <param name="sourceHandle">対象の音源</param>
/// <param name="outSeconds">素材内の秒数の出力先</param>
/// <returns>成功または入力・ハンドルの検証結果</returns>
CORE_API CoreResult CORE_CALL AudioSource_GetPlaybackSeconds(CoreAudioSourceHandle sourceHandle, float *outSeconds);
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
/// <param name="transform">物体を置く位置・向き・大きさ</param>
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
/// <param name="transform">新しい位置と向き</param>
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
/// <param name="transform">次のStepで向かう位置と向き</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CORE_API CoreResult CORE_CALL PhysicsBody_SetKinematicTarget(
	CorePhysicsBodyHandle bodyHandle,
	const CoreTransformData* transform);
/// <summary>
/// Physics BodyのDynamicを初期状態へ戻す。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="transform">戻す位置と向き</param>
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
/// Triggerが相手の物体と重なっているかを調べる。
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
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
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
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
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
/// <param name="effectData">再生する位置</param>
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



/// <summary>
/// 調整パネルへ渡す一項目。kindは文字0、ボタン1、数値2、切替3、選択4を表す。
/// </summary>
typedef struct CoreToolUiItem {
    // 項目の種類。
    uint32_t kind;
    // 操作を受け付ける場合は1。
    uint32_t enabled;
    // 表示名。呼出し中だけ参照するUTF-8文字列。
    const char* labelUtf8;
    // 選択肢。NULで区切り、末尾は二重NULにする。
    const char* choicesUtf8;
    // 数値、切替、選択番号の入出力。
    double value;
    // 数値入力で増減する量。
    double step;
    // 操作された場合は1を書き込む。
    uint32_t changed;
    // 将来用。0を指定する。
    uint32_t reserved;
} CoreToolUiItem;

/// <summary>
/// Core.Update後からEndFrameまでの間に、汎用ImGuiパネルを一つ構築する。
/// </summary>
/// <param name="coreHandle">描画するCore</param>
/// <param name="titleUtf8">パネル名</param>
/// <param name="items">表示と入力を共有する項目の配列</param>
/// <param name="count">項目数。上限512</param>
/// <param name="outCapturesInput">マウスまたはキー入力をUIが使用中なら1</param>
/// <returns>成功または失敗の理由</returns>
CORE_API CoreResult CORE_CALL Core_DrawToolPanel(CoreHandle coreHandle, const char* titleUtf8,
    CoreToolUiItem* items, uint32_t count, int32_t* outCapturesInput);

// 時間軸に置く区間または一点。同じ時刻の始点・終点はキーフレームになる。
typedef struct CoreToolTimelineKey {
    // キーを表示するトラックの番号。
    uint32_t row;
    // キーまたは区間の開始時刻（秒）。
    float start;
    // 区間の終了時刻（秒）。
    float end;
    // 帯やツールチップに表示する文字列。
    const char* labelUtf8;
} CoreToolTimelineKey;

// 汎用のスクラブ・キー選択・移動・端の調整に使う入出力。
typedef struct CoreToolTimelineView {
    // 台本または行動の長さ（秒）。
    float duration;
    // 赤い再生カーソルで指す時刻（秒）。
    float time;
    // 左端に表示する時刻（秒）。
    float viewStart;
    // 画面内に表示する時間の長さ（秒）。
    float viewLength;
    // 吸着させる間隔（秒）。0で吸着なし。
    float snapSeconds;
    // 選択中のキーの番号。未選択なら-1。
    int32_t selected;
    // 今回受け付けた操作。0は操作なし。
    int32_t action;
    // 操作の対象になったキー。スクラブの場合は-1。
    int32_t key;
    // 操作が指す変更後の時刻（秒）。
    float value;
} CoreToolTimelineView;

/// <summary>
/// 同じImGui Frameに時間軸を描画し、マウスで行った操作を一つ返す。
/// </summary>
/// <param name="coreHandle">描画するCore</param>
/// <param name="idUtf8">開いている文書の識別子</param>
/// <param name="rowLabels">表示する行の名前</param>
/// <param name="rowCount">行の数</param>
/// <param name="keys">行に表示するキー</param>
/// <param name="keyCount">キーの数</param>
/// <param name="view">時間軸の表示状態と今回の操作</param>
/// <returns>描画結果</returns>
CORE_API CoreResult CORE_CALL Core_DrawToolTimeline(CoreHandle coreHandle, const char* idUtf8, const char* const* rowLabels,
    uint32_t rowCount, const CoreToolTimelineKey* keys, uint32_t keyCount, CoreToolTimelineView* view);

#ifdef __cplusplus
}
#endif
