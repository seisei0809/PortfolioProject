#include "pch.h"

#include "PhysicsSystem.h"

namespace {

// Simulationに使うWorker Threadの数。
constexpr physx::PxU32 PhysicsWorkerThreadCount = 2;
// 1Frameで進める時間の上限（秒）。止まった後に大量のStepを進めないため。
constexpr double PhysicsMaximumFrameDeltaSeconds = 0.25;
// 接触を早めに検出する距離を、形状の一番短い辺に対して決める倍率。
constexpr float PhysicsContactOffsetSizeScale = 0.1f;
// 接触を早めに検出する距離の下限（m）。
constexpr float PhysicsMinimumContactOffset = 0.001f;
// 接触を早めに検出する距離の上限（m）。
constexpr float PhysicsMaximumContactOffset = 0.02f;

/// <summary>
/// 2つのPhysX PoseをPosition LerpとQuaternion Slerpで補間する。
/// </summary>
/// <param name="start">補間開始Transform</param>
/// <param name="end">補間終了Transform</param>
/// <param name="amount">0〜1へClampして使う補間率</param>
/// <returns>位置を線形補間し、QuaternionをSlerpしたPhysX Transform</returns>
physx::PxTransform InterpolatePhysicsTransform(const physx::PxTransform &start, const physx::PxTransform &end,
                                               float amount) {

	const float clampedAmount = std::clamp(amount, 0.0f, 1.0f);
	return physx::PxTransform(start.p + (end.p - start.p) * clampedAmount,
	                          physx::PxSlerp(clampedAmount, start.q, end.q));

}

/// <summary>
/// Collision Layer / Mask / Ignore IDからPhysX Pair FlagとFilter結果を決める。
/// </summary>
/// <param name="attributes0">1つ目のPhysX Filter Object属性</param>
/// <param name="filterData0">1つ目のCollision Layer / Mask / ID Filter Data</param>
/// <param name="attributes1">2つ目のPhysX Filter Object属性</param>
/// <param name="filterData1">2つ目のCollision Layer / Mask / ID Filter Data</param>
/// <param name="pairFlags">PhysXへ返すContact / Trigger通知Flag</param>
/// <param name="constantBlock">Filter Shaderへ渡された任意定数領域。第32回では使用しない</param>
/// <param name="constantBlockSize">constantBlockのByte数。第32回では使用しない</param>
/// <returns>Layer / Mask / Ignore設定に応じたPhysX Filter結果</returns>
physx::PxFilterFlags PhysicsSimulationFilterShader(physx::PxFilterObjectAttributes attributes0,
                                                   physx::PxFilterData filterData0,
                                                   physx::PxFilterObjectAttributes attributes1,
                                                   physx::PxFilterData filterData1, physx::PxPairFlags &pairFlags,
                                                   const void *constantBlock, physx::PxU32 constantBlockSize) {

	(void)constantBlock;
	(void)constantBlockSize;
	const bool layerMatches =
	    (filterData0.word0 & filterData1.word1) != 0 && (filterData1.word0 & filterData0.word1) != 0;
	const bool pairIsIgnored =
	    (filterData0.word3 & filterData1.word2) != 0 || (filterData1.word3 & filterData0.word2) != 0;
	if (!layerMatches || pairIsIgnored) {

		return physx::PxFilterFlag::eSUPPRESS;

	}

	if (physx::PxFilterObjectIsTrigger(attributes0) || physx::PxFilterObjectIsTrigger(attributes1)) {

		pairFlags = physx::PxPairFlag::eTRIGGER_DEFAULT;

	} else {

		pairFlags = physx::PxPairFlag::eCONTACT_DEFAULT;

	}

	return physx::PxFilterFlag::eDEFAULT;

}

/// <summary>
/// Raycast QueryへSimulationと同じLayer / Mask / Ignore ID規則を適用する。
/// </summary>
class PhysicsRaycastFilter final : public physx::PxQueryFilterCallback {
public:
	/// <summary>
	/// Raycastで当たってよい層と、除く物体を受け取る。
	/// </summary>
	/// <param name="hitTriggers">Trigger ShapeをHit対象に含める場合はtrue</param>
	explicit PhysicsRaycastFilter(bool hitTriggers) : m_hitTriggers(hitTriggers) {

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
		return layerMatches && !pairIsIgnored ? physx::PxQueryHitType::eBLOCK : physx::PxQueryHitType::eNONE;

	}
	/// <summary>
	/// Post Filterは使用せず、Pre FilterのBlocking結果を維持する。
	/// </summary>
	physx::PxQueryHitType::Enum postFilter(const physx::PxFilterData &filterData, const physx::PxQueryHit &hit,
	                                       const physx::PxShape *shape, const physx::PxRigidActor *actor) override {

		(void)filterData;
		(void)hit;
		(void)shape;
		(void)actor;
		return physx::PxQueryHitType::eBLOCK;

	}

private:
	// Trigger ShapeをHit対象に含める場合はtrue。
	bool m_hitTriggers = false;

};

} // namespace

