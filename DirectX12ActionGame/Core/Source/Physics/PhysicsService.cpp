#include "pch.h"

#include "PhysicsService.h"
#include "CoreUtilities.h"
#include "ModelLoader.h"
#include "RuntimeTable.h"

/// <summary>
/// Physics Bodyと物理世界を解放する。
/// </summary>
PhysicsService::~PhysicsService() {

	Shutdown();

}

/// <summary>
/// 物理世界を作る。
/// </summary>
/// <param name="gravity">Worldへ適用するGravity Vector</param>
void PhysicsService::Initialize(const DirectX::XMFLOAT3 &gravity) {

	if (m_initialized) {

		return;

	}
	m_physicsSystem.Initialize(gravity);
	m_initialized = true;

}

/// <summary>
/// Physics Bodyの一覧を消し、物理世界を終了する。
/// </summary>
void PhysicsService::Shutdown() {

	m_physicsBodies.clear();
	m_physicsSystem.Shutdown();
	m_initialized = false;

}

/// <summary>
/// 固定の時間刻みで物理を進める。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
/// <param name="fixedDeltaSeconds">Physics Simulationの固定更新間隔（秒）</param>
void PhysicsService::UpdatePhysics(double deltaSeconds, double fixedDeltaSeconds) {

	m_physicsSystem.Update(deltaSeconds, fixedDeltaSeconds);

}

/// <summary>
/// 描画側のSway / Debug Draw連携にPhysicsSystemを参照させ、所有権はPhysicsServiceに保持する。
/// </summary>
/// <returns>所有権を移さずPhysicsSystemへの参照を返す。</returns>
PhysicsSystem &PhysicsService::Physics() {

	return m_physicsSystem;

}

/// <summary>
/// 描画側のSway / Debug Draw連携にPhysicsSystemを参照させ、所有権はPhysicsServiceに保持する。
/// </summary>
/// <returns>所有権を移さずPhysicsSystemへのconst参照を返す。</returns>
const PhysicsSystem &PhysicsService::Physics() const {

	return m_physicsSystem;

}

/// <summary>
/// C APIの指定から物体を作り、実行時IDを返す。
/// </summary>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
/// <returns>生成したPhysics Bodyを返す。</returns>
std::uint64_t PhysicsService::CreatePhysicsBody(const Transform &transform, const CorePhysicsBodyData &bodyData) {

	auto body = std::make_unique<RuntimePhysicsBody>();
	body->id = m_nextRuntimeResourceId++;
	body->transform = transform;
	body->settings = CreatePhysicsSettings(bodyData);
	body->linearDamping = bodyData.linearDamping;
	body->angularDamping = bodyData.angularDamping;
	CreatePhysicsActor(*body);
	const std::uint64_t bodyId = body->id;
	m_physicsBodies.push_back(std::move(body));
	return bodyId;

}

/// <summary>
/// 物体の位置と向きを直接動かす。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void PhysicsService::SetPhysicsBodyTransform(std::uint64_t bodyId, const Transform &transform) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	body.transform = transform;
	m_physicsSystem.SetBodyTransform(body.physicsHandle, body.transform);

}

/// <summary>
/// 物体の形・大きさ・衝突の設定を変える。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
void PhysicsService::SetPhysicsBodyData(std::uint64_t bodyId, const CorePhysicsBodyData &bodyData) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	const PhysicsSettings newSettings = CreatePhysicsSettings(bodyData);
	if (newSettings.bodyType != body.settings.bodyType || newSettings.shapeType != body.settings.shapeType || newSettings.userId != body.settings.userId) {

		throw std::invalid_argument("PhysicsBodyのbodyType・shapeType・userIdは作成時に設定してください。");

	}

	DirectX::XMFLOAT3 preservedVelocity{};
	if (body.settings.bodyType == PhysicsBodyType::Dynamic) {

		preservedVelocity =
		    body.enabled ? m_physicsSystem.GetLinearVelocity(body.physicsHandle) : body.suspendedLinearVelocity;

	}
	m_physicsSystem.RemoveBody(body.physicsHandle);
	body.physicsHandle = PhysicsSystem::InvalidBodyHandle;
	body.settings = newSettings;
	body.linearDamping = bodyData.linearDamping;
	body.angularDamping = bodyData.angularDamping;
	CreatePhysicsActor(body);
	if (!body.enabled) {

		m_physicsSystem.SetBodyEnabled(body.physicsHandle, false);
		body.suspendedLinearVelocity = preservedVelocity;

	} else if (body.settings.bodyType == PhysicsBodyType::Dynamic) {

		m_physicsSystem.SetLinearVelocity(body.physicsHandle, preservedVelocity);

	}

}

