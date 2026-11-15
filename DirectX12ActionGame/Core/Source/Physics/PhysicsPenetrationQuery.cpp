#include "pch.h"

#include "PhysicsPenetrationQuery.h"
#include "PhysicsQueryFilter.h"

namespace {

/// <summary>
/// 重なった形状を一定数ずつ受け取り、PhysXの解消方向を呼出側の配列へ書く。
/// </summary>
class CapsulePenetrationCollector final : public physx::PxOverlapCallback,
    public physx::immediate::PxContactRecorder, public physx::PxCacheAllocator {
public:
	/// <summary>
	/// 問い合わせ中だけ有効なカプセルと出力領域を借りる。
	/// </summary>
	/// <param name="geometry">調べるカプセル</param>
	/// <param name="pose">カプセルのWorld姿勢</param>
	/// <param name="hits">結果の書き込み先</param>
	CapsulePenetrationCollector(const physx::PxCapsuleGeometry &geometry, const physx::PxTransform &pose,
		std::span<CorePhysicsPenetration> hits)
		: physx::PxOverlapCallback(m_buffer.data(), 32),
		  m_geometry(geometry), m_pose(pose), m_hits(hits) {

	}
	/// <summary>
	/// 問い合わせ中だけ使った追加の接触キャッシュを解放する。
	/// </summary>
	~CapsulePenetrationCollector() override {

		for (void *allocation : m_allocations) {

			m_allocator.deallocate(allocation);

		}

	}
	/// <summary>
	/// 重なりを解消できる接触面の総数を返す。
	/// </summary>
	/// <returns>出力容量で打ち切らない総数</returns>
	[[nodiscard]] std::uint32_t Count() const {

		return m_count;

	}
	/// <summary>
	/// 候補ごとに解消方向を求め、次の候補の検索を続ける。
	/// </summary>
	/// <param name="buffer">今回の候補</param>
	/// <param name="count">候補数</param>
	/// <returns>常にtrue。結果容量を超えても総数を数える</returns>
	physx::PxAgain processTouches(const physx::PxOverlapHit *buffer, physx::PxU32 count) override {

		for (physx::PxU32 i = 0; i < count; ++i) {

			const auto &hit = buffer[i];
			m_cacheUsed = 0;
			m_currentShape = hit.shape;
			m_currentActor = hit.actor;
			const physx::PxGeometry *source = &m_geometry;
			const physx::PxGeometry *target = &hit.shape->getGeometry();
			const auto pose = hit.actor->getGlobalPose() * hit.shape->getLocalPose();
			physx::PxVec3 direction;
			float depth = 0.0f;
			if (physx::PxGeometryQuery::computePenetration(direction, depth, m_geometry, m_pose, *target, pose)
			    && depth > 0.0f) {

				Append(direction, depth, m_pose.p, true);

			}
			physx::PxCache cache;
			// Mesh全体の最短解消方向だけでは床の裏面が壁を隠すため、接触面を個別に返す。
			if (!physx::immediate::PxGenerateContacts(&source, &target, &m_pose, &pose, &cache, 1, *this,
					0.001f, 0.001f, 1.0f, *this)) {

				throw std::runtime_error("カプセルと地形の接触面を取得できませんでした。");

			}

		}
		return true;

	}

	/// <summary>
	/// 接触面の法線と負の離隔距離を、押し戻しの方向と深さとして返す。
	/// </summary>
	/// <param name="contacts">今回求めた接触面</param>
	/// <param name="count">接触面数</param>
	/// <param name="index">単一ペアなので常に0</param>
	/// <returns>常にtrue。出力領域の容量を超えても数え続ける</returns>
	bool recordContacts(const physx::PxContactPoint *contacts, physx::PxU32 count, physx::PxU32 index) override {

		(void)index;
		for (physx::PxU32 i = 0; i < count; ++i) {

			const auto &contact = contacts[i];
			if (contact.separation >= 0.0f) {

				continue;

			}
			Append(contact.normal, -contact.separation, contact.point, false);

		}
		return true;

	}
	/// <summary>
	/// 接触計算が使う一時キャッシュを16byte境界で確保する。
	/// </summary>
	/// <param name="bytes">要求されたbyte数</param>
	/// <returns>問い合わせ終了まで有効な領域</returns>
	physx::PxU8 *allocateCacheData(physx::PxU32 bytes) override {

		const std::size_t alignedBytes = (static_cast<std::size_t>(bytes) + 15) & ~std::size_t(15);
		if (alignedBytes <= m_cache.size() - m_cacheUsed) {

			auto *result = m_cache.data() + m_cacheUsed;
			m_cacheUsed += alignedBytes;
			return result;

		}
		// 複雑な接触で作業領域を超えた時だけ、PhysXのAllocatorから追加する。
		m_allocations.push_back(nullptr);
		m_allocations.back() = m_allocator.allocate(bytes, "CapsulePenetration", __FILE__, __LINE__);
		if (m_allocations.back() == nullptr) {

			throw std::bad_alloc();

		}
		return static_cast<physx::PxU8 *>(m_allocations.back());

	}

private:
	/// <summary>
	/// 解消候補を書き込み、出力容量を超えた場合も総数へ含める。
	/// </summary>
	/// <param name="direction">解消方向</param>
	/// <param name="depth">必要な移動距離</param>
	/// <param name="position">接触面の位置。形状全体の候補ではカプセル中心</param>
	/// <param name="minimumTranslation">形状全体の最小解消量か</param>
	void Append(const physx::PxVec3 &direction, float depth, const physx::PxVec3 &position,
		bool minimumTranslation) {

		if (m_count < m_hits.size()) {

			auto &result = m_hits[m_count];
			result = {};
			result.direction[0] = direction.x;
			result.direction[1] = direction.y;
			result.direction[2] = direction.z;
			result.depth = depth;
			result.position[0] = position.x;
			result.position[1] = position.y;
			result.position[2] = position.z;
			result.minimumTranslation = minimumTranslation ? 1u : 0u;
			result.collisionId = m_currentShape->getQueryFilterData().word2;
			result.userId = static_cast<std::uint64_t>(reinterpret_cast<std::uintptr_t>(m_currentActor->userData));

		}
		++m_count;

	}

	// PhysXの候補を受け取る作業領域。呼出しごとのHeap確保を避ける。
	std::array<physx::PxOverlapHit, 32> m_buffer{};
	// 検査するカプセルを借りる。
	const physx::PxCapsuleGeometry &m_geometry;
	// カプセルの姿勢を借りる。
	const physx::PxTransform &m_pose;
	// 呼出側の結果配列を借りる。
	std::span<CorePhysicsPenetration> m_hits;
	// 容量に関係なく有効な結果の総数を保持する。
	std::uint32_t m_count = 0;
	// 現在の接触面の所有者を借りる。
	const physx::PxRigidActor *m_currentActor = nullptr;
	// 現在の接触面の形状を借りる。
	const physx::PxShape *m_currentShape = nullptr;
	// 通常の接触キャッシュはStack上の領域で処理する。
	alignas(16) std::array<physx::PxU8, 16384> m_cache{};
	// 今回のペアで使ったキャッシュのbyte数。
	std::size_t m_cacheUsed = 0;
	// 予備のキャッシュをPhysXと同じ規則で確保する。
	physx::PxDefaultAllocator m_allocator;
	// 固定領域を超えた追加のキャッシュを終了時に解放するため保持する。
	std::vector<void *> m_allocations;

};

} // namespace

