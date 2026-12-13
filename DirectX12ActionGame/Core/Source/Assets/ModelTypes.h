#pragma once

// Modelの読み込み設定と、描画中のModelの個体の型。

#include <Core/CoreAPI.h>
#include "MeshTypes.h"
#include "PhysicsTypes.h"
#include "SceneTypes.h"

/// <summary>
/// 1つのModelの読み込み方。FileのPath、Materialの上書き、揺れ物、物理、配置を持つ。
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

// 1つのModelで使えるパスの数（番号0の本体＋重ねて描くパス）。
constexpr std::uint32_t MaxModelPasses = 17;

/// <summary>
/// 同じModelを1回描く「パス」の設定。番号0が本体で、1以降は同じ姿勢のまま別のMaterial・描画層・順番・位置のずれで重ねて描く。
/// 写しのModelを作らずに、同じ姿勢のModelを別のMaterialで重ねて描くためのパス。
/// </summary>
struct ModelPassState {

	// 描くかを保持する。番号0（本体）はModelの有効・無効に従い、この値は使わない。
	bool enabled = false;
	// このパスが属するレイヤー（ビットの組）を保持する。0ならModelのレイヤー。
	std::uint32_t layers = 0;
	// 深度を書くかを保持する。falseなら不透明のMaterialでも半透明の経路（深度を書かず奥から順）で描く。
	bool writesDepth = true;
	// 不透明の段の後に描く順番を保持する。0が通常。0以外は全ての不透明面（順番0）の後に小さい順に描き、半透明でも霧より前に描く。
	std::int32_t drawOrder = 0;
	// 全Slotに適用するMaterial IDを保持する。0ならSlotごとの既定値を使う。
	std::uint64_t allSlotsMaterialId = 0;
	// このパスで描かない元Slotの小文字名を保持する。
	std::unordered_set<std::string> hiddenSourceSlots;
	// このパスだけの色とAlphaを上書きするかを保持する。
	bool tintEnabled = false;
	// RGB倍率と不透明度倍率を保持する。
	DirectX::XMFLOAT4 tint = {1.0f, 1.0f, 1.0f, 1.0f};
	// 色を上書きする時の合成方法を保持する。
	BlendMode blendMode = BlendMode::Opaque;
	// World位置のずれを保持する。
	DirectX::XMFLOAT3 offset = {0.0f, 0.0f, 0.0f};
	// 基準点（anchor）を中心にした拡大率を保持する。
	float scale = 1.0f;
	// 拡大の基準点（World位置）を保持する。
	DirectX::XMFLOAT3 anchor = {0.0f, 0.0f, 0.0f};
	// 画面処理で体の周りに広げる幅（画面のPixel）を保持する。0なら通常の描画、0より大きければ体だけの深度を作り、その周りの画面へMaterialを掛ける。
	float screenMarginPixels = 0.0f;

};

/// <summary>
/// 固定表示Poseと、描くパス（本体と重ねて描くパス）の設定をまとめる。
/// </summary>
struct ModelVisualState {

	// 属するレイヤー（ビットの組）を保持する。レイヤーの深度に含めるか（デカールを受けるか、隠れた所のシルエットの背景になるか）を決める。
	std::uint32_t layers = 1;
	// 平行光源の影を落とすかを保持する（本体のパスだけ）。
	bool castsShadows = true;
	// 取得したSkinning Poseを固定表示するかを保持する。
	bool poseFrozen = false;
	// AnimationとSwayを反映済みの固定Bone行列を保持する。
	SkinningConstantBuffer frozenPose{};
	// 描くパスの設定を保持する。番号0が本体（常にある）。
	std::vector<ModelPassState> passes = std::vector<ModelPassState>(1);

};

/// <summary>
/// 描画する1つのModelの個体。姿勢・Animationの再生状態・Morph・揺れ物の剛体を持つ。
/// </summary>
struct ModelInstance {

	// C APIへ返した実行時ID。
	std::uint64_t runtimeId = 0;
	// Pose固定とInstance固有の色・合成状態を保持する。
	ModelVisualState visual;
	// 画面処理を掛ける範囲（Pixel）を保持する。体の骨から毎Frame求め、処理する画素を体の周りだけにする。
	D3D12_RECT screenPassArea{};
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
	AnimationClipList animationClips;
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