/// <summary>
/// 物体を物理世界へ出す・外す。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void PhysicsService::SetPhysicsBodyEnabled(std::uint64_t bodyId, bool enabled) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	if (body.enabled == enabled) {

		return;

	}
	if (body.settings.bodyType == PhysicsBodyType::Dynamic) {

		if (!enabled) {

			body.suspendedLinearVelocity = m_physicsSystem.GetLinearVelocity(body.physicsHandle);

		}

	}
	body.enabled = enabled;
	m_physicsSystem.SetBodyEnabled(body.physicsHandle, enabled);
	if (enabled && body.settings.bodyType == PhysicsBodyType::Dynamic) {

		m_physicsSystem.SetLinearVelocity(body.physicsHandle, body.suspendedLinearVelocity);

	}

}

/// <summary>
/// Gameが動かす物体の、次の更新での目標の姿勢を設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void PhysicsService::SetPhysicsBodyKinematicTarget(std::uint64_t bodyId, const Transform &transform) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	body.transform = transform;
	m_physicsSystem.SetKinematicTarget(body.physicsHandle, body.transform);

}

/// <summary>
/// Dynamic Physics Bodyを初期状態へ戻す。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void PhysicsService::ResetDynamicPhysicsBody(std::uint64_t bodyId, const Transform &transform) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	body.transform = transform;
	m_physicsSystem.ResetDynamicBody(body.physicsHandle, body.transform);

}

/// <summary>
/// 物体の速度を設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
void PhysicsService::SetPhysicsBodyLinearVelocity(std::uint64_t bodyId, const DirectX::XMFLOAT3 &velocity) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	if (!body.enabled) {

		body.suspendedLinearVelocity = velocity;
		return;

	}
	m_physicsSystem.SetLinearVelocity(body.physicsHandle, velocity);

}

/// <summary>
/// 物体の速度を返す。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>取得したPhysics Body Linear Velocityを返す。</returns>
DirectX::XMFLOAT3 PhysicsService::GetPhysicsBodyLinearVelocity(std::uint64_t bodyId) const {

	const RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	if (!body.enabled) {

		return {};

	}
	return m_physicsSystem.GetLinearVelocity(body.physicsHandle);

}

/// <summary>
/// 物体へ瞬間的な力を加える。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="impulse">Dynamic Bodyへ加えるImpulse</param>
void PhysicsService::AddPhysicsBodyImpulse(std::uint64_t bodyId, const DirectX::XMFLOAT3 &impulse) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	if (!body.enabled) {

		throw std::runtime_error("PhysicsBodyは無効になっています。");

	}
	m_physicsSystem.AddImpulse(body.physicsHandle, impulse);

}

/// <summary>
/// 物体の今の位置と向きを返す。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>取得したPhysics Body Transformを返す。</returns>
Transform PhysicsService::GetPhysicsBodyTransform(std::uint64_t bodyId) const {

	return FindPhysicsBody(bodyId).transform;

}

/// <summary>
/// Actorを維持して形状の寸法を更新する。
/// </summary>
/// <param name="bodyId">更新するBody</param>
/// <param name="size">正の有限な全寸法</param>
void PhysicsService::ResizePhysicsBody(std::uint64_t bodyId, const DirectX::XMFLOAT3 &size) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	m_physicsSystem.ResizeBody(body.physicsHandle, size);
	body.settings.size = size;

}

/// <summary>
/// 最新のPhysX形状を移動前から現在位置まで掃引する。
/// </summary>
/// <param name="triggerBodyId">移動するTrigger</param>
/// <param name="otherBodyId">検査するBody</param>
/// <param name="previousPosition">移動前の中心</param>
/// <param name="fraction">最初の接触割合</param>
/// <returns>接触した場合はtrue</returns>
bool PhysicsService::SweepPhysicsBody(std::uint64_t triggerBodyId, std::uint64_t otherBodyId,
                                        const DirectX::XMFLOAT3 &previousPosition, float &fraction) const {

	const RuntimePhysicsBody &a = FindPhysicsBody(triggerBodyId);
	const RuntimePhysicsBody &b = FindPhysicsBody(otherBodyId);
	return m_physicsSystem.SweepTrigger(a.physicsHandle, b.physicsHandle, previousPosition, fraction);

}

