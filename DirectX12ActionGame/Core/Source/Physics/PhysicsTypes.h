#pragma once

// 剛体・衝突・揺れ物の設定と、物理のDebug表示の型。

#include <Core/CoreAPI.h>
#include "Transform.h"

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
	Capsule,
	Sphere,
	Cylinder,
	TriangleMesh

};

/// <summary>
/// SwayColliderGroupで使用する列挙値を定義する。
/// </summary>
enum class SwayColliderGroup {

	Head,
	Body

};

// 通常Gameplay Physicsへ割り当てるCollision Layer。
constexpr std::uint32_t PhysicsCollisionLayerDefault = CorePhysicsCollisionLayers_Default;

// Gameplay Physicsで使用可能な下位29bitのCollision Layer Mask。
constexpr std::uint32_t PhysicsCollisionLayerGameplayMask = CorePhysicsCollisionLayers_All;

// 内部Sway Physicsへ割り当てる非公開Collision Layer。
constexpr std::uint32_t PhysicsCollisionLayerSway = 1u << 29;

// 内部Sway Head Colliderへ割り当てる非公開Collision Layer。
constexpr std::uint32_t PhysicsCollisionLayerSwayHeadCollider = 1u << 30;

// 内部Sway Body Colliderへ割り当てる非公開Collision Layer。
constexpr std::uint32_t PhysicsCollisionLayerSwayBodyCollider = 1u << 31;

// Gameplay PhysicsのすべてのCollision Layerを対象にするMask。
constexpr std::uint32_t PhysicsCollisionMaskAll = PhysicsCollisionLayerGameplayMask;

// 1Modelへ登録できるSway Collider最大数。
constexpr UINT SwayColliderMaximumCount = 32;

/// <summary>
/// MeshColliderで使う三角形の頂点とIndexを、描画と同じModel空間で保持する。
/// </summary>
struct PhysicsTriangleMeshData {

	// 正規化Transformを適用済みの頂点位置を保持する。
	std::vector<DirectX::XMFLOAT3> positions;
	// 3個で1三角形を表す頂点Indexを保持する。
	std::vector<std::uint32_t> indices;

};

/// <summary>
/// PhysicsSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct PhysicsSettings {

	// 剛体の種類。Noneなら剛体を作らない。
	PhysicsBodyType bodyType = PhysicsBodyType::None;
	// 衝突の形状。
	PhysicsShapeType shapeType = PhysicsShapeType::Box;
	// 形状の大きさ（m）。箱は幅・高さ・奥行き、カプセルと円柱は直径・高さ。
	DirectX::XMFLOAT3 size = {1.0f, 1.0f, 1.0f};
	// 質量の計算に使う密度。Dynamicの時だけ使う。
	float density = 1.0f;
	// 重力の倍率。1で通常の重力。
	float gravityScale = 1.0f;
	// 止まっている物同士の摩擦。
	float staticFriction = 0.5f;
	// 滑っている物同士の摩擦。
	float dynamicFriction = 0.5f;
	// 反発の係数（0から1）。
	float restitution = 0.1f;
	// 押し返さず、重なりだけを調べる判定か。
	bool isTrigger = false;
	// 物理のDebug表示で線を描くか。
	bool debugDraw = false;
	// 重力を受けないか。
	bool disableGravity = false;
	// 他の物体と衝突しないか。
	bool disableCollision = false;
	// 速い物体のすり抜けを防ぐ先読みの衝突判定を使うか。
	bool enableSpeculativeCcd = false;
	// めり込みを解く計算の反復回数。
	std::uint32_t solverPositionIterations = 4;
	// 速度を合わせる計算の反復回数。
	std::uint32_t solverVelocityIterations = 1;
	// めり込みを解く時の速さの上限。0なら制限しない。
	float maximumDepenetrationVelocity = 0.0f;
	// 自分の衝突Layerのビット。
	std::uint32_t collisionLayer = PhysicsCollisionLayerDefault;
	// 衝突する相手のLayerのビット。
	std::uint32_t collisionMask = PhysicsCollisionMaskAll;
	// 個体を区別するビット。相手のignoredCollisionIdsで除外に使う。
	std::uint32_t collisionId = 0;
	// 衝突しない相手のcollisionIdのビット。
	std::uint32_t ignoredCollisionIds = 0;
	// 呼出側が付けた所有者の識別番号を保持する。
	std::uint64_t userId = 0;
	// TriangleMesh形状で使う三角形を保持する。他の形状ではnull。
	std::shared_ptr<const PhysicsTriangleMeshData> triangleMesh;

};

