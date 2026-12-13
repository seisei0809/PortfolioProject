#pragma once

// Model Fileから読んだ頂点・Bone・Animation・Morphの型。

#include "MaterialTypes.h"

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
/// DefaultModelTypeで使用する列挙値を定義する。
/// </summary>
enum class DefaultModelType {

	None,
	Cube,
	Capsule

};

/// <summary>
/// Modelの1頂点。位置・色・法線・接線・UVと、Skinningの骨の番号と重みを持つ。
/// </summary>
struct Vertex {

	// Model空間の位置。
	float position[3];
	// 頂点色（RGBA）。無いModelは白。
	float color[4];
	// Model空間の法線（長さ1）。
	float normal[3];
	// Tangent XYZとBitangent Handednessを保持する。
	float tangent[4];
	// TextureのUV。
	float texcoord[2];
	// この頂点を動かすBoneの番号。
	std::uint32_t boneIndices[MaxSkinInfluenceCount];
	// boneIndicesの各Boneの影響の割合。合計は1。
	float boneWeights[MaxSkinInfluenceCount];

};

/// <summary>
/// 1つのMaterialで描くIndexの範囲。
/// </summary>
struct SubMesh {

	// 共有のIndexの中での、最初のIndexの位置。
	UINT startIndex = 0;
	// 描くIndexの数。
	UINT indexCount = 0;
	// 全体のMaterialの一覧の中での番号。
	UINT materialIndex = 0;
	// 使うMorph Target Setの番号。無ければ-1。
	int morphTargetSetIndex = -1;
	// 共有のMorphの差分の中での、最初の差分の位置。
	UINT morphTargetDataOffset = 0;
	// Morphで動かす最初の頂点の、共有の頂点の中での位置。
	UINT morphVertexOffset = 0;
	// Morphで動かす頂点の数。
	UINT morphVertexCount = 0;
	// 使えるMorph Targetの名前。Shaderへ渡す番号の順。
	std::vector<std::string> morphTargetNames;

};

/// <summary>
/// Morph Targetが1頂点を動かす量（位置と法線の差）。
/// </summary>
struct MorphVertexDelta {

	// 元の頂点から動かす位置の差。
	DirectX::XMFLOAT3 position;
	// 元の頂点から変える法線の差。
	DirectX::XMFLOAT3 normal;

};

/// <summary>
/// 名前で選ぶ1つのMorph Target（表情など）と、頂点ごとの差の一覧。
/// </summary>
struct MorphTarget {

	// Morph Targetの名前。表情などを名前で指定するのに使う。
	std::string name;
	// Meshの頂点の順の、頂点ごとの差。
	std::vector<MorphVertexDelta> vertexDeltas;

};

/// <summary>
/// 1つのMeshが持つMorph Targetの一覧と、そのMeshの頂点の範囲。
/// </summary>
struct MorphTargetSet {

	// このMeshの最初の頂点の、MeshData内での番号。
	UINT vertexOffset = 0;
	// このMeshの頂点の数。
	UINT vertexCount = 0;
	// このMeshのMorph Target。
	std::vector<MorphTarget> targets;

};

/// <summary>
/// Skinningの骨1本。親子関係と、頂点を骨の空間へ移す逆Bind行列を持つ。
/// </summary>
struct BoneInfo {

	// Boneの名前。
	std::string name;
	// 親のBoneの番号。根なら-1。
	int parentIndex = -1;
	// このBoneを動かすSkeleton Nodeの番号。固定Boneは-1。
	int nodeIndex = -1;
	// Model空間の頂点を、Boneの空間へ移す行列（逆Bind行列）。
	DirectX::XMFLOAT4X4 offsetMatrix;

};

/// <summary>
/// Skeletonの1 Node。親の番号と、親から見たBind Poseの変換を持つ。
/// </summary>
struct SkeletonNode {

	// Nodeの名前。
	std::string name;
	// 親のNodeの番号。根なら-1。
	int parentIndex = -1;
	// 親から見たBind Poseの変換。
	DirectX::XMFLOAT4X4 localTransform;

};

/// <summary>
/// Animationの位置か拡大率の1つのキー。
/// </summary>
struct AnimationVectorKey {

	// Keyの時刻（Tick）。
	double time = 0.0;
	// その時刻の位置または拡大率。
	DirectX::XMFLOAT3 value = {0.0f, 0.0f, 0.0f};

};

/// <summary>
/// Animationの回転の1つのキー。
/// </summary>
struct AnimationQuaternionKey {

	// Keyの時刻（Tick）。
	double time = 0.0;
	// その時刻の回転（Quaternion）。
	DirectX::XMFLOAT4 value = {0.0f, 0.0f, 0.0f, 1.0f};

};

/// <summary>
/// 1つのNodeを動かす位置・回転・拡大率のキーの列。
/// </summary>
struct AnimationNodeChannel {

