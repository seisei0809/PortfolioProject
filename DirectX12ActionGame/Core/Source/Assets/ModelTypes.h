#pragma once

// Modelの読み込み設定と、描画中のModelの個体の型。

#include <Core/CoreAPI.h>
#include "MeshTypes.h"
#include "PhysicsTypes.h"
#include "SceneTypes.h"

/// <summary>
/// ModelLoadSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct ModelLoadSettings {

	// C APIへ返した実行時ID。Sceneの設定から作った物は0。
	std::uint64_t runtimeId = 0;
	// 0なら原点と大きさを正規化し、正値なら原点を保って指定の倍率でmへ換算する。
	float sourceUnitScale = 0.0f;
	// trueならModelの最下点を置き場所の高さへ持ち上げず、元の原点をそのまま置き場所にする。
	bool preserveOrigin = false;
	// Debug表示などに使う名前。
	std::string name;
	// Fileの代わりに使う標準形状。Fileを読むならNone。
	DefaultModelType defaultModel = DefaultModelType::None;
	// Model FileのPack内のPath。
	std::filesystem::path modelPath;
	// 置く位置・回転・大きさ。
	Transform transform;
	// Slot名（小文字）ごとのMaterialの上書き。
	std::unordered_map<std::string, MaterialOverride> materialOverrides;
	// 同じ頂点を共有するModelを見分ける識別名。File・Skinning・Morphの指定から作る。
	std::string modelKey;
	// Modelへ付ける剛体の設定。
	PhysicsSettings physics;
	// 揺れ物の列の設定。
	std::vector<SwayChainSettings> swayChains;
	// 揺れ物が当たるColliderの設定。
	std::vector<SwayColliderSettings> swayColliders;
	// 入る時と抜ける時にSwayを新しいAnimation Poseへ再同期するAnimation名一覧を保持する。
	std::vector<std::string> swayResetAnimations;
	// 読み込んだ直後に再生するClipの名前。空なら最初のClip。
	std::string initialAnimationName;
	// 同じModelをまとめて1回で描くか。
	bool useInstancing = false;
	// 骨の動きで頂点を変形するか。
	bool useSkinning = false;
	// 表情などのMorphで頂点を変形するか。
	bool useMorphTargets = false;
	// 髪などを物理で揺らすか。
	bool useSway = false;

};

/// <summary>
/// 固定表示PoseとInstance固有の色・Alpha・合成状態をまとめる。
/// </summary>
struct ModelVisualState {

	// 不透明面へ投影デカールを重ねるかを保持する。
	bool receivesDecals = true;
	// 取得したSkinning Poseを固定表示するかを保持する。
	bool poseFrozen = false;
	// AnimationとSwayを反映済みの固定Bone行列を保持する。
	SkinningConstantBuffer frozenPose{};
	// このInstanceだけの色とAlphaを上書きするかを保持する。
	bool tintEnabled = false;
	// Sceneまたは画面効果後の描画層を保持する。
	CoreRenderLayer renderLayer = CoreRenderLayer_Scene;
	// 全Slotに適用するMaterial IDを保持する。0ならSlotごとの既定値を使う。
	std::uint64_t allSlotsMaterialId = 0;
	// このInstanceで描かない元Slotの小文字名を保持する。
	std::unordered_set<std::string> hiddenSourceSlots;
	// RGB倍率と不透明度倍率を保持する。
	DirectX::XMFLOAT4 tint = {1.0f, 1.0f, 1.0f, 1.0f};
	// Instanceだけの合成方法を保持する。
	BlendMode blendMode = BlendMode::Opaque;

};

/// <summary>
/// ModelInstanceで受け渡すDataをまとめる構造体。
/// </summary>
struct ModelInstance {

