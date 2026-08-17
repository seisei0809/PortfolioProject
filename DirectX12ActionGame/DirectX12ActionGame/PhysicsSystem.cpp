#include "pch.h"

#include "PhysicsSystem.h"

namespace{

constexpr physx::PxU32 PhysicsWorkerThreadCount = 2;
constexpr double PhysicsMaximumFrameDeltaSeconds = 0.25;
constexpr float PhysicsStaticFriction = 0.5f;
constexpr float PhysicsDynamicFriction = 0.5f;
constexpr float PhysicsRestitution = 0.1f;
constexpr float PhysicsContactOffsetSizeScale = 0.1f;
constexpr float PhysicsMinimumContactOffset = 0.001f;
constexpr float PhysicsMaximumContactOffset = 0.02f;

physx::PxTransform InterpolatePhysicsTransform(
	const physx::PxTransform& start,
	const physx::PxTransform& end,
	float amount){

	const float clampedAmount = std::clamp(amount, 0.0f, 1.0f);
	return physx::PxTransform(
		start.p + (end.p - start.p) * clampedAmount,
		physx::PxSlerp(clampedAmount, start.q, end.q));

}

physx::PxFilterFlags PhysicsSimulationFilterShader(
	physx::PxFilterObjectAttributes attributes0,
	physx::PxFilterData filterData0,
	physx::PxFilterObjectAttributes attributes1,
	physx::PxFilterData filterData1,
	physx::PxPairFlags& pairFlags,
	const void*,
	physx::PxU32){

	const bool layerMatches =
		(filterData0.word0 & filterData1.word1) != 0 &&
		(filterData1.word0 & filterData0.word1) != 0;
	const bool pairIsIgnored =
		(filterData0.word3 & filterData1.word2) != 0 ||
		(filterData1.word3 & filterData0.word2) != 0;
	if (!layerMatches || pairIsIgnored){

		return physx::PxFilterFlag::eSUPPRESS;

	}

	if (physx::PxFilterObjectIsTrigger(attributes0) ||
		physx::PxFilterObjectIsTrigger(attributes1)){

		pairFlags = physx::PxPairFlag::eTRIGGER_DEFAULT;

	}
	else{

		pairFlags = physx::PxPairFlag::eCONTACT_DEFAULT;

	}

	return physx::PxFilterFlag::eDEFAULT;

}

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
		sceneDesc.filterShader = PhysicsSimulationFilterShader;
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
	if (settings.gravityScale < 0.0f){

		throw std::runtime_error("PhysX gravity scale must be zero or greater.");

	}
	if (settings.solverPositionIterations == 0 ||
		settings.solverVelocityIterations == 0){

		throw std::runtime_error("PhysX solver iteration counts must be greater than zero.");

	}
	if (settings.maximumDepenetrationVelocity < 0.0f){

		throw std::runtime_error(
			"PhysX maximum depenetration velocity must be zero or greater.");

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

		if (settings.disableGravity){

			dynamicActor->setActorFlag(physx::PxActorFlag::eDISABLE_GRAVITY, true);

		}
		if (settings.enableSpeculativeCcd){

			dynamicActor->setRigidBodyFlag(
				physx::PxRigidBodyFlag::eENABLE_SPECULATIVE_CCD,
				true);

		}

		dynamicActor->setSolverIterationCounts(
			settings.solverPositionIterations,
			settings.solverVelocityIterations);
		if (settings.maximumDepenetrationVelocity > 0.0f){

			dynamicActor->setMaxDepenetrationVelocity(
				settings.maximumDepenetrationVelocity);

		}

	}

	// 質量計算のあとに接触を切る。先に切ると updateMassAndInertia が失敗する。
	if (settings.disableCollision && !settings.isTrigger){

		DisableBodyCollision(*actor);

	}

	m_scene->addActor(*actor);
	const BodyHandle handle = static_cast<BodyHandle>(m_bodies.size());
	Body body;
	body.actor = actor;
	body.transform = &transform;
	body.settings = settings;
	body.previousSimulationPose = actor->getGlobalPose();
	body.currentSimulationPose = actor->getGlobalPose();
	body.previousKinematicTarget = actor->getGlobalPose();
	body.pendingKinematicTarget = actor->getGlobalPose();
	m_bodies.push_back(body);

	return handle;

}

