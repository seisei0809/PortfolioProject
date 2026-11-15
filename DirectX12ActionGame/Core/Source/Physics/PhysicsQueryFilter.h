#pragma once

/// <summary>
/// 形状の問い合わせへSimulationと同じLayer / Mask / Ignore ID規則を適用する。
/// </summary>
class PhysicsQueryFilter final : public physx::PxQueryFilterCallback {
public:
	/// <summary>
	/// Triggerを含めるかと、命中を返す方法を受け取る。
	/// </summary>
	/// <param name="hitTriggers">Trigger ShapeをHit対象に含める場合はtrue</param>
	/// <param name="hitType">RayはBlocking、OverlapはTouchとして返す</param>
	explicit PhysicsQueryFilter(bool hitTriggers, physx::PxQueryHitType::Enum hitType = physx::PxQueryHitType::eBLOCK)
	    : m_hitTriggers(hitTriggers), m_hitType(hitType) {

	}
	/// <summary>
	/// Exact Intersection Test前にShapeをFilterする。
	/// </summary>
	physx::PxQueryHitType::Enum preFilter(const physx::PxFilterData &filterData, const physx::PxShape *shape,
	                                      const physx::PxRigidActor *actor, physx::PxHitFlags &queryFlags) override {

		(void)queryFlags;
		if (shape == nullptr || actor == nullptr ||
		    actor->getActorFlags().isSet(physx::PxActorFlag::eDISABLE_SIMULATION)) {

			return physx::PxQueryHitType::eNONE;

		}
		if (!m_hitTriggers && shape->getFlags().isSet(physx::PxShapeFlag::eTRIGGER_SHAPE)) {

			return physx::PxQueryHitType::eNONE;

		}

		const physx::PxFilterData shapeData = shape->getQueryFilterData();
		const bool layerMatches =
		    (filterData.word0 & shapeData.word1) != 0 && (shapeData.word0 & filterData.word1) != 0;
		const bool pairIsIgnored =
		    (filterData.word3 & shapeData.word2) != 0 || (shapeData.word3 & filterData.word2) != 0;
		return layerMatches && !pairIsIgnored ? m_hitType : physx::PxQueryHitType::eNONE;

	}
	/// <summary>
	/// Post Filterでは、指定された命中の返し方を維持する。
	/// </summary>
	physx::PxQueryHitType::Enum postFilter(const physx::PxFilterData &filterData, const physx::PxQueryHit &hit,
	                                       const physx::PxShape *shape, const physx::PxRigidActor *actor) override {

		(void)filterData;
		(void)hit;
		(void)shape;
		(void)actor;
		return m_hitType;

	}

private:
	// Trigger ShapeをHit対象に含める場合はtrue。
	bool m_hitTriggers = false;
	// 1件で止めるRayと全件を調べるOverlapの返し方。
	physx::PxQueryHitType::Enum m_hitType;

};

