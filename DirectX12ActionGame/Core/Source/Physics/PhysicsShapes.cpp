#include "pch.h"

#include "PhysicsSystem.h"

namespace {

// 接触を早めに検出する距離を、形状の一番短い辺に対して決める倍率。
constexpr float PhysicsContactOffsetSizeScale = 0.1f;
// 接触を早めに検出する距離の下限（m）。
constexpr float PhysicsMinimumContactOffset = 0.001f;
// 接触を早めに検出する距離の上限（m）。
constexpr float PhysicsMaximumContactOffset = 0.02f;

} // namespace

/// <summary>
/// 寸法からPhysXの解析形状を作る。
/// </summary>
/// <param name="type">形状の種類</param>
/// <param name="size">World Scale適用済みの全寸法</param>
/// <returns>形状を所有するGeometry Holder</returns>
physx::PxGeometryHolder PhysicsSystem::CreateGeometry(PhysicsShapeType type, const DirectX::XMFLOAT3 &size) const {

	if (!std::isfinite(size.x) || !std::isfinite(size.y) || !std::isfinite(size.z) || size.x <= 0.0f ||
	    size.y <= 0.0f || size.z <= 0.0f) {

		throw std::invalid_argument("物理形状の各辺の大きさには正の有限値を指定してください。");

	}
	const float radius = std::min(size.x, size.z) * 0.5f;
	switch (type) {

	case PhysicsShapeType::Box:
		return physx::PxGeometryHolder(physx::PxBoxGeometry(size.x * 0.5f, size.y * 0.5f, size.z * 0.5f));
	case PhysicsShapeType::Capsule:
		return physx::PxGeometryHolder(physx::PxCapsuleGeometry(radius, size.y * 0.5f));
	case PhysicsShapeType::Sphere:
		return physx::PxGeometryHolder(physx::PxSphereGeometry(std::min(radius, size.y * 0.5f)));
	case PhysicsShapeType::Cylinder:
		return physx::PxGeometryHolder(
		    physx::PxConvexCoreGeometry(physx::PxConvexCore::Cylinder(size.y, radius), 0.0f));
	default:
		throw std::invalid_argument("対応していない物理形状です。");

	}

}

/// <summary>
/// 設定の形状からPhysXの形状を作る。TriangleMeshはCooking済みMeshへScaleを掛ける。
/// </summary>
/// <param name="settings">形状の種類と三角形を含む設定</param>
/// <param name="size">World Scale適用済みの全寸法。TriangleMeshでは各軸の倍率</param>
/// <returns>形状を所有するGeometry Holder</returns>
physx::PxGeometryHolder PhysicsSystem::CreateBodyGeometry(const PhysicsSettings &settings,
                                                          const DirectX::XMFLOAT3 &size) {

	if (settings.shapeType != PhysicsShapeType::TriangleMesh) {

		return CreateGeometry(settings.shapeType, size);

	}
	if (settings.triangleMesh == nullptr || !std::isfinite(size.x) || !std::isfinite(size.y) ||
	    !std::isfinite(size.z) || size.x <= 0.0f || size.y <= 0.0f || size.z <= 0.0f) {

		throw std::invalid_argument("MeshColliderには三角形データと正の有限な倍率を指定してください。");

	}

	// 読み込み時の軸変換で三角形の向きが反転しても当たるよう、両面で判定する。
	return physx::PxGeometryHolder(
	    physx::PxTriangleMeshGeometry(&GetTriangleMesh(*settings.triangleMesh), physx::PxMeshScale(physx::PxVec3(size.x, size.y, size.z)),
	                                  physx::PxMeshGeometryFlag::eDOUBLE_SIDED));

}

/// <summary>
/// 三角形DataをCookingしたPhysX Meshを取得する。同じDataは一度だけCookingする。
/// </summary>
/// <param name="data">MeshColliderの三角形Data</param>
/// <returns>Physicsが所有するTriangle Mesh</returns>
physx::PxTriangleMesh &PhysicsSystem::GetTriangleMesh(const PhysicsTriangleMeshData &data) {

	const auto found = m_triangleMeshes.find(&data);
	if (found != m_triangleMeshes.end()) {

		return *found->second;

	}
	if (data.positions.empty() || data.indices.empty() || data.indices.size() % 3 != 0) {

		throw std::invalid_argument("MeshColliderの三角形データが空か、頂点Indexの数が3の倍数ではありません。");

	}

	// 頂点とIndexをそのまま渡し、PhysXの実行時Cookingで判定用の構造を作る。
	physx::PxTriangleMeshDesc description;
	description.points.count = static_cast<physx::PxU32>(data.positions.size());
	description.points.stride = sizeof(DirectX::XMFLOAT3);
	description.points.data = data.positions.data();
	description.triangles.count = static_cast<physx::PxU32>(data.indices.size() / 3);
	description.triangles.stride = sizeof(std::uint32_t) * 3;
	description.triangles.data = data.indices.data();
	if (!description.isValid()) {

		throw std::invalid_argument("MeshColliderの三角形データがPhysXの条件を満たしていません。");

	}
	const physx::PxCookingParams cookingParams(m_physics->getTolerancesScale());
	physx::PxTriangleMeshCookingResult::Enum result = physx::PxTriangleMeshCookingResult::eSUCCESS;
	physx::PxTriangleMesh *mesh =
	    PxCreateTriangleMesh(cookingParams, description, m_physics->getPhysicsInsertionCallback(), &result);
	if (mesh == nullptr) {

		throw std::runtime_error("MeshColliderの三角形メッシュをPhysXへ変換できませんでした。");

	}
	m_triangleMeshes.emplace(&data, mesh);
	return *mesh;

}