PhysicsSystem::JointHandle PhysicsSystem::CreateD6SwayJoint(
	BodyHandle parentHandle,
	BodyHandle childHandle,
	float driveStiffness,
	float driveDamping,
	float twistLimit,
	float swingLimit){

	Body& parentBody = GetBody(parentHandle);
	Body& childBody = GetBody(childHandle);
	if (parentBody.actor == nullptr || childBody.actor == nullptr){

		throw std::runtime_error("PhysX sway joint needs valid actors.");

	}

	const physx::PxTransform parentPose = parentBody.actor->getGlobalPose();
	const physx::PxTransform childPose = childBody.actor->getGlobalPose();
	const physx::PxTransform localFrame0 = parentPose.transformInv(childPose);
	const physx::PxTransform localFrame1(physx::PxIdentity);

	physx::PxD6Joint* joint = physx::PxD6JointCreate(
		*m_physics,
		parentBody.actor,
		localFrame0,
		childBody.actor,
		localFrame1);
	if (joint == nullptr){

		throw std::runtime_error("Failed to create PhysX D6 sway joint.");

	}

	joint->setMotion(physx::PxD6Axis::eX, physx::PxD6Motion::eLOCKED);
	joint->setMotion(physx::PxD6Axis::eY, physx::PxD6Motion::eLOCKED);
	joint->setMotion(physx::PxD6Axis::eZ, physx::PxD6Motion::eLOCKED);
	joint->setMotion(physx::PxD6Axis::eTWIST, physx::PxD6Motion::eLIMITED);
	joint->setMotion(physx::PxD6Axis::eSWING1, physx::PxD6Motion::eLIMITED);
	joint->setMotion(physx::PxD6Axis::eSWING2, physx::PxD6Motion::eLIMITED);

	const physx::PxJointAngularLimitPair twistLimitPair(-twistLimit, twistLimit);
	joint->setTwistLimit(twistLimitPair);
	joint->setSwingLimit(physx::PxJointLimitCone(swingLimit, swingLimit));

	joint->setAngularDriveConfig(physx::PxD6AngularDriveConfig::eSLERP);
	const physx::PxD6JointDrive drive(
		driveStiffness,
		driveDamping,
		PX_MAX_F32,
		true);
	joint->setDrive(physx::PxD6Drive::eSLERP, drive);
	joint->setDrivePosition(physx::PxTransform(physx::PxIdentity));

	const JointHandle handle = static_cast<JointHandle>(m_joints.size());
	m_joints.push_back(joint);
	return handle;

}

void PhysicsSystem::SetBodyDamping(
	BodyHandle handle,
	float linearDamping,
	float angularDamping){

	Body& body = GetBody(handle);
	if (body.settings.bodyType != PhysicsBodyType::Dynamic){

		throw std::runtime_error("PhysX damping requires a dynamic body.");

	}

	physx::PxRigidDynamic* actor =
		static_cast<physx::PxRigidDynamic*>(body.actor);
	actor->setLinearDamping(linearDamping);
	actor->setAngularDamping(angularDamping);

}