/// <summary>
/// Physics Body Trigger Overlappingかどうかを確認する。
/// </summary>
/// <param name="triggerBodyId">重なりだけを調べる判定の物体の実行時ID</param>
/// <param name="otherBodyId">重なりを調べる相手の物体の実行時ID</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool PhysicsService::IsPhysicsBodyTriggerOverlapping(std::uint64_t triggerBodyId, std::uint64_t otherBodyId) const {

	const RuntimePhysicsBody &triggerBody = FindPhysicsBody(triggerBodyId);
	const RuntimePhysicsBody &otherBody = FindPhysicsBody(otherBodyId);
	if (!triggerBody.enabled || !otherBody.enabled || !triggerBody.settings.isTrigger ||
	    triggerBody.settings.disableCollision || otherBody.settings.disableCollision) {

		return false;

	}
	return m_physicsSystem.IsTriggerOverlapping(triggerBody.physicsHandle, otherBody.physicsHandle);

}

/// <summary>
/// PhysX SceneへRaycastする。
/// </summary>
/// <param name="raycastData">RayとCollision Filter設定</param>
/// <param name="outHit">Hit結果を書き込む出力先</param>
/// <returns>Hitした場合はtrueを返す。</returns>
bool PhysicsService::RaycastPhysics(const CorePhysicsRaycastData &raycastData, CorePhysicsRaycastHit &outHit) const {

	if ((raycastData.collisionLayer & ~PhysicsCollisionLayerGameplayMask) != 0 ||
	    (raycastData.collisionMask & ~PhysicsCollisionLayerGameplayMask) != 0) {

		throw std::invalid_argument("レイ判定の衝突レイヤーにはゲーム用レイヤーを指定してください。");

	}

	PhysicsSystem::RaycastQuery query;
	query.origin = {raycastData.origin[0], raycastData.origin[1], raycastData.origin[2]};
	query.direction = {raycastData.direction[0], raycastData.direction[1], raycastData.direction[2]};
	query.distance = raycastData.distance;
	query.collisionLayer = raycastData.collisionLayer;
	query.collisionMask = raycastData.collisionMask;
	query.collisionId = raycastData.collisionId;
	query.ignoredCollisionIds = raycastData.ignoredCollisionIds;
	query.hitTriggers = raycastData.hitTriggers != 0;
	query.hitStatic = raycastData.hitStatic != 0;
	query.hitDynamic = raycastData.hitDynamic != 0;

	PhysicsSystem::RaycastHit nativeHit;
	const bool didHit = m_physicsSystem.Raycast(query, nativeHit);
	outHit = {};
	outHit.hit = didHit ? 1 : 0;
	if (!didHit) {

		return false;

	}

	outHit.position[0] = nativeHit.position.x;
	outHit.position[1] = nativeHit.position.y;
	outHit.position[2] = nativeHit.position.z;
	outHit.normal[0] = nativeHit.normal.x;
	outHit.normal[1] = nativeHit.normal.y;
	outHit.normal[2] = nativeHit.normal.z;
	outHit.distance = nativeHit.distance;
	outHit.collisionId = nativeHit.collisionId;
	outHit.userId = nativeHit.userId;
	return true;

}

/// <summary>
/// 衝突条件に合うカプセルの重なりを、物理世界へ問い合わせる。
/// </summary>
/// <param name="query">カプセルと衝突条件</param>
/// <param name="hits">結果の書き込み先</param>
/// <returns>必要な結果配列の要素数</returns>
std::uint32_t PhysicsService::CapsulePenetrations(const CorePhysicsCapsuleQuery &query,
	std::span<CorePhysicsPenetration> hits) const {

	return m_physicsSystem.CapsulePenetrations(query, hits);

}

/// <summary>
/// Physics Bodyを破棄する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
void PhysicsService::DestroyPhysicsBody(std::uint64_t bodyId) {

	const auto iterator = FindRuntimeEntry(m_physicsBodies, bodyId, "PhysicsBody");
	if ((*iterator)->physicsHandle != PhysicsSystem::InvalidBodyHandle) {

		m_physicsSystem.RemoveBody((*iterator)->physicsHandle);

	}
	m_physicsBodies.erase(iterator);

}

/// <summary>
/// Physics Bodyを検索する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>検索したPhysics Bodyを返す。</returns>
PhysicsService::RuntimePhysicsBody &PhysicsService::FindPhysicsBody(std::uint64_t bodyId) {

	const auto iterator = FindRuntimeEntry(m_physicsBodies, bodyId, "PhysicsBody");
	return **iterator;

}

