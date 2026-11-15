#pragma once

// 描画の場面（光源・Camera・定数Buffer・再生状態・Instance・Decal）の型。

#include <Core/CoreAPI.h>
#include "MeshTypes.h"
#include "Transform.h"

// Sceneへ同時に渡せるLight数。
inline constexpr UINT SceneLightCount = 9;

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
/// Lightで受け渡すDataをまとめる構造体。
/// </summary>
struct Light {

	// 光源の種類。
	LightType type = LightType::Directional;
	// 平行光とSpot Lightが照らす向き。
	DirectX::XMFLOAT3 direction = {0.0f, -1.0f, 0.0f};
	// Point LightとSpot LightのWorldの位置（m）。
	DirectX::XMFLOAT3 position = {0.0f, 4.0f, 0.0f};
	// 光の色（RGBA）。
	DirectX::XMFLOAT4 color = {1.0f, 1.0f, 1.0f, 1.0f};
	// 平行光と一緒に足す環境光の色（RGBA）。
	DirectX::XMFLOAT4 ambientColor = {0.3f, 0.3f, 0.3f, 1.0f};
	// Point LightとSpot Lightが届く距離（m）。
	float range = 10.0f;
	// Spot Lightが最も明るい範囲の半角（度）。
	float innerConeAngleDegrees = 20.0f;
	// Spot Lightが届く範囲の半角（度）。この外は照らさない。
	float outerConeAngleDegrees = 35.0f;

};

/// <summary>
/// ParticleVertexで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleVertex {

	// Worldの位置。
	float position[3];
	// 粒の色と不透明度（RGBA）。
	float color[4];
	// TextureのUV。
	float texcoord[2];

};

/// <summary>
/// InstanceDataで受け渡すDataをまとめる構造体。
/// </summary>
struct InstanceData {

	// 個体のWorld行列。頂点Shaderへ4行に分けて渡す。
	DirectX::XMFLOAT4X4 world;

};

/// <summary>
/// AnimationPlaybackStateで受け渡すDataをまとめる構造体。
/// </summary>
struct AnimationPlaybackState {

	// 再生中のClipの番号。
	size_t activeClipIndex = 0;
	// Clipの中の再生時刻（秒）。
	double timeSeconds = 0.0;
	// 再生の速さの倍率。
	float speed = 1.0f;
	// 終わったら最初から繰り返すか。
	bool loop = true;
	// 次のClip切り替えで前のClipから補間する秒数を保持する。0ならカットで切り替える。
	float crossfadeSeconds = 0.0f;
	// 補間元Clipの番号を保持する。
	size_t blendFromClipIndex = 0;
	// 補間元Clipの再生時刻を保持する。
	double blendFromTimeSeconds = 0.0;
	// 補間元Clipの再生速度を保持する。
	float blendFromSpeed = 1.0f;
	// 補間元ClipがLoopかを保持する。
	bool blendFromLoop = true;
	// 現在の補間にかける秒数を保持する。0なら補間していない。
	float blendDuration = 0.0f;
	// 現在の補間の経過秒数を保持する。
	float blendElapsed = 0.0f;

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
inline constexpr UINT MorphTargetCategoryCount = static_cast<UINT>(MorphTargetCategory::Count);

/// <summary>
/// MorphCategoryPlaybackStateで受け渡すDataをまとめる構造体。
/// </summary>
struct MorphCategoryPlaybackState {

	// 選んでいる候補の番号。選んでいなければInvalidMorphTargetIndex。
	size_t activeVariantIndex = InvalidMorphTargetIndex;
	// 候補が動かすMorph Targetの番号。
	std::array<size_t, MaxMorphTargetsPerCategory> targetIndices = {InvalidMorphTargetIndex, InvalidMorphTargetIndex};

	// targetIndicesのうち使う数。
	UINT targetCount = 0;
	// 候補を掛ける強さ（0から1）。
	float weight = 1.0f;

};

/// <summary>
/// MorphPlaybackStateで受け渡すDataをまとめる構造体。
/// </summary>
struct MorphPlaybackState {

	// 独立したWeightで合成するTarget Indexを保持する。
	std::array<size_t, MorphTargetSlotCount> independentIndices{};
	// 各TargetのWeightを保持する。
	std::array<float, MorphTargetSlotCount> independentWeights{};
	// 独立合成の有効なTarget数を保持する。
	UINT independentCount = 0;
	// 部位の選択ではなく、各レイヤーを独立して合成するかを指定する。
	bool independent = false;

	// 口・目などの分類ごとの再生状態。
	std::array<MorphCategoryPlaybackState, MorphTargetCategoryCount> categories;
	// 次の要求を受ける分類。
	MorphTargetCategory selectedCategory = MorphTargetCategory::Mouth;

};

/// <summary>
/// SceneLightSetupで受け渡すDataをまとめる構造体。
/// </summary>
struct SceneLightSetup {

