#include "pch.h"

#include "PhysicsSystem.h"

namespace{

constexpr physx::PxU32 PhysicsWorkerThreadCount = 2;
constexpr double PhysicsFixedDeltaSeconds = 1.0 / 60.0;
constexpr double PhysicsMaximumFrameDeltaSeconds = 0.25;
constexpr float PhysicsStaticFriction = 0.5f;
constexpr float PhysicsDynamicFriction = 0.5f;
constexpr float PhysicsRestitution = 0.1f;

}

PhysicsSystem::~PhysicsSystem(){

	Shutdown();

}

void PhysicsSystem::Initialize(){

	if (m_foundation != nullptr){

		return;

	}

	try{

		m_foundation = PxCreateFoundation(
			PX_PHYSICS_VERSION,
			m_allocator,
			m_errorCallback);
		if (m_foundation == nullptr){

			throw std::runtime_error("Failed to create PhysX Foundation.");

		}

		const physx::PxTolerancesScale tolerancesScale;
		m_physics = PxCreatePhysics(
			PX_PHYSICS_VERSION,
			*m_foundation,
			tolerancesScale,
			true,
			nullptr);
		if (m_physics == nullptr){

			throw std::runtime_error("Failed to create PhysX Physics.");

		}

		m_cpuDispatcher = physx::PxDefaultCpuDispatcherCreate(PhysicsWorkerThreadCount);
		if (m_cpuDispatcher == nullptr){

			throw std::runtime_error("Failed to create PhysX CPU Dispatcher.");

		}

		physx::PxSceneDesc sceneDesc(m_physics->getTolerancesScale());
		sceneDesc.gravity = physx::PxVec3(0.0f, -9.81f, 0.0f);
		sceneDesc.cpuDispatcher = m_cpuDispatcher;
		sceneDesc.filterShader = physx::PxDefaultSimulationFilterShader;
		sceneDesc.simulationEventCallback = this;

		m_scene = m_physics->createScene(sceneDesc);
		if (m_scene == nullptr){

			throw std::runtime_error("Failed to create PhysX Scene.");

		}

		m_material = m_physics->createMaterial(
			PhysicsStaticFriction,
			PhysicsDynamicFriction,
			PhysicsRestitution);
		if (m_material == nullptr){

			throw std::runtime_error("Failed to create PhysX Material.");

		}

	}
	catch (...){

		Shutdown();
		throw;

	}

}

PhysicsSystem::BodyHandle PhysicsSystem::AddBody(
	Transform& transform,
	const PhysicsSettings& settings){

	if (settings.bodyType == PhysicsBodyType::None){

		return InvalidBodyHandle;

	}

	if (m_physics == nullptr || m_scene == nullptr || m_material == nullptr){

		throw std::runtime_error("PhysX must be initialized before adding a body.");

	}

	physx::PxRigidActor* actor = nullptr;
	physx::PxRigidDynamic* dynamicActor = nullptr;
	if (settings.bodyType == PhysicsBodyType::Static){

		actor = m_physics->createRigidStatic(CreatePhysicsTransform(transform));

	}
	else{

		dynamicActor = m_physics->createRigidDynamic(CreatePhysicsTransform(transform));
		actor = dynamicActor;

	}

	if (actor == nullptr){

		throw std::runtime_error("Failed to create PhysX rigid actor.");

	}

	physx::PxShape* shape = nullptr;
	try{

		shape = CreateShape(transform, settings, *actor);

	}
	catch (...){

		actor->release();
		throw;

	}
	shape->release();

	if (dynamicActor != nullptr){

		if (settings.bodyType == PhysicsBodyType::Kinematic){

			dynamicActor->setRigidBodyFlag(
				physx::PxRigidBodyFlag::eKINEMATIC,
				true);

		}
		else if (settings.density <= 0.0f){

			actor->release();
			throw std::runtime_error("PhysX dynamic body density must be greater than zero.");

		}
		else if (!physx::PxRigidBodyExt::updateMassAndInertia(*dynamicActor, settings.density)){

			actor->release();
			throw std::runtime_error("Failed to update PhysX mass and inertia.");

		}

	}

	m_scene->addActor(*actor);
	const BodyHandle handle = static_cast<BodyHandle>(m_bodies.size());
	m_bodies.push_back({ actor, &transform, settings });

	return handle;

}

void PhysicsSystem::SetKinematicTarget(
	BodyHandle handle,
	const Transform& targetTransform){

	Body& body = GetBody(handle);
	if (body.settings.bodyType != PhysicsBodyType::Kinematic){

		throw std::runtime_error("PhysX body is not kinematic.");

	}

	physx::PxRigidDynamic* actor =
		static_cast<physx::PxRigidDynamic*>(body.actor);
	actor->setKinematicTarget(CreatePhysicsTransform(targetTransform));

}

