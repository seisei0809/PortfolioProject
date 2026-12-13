#include "pch.h"

#include "PhysicsSystem.h"
#include "PhysicsQueryFilter.h"
#include "PhysicsPenetrationQuery.h"

/// <summary>
/// Trigger Overlappingかどうかを確認する。
/// </summary>
/// <param name="triggerHandle">重なりだけを調べる判定の物体</param>
/// <param name="otherHandle">重なりを調べる相手の物体</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool PhysicsSystem::IsTriggerOverlapping(BodyHandle triggerHandle, BodyHandle otherHandle) const {

	if (!CanQueryTrigger(triggerHandle, otherHandle)) {

		return false;

	}
	const Body &trigger = GetBody(triggerHandle);
	const Body &other = GetBody(otherHandle);
	physx::PxShape *a = nullptr;
	physx::PxShape *b = nullptr;
	trigger.actor->getShapes(&a, 1);
	other.actor->getShapes(&b, 1);
	return physx::PxGeometryQuery::overlap(
	    a->getGeometry(), CreatePhysicsTransform(*trigger.transform) * a->getLocalPose(), b->getGeometry(),
	    CreatePhysicsTransform(*other.transform) * b->getLocalPose());

}

/// <summary>
/// Trigger問合せにもSimulationと同じFilterを適用する。
/// </summary>
/// <param name="triggerHandle">TriggerのHandle</param>
/// <param name="otherHandle">対象のHandle</param>
/// <returns>検査可能ならtrue</returns>
bool PhysicsSystem::CanQueryTrigger(BodyHandle triggerHandle, BodyHandle otherHandle) const {

	const Body &a = GetBody(triggerHandle);
	const Body &b = GetBody(otherHandle);
	return triggerHandle != otherHandle && a.actor != nullptr && b.actor != nullptr && a.enabled && b.enabled &&
	       a.settings.isTrigger && !a.settings.disableCollision && !b.settings.disableCollision &&
	       (a.settings.collisionLayer & b.settings.collisionMask) != 0 &&
	       (b.settings.collisionLayer & a.settings.collisionMask) != 0 &&
	       (a.settings.ignoredCollisionIds & b.settings.collisionId) == 0 &&
	       (b.settings.ignoredCollisionIds & a.settings.collisionId) == 0;

}

/// <summary>
/// Triggerを以前の中心から現在位置まで掃引し、最初の接触割合を求める。
/// </summary>
/// <param name="triggerHandle">移動するTrigger</param>
/// <param name="otherHandle">検査するBody</param>
/// <param name="previousPosition">掃引開始位置</param>
/// <param name="fraction">接触までの移動割合</param>
/// <returns>接触した場合はtrue</returns>
bool PhysicsSystem::SweepTrigger(BodyHandle triggerHandle, BodyHandle otherHandle,
                                 const DirectX::XMFLOAT3 &previousPosition, float &fraction) const {

	fraction = 1.0f;
	if (!CanQueryTrigger(triggerHandle, otherHandle)) {

		return false;

	}
	const Body &a = GetBody(triggerHandle);
	const Body &b = GetBody(otherHandle);
	physx::PxShape *source = nullptr;
	if (a.settings.shapeType == PhysicsShapeType::Cylinder) {

		throw std::invalid_argument(
		    "PhysXのスイープ元にはBox、Sphere、Capsuleを指定してください。Cylinderでは重なり判定だけを使えます。");

	}
	physx::PxShape *target = nullptr;
	a.actor->getShapes(&source, 1);
	b.actor->getShapes(&target, 1);
	Transform start = *a.transform;
	start.position = previousPosition;
	const auto sourcePose = CreatePhysicsTransform(start) * source->getLocalPose();
	const auto targetPose = CreatePhysicsTransform(*b.transform) * target->getLocalPose();
	if (physx::PxGeometryQuery::overlap(source->getGeometry(), sourcePose, target->getGeometry(), targetPose)) {

		fraction = 0.0f;
		return true;

	}
	const physx::PxVec3 delta = CreatePhysicsTransform(*a.transform).p - CreatePhysicsTransform(start).p;
	const float length = delta.magnitude();
	if (length <= 0.0f) {

		return false;

	}
	physx::PxGeomSweepHit hit;
	if (!physx::PxGeometryQuery::sweep(delta / length, length, source->getGeometry(), sourcePose, target->getGeometry(),
	                                   targetPose, hit)) {

		return IsTriggerOverlapping(triggerHandle, otherHandle);

	}
	fraction = std::clamp(hit.distance / length, 0.0f, 1.0f);
	return true;

}

/// <summary>
/// PhysX SceneへRaycastし、最も近いBlocking Hitを取得する。Debug表示中はRayの線を記録する。
/// </summary>
/// <param name="query">RayとCollision Filter設定</param>
/// <param name="hit">Hit時の位置・法線・距離・Collision ID出力先。外れた時は空にする</param>
/// <returns>Hitした場合はtrueを返す。</returns>
bool PhysicsSystem::Raycast(const RaycastQuery &query, RaycastHit &hit) const {

	if (m_scene == nullptr) {

		throw std::runtime_error("レイ判定の前にPhysXを初期化してください。");

	}
	const physx::PxVec3 direction = GetRayDirection(query);
	physx::PxRaycastBuffer hitBuffer;
	if (!(query.hitStatic || query.hitDynamic) || !CastRay(query, direction, hitBuffer)) {

		hit = {};
		RecordDebugRay(query, nullptr);
		return false;

	}

	const physx::PxRaycastHit &block = hitBuffer.block;
	hit.position = {block.position.x, block.position.y, block.position.z};
	hit.normal = {block.normal.x, block.normal.y, block.normal.z};
	hit.distance = block.distance;
	hit.collisionId = block.shape != nullptr ? block.shape->getQueryFilterData().word2 : 0;
	hit.userId = block.actor != nullptr ? static_cast<std::uint64_t>(reinterpret_cast<std::uintptr_t>(block.actor->userData)) : 0;
	RecordDebugRay(query, &hit);
	return true;

}

