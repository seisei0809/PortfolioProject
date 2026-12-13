#include "pch.h"

#include "PhysicsSystem.h"

/// <summary>
/// Transformの位置・回転・形状で剛体を作り、Sceneへ追加する。bodyTypeがNoneなら何も作らない。
/// 作成の途中で失敗した場合は、作りかけの剛体を解放してから例外を投げる。
/// </summary>
/// <param name="transform">剛体の初期位置と形状の大きさ。Simulation後の姿勢の書き込み先として、剛体の削除まで借りる</param>
/// <param name="settings">剛体の種類・形状・衝突・質量の設定</param>
/// <returns>追加した剛体のHandle。作らなかった場合はInvalidBodyHandle</returns>
PhysicsSystem::BodyHandle PhysicsSystem::AddBody(Transform &transform, const PhysicsSettings &settings) {

	if (settings.bodyType == PhysicsBodyType::None) {

		return InvalidBodyHandle;

	}
	ValidateBodySettings(settings);
	if (m_physics == nullptr || m_scene == nullptr) {

		throw std::runtime_error("物体を追加する前にPhysXを初期化してください。");

	}

	PhysXPtr<physx::PxRigidActor> actor(CreateActor(transform, settings));
	CreateShape(transform, settings, *actor)->release();
	if (settings.bodyType != PhysicsBodyType::Static) {

		ConfigureDynamicActor(static_cast<physx::PxRigidDynamic &>(*actor), settings);

	}
	// Dynamic Bodyの質量計算にはSimulation Shapeが必要なので、
	// Trigger / Collision無効化はupdateMassAndInertia完了後に適用する。
	ApplyBodyCollisionSettings(*actor, settings);
	return RegisterBody(actor.release(), transform, settings);

}

/// <summary>
/// 剛体の設定が、PhysXで作れる値かを確かめる。
/// </summary>
/// <param name="settings">確かめる設定</param>
void PhysicsSystem::ValidateBodySettings(const PhysicsSettings &settings) {

	if (settings.gravityScale < 0.0f) {

		throw std::runtime_error("PhysXの重力倍率には0以上を指定してください。");

	}
	if (settings.solverPositionIterations == 0 || settings.solverVelocityIterations == 0) {

		throw std::runtime_error("PhysXのソルバーの反復回数には正の値を指定してください。");

	}
	if (settings.maximumDepenetrationVelocity < 0.0f) {

		throw std::runtime_error("PhysXのめり込みを解消する最大速度には0以上を指定してください。");

	}
	// PhysXの三角形メッシュは動かない物体か、Kinematicでしか衝突できない。
	if (settings.shapeType == PhysicsShapeType::TriangleMesh) {

		if (settings.triangleMesh == nullptr) {

			throw std::invalid_argument("MeshColliderの三角形データを指定してください。");

		}
		if (settings.bodyType == PhysicsBodyType::Dynamic) {

			throw std::invalid_argument("MeshColliderはStaticかKinematicの物体にだけ付けられます。");

		}

	}

}

/// <summary>
/// 種類に合わせて、形状を持たない剛体を作る。StaticならRigidStatic、KinematicとDynamicはRigidDynamic。
/// </summary>
/// <param name="transform">剛体の初期位置</param>
/// <param name="settings">剛体の種類</param>
/// <returns>作った剛体。呼出し側が所有する</returns>
physx::PxRigidActor *PhysicsSystem::CreateActor(const Transform &transform, const PhysicsSettings &settings) const {

	physx::PxRigidActor *actor = nullptr;
	if (settings.bodyType == PhysicsBodyType::Static) {

		actor = m_physics->createRigidStatic(CreatePhysicsTransform(transform));

	} else {

		actor = m_physics->createRigidDynamic(CreatePhysicsTransform(transform));

	}
	if (actor == nullptr) {

		throw std::runtime_error("PhysXの剛体の作成に失敗しました。");

	}
	return actor;

}