void PhysicsSystem::ResetDynamicBody(
	BodyHandle handle,
	const Transform& resetTransform){

	Body& body = GetBody(handle);
	if (body.settings.bodyType != PhysicsBodyType::Dynamic){

		throw std::runtime_error("PhysX body is not dynamic.");

	}

	physx::PxRigidDynamic* actor =
		static_cast<physx::PxRigidDynamic*>(body.actor);
	actor->setGlobalPose(CreatePhysicsTransform(resetTransform));
	actor->setLinearVelocity(physx::PxVec3(0.0f));
	actor->setAngularVelocity(physx::PxVec3(0.0f));
	actor->clearForce();
	actor->clearTorque();
	actor->wakeUp();

	*body.transform = resetTransform;

}

void PhysicsSystem::GetDebugShapes(
	std::vector<PhysicsDebugShape>& debugShapes) const{

	debugShapes.clear();
	debugShapes.reserve(m_bodies.size());
	for (const Body& body : m_bodies){

		if (!body.settings.debugDraw || body.transform == nullptr){

			continue;

		}

		PhysicsDebugShape debugShape;
		debugShape.transform = *body.transform;
		debugShape.transform.scale = { 1.0f, 1.0f, 1.0f };
		debugShape.shapeType = body.settings.shapeType;
		debugShape.isTrigger = body.settings.isTrigger;

		const DirectX::XMFLOAT3 scaledSize =
			CalculateScaledShapeSize(*body.transform, body.settings);
		if (body.settings.shapeType == PhysicsShapeType::Box){

			debugShape.boxHalfExtents = {
				scaledSize.x * 0.5f,
				scaledSize.y * 0.5f,
				scaledSize.z * 0.5f
			};

		}
		else{

			debugShape.capsuleRadius = std::min(scaledSize.x, scaledSize.z) * 0.5f;
			debugShape.capsuleHalfHeight = scaledSize.y * 0.5f;

		}

		debugShapes.push_back(debugShape);

	}

}

bool PhysicsSystem::IsTriggerOverlapping(
	BodyHandle triggerHandle,
	BodyHandle otherHandle) const{

	const physx::PxActor* triggerActor = GetBody(triggerHandle).actor;
	const physx::PxActor* otherActor = GetBody(otherHandle).actor;

	return std::any_of(
		m_triggerOverlaps.begin(),
		m_triggerOverlaps.end(),
		[triggerActor, otherActor](const TriggerOverlap& overlap){

			return overlap.triggerActor == triggerActor &&
				overlap.otherActor == otherActor;

		});

}

void PhysicsSystem::Update(double deltaSeconds){

	if (m_scene == nullptr){

		return;

	}

	m_accumulatorSeconds += std::min(deltaSeconds, PhysicsMaximumFrameDeltaSeconds);
	while (m_accumulatorSeconds >= PhysicsFixedDeltaSeconds){

		m_scene->simulate(static_cast<float>(PhysicsFixedDeltaSeconds));
		m_scene->fetchResults(true);
		m_accumulatorSeconds -= PhysicsFixedDeltaSeconds;

	}

	SynchronizeMovingBodies();

}

void PhysicsSystem::Shutdown(){

	m_triggerOverlaps.clear();
	for (const Body& body : m_bodies){

		if (body.actor != nullptr){

			body.actor->release();

		}

	}
	m_bodies.clear();

	if (m_material != nullptr){

		m_material->release();
		m_material = nullptr;

	}

	if (m_scene != nullptr){

		m_scene->release();
		m_scene = nullptr;

	}

	if (m_cpuDispatcher != nullptr){

		m_cpuDispatcher->release();
		m_cpuDispatcher = nullptr;

	}

	if (m_physics != nullptr){

		m_physics->release();
		m_physics = nullptr;

	}

	if (m_foundation != nullptr){

		m_foundation->release();
		m_foundation = nullptr;

	}

	m_accumulatorSeconds = 0.0;

}

physx::PxTransform PhysicsSystem::CreatePhysicsTransform(const Transform& transform) const{

	DirectX::XMVECTOR rotationQuaternion;
	if (transform.useQuaternion){

		rotationQuaternion = DirectX::XMLoadFloat4(&transform.rotationQuaternion);

	}
	else{

		rotationQuaternion = DirectX::XMQuaternionRotationRollPitchYaw(
			transform.rotation.x,
			transform.rotation.y,
			transform.rotation.z);

	}

	DirectX::XMFLOAT4 quaternion;
	DirectX::XMStoreFloat4(
		&quaternion,
		DirectX::XMQuaternionNormalize(rotationQuaternion));

	return physx::PxTransform(
		physx::PxVec3(
			transform.position.x,
			transform.position.y,
			transform.position.z),
		physx::PxQuat(
			quaternion.x,
			quaternion.y,
			quaternion.z,
			quaternion.w));

}

DirectX::XMFLOAT3 PhysicsSystem::CalculateScaledShapeSize(
	const Transform& transform,
	const PhysicsSettings& settings) const{

	return {
		std::abs(settings.size.x * transform.scale.x),
		std::abs(settings.size.y * transform.scale.y),
		std::abs(settings.size.z * transform.scale.z)
	};

}