/// <summary>
/// カプセルと重なる接触面を物理世界へ問い合わせる。
/// </summary>
/// <param name="query">カプセルと衝突条件</param>
/// <param name="hits">結果の書き込み先</param>
/// <returns>容量を超えた分も含む結果数</returns>
std::uint32_t PhysicsSystem::CapsulePenetrations(const CorePhysicsCapsuleQuery &query,
	std::span<CorePhysicsPenetration> hits) const {

	if (m_scene == nullptr) {

		throw std::runtime_error("重なり判定の前にPhysXを初期化してください。");

	}
	return QueryCapsulePenetrations(*m_scene, query, hits);

}

/// <summary>
/// Rayの値を確かめ、長さ1の方向を返す。有限でない値・正でない距離・長さ0の方向は例外にする。
/// </summary>
/// <param name="query">確かめるRay</param>
/// <returns>長さ1の方向</returns>
physx::PxVec3 PhysicsSystem::GetRayDirection(const RaycastQuery &query) {

	const std::array<float, 7> finiteValues = {query.origin.x,    query.origin.y,    query.origin.z, query.direction.x,
	                                           query.direction.y, query.direction.z, query.distance};
	const bool hasInvalidValue =
	    std::any_of(finiteValues.begin(), finiteValues.end(), [](float value) { return !std::isfinite(value); });
	if (hasInvalidValue || query.distance <= 0.0f) {

		throw std::invalid_argument("物理レイ判定のデータには有限値を、距離には正の値を指定してください。");

	}

	physx::PxVec3 direction(query.direction.x, query.direction.y, query.direction.z);
	const float directionLengthSquared = direction.magnitudeSquared();
	if (!std::isfinite(directionLengthSquared) || directionLengthSquared <= std::numeric_limits<float>::epsilon()) {

		throw std::invalid_argument("物理レイの方向ベクトルの長さを0にすることはできません。");

	}
	return direction * physx::PxRecipSqrt(directionLengthSquared);

}

/// <summary>
/// 静止物・動く物の指定とCollision Filterで、Sceneへ1本のRayを飛ばす。
/// </summary>
/// <param name="query">RayとCollision Filter設定</param>
/// <param name="direction">長さ1の方向</param>
/// <param name="hitBuffer">結果の書き込み先</param>
/// <returns>遮るHitがあればtrue</returns>
bool PhysicsSystem::CastRay(const RaycastQuery &query, const physx::PxVec3 &direction,
                            physx::PxRaycastBuffer &hitBuffer) const {

	physx::PxQueryFlags queryFlags = physx::PxQueryFlag::ePREFILTER | physx::PxQueryFlag::eDISABLE_HARDCODED_FILTER;
	if (query.hitStatic) {

		queryFlags |= physx::PxQueryFlag::eSTATIC;

	}
	if (query.hitDynamic) {

		queryFlags |= physx::PxQueryFlag::eDYNAMIC;

	}
	const physx::PxQueryFilterData filterData(
	    physx::PxFilterData(query.collisionLayer, query.collisionMask, query.collisionId, query.ignoredCollisionIds),
	    queryFlags);
	PhysicsQueryFilter filter(query.hitTriggers);
	const physx::PxHitFlags hitFlags = physx::PxHitFlag::ePOSITION | physx::PxHitFlag::eNORMAL;
	const bool hasHit = m_scene->raycast(physx::PxVec3(query.origin.x, query.origin.y, query.origin.z), direction,
	                                     query.distance, hitBuffer, hitFlags, filterData, &filter);
	return hasHit && hitBuffer.hasBlock;

}

/// <summary>
/// Rayの始点から命中点または終点までを、表示中の時だけ記録する。
/// </summary>
/// <param name="query">発射したRay</param>
/// <param name="hit">命中情報。外れた時はnull</param>
void PhysicsSystem::RecordDebugRay(const RaycastQuery &query, const RaycastHit *hit) const {

	// 描画されない間や大量のQueryが続く時に、記録が増え続けることを防ぐ。
	constexpr size_t MaximumDebugLines = 4096;
	if (!m_debugDrawEnabled || m_debugLines.size() >= MaximumDebugLines) {

		return;

	}
	const auto direction = DirectX::XMVector3Normalize(DirectX::XMLoadFloat3(&query.direction));
	DirectX::XMFLOAT3 end;
	DirectX::XMStoreFloat3(&end, DirectX::XMVectorAdd(DirectX::XMLoadFloat3(&query.origin),
	    DirectX::XMVectorScale(direction, query.distance)));
	m_debugLines.push_back({query.origin, hit != nullptr ? hit->position : end,
	    hit != nullptr ? DirectX::XMFLOAT4{0.0f, 1.0f, 1.0f, 1.0f} : DirectX::XMFLOAT4{1.0f, 0.25f, 0.25f, 1.0f}});

}