void PhysicsSystem::SetKinematicTarget(
	BodyHandle handle,
	const Transform& targetTransform){

	Body& body = GetBody(handle);
	if (body.settings.bodyType != PhysicsBodyType::Kinematic){

		throw std::runtime_error("PhysX body is not kinematic.");

	}

	body.pendingKinematicTarget = CreatePhysicsTransform(targetTransform);
	body.hasPendingKinematicTarget = true;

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
	const physx::PxTransform resetPose = CreatePhysicsTransform(resetTransform);
	body.previousSimulationPose = resetPose;
	body.currentSimulationPose = resetPose;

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

void PhysicsSystem::ApplyGravityScales(){

	const physx::PxVec3 gravity = m_scene->getGravity();
	for (Body& body : m_bodies){

		if (body.actor == nullptr ||
			body.settings.bodyType != PhysicsBodyType::Dynamic ||
			body.settings.disableGravity ||
			body.settings.gravityScale == 1.0f){

			continue;

		}

		physx::PxRigidDynamic* dynamicActor =
			static_cast<physx::PxRigidDynamic*>(body.actor);
		// 通常重力との差分だけを加え、合計を Gravity * gravityScale にする。
		const physx::PxVec3 gravityCorrection =
			gravity * (body.settings.gravityScale - 1.0f);
		dynamicActor->addForce(
			gravityCorrection,
			physx::PxForceMode::eACCELERATION);

	}

}

void PhysicsSystem::Update(double deltaSeconds, double fixedDeltaSeconds){

	if (m_scene == nullptr || fixedDeltaSeconds <= 0.0){

		return;

	}

	const double frameDeltaSeconds = std::clamp(
		deltaSeconds,
		0.0,
		PhysicsMaximumFrameDeltaSeconds);
	const double accumulatorBeforeFrame = m_accumulatorSeconds;
	m_accumulatorSeconds += frameDeltaSeconds;
	const physx::PxU32 fixedStepCount = static_cast<physx::PxU32>(
		m_accumulatorSeconds / fixedDeltaSeconds);
	for (physx::PxU32 fixedStepIndex = 0;
		fixedStepIndex < fixedStepCount;
		++fixedStepIndex){

		// Render Frame内のFixed Step時刻に合わせてKinematic Targetを補間する。
		const double stepTimeInFrame =
			fixedDeltaSeconds * static_cast<double>(fixedStepIndex + 1) -
			accumulatorBeforeFrame;
		const float kinematicTargetAmount = frameDeltaSeconds > 0.0
			? static_cast<float>(std::clamp(
				stepTimeInFrame / frameDeltaSeconds,
				0.0,
				1.0))
			: 1.0f;
		ApplyKinematicTargets(kinematicTargetAmount);
		ApplyGravityScales();
		m_scene->simulate(static_cast<float>(fixedDeltaSeconds));
		m_scene->fetchResults(true);
		CaptureSimulationPoses();
		m_accumulatorSeconds -= fixedDeltaSeconds;

	}
	for (Body& body : m_bodies){

		if (!body.hasPendingKinematicTarget){

			continue;

		}

		body.previousKinematicTarget = body.pendingKinematicTarget;
		body.hasPendingKinematicTarget = false;

	}

	// 描画時刻を直前と現在のSimulation Poseの間へ置く。
	const float interpolationAmount = static_cast<float>(
		m_accumulatorSeconds / fixedDeltaSeconds);
	SynchronizeMovingBodies(interpolationAmount);

}

void PhysicsSystem::Shutdown(){

	m_triggerOverlaps.clear();
	for (physx::PxJoint* joint : m_joints){

		if (joint != nullptr){

			joint->release();

		}

	}
	m_joints.clear();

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

	const float minimumSize =
		std::min(scaledSize.x, std::min(scaledSize.y, scaledSize.z));
	const float contactOffset = std::clamp(
		minimumSize * PhysicsContactOffsetSizeScale,
		PhysicsMinimumContactOffset,
		PhysicsMaximumContactOffset);
	shape->setRestOffset(0.0f);
	shape->setContactOffset(contactOffset);

	shape->setSimulationFilterData(physx::PxFilterData(
		settings.collisionLayer,
		settings.collisionMask,
		settings.collisionId,
		settings.ignoredCollisionIds));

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

void PhysicsSystem::DisableBodyCollision(physx::PxRigidActor& actor){

	physx::PxU32 shapeCount = actor.getNbShapes();
	if (shapeCount == 0){

		return;

	}

	std::vector<physx::PxShape*> shapes(shapeCount);
	shapeCount = actor.getShapes(shapes.data(), shapeCount);
	for (physx::PxU32 shapeIndex = 0; shapeIndex < shapeCount; ++shapeIndex){

		if (shapes[shapeIndex] != nullptr){

			shapes[shapeIndex]->setFlag(physx::PxShapeFlag::eSIMULATION_SHAPE, false);

		}

	}

}

void PhysicsSystem::ApplyKinematicTargets(float interpolationAmount){

	for (Body& body : m_bodies){

		if (body.settings.bodyType != PhysicsBodyType::Kinematic ||
			!body.hasPendingKinematicTarget){

			continue;

		}

		physx::PxRigidDynamic* actor =
			static_cast<physx::PxRigidDynamic*>(body.actor);
		const physx::PxTransform target = InterpolatePhysicsTransform(
			body.previousKinematicTarget,
			body.pendingKinematicTarget,
			interpolationAmount);
		actor->setKinematicTarget(target);

	}

}

void PhysicsSystem::CaptureSimulationPoses(){

	for (Body& body : m_bodies){

		if (body.settings.bodyType != PhysicsBodyType::Dynamic &&
			body.settings.bodyType != PhysicsBodyType::Kinematic){

			continue;

		}

		body.previousSimulationPose = body.currentSimulationPose;
		body.currentSimulationPose = body.actor->getGlobalPose();

	}

}

void PhysicsSystem::SynchronizeMovingBodies(float interpolationAmount){

	for (const Body& body : m_bodies){

		if (body.settings.bodyType != PhysicsBodyType::Dynamic &&
			body.settings.bodyType != PhysicsBodyType::Kinematic){

			continue;

		}

		const physx::PxTransform pose = InterpolatePhysicsTransform(
			body.previousSimulationPose,
			body.currentSimulationPose,
			interpolationAmount);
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