/// <summary>
/// 動く剛体へ、Kinematicの指定か質量と慣性、重力・CCD・ソルバーの設定を適用する。
/// </summary>
/// <param name="actor">形状を付けた後の剛体</param>
/// <param name="settings">適用する設定</param>
void PhysicsSystem::ConfigureDynamicActor(physx::PxRigidDynamic &actor, const PhysicsSettings &settings) {

	if (settings.bodyType == PhysicsBodyType::Kinematic) {

		actor.setRigidBodyFlag(physx::PxRigidBodyFlag::eKINEMATIC, true);

	} else if (settings.density <= 0.0f) {

		throw std::runtime_error("PhysXのDynamicの物体の密度には正の値を指定してください。");

	} else if (!physx::PxRigidBodyExt::updateMassAndInertia(actor, settings.density)) {

		throw std::runtime_error("PhysXの質量と慣性の更新に失敗しました。");

	}
	if (settings.disableGravity) {

		actor.setActorFlag(physx::PxActorFlag::eDISABLE_GRAVITY, true);

	}
	if (settings.enableSpeculativeCcd) {

		actor.setRigidBodyFlag(physx::PxRigidBodyFlag::eENABLE_SPECULATIVE_CCD, true);

	}
	actor.setSolverIterationCounts(settings.solverPositionIterations, settings.solverVelocityIterations);
	if (settings.maximumDepenetrationVelocity > 0.0f) {

		actor.setMaxDepenetrationVelocity(settings.maximumDepenetrationVelocity);

	}

}