	// 光源のWorldの位置（m）。
	DirectX::XMFLOAT3 position = {0.0f, 6.0f, 0.0f};
	// 光が届く距離（m）。
	float range = 10.0f;
	// 光が照らす向き。
	DirectX::XMFLOAT3 direction = {0.0f, -1.0f, 0.0f};
	// Spot Lightが最も明るい範囲の半角（度）。
	float innerConeAngleDegrees = 20.0f;
	// 光の色（RGBA）。
	DirectX::XMFLOAT4 color = {1.0f, 1.0f, 1.0f, 1.0f};
	// Spot Lightが届く範囲の半角（度）。
	float outerConeAngleDegrees = 35.0f;

};

/// <summary>
/// GpuSceneLightで受け渡すDataをまとめる構造体。
/// </summary>
struct GpuSceneLight {

	// xyzにWorldの位置、wに届く距離。
	DirectX::XMFLOAT4 positionRange;
	// xyzに照らす向き、wに明るい範囲の半角のcos（Spot以外は0）。
	DirectX::XMFLOAT4 directionInner;
	// xyzに光の色、wに届く範囲の半角のcos（Spot以外は0）。
	DirectX::XMFLOAT4 colorOuter;

};

/// <summary>
/// SceneConstantBufferで受け渡すDataをまとめる構造体。
/// </summary>
struct SceneConstantBuffer {

	// World 視点と投影を合成した行列を保持する。
	DirectX::XMFLOAT4X4 worldViewProjection;
	// Light World 視点と投影を合成した行列を保持する。
	DirectX::XMFLOAT4X4 lightWorldViewProjection;
	// 視点と投影を合成した行列を保持する。
	DirectX::XMFLOAT4X4 viewProjection;
	// Light 視点と投影を合成した行列を保持する。
	DirectX::XMFLOAT4X4 lightViewProjection;
	// 物のWorld行列（転置済み）。
	DirectX::XMFLOAT4X4 world;
	// CameraのWorldの位置。wは1。
	DirectX::XMFLOAT4 cameraPosition;
	// 平行光を置く位置。wは1。
	DirectX::XMFLOAT4 lightPosition;
	// xyzにLight Direction、wに受信側Shadow比較の正規化深度余裕を保持する。
	DirectX::XMFLOAT4 lightDirection;
	// 平行光の色。
	DirectX::XMFLOAT4 lightColor;
	// 環境光の色。
	DirectX::XMFLOAT4 ambientLight;
	// xに平行光の有無（LightTypeの値）、yに局所光源の数、zに法線Mapの有無、wに影の濃さ。
	DirectX::XMFLOAT4 lightParams;
	// Point / Spot Lightの値。lightParams.yの数だけ使う。
	GpuSceneLight sceneLights[SceneLightCount];

};

/// <summary>
/// SkinningConstantBufferで受け渡すDataをまとめる構造体。
/// </summary>
struct SkinningConstantBuffer {

	// Boneごとの、Model空間の頂点を今の姿勢へ動かす行列（転置済み）。
	DirectX::XMFLOAT4X4 boneMatrices[MaxSkinBoneCount];

};

/// <summary>
/// MorphConstantsで受け渡すDataをまとめる構造体。
/// </summary>
struct MorphConstants {

	// 選んだMorph Targetごとの、共有の差分の中での最初の位置。
	UINT targetDataOffsets[MorphTargetSlotCount]{};
	// 選んだMorph Targetごとの強さ。
	float weights[MorphTargetSlotCount]{};
	// Morphで動かす最初の頂点の、共有の頂点の中での位置。
	UINT vertexOffset = 0;
	// Morphで動かす頂点の数。
	UINT vertexCount = 0;
	// 使うMorph Targetの数。
	UINT activeTargetCount = 0;
	// 定数の大きさを16バイトの倍数へ揃える詰め物。
	UINT padding = 0;

};

/// <summary>
/// Handleを解決済みのデカールを描画層へ渡す。
/// </summary>
struct DecalDrawData {

	// 共有MaterialのRuntime IDを保持する。
	std::uint64_t materialId = 0;
	// 投影箱の中心・回転・各辺の長さを保持する。
	Transform transform;
	// MaterialのAlphaへ掛ける不透明度を保持する。
	float opacity = 1.0f;
	// 投影方向から外れる面を除く内積の下限を保持する。
	float normalThreshold = 0.5f;
	// 画像全体または角度で切り出した画像を選ぶ種類を保持する。
	CoreDecalShape shape = CoreDecalShape_Texture;
	// 扇形の全開き角を度で保持する。
	float sectorAngleDegrees = 360.0f;
	// 投影箱内の扇形の中心方向を度で保持する。
	float sectorDirectionDegrees = 0.0f;
	// Sceneの投影または画面効果後の投影を保持する。
	CoreRenderLayer renderLayer = CoreRenderLayer_Scene;

};

/// <summary>
/// Cameraで受け渡すDataをまとめる構造体。
/// </summary>
struct Camera {

	// CameraのWorldの位置。
	DirectX::XMFLOAT3 eye = {0.0f, 1.4f, -2.5f};
	// Cameraが見る点。
	DirectX::XMFLOAT3 target = {0.0f, 0.9f, 0.0f};
	// Cameraの上の向き。
	DirectX::XMFLOAT3 up = {0.0f, 1.0f, 0.0f};
	// 縦の画角（度）。
	float fovY = 50.0f;
	// 描く範囲の手前の距離（m）。
	float nearZ = 0.1f;
	// 描く範囲の奥の距離（m）。
	float farZ = 100.0f;

};