/// <summary>
/// Physics Bodyを検索する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>検索したPhysics Bodyを返す。</returns>
const PhysicsService::RuntimePhysicsBody &PhysicsService::FindPhysicsBody(std::uint64_t bodyId) const {

	const auto iterator = FindRuntimeEntry(m_physicsBodies, bodyId, "PhysicsBody");
	return **iterator;

}

namespace {

/// <summary>
/// C APIの剛体の種類を、物理世界の種類へ変換する。未知の値は例外にする。
/// </summary>
/// <param name="bodyType">C APIの値</param>
/// <returns>物理世界の種類</returns>
PhysicsBodyType ToPhysicsBodyType(CorePhysicsBodyType bodyType) {

	switch (bodyType) {

	case CorePhysicsBodyType_Static:
		return PhysicsBodyType::Static;
	case CorePhysicsBodyType_Dynamic:
		return PhysicsBodyType::Dynamic;
	case CorePhysicsBodyType_Kinematic:
		return PhysicsBodyType::Kinematic;
	default:
		throw std::invalid_argument("PhysicsBodyの種類が不正です。");

	}

}

/// <summary>
/// C APIの形状の種類を、物理世界の種類へ変換する。未知の値は例外にする。
/// </summary>
/// <param name="shapeType">C APIの値</param>
/// <returns>物理世界の種類</returns>
PhysicsShapeType ToPhysicsShapeType(CorePhysicsShapeType shapeType) {

	switch (shapeType) {

	case CorePhysicsShapeType_Box:
		return PhysicsShapeType::Box;
	case CorePhysicsShapeType_Capsule:
		return PhysicsShapeType::Capsule;
	case CorePhysicsShapeType_Sphere:
		return PhysicsShapeType::Sphere;
	case CorePhysicsShapeType_Cylinder:
		return PhysicsShapeType::Cylinder;
	case CorePhysicsShapeType_TriangleMesh:
		return PhysicsShapeType::TriangleMesh;
	default:
		throw std::invalid_argument("PhysicsBodyの形状の種類が不正です。");

	}

}

/// <summary>
/// 剛体のDataの数値が使える範囲かを確かめる。すべて有限で、減衰・摩擦は0以上、反発は0から1、大きさは正、Layerはゲーム用の範囲。
/// </summary>
/// <param name="bodyData">確かめるData</param>
void ValidatePhysicsBodyData(const CorePhysicsBodyData &bodyData) {

	const std::array<float, 10> finiteValues = {

	    bodyData.size[0],         bodyData.size[1],       bodyData.size[2],        bodyData.density,
	    bodyData.gravityScale,    bodyData.linearDamping, bodyData.angularDamping, bodyData.staticFriction,
	    bodyData.dynamicFriction, bodyData.restitution};
	if (std::any_of(finiteValues.begin(), finiteValues.end(),
	                [](float value) {

		                return !std::isfinite(value);

	                }) ||
	    !std::isfinite(bodyData.maximumDepenetrationVelocity)) {

		throw std::invalid_argument("PhysicsBodyのデータには有限値を指定してください。");

	}
	if (bodyData.linearDamping < 0.0f || bodyData.angularDamping < 0.0f) {

		throw std::invalid_argument("PhysicsBodyの減衰には0以上を指定してください。");

	}
	if (bodyData.staticFriction < 0.0f || bodyData.dynamicFriction < 0.0f || bodyData.restitution < 0.0f ||
	    bodyData.restitution > 1.0f) {

		throw std::invalid_argument("PhysicsBodyの摩擦には0以上を、反発係数には0から1を指定してください。");

	}
	if ((bodyData.collisionLayer & ~PhysicsCollisionLayerGameplayMask) != 0 ||
	    (bodyData.collisionMask & ~PhysicsCollisionLayerGameplayMask) != 0) {

		throw std::invalid_argument("PhysicsBodyの衝突レイヤーにはゲーム用レイヤーを指定してください。");

	}

	if (bodyData.size[0] <= 0.0f || bodyData.size[1] <= 0.0f || bodyData.size[2] <= 0.0f) {

		throw std::invalid_argument("PhysicsBodyの大きさには正の値を指定してください。");

	}

}

/// <summary>
/// 確かめた剛体のDataの大きさ・質量・摩擦・各種の指定・衝突のLayerを、物理世界の設定へ写す。
/// </summary>
/// <param name="bodyData">写すData</param>
/// <param name="settings">書き込む先</param>
void CopyPhysicsBodyData(const CorePhysicsBodyData &bodyData, PhysicsSettings &settings) {

	settings.size = {bodyData.size[0], bodyData.size[1], bodyData.size[2]};
	settings.density = bodyData.density;
	settings.gravityScale = bodyData.gravityScale;
	settings.staticFriction = bodyData.staticFriction;
	settings.dynamicFriction = bodyData.dynamicFriction;
	settings.restitution = bodyData.restitution;
	settings.isTrigger = bodyData.isTrigger != 0;
	settings.debugDraw = bodyData.debugDraw != 0;
	settings.disableGravity = bodyData.disableGravity != 0;
	settings.disableCollision = bodyData.disableCollision != 0;
	settings.enableSpeculativeCcd = bodyData.enableSpeculativeCcd != 0;
	settings.solverPositionIterations = bodyData.solverPositionIterations;
	settings.solverVelocityIterations = bodyData.solverVelocityIterations;
	settings.maximumDepenetrationVelocity = bodyData.maximumDepenetrationVelocity;
	settings.collisionLayer = bodyData.collisionLayer;
	settings.collisionMask = bodyData.collisionMask;
	settings.collisionId = bodyData.collisionId;
	settings.ignoredCollisionIds = bodyData.ignoredCollisionIds;
	settings.userId = bodyData.userId;

}

} // namespace

