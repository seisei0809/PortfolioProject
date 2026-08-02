#pragma once

#include "GameTypes.h"

#include <PxPhysicsAPI.h>

class PhysicsSystem : private physx::PxSimulationEventCallback{

public:
	using BodyHandle = int;
	static constexpr BodyHandle InvalidBodyHandle = -1;

	PhysicsSystem() = default;
	~PhysicsSystem();

	PhysicsSystem(const PhysicsSystem&) = delete;
	PhysicsSystem& operator=(const PhysicsSystem&) = delete;

	void Initialize();
	BodyHandle AddBody(Transform& transform, const PhysicsSettings& settings);
	void SetKinematicTarget(BodyHandle handle, const Transform& targetTransform);
	void ResetDynamicBody(BodyHandle handle, const Transform& resetTransform);
	bool IsTriggerOverlapping(BodyHandle triggerHandle, BodyHandle otherHandle) const;
	void GetDebugShapes(std::vector<PhysicsDebugShape>& debugShapes) const;
	void Update(double deltaSeconds);
	void Shutdown();

private:
	struct Body{

		physx::PxRigidActor* actor = nullptr;
		Transform* transform = nullptr;
		PhysicsSettings settings;

	};

	struct TriggerOverlap{

		const physx::PxActor* triggerActor = nullptr;
		const physx::PxActor* otherActor = nullptr;

	};

	physx::PxTransform CreatePhysicsTransform(const Transform& transform) const;
	DirectX::XMFLOAT3 CalculateScaledShapeSize(
		const Transform& transform,
		const PhysicsSettings& settings) const;
	physx::PxShape* CreateShape(
		const Transform& transform,
		const PhysicsSettings& settings,
		physx::PxRigidActor& actor);
	void SynchronizeMovingBodies();
	const Body& GetBody(BodyHandle handle) const;
	Body& GetBody(BodyHandle handle);

	void onConstraintBreak(
		physx::PxConstraintInfo* constraints,
		physx::PxU32 count) override;
	void onWake(physx::PxActor** actors, physx::PxU32 count) override;
	void onSleep(physx::PxActor** actors, physx::PxU32 count) override;
	void onContact(
		const physx::PxContactPairHeader& pairHeader,
		const physx::PxContactPair* pairs,
		physx::PxU32 pairCount) override;
	void onTrigger(physx::PxTriggerPair* pairs, physx::PxU32 count) override;
	void onAdvance(
		const physx::PxRigidBody* const* bodyBuffer,
		const physx::PxTransform* poseBuffer,
		physx::PxU32 count) override;

	physx::PxDefaultAllocator m_allocator;
	physx::PxDefaultErrorCallback m_errorCallback;
	physx::PxFoundation* m_foundation = nullptr;
	physx::PxPhysics* m_physics = nullptr;
	physx::PxDefaultCpuDispatcher* m_cpuDispatcher = nullptr;
	physx::PxScene* m_scene = nullptr;
	physx::PxMaterial* m_material = nullptr;
	std::vector<Body> m_bodies;
	std::vector<TriggerOverlap> m_triggerOverlaps;
	double m_accumulatorSeconds = 0.0;

};