/// <summary>
/// Physics Systemを破棄する。
/// </summary>
PhysicsSystem::~PhysicsSystem() {

	Shutdown();

}

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
/// <param name="gravity">Worldへ適用するGravity Vector</param>
void PhysicsSystem::Initialize(const DirectX::XMFLOAT3 &gravity) {

	if (m_foundation != nullptr) {

		return;

	}

	try {

		m_foundation.reset(PxCreateFoundation(PX_PHYSICS_VERSION, m_allocator, m_errorCallback));
		if (m_foundation == nullptr) {

			throw std::runtime_error("PhysXのFoundationの作成に失敗しました。");

		}

		const physx::PxTolerancesScale tolerancesScale;
		m_physics.reset(PxCreatePhysics(PX_PHYSICS_VERSION, *m_foundation, tolerancesScale, true, nullptr));
		if (m_physics == nullptr) {

			throw std::runtime_error("PhysXのPhysicsの作成に失敗しました。");

		}

		m_cpuDispatcher.reset(physx::PxDefaultCpuDispatcherCreate(PhysicsWorkerThreadCount));
		if (m_cpuDispatcher == nullptr) {

			throw std::runtime_error("PhysXのCPU Dispatcherの作成に失敗しました。");

		}

		physx::PxSceneDesc sceneDesc(m_physics->getTolerancesScale());
		sceneDesc.gravity = physx::PxVec3(gravity.x, gravity.y, gravity.z);
		sceneDesc.cpuDispatcher = m_cpuDispatcher.get();
		sceneDesc.filterShader = PhysicsSimulationFilterShader;
		sceneDesc.simulationEventCallback = this;

		m_scene.reset(m_physics->createScene(sceneDesc));
		if (m_scene == nullptr) {

			throw std::runtime_error("PhysXのシーンの作成に失敗しました。");

		}

	} catch (...) {

		Shutdown();
		throw;

	}

}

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
/// <param name="linearDamping">Linear Velocityへ適用する減衰係数</param>
/// <param name="angularDamping">Angular Velocityへ適用する減衰係数</param>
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
/// <param name="transform">対象Objectへ適用するTransform</param>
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
/// <param name="targetTransform">KinematicまたはSway Bodyへ適用する目標Transform</param>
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
/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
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
/// <returns>現在状態から求めたベクトル値を返す。</returns>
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
/// <param name="velocity">Dynamic Bodyへ適用する角速度</param>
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
/// Debug表示で線を描く物体の形の一覧を返す。
/// </summary>
/// <param name="debugShapes">描画するPhysics Debug Shape一覧</param>
void PhysicsSystem::GetDebugShapes(std::vector<PhysicsDebugShape> &debugShapes) const {

	debugShapes.clear();
	debugShapes.reserve(m_bodies.size());
	for (const Body &body : m_bodies) {

		if (body.actor == nullptr || !body.enabled || !body.settings.debugDraw || body.transform == nullptr) {

			continue;

		}

		PhysicsDebugShape debugShape;
		debugShape.transform = *body.transform;
		debugShape.transform.scale = {1.0f, 1.0f, 1.0f};
		debugShape.shapeType = body.settings.shapeType;
		debugShape.isTrigger = body.settings.isTrigger;

		const DirectX::XMFLOAT3 scaledSize = CalculateScaledShapeSize(*body.transform, body.settings);
		if (body.settings.shapeType == PhysicsShapeType::TriangleMesh) {

			debugShape.triangleMesh = body.settings.triangleMesh.get();
			debugShape.transform.scale = scaledSize;

		} else if (body.settings.shapeType == PhysicsShapeType::Box) {

			debugShape.boxHalfExtents = {scaledSize.x * 0.5f, scaledSize.y * 0.5f, scaledSize.z * 0.5f};

		} else {

			debugShape.capsuleRadius = (body.settings.shapeType == PhysicsShapeType::Sphere
			                                ? std::min({scaledSize.x, scaledSize.y, scaledSize.z})
			                                : std::min(scaledSize.x, scaledSize.z)) *
			                           0.5f;
			debugShape.capsuleHalfHeight = scaledSize.y * 0.5f;

		}

		debugShapes.push_back(debugShape);

	}

}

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
	PhysicsRaycastFilter filter(query.hitTriggers);
	const physx::PxHitFlags hitFlags = physx::PxHitFlag::ePOSITION | physx::PxHitFlag::eNORMAL;
	const bool hasHit = m_scene->raycast(physx::PxVec3(query.origin.x, query.origin.y, query.origin.z), direction,
	                                     query.distance, hitBuffer, hitFlags, filterData, &filter);
	return hasHit && hitBuffer.hasBlock;

}