	// 動かすSkeleton Nodeの番号。
	int nodeIndex = -1;
	// 位置のKey。時刻の順。
	std::vector<AnimationVectorKey> positionKeys;
	// 回転のKey。時刻の順。
	std::vector<AnimationQuaternionKey> rotationKeys;
	// 拡大率のKey。時刻の順。
	std::vector<AnimationVectorKey> scalingKeys;

};

/// <summary>
/// 名前の付いた1つのAnimation。長さとNodeごとの動きを持つ。
/// </summary>
struct AnimationClip {

	// Clipの名前。
	std::string name;
	// Clipの長さ（Tick）。
	double durationTicks = 0.0;
	// 1秒あたりのTick数。
	double ticksPerSecond = 0.0;
	// Nodeごとの動き。
	std::vector<AnimationNodeChannel> channels;

};

/// <summary>
/// 読み込んだClip一覧を、同じModelの全Instanceで共有する読み取り専用の一覧。代入しても中身は複製しない。
/// 範囲forと標準のアルゴリズムで使えるよう、begin・end・size・emptyは標準の容器と同じ名前にする。
/// </summary>
class AnimationClipList final {
public:
	/// <summary>
	/// 空の一覧を作る。
	/// </summary>
	AnimationClipList() = default;
	/// <summary>
	/// 読み込んだClipを受け取り、共有できる一覧にする。
	/// </summary>
	/// <param name="clips">読み込んだClip</param>
	explicit AnimationClipList(std::vector<AnimationClip> &&clips)
	    : m_clips(std::make_shared<const std::vector<AnimationClip>>(std::move(clips))) {

	}
	/// <summary>
	/// Clipの数を返す。
	/// </summary>
	/// <returns>Clipの数</returns>
	std::size_t size() const noexcept {

		return Clips().size();

	}
	/// <summary>
	/// Clipが無いかを返す。
	/// </summary>
	/// <returns>無ければtrue</returns>
	bool empty() const noexcept {

		return Clips().empty();

	}
	/// <summary>
	/// 番号のClipを返す。
	/// </summary>
	/// <param name="index">0始まりの番号</param>
	/// <returns>Clip</returns>
	const AnimationClip &operator[](std::size_t index) const {

		return Clips()[index];

	}
	/// <summary>
	/// 先頭を返す。
	/// </summary>
	/// <returns>先頭の位置</returns>
	std::vector<AnimationClip>::const_iterator begin() const noexcept {

		return Clips().begin();

	}
	/// <summary>
	/// 末尾の次を返す。
	/// </summary>
	/// <returns>末尾の次の位置</returns>
	std::vector<AnimationClip>::const_iterator end() const noexcept {

		return Clips().end();

	}

private:
	/// <summary>
	/// 中身を返す。空の一覧なら共通の空の容器を返す。
	/// </summary>
	/// <returns>Clipの容器</returns>
	const std::vector<AnimationClip> &Clips() const noexcept {

		static const std::vector<AnimationClip> Empty;
		return m_clips ? *m_clips : Empty;

	}

	// 全Instanceで共有するClipの容器を保持する。
	std::shared_ptr<const std::vector<AnimationClip>> m_clips;

};

/// <summary>
/// 読み込んだModel全体。頂点・Index・Material・骨・Animation・Morphをまとめて持つ。
/// </summary>
struct MeshData {

	// 全Meshの頂点。
	std::vector<Vertex> vertices;
	// 全Meshの三角形のIndex。verticesの番号。
	std::vector<std::uint32_t> indices;
	// Materialごとの描画の範囲。
	std::vector<SubMesh> subMeshes;
	// Model FileのMaterial。
	std::vector<Material> materials;
	// 頂点を動かすBone。
	std::vector<BoneInfo> bones;
	// Model FileのNodeの木。親が子より先に並ぶ。
	std::vector<SkeletonNode> skeletonNodes;
	// Model Fileに収録されたAnimation。
	std::vector<AnimationClip> animationClips;
	// MeshごとのMorph Target。
	std::vector<MorphTargetSet> morphTargetSets;
	// 全Meshを通したMorph Targetの名前。重複は除く。
	std::vector<std::string> morphTargetNames;
	// Rootの変換の逆行列。Model空間をRoot基準にするのに使う。
	DirectX::XMFLOAT4X4 rootInverseTransform = {1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.0f,
	                                            0.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f};

	// 読み込んだ空間から、配置に使う空間（中心と大きさを揃えた空間）への変換。
	DirectX::XMFLOAT4X4 normalizationTransform = {1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.0f,
	                                              0.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f};

	// 配置に使う空間での最下点の高さ。置いた時に地面へ合わせる持ち上げ量に使う。
	float boundsMinY = 0.0f;

};