physx::PxShape* PhysicsSystem::CreateShape(
	const Transform& transform,
	const PhysicsSettings& settings,
	physx::PxRigidActor& actor){

	physx::PxShape* shape = nullptr;
	const DirectX::XMFLOAT3 scaledSize = CalculateScaledShapeSize(transform, settings);
	if (settings.shapeType == PhysicsShapeType::Box){

		const physx::PxVec3 halfExtents(
			scaledSize.x * 0.5f,
			scaledSize.y * 0.5f,
			scaledSize.z * 0.5f);
		if (halfExtents.x <= 0.0f ||
			halfExtents.y <= 0.0f ||
			halfExtents.z <= 0.0f){

			throw std::runtime_error("PhysX box scaled size must be greater than zero.");

		}

		shape = m_physics->createShape(
			physx::PxBoxGeometry(halfExtents),
			*m_material);

	}
	else{

		const float radius =
			std::min(scaledSize.x, scaledSize.z) * 0.5f;
		const float halfHeight = scaledSize.y * 0.5f;
		if (radius <= 0.0f || halfHeight <= 0.0f){

			throw std::runtime_error(
				"PhysX capsule scaled size needs a positive radius and cylinder height.");

		}

		shape = m_physics->createShape(
			physx::PxCapsuleGeometry(radius, halfHeight),
			*m_material);
		if (shape != nullptr){

			shape->setLocalPose(physx::PxTransform(
				physx::PxQuat(
					physx::PxHalfPi,
					physx::PxVec3(0.0f, 0.0f, 1.0f))));

		}

	}

	if (shape == nullptr){

		throw std::runtime_error("Failed to create PhysX shape.");

	}

	if (settings.isTrigger){

		shape->setFlag(physx::PxShapeFlag::eSIMULATION_SHAPE, false);
		shape->setFlag(physx::PxShapeFlag::eTRIGGER_SHAPE, true);

	}

	if (!actor.attachShape(*shape)){

		shape->release();
		throw std::runtime_error("Failed to attach PhysX shape.");

	}

	return shape;

}

void PhysicsSystem::SynchronizeMovingBodies(){

	for (const Body& body : m_bodies){

		if (body.settings.bodyType != PhysicsBodyType::Dynamic &&
			body.settings.bodyType != PhysicsBodyType::Kinematic){

			continue;

		}

		const physx::PxTransform pose = body.actor->getGlobalPose();
		body.transform->position = {
			pose.p.x,
			pose.p.y,
			pose.p.z
		};
		body.transform->rotationQuaternion = {
			pose.q.x,
			pose.q.y,
			pose.q.z,
			pose.q.w
		};
		body.transform->useQuaternion = true;

	}

}

const PhysicsSystem::Body& PhysicsSystem::GetBody(BodyHandle handle) const{

	if (handle < 0 || handle >= static_cast<BodyHandle>(m_bodies.size())){

		throw std::runtime_error("Invalid PhysX body handle.");

	}

	return m_bodies[handle];

}

PhysicsSystem::Body& PhysicsSystem::GetBody(BodyHandle handle){

	if (handle < 0 || handle >= static_cast<BodyHandle>(m_bodies.size())){

		throw std::runtime_error("Invalid PhysX body handle.");

	}

	return m_bodies[handle];

}

void PhysicsSystem::onConstraintBreak(
	physx::PxConstraintInfo*,
	physx::PxU32){

}

void PhysicsSystem::onWake(
	physx::PxActor**,
	physx::PxU32){

}

void PhysicsSystem::onSleep(
	physx::PxActor**,
	physx::PxU32){

}

void PhysicsSystem::onContact(
	const physx::PxContactPairHeader&,
	const physx::PxContactPair*,
	physx::PxU32){

}

void PhysicsSystem::onTrigger(
	physx::PxTriggerPair* pairs,
	physx::PxU32 count){

	for (physx::PxU32 pairIndex = 0; pairIndex < count; ++pairIndex){

		const physx::PxTriggerPair& pair = pairs[pairIndex];
		if (pair.flags &
			(physx::PxTriggerPairFlag::eREMOVED_SHAPE_TRIGGER |
				physx::PxTriggerPairFlag::eREMOVED_SHAPE_OTHER)){

			continue;

		}

		const TriggerOverlap overlap = {
			pair.triggerActor,
			pair.otherActor
		};
		if (pair.status & physx::PxPairFlag::eNOTIFY_TOUCH_FOUND){

			const auto iterator = std::find_if(
				m_triggerOverlaps.begin(),
				m_triggerOverlaps.end(),
				[&overlap](const TriggerOverlap& current){

					return current.triggerActor == overlap.triggerActor &&
						current.otherActor == overlap.otherActor;

				});
			if (iterator == m_triggerOverlaps.end()){

				m_triggerOverlaps.push_back(overlap);

			}

		}
		else if (pair.status & physx::PxPairFlag::eNOTIFY_TOUCH_LOST){

			std::erase_if(
				m_triggerOverlaps,
				[&overlap](const TriggerOverlap& current){

					return current.triggerActor == overlap.triggerActor &&
						current.otherActor == overlap.otherActor;

				});

		}

	}

}

void PhysicsSystem::onAdvance(
	const physx::PxRigidBody* const*,
	const physx::PxTransform*,
	physx::PxU32){

}