/// <summary>
/// 重力の倍率が1でない物体へ、通常の重力との差だけ力を加える。
/// </summary>
void PhysicsSystem::ApplyGravityScales() {

	const physx::PxVec3 gravity = m_scene->getGravity();
	for (Body &body : m_bodies) {

		if (body.actor == nullptr || !body.enabled || body.settings.bodyType != PhysicsBodyType::Dynamic ||
		    body.settings.disableGravity || body.settings.gravityScale == 1.0f) {

			continue;

		}

		physx::PxRigidDynamic *dynamicActor = static_cast<physx::PxRigidDynamic *>(body.actor);
		// 通常重力との差分だけを加え、合計を Gravity * gravityScale にする。
		const physx::PxVec3 gravityCorrection = gravity * (body.settings.gravityScale - 1.0f);
		dynamicActor->addForce(gravityCorrection, physx::PxForceMode::eACCELERATION);

	}

}

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
/// <param name="fixedDeltaSeconds">Physics Simulationの固定更新間隔（秒）</param>
void PhysicsSystem::Update(double deltaSeconds, double fixedDeltaSeconds) {

	if (m_scene == nullptr || fixedDeltaSeconds <= 0.0) {

		return;

	}

	const double frameDeltaSeconds = std::clamp(deltaSeconds, 0.0, PhysicsMaximumFrameDeltaSeconds);
	const double accumulatorBeforeFrame = m_accumulatorSeconds;
	m_accumulatorSeconds += frameDeltaSeconds;
	const physx::PxU32 fixedStepCount = static_cast<physx::PxU32>(m_accumulatorSeconds / fixedDeltaSeconds);
	for (physx::PxU32 fixedStepIndex = 0; fixedStepIndex < fixedStepCount; ++fixedStepIndex) {

		// Render Frame内のFixed Step時刻に合わせてKinematic Targetを補間する。
		const double stepTimeInFrame =
		    fixedDeltaSeconds * static_cast<double>(fixedStepIndex + 1) - accumulatorBeforeFrame;
		const float kinematicTargetAmount =
		    frameDeltaSeconds > 0.0 ? static_cast<float>(std::clamp(stepTimeInFrame / frameDeltaSeconds, 0.0, 1.0))
		                            : 1.0f;
		ApplyKinematicTargets(kinematicTargetAmount);
		ApplyGravityScales();
		m_scene->simulate(static_cast<float>(fixedDeltaSeconds));
		m_scene->fetchResults(true);
		CaptureSimulationPoses();
		m_accumulatorSeconds -= fixedDeltaSeconds;

	}
	for (Body &body : m_bodies) {

		if (!body.hasPendingKinematicTarget) {

			continue;

		}

		body.previousKinematicTarget = body.pendingKinematicTarget;
		body.hasPendingKinematicTarget = false;

	}

	// 描画時刻を直前と現在のSimulation Poseの間へ置く。
	const float interpolationAmount = static_cast<float>(m_accumulatorSeconds / fixedDeltaSeconds);
	SynchronizeMovingBodies(interpolationAmount);

}

/// <summary>
/// 所有するResourceを終了処理して解放する。
/// Jointと剛体は形状を参照し、形状はCooking済みのMeshを参照するので、参照する側から順に解放する。
/// Sceneより後にWorker Thread、最後にPhysicsとFoundationを解放する。
/// </summary>
void PhysicsSystem::Shutdown() {

	m_debugLines.clear();
	m_debugDrawEnabled = false;
	ReleaseJoints();
	ReleaseBodies();
	ReleaseTriangleMeshes();
	m_scene.reset();
	m_cpuDispatcher.reset();
	m_physics.reset();
	m_foundation.reset();
	m_accumulatorSeconds = 0.0;

}

/// <summary>
/// 揺れ物のJointをすべて解放する。
/// </summary>
void PhysicsSystem::ReleaseJoints() {

	for (physx::PxJoint *joint : m_joints) {

		if (joint != nullptr) {

			joint->release();

		}

	}
	m_joints.clear();

}