/// <summary>
/// 剛体をSceneへ追加し、Handleの表へ登録する。前回と今回のSimulation姿勢は現在の姿勢から始める。
/// </summary>
/// <param name="actor">登録する剛体。所有をこの表へ移す</param>
/// <param name="transform">Simulation後の姿勢の書き込み先</param>
/// <param name="settings">剛体の設定</param>
/// <returns>登録した剛体のHandle</returns>
PhysicsSystem::BodyHandle PhysicsSystem::RegisterBody(physx::PxRigidActor *actor, Transform &transform,
                                                      const PhysicsSettings &settings) {

	actor->userData = reinterpret_cast<void *>(static_cast<std::uintptr_t>(settings.userId));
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

/// <summary>
/// 物体を物理世界から外して捨てる。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
void PhysicsSystem::RemoveBody(BodyHandle handle) {

	Body &body = GetBody(handle);
	physx::PxActor *actor = body.actor;
	actor->release();
	body.actor = nullptr;
	body.transform = nullptr;
	body.settings.bodyType = PhysicsBodyType::None;

}

/// <summary>
/// 物体を物理世界へ出す・外す。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="enabled">有効にする場合はtrue</param>
void PhysicsSystem::SetBodyEnabled(BodyHandle handle, bool enabled) {

	Body &body = GetBody(handle);
	if (body.enabled == enabled) {

		return;

	}
	body.enabled = enabled;
	// 静的・Kinematicの物体（地形や被弾判定の箱）は、Simulationを止めるFlagの切り替えで再有効化すると次のStepでPhysXが不正な状態になる。
	// そのため物理世界から外して入れ直す。Dynamicの物体は速度やJointを保つため、Flagで止める。
	if ((body.settings.bodyType == PhysicsBodyType::Static || body.settings.bodyType == PhysicsBodyType::Kinematic) && m_scene != nullptr) {

		if (enabled) {

			m_scene->addActor(*body.actor);

		}
		else {

			m_scene->removeActor(*body.actor);

		}
		return;

	}
	body.actor->setActorFlag(physx::PxActorFlag::eDISABLE_SIMULATION, !enabled);
	if (enabled && m_scene != nullptr) {

		// 再有効化したShapeのCollision Filter Pairを再評価する。
		m_scene->resetFiltering(*body.actor);

	}

}

/// <summary>
/// D6 Sway Jointを生成する。
/// </summary>
/// <param name="parentHandle">Jointでつなぐ親の物体</param>
/// <param name="childHandle">Jointでつなぐ子の物体</param>
/// <param name="driveStiffness">D6 Driveのばね強度</param>
/// <param name="driveDamping">D6 Driveの減衰係数</param>
/// <param name="twistLimit">D6 JointのTwist可動角制限</param>
/// <param name="swingLimit">D6 JointのSwing可動角制限</param>
/// <returns>生成したD6 Sway Jointを返す。</returns>
PhysicsSystem::JointHandle PhysicsSystem::CreateD6SwayJoint(BodyHandle parentHandle, BodyHandle childHandle,
                                                            float driveStiffness, float driveDamping, float twistLimit,
                                                            float swingLimit) {

	Body &parentBody = GetBody(parentHandle);
	Body &childBody = GetBody(childHandle);
	if (parentBody.actor == nullptr || childBody.actor == nullptr) {

		throw std::runtime_error("PhysXの揺れ物ジョイントには有効な剛体が必要です。");

	}

	const physx::PxTransform parentPose = parentBody.actor->getGlobalPose();
	const physx::PxTransform childPose = childBody.actor->getGlobalPose();
	const physx::PxTransform localFrame0 = parentPose.transformInv(childPose);
	const physx::PxTransform localFrame1(physx::PxIdentity);

	physx::PxD6Joint *joint =
	    physx::PxD6JointCreate(*m_physics, parentBody.actor, localFrame0, childBody.actor, localFrame1);
	if (joint == nullptr) {

		throw std::runtime_error("PhysXの揺れ物用D6ジョイントの作成に失敗しました。");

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
	const physx::PxD6JointDrive drive(driveStiffness, driveDamping, PX_MAX_F32, true);
	joint->setDrive(physx::PxD6Drive::eSLERP, drive);
	joint->setDrivePosition(physx::PxTransform(physx::PxIdentity));

	const JointHandle handle = static_cast<JointHandle>(m_joints.size());
	m_joints.push_back(joint);
	return handle;

}

/// <summary>
/// Sway JointのLocal Frameを現在のParent / Child Poseへ合わせる。
/// </summary>
/// <param name="jointHandle">再同期するJoint Handle</param>
/// <param name="parentHandle">親となる剛体のハンドル</param>
/// <param name="childHandle">子となる剛体のハンドル</param>
void PhysicsSystem::ResetSwayJointFrames(JointHandle jointHandle, BodyHandle parentHandle, BodyHandle childHandle) {

	if (jointHandle < 0 || jointHandle >= static_cast<JointHandle>(m_joints.size()) ||
	    m_joints[jointHandle] == nullptr) {

		throw std::runtime_error("PhysXの揺れ物ジョイントハンドルが不正です。");

	}
	Body &parentBody = GetBody(parentHandle);
	Body &childBody = GetBody(childHandle);
	if (parentBody.actor == nullptr || childBody.actor == nullptr) {

		throw std::runtime_error("PhysXの揺れ物ジョイントには有効な剛体が必要です。");

	}
	const physx::PxTransform parentPose = parentBody.actor->getGlobalPose();
	const physx::PxTransform childPose = childBody.actor->getGlobalPose();
	m_joints[jointHandle]->setLocalPose(physx::PxJointActorIndex::eACTOR0, parentPose.transformInv(childPose));
	m_joints[jointHandle]->setLocalPose(physx::PxJointActorIndex::eACTOR1, physx::PxTransform(physx::PxIdentity));

}

/// <summary>
/// 物体同士をつなぐJointを捨てる。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
void PhysicsSystem::RemoveJoint(JointHandle handle) {

	if (handle < 0 || handle >= static_cast<JointHandle>(m_joints.size())) {

		throw std::runtime_error("PhysXのジョイントハンドルが不正です。");

	}
	physx::PxJoint *&joint = m_joints[handle];
	if (joint == nullptr) {

		return;

	}
	joint->release();
	joint = nullptr;

}

/// <summary>
/// 物体の移動と回転の減衰を設定する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="linearDamping">移動の速さの減衰係数</param>
/// <param name="angularDamping">回転の速さの減衰係数</param>
void PhysicsSystem::SetBodyDamping(BodyHandle handle, float linearDamping, float angularDamping) {

	Body &body = GetBody(handle);
	if (body.settings.bodyType != PhysicsBodyType::Dynamic) {

		throw std::runtime_error("PhysXの減衰の指定にはDynamicの物体が必要です。");

	}

	physx::PxRigidDynamic *actor = static_cast<physx::PxRigidDynamic *>(body.actor);
	actor->setLinearDamping(linearDamping);
	actor->setAngularDamping(angularDamping);

}

/// <summary>
/// 物体の位置と向きを直接動かす。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="transform">新しい位置と向き</param>
void PhysicsSystem::SetBodyTransform(BodyHandle handle, const Transform &transform) {

	Body &body = GetBody(handle);
	const physx::PxTransform pose = CreatePhysicsTransform(transform);
	body.actor->setGlobalPose(pose);
	body.previousSimulationPose = pose;
	body.currentSimulationPose = pose;
	body.previousKinematicTarget = pose;
	body.pendingKinematicTarget = pose;
	body.hasPendingKinematicTarget = false;
	*body.transform = transform;

}

/// <summary>
/// 親Root座標系の変化をBodyへ剛体変換として適用し、相対PoseとVelocityを維持する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="previousRootTransform">変化前の親Root Transform</param>
/// <param name="currentRootTransform">変化後の親Root Transform</param>
void PhysicsSystem::RebaseBody(BodyHandle handle, const Transform &previousRootTransform,
                               const Transform &currentRootTransform) {

	Body &body = GetBody(handle);
	const physx::PxTransform previousRootPose = CreatePhysicsTransform(previousRootTransform);
	const physx::PxTransform currentRootPose = CreatePhysicsTransform(currentRootTransform);
	const physx::PxTransform bodyPose = body.actor->getGlobalPose();
	const physx::PxTransform relativePose = previousRootPose.transformInv(bodyPose);
	const physx::PxTransform rebasedPose = currentRootPose.transform(relativePose);

	if (body.settings.bodyType == PhysicsBodyType::Dynamic) {

		physx::PxRigidDynamic *actor = static_cast<physx::PxRigidDynamic *>(body.actor);
		const physx::PxVec3 localLinearVelocity = previousRootPose.q.rotateInv(actor->getLinearVelocity());
		const physx::PxVec3 localAngularVelocity = previousRootPose.q.rotateInv(actor->getAngularVelocity());
		actor->setGlobalPose(rebasedPose);
		actor->setLinearVelocity(currentRootPose.q.rotate(localLinearVelocity));
		actor->setAngularVelocity(currentRootPose.q.rotate(localAngularVelocity));

	} else {

		body.actor->setGlobalPose(rebasedPose);

	}

	body.previousSimulationPose = rebasedPose;
	body.currentSimulationPose = rebasedPose;
	body.previousKinematicTarget = rebasedPose;
	body.pendingKinematicTarget = rebasedPose;
	body.hasPendingKinematicTarget = false;
	body.transform->position = {rebasedPose.p.x, rebasedPose.p.y, rebasedPose.p.z};
	body.transform->rotationQuaternion = {rebasedPose.q.x, rebasedPose.q.y, rebasedPose.q.z, rebasedPose.q.w};
	body.transform->useQuaternion = true;

}

/// <summary>
/// Gameが動かす物体の、次の更新での目標の姿勢を設定する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="targetTransform">次のStepで向かう位置と向き</param>
void PhysicsSystem::SetKinematicTarget(BodyHandle handle, const Transform &targetTransform) {

	Body &body = GetBody(handle);
	if (body.settings.bodyType != PhysicsBodyType::Kinematic) {

		throw std::runtime_error("PhysXの物体はKinematicではありません。");

	}

	body.pendingKinematicTarget = CreatePhysicsTransform(targetTransform);
	body.hasPendingKinematicTarget = true;

}

/// <summary>
/// Dynamic Bodyを初期状態へ戻す。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="resetTransform">Dynamic BodyをTeleportで戻すTransform</param>
void PhysicsSystem::ResetDynamicBody(BodyHandle handle, const Transform &resetTransform) {

	Body &body = GetBody(handle);
	if (body.settings.bodyType != PhysicsBodyType::Dynamic) {

		throw std::runtime_error("PhysXの物体はDynamicではありません。");

	}

	physx::PxRigidDynamic *actor = static_cast<physx::PxRigidDynamic *>(body.actor);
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

/// <summary>
/// 物体の速度を設定する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="velocity">設定する速度（m/秒）</param>
void PhysicsSystem::SetLinearVelocity(BodyHandle handle, const DirectX::XMFLOAT3 &velocity) {

	Body &body = GetBody(handle);
	if (body.settings.bodyType != PhysicsBodyType::Dynamic) {

		throw std::runtime_error("PhysXの直線速度の指定にはDynamicの物体が必要です。");

	}
	physx::PxRigidDynamic *actor = static_cast<physx::PxRigidDynamic *>(body.actor);
	actor->setLinearVelocity(physx::PxVec3(velocity.x, velocity.y, velocity.z));
	actor->wakeUp();

}

/// <summary>
/// 物体の速度を返す。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <returns>今の速度（m/秒）</returns>
DirectX::XMFLOAT3 PhysicsSystem::GetLinearVelocity(BodyHandle handle) const {

	const Body &body = GetBody(handle);
	if (body.settings.bodyType != PhysicsBodyType::Dynamic) {

		throw std::runtime_error("PhysXの直線速度の指定にはDynamicの物体が必要です。");

	}
	const physx::PxRigidDynamic *actor = static_cast<const physx::PxRigidDynamic *>(body.actor);
	const physx::PxVec3 velocity = actor->getLinearVelocity();
	return {velocity.x, velocity.y, velocity.z};

}

/// <summary>
/// 物体の回転の速さを設定する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="velocity">設定する角速度（ラジアン/秒）</param>
void PhysicsSystem::SetAngularVelocity(BodyHandle handle, const DirectX::XMFLOAT3 &velocity) {

	Body &body = GetBody(handle);
	if (body.settings.bodyType != PhysicsBodyType::Dynamic) {

		throw std::runtime_error("PhysXの角速度の指定にはDynamicの物体が必要です。");

	}
	physx::PxRigidDynamic *actor = static_cast<physx::PxRigidDynamic *>(body.actor);
	actor->setAngularVelocity(physx::PxVec3(velocity.x, velocity.y, velocity.z));
	actor->wakeUp();

}

/// <summary>
/// 物体の回転の速さを返す。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <returns>現在状態から求めた角速度を返す。</returns>
DirectX::XMFLOAT3 PhysicsSystem::GetAngularVelocity(BodyHandle handle) const {

	const Body &body = GetBody(handle);
	if (body.settings.bodyType != PhysicsBodyType::Dynamic) {

		throw std::runtime_error("PhysXの角速度の指定にはDynamicの物体が必要です。");

	}
	const physx::PxRigidDynamic *actor = static_cast<const physx::PxRigidDynamic *>(body.actor);
	const physx::PxVec3 velocity = actor->getAngularVelocity();
	return {velocity.x, velocity.y, velocity.z};

}

/// <summary>
/// 物体へ瞬間的な力を加える。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="impulse">Dynamic Bodyへ加えるImpulse</param>
void PhysicsSystem::AddImpulse(BodyHandle handle, const DirectX::XMFLOAT3 &impulse) {

	Body &body = GetBody(handle);
	if (body.settings.bodyType != PhysicsBodyType::Dynamic) {

		throw std::runtime_error("PhysXの衝撃の適用にはDynamicの物体が必要です。");

	}
	physx::PxRigidDynamic *actor = static_cast<physx::PxRigidDynamic *>(body.actor);
	actor->addForce(physx::PxVec3(impulse.x, impulse.y, impulse.z), physx::PxForceMode::eIMPULSE);
	actor->wakeUp();

}

/// <summary>
/// 位置と回転を、PhysXの姿勢へ変換する。
/// </summary>
/// <param name="transform">PhysXの姿勢へ変える位置と向き</param>
/// <returns>PhysXの姿勢</returns>
physx::PxTransform PhysicsSystem::CreatePhysicsTransform(const Transform &transform) const {

	DirectX::XMVECTOR rotationQuaternion;
	if (transform.useQuaternion) {

		rotationQuaternion = DirectX::XMLoadFloat4(&transform.rotationQuaternion);

	} else {

		rotationQuaternion =
		    DirectX::XMQuaternionRotationRollPitchYaw(transform.rotation.x, transform.rotation.y, transform.rotation.z);

	}

	DirectX::XMFLOAT4 quaternion;
	DirectX::XMStoreFloat4(&quaternion, DirectX::XMQuaternionNormalize(rotationQuaternion));

	return physx::PxTransform(physx::PxVec3(transform.position.x, transform.position.y, transform.position.z),
	                          physx::PxQuat(quaternion.x, quaternion.y, quaternion.z, quaternion.w));

}

/// <summary>
/// 形へ衝突の層・重なりだけの判定・先読みの衝突判定を設定する。
/// </summary>
/// <param name="actor">操作対象PhysX Actor</param>
/// <param name="settings">衝突のレイヤー・摩擦などを持つ物体の設定</param>
void PhysicsSystem::ApplyBodyCollisionSettings(physx::PxRigidActor &actor, const PhysicsSettings &settings) {

	// Shapeは質量計算まで通常Simulation Shapeとして保持し、
	// その後でGameplay設定に合わせてSimulation / Trigger参加を切り替える。
	physx::PxU32 shapeCount = actor.getNbShapes();
	if (shapeCount == 0) {

		return;

	}

	std::vector<physx::PxShape *> shapes(shapeCount);
	shapeCount = actor.getShapes(shapes.data(), shapeCount);
	for (physx::PxU32 shapeIndex = 0; shapeIndex < shapeCount; ++shapeIndex) {

		physx::PxShape *shape = shapes[shapeIndex];
		if (shape == nullptr) {

			continue;

		}
		if (settings.disableCollision) {

			shape->setFlag(physx::PxShapeFlag::eSIMULATION_SHAPE, false);
			shape->setFlag(physx::PxShapeFlag::eTRIGGER_SHAPE, false);
			shape->setFlag(physx::PxShapeFlag::eSCENE_QUERY_SHAPE, false);

		} else if (settings.isTrigger) {

			shape->setFlag(physx::PxShapeFlag::eSIMULATION_SHAPE, false);
			shape->setFlag(physx::PxShapeFlag::eTRIGGER_SHAPE, true);
			shape->setFlag(physx::PxShapeFlag::eSCENE_QUERY_SHAPE, true);

		} else {

			shape->setFlag(physx::PxShapeFlag::eSCENE_QUERY_SHAPE, true);

		}

	}

}