	// C APIへ返した実行時ID。
	std::uint64_t runtimeId = 0;
	// Pose固定とInstance固有の色・合成状態を保持する。
	ModelVisualState visual;
	// falseの間はRuntime状態を保持したまま描画対象から除外する。
	bool enabled = true;
	// Debug表示などに使う名前。
	std::string name;
	// Worldの位置・回転・大きさ。
	Transform transform;
	// 剛体の設定。
	PhysicsSettings physics;
	// 剛体のHandle。無ければ-1。
	int physicsBodyHandle = -1;
	// 全体のSub Meshの一覧の中での最初の位置。
	UINT subMeshStart = 0;
	// このModelのSub Meshの数。
	UINT subMeshCount = 0;
	// 全体のMaterialの一覧の中での最初の位置。
	UINT materialStart = 0;
	// このModelのMaterialの数。
	UINT materialCount = 0;
	// Slotごとに差し替える実行時Materialの実行時ID。0なら差し替えない。
	std::vector<std::uint64_t> materialOverrides;
	// Boneの数。
	UINT boneCount = 0;
	// 骨の動きで頂点を変形するか。
	bool useSkinning = false;
	// 表情などのMorphで頂点を変形するか。
	bool useMorphTargets = false;
	// 頂点を動かすBone。
	std::vector<BoneInfo> bones;
	// Skeleton Nodeの木。
	std::vector<SkeletonNode> skeletonNodes;
	// 再生できるAnimation。
	std::vector<AnimationClip> animationClips;
	// Animationの再生状態。
	AnimationPlaybackState animationPlayback;
	// 使えるMorph Targetの名前。
	std::vector<std::string> morphTargetNames;
	// Morphの再生状態。
	MorphPlaybackState morphPlayback;
	// 揺れ物の列の設定。
	std::vector<SwayChainSettings> swayChainSettings;
	// 揺れ物が当たるColliderの設定。
	std::vector<SwayColliderSettings> swayColliderSettings;
	// 入る時と抜ける時にSwayを新しいAnimation Poseへ再同期するAnimation名一覧を保持する。
	std::vector<std::string> swayResetAnimations;
	// 作った揺れ物の列。
	std::vector<SwayChainRuntime> swayChains;
	// 作った揺れ物のCollider。
	std::vector<SwayColliderRuntime> swayColliders;
	// Nodeごとに、物理の姿勢でAnimationを上書きするか（0か1）。
	std::vector<char> swayLocalOverrideEnabled;
	// Nodeごとの、物理から求めた親から見た変換。
	std::vector<DirectX::XMFLOAT4X4> swayLocalOverrides;
	// Animationの上へ重ねるNodeごとのLocal回転Offsetが有効かを保持する。
	std::vector<char> poseRotationEnabled;
	// Animationの上へ重ねるNodeごとのLocal回転Offset（Quaternion）を保持する。
	std::vector<DirectX::XMFLOAT4> poseRotationOffsets;
	// 前FrameのCharacter Root Transformを保持する。
	Transform previousSwayRootTransform;
	// 前FrameのCharacter Root速度を保持する。
	DirectX::XMFLOAT3 previousSwayRootVelocity = {0.0f, 0.0f, 0.0f};
	// 前FrameのCharacter Root角速度を保持する。
	DirectX::XMFLOAT3 previousSwayRootAngularVelocity = {0.0f, 0.0f, 0.0f};
	// Character Root慣性状態を初期化済みかどうかを保持する。
	bool swayRootMotionInitialized = false;
	// Animation Poseの不連続切替後にSway Bodyを再同期する必要があるか保持する。
	bool swayPoseResetPending = false;
	// Rootの変換の逆行列。
	DirectX::XMFLOAT4X4 rootInverseTransform = {1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.0f,
	                                            0.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f};

	// 読み込んだ空間から配置に使う空間への変換。
	DirectX::XMFLOAT4X4 normalizationTransform = {1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.0f,
	                                              0.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f};

	// Back Bufferごとの場面の定数Buffer。
	std::vector<ComPtr<ID3D12Resource>> constantBuffers;
	// constantBuffersの、CPUから書き込む先。
	std::vector<uint8_t *> constantBufferMappedData;
	// Back BufferごとのBoneの行列の定数Buffer。
	std::vector<ComPtr<ID3D12Resource>> skinningConstantBuffers;
	// skinningConstantBuffersの、CPUから書き込む先。
	std::vector<uint8_t *> skinningConstantBufferMappedData;

};