/// <summary>
/// 剛体をすべて解放する。剛体が持つ形状も一緒に解放される。
/// </summary>
void PhysicsSystem::ReleaseBodies() {

	for (const Body &body : m_bodies) {

		if (body.actor != nullptr) {

			body.actor->release();

		}

	}
	m_bodies.clear();

}

/// <summary>
/// Cooking済みのTriangle Meshをすべて解放する。参照する形状を解放した後に呼ぶ。
/// </summary>
void PhysicsSystem::ReleaseTriangleMeshes() {

	for (const auto &[data, mesh] : m_triangleMeshes) {

		(void)data;
		mesh->release();

	}
	m_triangleMeshes.clear();

}

/// <summary>
/// 位置と回転を、PhysXの姿勢へ変換する。
/// </summary>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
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
/// 形の大きさに物体の拡大率を掛けた大きさを返す。
/// </summary>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <param name="settings">CalculateScaledShapeSizeへ適用する設定Data</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
DirectX::XMFLOAT3 PhysicsSystem::CalculateScaledShapeSize(const Transform &transform,
                                                          const PhysicsSettings &settings) const {

	return {std::abs(settings.size.x * transform.scale.x), std::abs(settings.size.y * transform.scale.y),
	        std::abs(settings.size.z * transform.scale.z)};

}

/// <summary>
/// 設定に合う形（箱・球・Capsule・Mesh）を作る。
/// </summary>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <param name="settings">CreateShapeへ適用する設定Data</param>
/// <param name="actor">操作対象PhysX Actor</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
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

/// <summary>
/// 形へ衝突の層・重なりだけの判定・先読みの衝突判定を設定する。
/// </summary>
/// <param name="actor">操作対象PhysX Actor</param>
/// <param name="settings">ApplyBodyCollisionSettingsへ適用する設定Data</param>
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

/// <summary>
/// 受け取ったGameの目標の姿勢を、物理を進める前に反映する。
/// </summary>
/// <param name="interpolationAmount">前後Physics Poseを補間する0〜1の比率</param>
void PhysicsSystem::ApplyKinematicTargets(float interpolationAmount) {

	for (Body &body : m_bodies) {

		if (body.actor == nullptr || body.settings.bodyType != PhysicsBodyType::Kinematic ||
		    !body.hasPendingKinematicTarget) {

			continue;

		}

		physx::PxRigidDynamic *actor = static_cast<physx::PxRigidDynamic *>(body.actor);
		const physx::PxTransform target =
		    InterpolatePhysicsTransform(body.previousKinematicTarget, body.pendingKinematicTarget, interpolationAmount);
		actor->setKinematicTarget(target);

	}

}

/// <summary>
/// PhysX Step後のBody PoseをInterpolation用の前後状態へ保存する。
/// </summary>
void PhysicsSystem::CaptureSimulationPoses() {

	for (Body &body : m_bodies) {

		if (body.actor == nullptr || (body.settings.bodyType != PhysicsBodyType::Dynamic &&
		                              body.settings.bodyType != PhysicsBodyType::Kinematic)) {

			continue;

		}

		body.previousSimulationPose = body.currentSimulationPose;
		body.currentSimulationPose = body.actor->getGlobalPose();

	}

}

/// <summary>
/// PhysX Simulation結果をRuntime BodyのEngine Transformへ同期する。
/// </summary>
/// <param name="interpolationAmount">前後Physics Poseを補間する0〜1の比率</param>
void PhysicsSystem::SynchronizeMovingBodies(float interpolationAmount) {

	for (const Body &body : m_bodies) {

		if (body.actor == nullptr || body.transform == nullptr ||
		    (body.settings.bodyType != PhysicsBodyType::Dynamic &&
		     body.settings.bodyType != PhysicsBodyType::Kinematic)) {

			continue;

		}

		const physx::PxTransform pose =
		    InterpolatePhysicsTransform(body.previousSimulationPose, body.currentSimulationPose, interpolationAmount);
		body.transform->position = {pose.p.x, pose.p.y, pose.p.z};
		body.transform->rotationQuaternion = {pose.q.x, pose.q.y, pose.q.z, pose.q.w};
		body.transform->useQuaternion = true;

	}

}