/// <summary>
/// SwayBoneSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct SwayBoneSettings {

	// 揺らすBoneの名前。
	std::string boneName;
	// このBoneとは当てないColliderの名前。
	std::vector<std::string> ignoredColliderNames;

};

/// <summary>
/// SwayChainSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct SwayChainSettings {

	// 揺れ物の列を付けるBone（揺れない根元）の名前。
	std::string attachBoneName;
	// 根元から先端の順の、揺らすBone。
	std::vector<SwayBoneSettings> bones;
	// 各Boneの剛体の形状。
	PhysicsShapeType shapeType = PhysicsShapeType::Capsule;
	// 各Boneの剛体の大きさ（m）。
	DirectX::XMFLOAT3 size = {0.04f, 0.1f, 0.04f};
	// 各Boneの剛体の密度。
	float density = 1.0f;
	// Animationの姿勢へ戻そうとするJointの強さ。
	float driveStiffness = 80.0f;
	// Animationの姿勢へ戻る動きの減衰。
	float driveDamping = 8.0f;
	// 剛体の移動の減衰。
	float linearDamping = 2.0f;
	// 剛体の回転の減衰。
	float angularDamping = 2.0f;
	// 揺れ物に掛ける重力の倍率。
	float gravityScale = 1.0f;
	// Character Root加減速から戻すSway慣性の強さを保持する。
	float rootTranslationInertia = 0.0f;
	// Character Root旋回から戻すSway慣性の強さを保持する。
	float rootRotationInertia = 0.0f;
	// Attach Boneが動いた量のうち、揺れ物の慣性として残す割合（0〜1）を保持する。残りは揺れ物ごと剛体的に運ぶ。
	float attachInertia = 1.0f;
	// Sway Bodyへ許可する移動速度の上限（m/s）を保持する。0なら制限しない。
	float maxLinearSpeed = 0.0f;
	// 描画するBone回転を、Animationが作る回転へ戻す強さ(0〜1、60FPS換算の1Frameあたりの割合)を保持する。0なら物理結果をそのまま使う。
	float animationFollow = 0.0f;
	// 描画するBone回転がAnimationの回転から離れてよい最大角度(ラジアン)を保持する。Pi以上なら制限しない。
	float maxAngleFromAnimation = DirectX::XM_PI;
	// 描画するBone回転へ掛ける平滑化の時定数(秒)を保持する。0なら平滑化しない。
	float displaySmoothingSeconds = 0.0f;
	// Boneの軸周りのねじれの上限（ラジアン）。
	float twistLimit = 0.5f;
	// Boneの振れの上限（ラジアン）。
	float swingLimit = 0.7f;
	// 頭の当たり判定とぶつかるか。
	bool collideWithHeadCollider = false;
	// 体の当たり判定とぶつかるか。
	bool collideWithBodyCollider = false;
	// 物理のDebug表示で線を描くか。
	bool debugDraw = true;

};

/// <summary>
/// SwayColliderSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct SwayColliderSettings {

	// Colliderの名前。Boneの除外の指定に使う。
	std::string name;
	// Colliderを付けるBoneの名前。
	std::string boneName;
	// 頭か体か。揺れ物の列はどちらと当てるかを選ぶ。
	SwayColliderGroup group = SwayColliderGroup::Head;
	// Colliderの形状。
	PhysicsShapeType shapeType = PhysicsShapeType::Capsule;
	// Boneから見たColliderの中心の位置（m）。
	DirectX::XMFLOAT3 localPosition = {0.0f, 0.0f, 0.0f};
	// Colliderの大きさ（m）。
	DirectX::XMFLOAT3 size = {0.16f, 0.1f, 0.16f};
	// 物理のDebug表示で線を描くか。
	bool debugDraw = true;

};