/// <summary>
/// カプセルをSceneへ問い合わせ、重なりを解消する方向と距離を集める。
/// </summary>
/// <param name="scene">問い合わせ先の物理世界</param>
/// <param name="query">カプセルと衝突条件</param>
/// <param name="hits">結果の書き込み先</param>
/// <returns>容量を超えた分も含む結果数</returns>
std::uint32_t QueryCapsulePenetrations(const physx::PxScene &scene, const CorePhysicsCapsuleQuery &query,
	std::span<CorePhysicsPenetration> hits) {

	const physx::PxVec3 point0(query.point0[0], query.point0[1], query.point0[2]);
	const physx::PxVec3 point1(query.point1[0], query.point1[1], query.point1[2]);
	const std::array<std::int32_t, 3> flags = {query.hitStatic, query.hitDynamic, query.hitTriggers};
	const bool invalidFlags = std::any_of(flags.begin(), flags.end(), [](std::int32_t value) {

		return value != 0 && value != 1;

	});
	if (!point0.isFinite() || !point1.isFinite() || !std::isfinite(query.radius) || query.radius <= 0.0f ||
		!(point1 - point0).isFinite() || !std::isfinite((point1 - point0).magnitudeSquared()) ||
		invalidFlags ||
		((query.collisionLayer | query.collisionMask) & ~PhysicsCollisionLayerGameplayMask) != 0) {

		throw std::invalid_argument("カプセルには有限な端点と正の半径、ゲーム用レイヤー、0または1の検索条件を指定してください。");

	}
	if (query.hitStatic == 0 && query.hitDynamic == 0) {

		return 0;

	}
	const auto delta = point1 - point0;
	const float length = delta.magnitude();
	const physx::PxCapsuleGeometry geometry(query.radius, length * 0.5f);
	const physx::PxTransform pose(point0 + delta * 0.5f,
		length > 0.0f ? physx::PxShortestRotation(physx::PxVec3(1, 0, 0), delta / length) : physx::PxQuat(physx::PxIdentity));
	physx::PxQueryFlags queryFlags = physx::PxQueryFlag::ePREFILTER | physx::PxQueryFlag::eDISABLE_HARDCODED_FILTER;
	if (query.hitStatic != 0) {

		queryFlags |= physx::PxQueryFlag::eSTATIC;

	}
	if (query.hitDynamic != 0) {

		queryFlags |= physx::PxQueryFlag::eDYNAMIC;

	}
	const physx::PxQueryFilterData filterData(physx::PxFilterData(query.collisionLayer, query.collisionMask,
		query.collisionId, query.ignoredCollisionIds), queryFlags);
	PhysicsQueryFilter filter(query.hitTriggers != 0, physx::PxQueryHitType::eTOUCH);
	CapsulePenetrationCollector collector(geometry, pose, hits);
	static_cast<void>(scene.overlap(geometry, pose, collector, filterData, &filter));
	return collector.Count();

}