/// <summary>
/// 実行時IDの物体を返す。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <returns>取得したBodyを返す。</returns>
const PhysicsSystem::Body &PhysicsSystem::GetBody(BodyHandle handle) const {

	if (handle < 0 || handle >= static_cast<BodyHandle>(m_bodies.size())) {

		throw std::runtime_error("PhysXの剛体ハンドルが不正です。");

	}
	if (m_bodies[handle].actor == nullptr) {

		throw std::runtime_error("PhysXの剛体ハンドルはすでに破棄されています。");

	}

	return m_bodies[handle];

}

/// <summary>
/// 実行時IDの物体を返す。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <returns>取得したBodyを返す。</returns>
PhysicsSystem::Body &PhysicsSystem::GetBody(BodyHandle handle) {

	if (handle < 0 || handle >= static_cast<BodyHandle>(m_bodies.size())) {

		throw std::runtime_error("PhysXの剛体ハンドルが不正です。");

	}
	if (m_bodies[handle].actor == nullptr) {

		throw std::runtime_error("PhysXの剛体ハンドルはすでに破棄されています。");

	}

	return m_bodies[handle];

}

/// <summary>
/// Constraint Break通知を受け、必要な内部状態を同期する。
/// </summary>
/// <param name="constraints">PhysXから通知された破断Constraint情報の先頭</param>
/// <param name="count">通知されたConstraint情報の要素数</param>
void PhysicsSystem::onConstraintBreak(physx::PxConstraintInfo *constraints, physx::PxU32 count) {

	(void)constraints;
	(void)count;

}

/// <summary>
/// Wake通知を受け、必要な内部状態を同期する。
/// </summary>
/// <param name="actors">Sleep状態から復帰したPhysX Actor配列</param>
/// <param name="count">通知されたActorの要素数</param>
void PhysicsSystem::onWake(physx::PxActor **actors, physx::PxU32 count) {

	(void)actors;
	(void)count;

}

/// <summary>
/// Sleep通知を受け、必要な内部状態を同期する。
/// </summary>
/// <param name="actors">Sleep状態へ入ったPhysX Actor配列</param>
/// <param name="count">通知されたActorの要素数</param>
void PhysicsSystem::onSleep(physx::PxActor **actors, physx::PxU32 count) {

	(void)actors;
	(void)count;

}

/// <summary>
/// Contact通知を受け、必要な内部状態を同期する。
/// </summary>
/// <param name="pairHeader">Contactを発生させたActor Pairの共通情報</param>
/// <param name="pairs">PhysXから通知されたContact Pair配列</param>
/// <param name="pairCount">通知されたContact Pairの要素数</param>
void PhysicsSystem::onContact(const physx::PxContactPairHeader &pairHeader, const physx::PxContactPair *pairs,
                              physx::PxU32 pairCount) {

	(void)pairHeader;
	(void)pairs;
	(void)pairCount;

}

/// <summary>
/// Trigger通知を受け、必要な内部状態を同期する。
/// </summary>
/// <param name="pairs">PhysXから通知されたTrigger Pair配列</param>
/// <param name="count">処理または生成する要素数</param>
void PhysicsSystem::onTrigger(physx::PxTriggerPair *pairs, physx::PxU32 count) {

	// Overlap APIは最新Poseを即時Queryするため、固定Step通知のCacheは持たない。
	(void)pairs;
	(void)count;

}

/// <summary>
/// Advance通知を受け、必要な内部状態を同期する。
/// </summary>
/// <param name="bodyBuffer">Advance通知対象のRigidBody配列</param>
/// <param name="poseBuffer">各RigidBodyに対応するSimulation後Pose配列</param>
/// <param name="count">通知されたRigidBody / Pose Pairの要素数</param>
void PhysicsSystem::onAdvance(const physx::PxRigidBody *const *bodyBuffer, const physx::PxTransform *poseBuffer,
                              physx::PxU32 count) {

	(void)bodyBuffer;
	(void)poseBuffer;
	(void)count;

}

/// <summary>
/// 表示が有効な間だけQueryの線を記録し、無効化時には残った線を消す。
/// </summary>
/// <param name="enabled">コライダーのDebug表示が有効か</param>
void PhysicsSystem::SetDebugDrawEnabled(bool enabled) {

	m_debugDrawEnabled = enabled;
	if (!enabled) {

		m_debugLines.clear();

	}

}

/// <summary>
/// 今回描画するQueryの線を受け渡し、前のFrameの線を残さない。
/// </summary>
/// <param name="lines">取得先の線の一覧</param>
void PhysicsSystem::TakeDebugLines(std::vector<PhysicsDebugLine> &lines) {

	lines.clear();
	lines.swap(m_debugLines);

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