/// <summary>
/// C APIの剛体のDataを検証し、物理世界の設定へ変換する。MeshColliderなら三角形のDataを読む。
/// </summary>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
/// <returns>物理世界の設定</returns>
PhysicsSettings PhysicsService::CreatePhysicsSettings(const CorePhysicsBodyData &bodyData) {

	PhysicsSettings settings;
	settings.bodyType = ToPhysicsBodyType(bodyData.bodyType);
	settings.shapeType = ToPhysicsShapeType(bodyData.shapeType);
	if (settings.shapeType == PhysicsShapeType::TriangleMesh) {

		if (bodyData.meshAssetPathUtf8 == nullptr || std::string_view(bodyData.meshAssetPathUtf8).empty()) {

			throw std::invalid_argument("MeshColliderには三角形を読むModel設定JSONのPathを指定してください。");

		}
		settings.triangleMesh = LoadPhysicsTriangleMesh(bodyData.meshAssetPathUtf8);

	}
	ValidatePhysicsBodyData(bodyData);
	CopyPhysicsBodyData(bodyData, settings);
	return settings;

}

/// <summary>
/// MeshCollider用にModel設定JSONの三角形を読み込む。同じPathは一度だけ読み込む。
/// </summary>
/// <param name="pathUtf8">Model設定JSONのPack内UTF-8 Path</param>
/// <returns>描画と同じModel空間の三角形Data</returns>
std::shared_ptr<const PhysicsTriangleMeshData> PhysicsService::LoadPhysicsTriangleMesh(const std::string &pathUtf8) {

	const auto found = m_physicsTriangleMeshes.find(pathUtf8);
	if (found != m_physicsTriangleMeshes.end()) {

		return found->second;

	}

	// 描画と同じ読み込み設定で静的Meshとして読む。Model JSONの単位変換は読込時に頂点へ適用済み。
	ModelLoadSettings modelSettings = ModelLoader::LoadModelConfig(CoreUtilities::Utf8ToWideString(pathUtf8));
	ModelLoader::ApplyRuntimeImportOptions(modelSettings, false, false);
	const MeshData meshData = ModelLoader::LoadModel(modelSettings);
	auto triangles = std::make_shared<PhysicsTriangleMeshData>();
	triangles->positions.reserve(meshData.vertices.size());
	for (const Vertex &vertex : meshData.vertices) {

		triangles->positions.push_back({vertex.position[0], vertex.position[1], vertex.position[2]});

	}
	triangles->indices = meshData.indices;
	if (triangles->indices.empty() || triangles->indices.size() % 3 != 0) {

		throw std::invalid_argument("MeshColliderのModelに三角形がありません: " + pathUtf8);

	}
	m_physicsTriangleMeshes.emplace(pathUtf8, triangles);
	return triangles;

}

/// <summary>
/// C APIの指定を、物理世界の物体の設定へ変換して作る。
/// </summary>
/// <param name="body">操作対象Physics Body</param>
void PhysicsService::CreatePhysicsActor(RuntimePhysicsBody &body) {

	body.physicsHandle = m_physicsSystem.AddBody(body.transform, body.settings);
	if (body.settings.bodyType == PhysicsBodyType::Dynamic) {

		m_physicsSystem.SetBodyDamping(body.physicsHandle, body.linearDamping, body.angularDamping);

	}

}