/// <summary>
/// Actorを維持したまま形状の寸法を更新する。
/// </summary>
/// <param name="handle">更新するBody</param>
/// <param name="size">正の有限な全寸法</param>
void PhysicsSystem::ResizeBody(BodyHandle handle, const DirectX::XMFLOAT3 &size) {

	// Scaleの符号反転と、寸法そのものの負値を区別する。
	if (!std::isfinite(size.x) || !std::isfinite(size.y) || !std::isfinite(size.z) || size.x <= 0.0f ||
	    size.y <= 0.0f || size.z <= 0.0f) {

		throw std::invalid_argument("物理ボディの大きさには正の有限値を指定してください。");

	}
	Body &body = GetBody(handle);
	PhysicsSettings settings = body.settings;
	settings.size = size;
	const auto geometry = CreateBodyGeometry(settings, CalculateScaledShapeSize(*body.transform, settings));
	physx::PxShape *shape = nullptr;
	body.actor->getShapes(&shape, 1);
	shape->setGeometry(geometry.any());
	body.settings.size = size;
	if (body.settings.bodyType == PhysicsBodyType::Dynamic) {

		physx::PxRigidBodyExt::updateMassAndInertia(*body.actor->is<physx::PxRigidDynamic>(), body.settings.density);

	}

}

/// <summary>
/// 形の大きさに物体の拡大率を掛けた大きさを返す。
/// </summary>
/// <param name="transform">大きさを掛けるTransform</param>
/// <param name="settings">形の種類と大きさを持つ物体の設定</param>
/// <returns>大きさを掛けた形の寸法</returns>
DirectX::XMFLOAT3 PhysicsSystem::CalculateScaledShapeSize(const Transform &transform,
                                                          const PhysicsSettings &settings) const {

	return {std::abs(settings.size.x * transform.scale.x), std::abs(settings.size.y * transform.scale.y),
	        std::abs(settings.size.z * transform.scale.z)};

}

/// <summary>
/// 設定に合う形（箱・球・Capsule・Mesh）を作る。
/// </summary>
/// <param name="transform">大きさを掛けるTransform</param>
/// <param name="settings">形の種類と大きさを持つ物体の設定</param>
/// <param name="actor">操作対象PhysX Actor</param>
/// <returns>作ったPhysXの形</returns>
physx::PxShape *PhysicsSystem::CreateShape(const Transform &transform, const PhysicsSettings &settings,
                                           physx::PxRigidActor &actor) {

	physx::PxMaterial *material =
	    m_physics->createMaterial(settings.staticFriction, settings.dynamicFriction, settings.restitution);
	if (material == nullptr) {

		throw std::runtime_error("PhysXのマテリアルの作成に失敗しました。");

	}

	physx::PxShape *shape = nullptr;
	const DirectX::XMFLOAT3 scaledSize = CalculateScaledShapeSize(transform, settings);
	try {

		const auto geometry = CreateBodyGeometry(settings, scaledSize);
		shape = m_physics->createShape(geometry.any(), *material);
		if (shape != nullptr &&
		    (settings.shapeType == PhysicsShapeType::Capsule || settings.shapeType == PhysicsShapeType::Cylinder)) {

			// CapsuleとCylinderのNative軸Xを公開形状の軸Yへ揃える。
			shape->setLocalPose(physx::PxTransform(physx::PxQuat(physx::PxHalfPi, physx::PxVec3(0.0f, 0.0f, 1.0f))));

		}

	} catch (...) {

		material->release();
		throw;

	}
	material->release();

	if (shape == nullptr) {

		throw std::runtime_error("PhysXの形状の作成に失敗しました。");

	}

	const float minimumSize = std::min(scaledSize.x, std::min(scaledSize.y, scaledSize.z));
	const float contactOffset = std::clamp(minimumSize * PhysicsContactOffsetSizeScale, PhysicsMinimumContactOffset,
	                                       PhysicsMaximumContactOffset);
	shape->setRestOffset(0.0f);
	shape->setContactOffset(contactOffset);

	shape->setSimulationFilterData(physx::PxFilterData(settings.collisionLayer, settings.collisionMask,
	                                                   settings.collisionId, settings.ignoredCollisionIds));
	shape->setQueryFilterData(physx::PxFilterData(settings.collisionLayer, settings.collisionMask, settings.collisionId,
	                                              settings.ignoredCollisionIds));

	if (!actor.attachShape(*shape)) {

		shape->release();
		throw std::runtime_error("PhysXの形状の取り付けに失敗しました。");

	}

	return shape;

}