/// <summary>
/// SwayColliderRuntimeで受け渡すDataをまとめる構造体。
/// </summary>
struct SwayColliderRuntime {

	// Colliderを付けたSkeleton Nodeの番号。
	int nodeIndex = -1;
	// Colliderの剛体のHandle。
	int physicsBodyHandle = -1;
	// Boneから見たColliderの中心の位置（m）。
	DirectX::XMFLOAT3 localPosition = {0.0f, 0.0f, 0.0f};
	// 剛体へ渡すWorldの姿勢。物理世界が参照するので、剛体を消すまで移動しない。
	Transform bodyTransform;

};

/// <summary>
/// SwayBoneRuntimeで受け渡すDataをまとめる構造体。
/// </summary>
struct SwayBoneRuntime {

	// 揺らすSkeleton Nodeの番号。
	int nodeIndex = -1;
	// Boneの剛体のHandle。
	int physicsBodyHandle = -1;
	// 親とつなぐD6 JointのHandle。
	int jointHandle = -1;
	// 剛体と同期するWorldの姿勢。物理世界が参照するので、剛体を消すまで移動しない。
	Transform bodyTransform;
	// 前Frameに描画へ使ったBone Local回転(Quaternion)を保持する。平滑化の基準になる。
	DirectX::XMFLOAT4 displayRotation = {0.0f, 0.0f, 0.0f, 1.0f};
	// displayRotationが有効かを保持する。
	bool hasDisplayRotation = false;

};

/// <summary>
/// SwayChainRuntimeで受け渡すDataをまとめる構造体。
/// </summary>
struct SwayChainRuntime {

	// 根元のSkeleton Nodeの番号。
	int attachNodeIndex = -1;
	// 根元の、動かすだけの剛体のHandle。
	int attachBodyHandle = -1;
	// 根元の剛体へ渡すWorldの姿勢。物理世界が参照する。
	Transform attachTransform;
	// 前FrameのAttach BoneのModel空間Matrixを保持する。Attach Boneの動きを揺れ物へ運ぶ量の計算に使う。
	DirectX::XMFLOAT4X4 previousAttachModel{};
	// previousAttachModelが有効かを保持する。
	bool hasPreviousAttachModel = false;
	// 根元から先端の順の、揺らすBone。
	std::vector<SwayBoneRuntime> bones;

};

/// <summary>
/// 物理QueryをWorld空間の線として描画するためのデータ。
/// </summary>
struct PhysicsDebugLine {

	// 線の始点を保持する。
	DirectX::XMFLOAT3 start;
	// 線の終点を保持する。
	DirectX::XMFLOAT3 end;
	// 線の色を保持する。
	DirectX::XMFLOAT4 color;

};

/// <summary>
/// PhysicsDebugShapeで受け渡すDataをまとめる構造体。
/// </summary>
struct PhysicsDebugShape {

	// 三角形メッシュの元データを保持する。取得したFrame内だけ参照する。
	const PhysicsTriangleMeshData *triangleMesh = nullptr;
	// 形状のWorldの姿勢。
	Transform transform;
	// 形状の種類。
	PhysicsShapeType shapeType = PhysicsShapeType::Box;
	// 箱の半分の大きさ（m）。
	DirectX::XMFLOAT3 boxHalfExtents = {0.5f, 0.5f, 0.5f};
	// Capsule / Sphere / Cylinderの半径を保持する。
	float capsuleRadius = 0.5f;
	// Capsuleの円柱部分またはCylinderの半高を保持する。Sphereでは使用しない。
	float capsuleHalfHeight = 0.5f;
	// 押し返さず、重なりだけを調べる判定か。
	bool isTrigger = false;

};
