#include "pch.h"

#include "PhysicsSystem.h"

namespace {

// Simulationに使うWorker Threadの数。
constexpr physx::PxU32 PhysicsWorkerThreadCount = 2;
// 1Frameで進める時間の上限（秒）。止まった後に大量のStepを進めないため。
constexpr double PhysicsMaximumFrameDeltaSeconds = 0.25;

/// <summary>
/// 2つのPhysX PoseをPosition LerpとQuaternion Slerpで補間する。
/// </summary>
/// <param name="start">補間の始めの姿勢</param>
/// <param name="end">補間の終わりの姿勢</param>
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
/// <param name="constantBlock">Filter Shaderへ渡された任意定数領域。使用しない</param>
/// <param name="constantBlockSize">constantBlockのByte数。使用しない</param>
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
/// <param name="gravity">重力加速度（m/秒²）</param>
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
/// 受け取ったGameの目標の姿勢を、物理を進める前に反映する。
/// </summary>
/// <param name="interpolationAmount">前後Physics Poseを補間する0〜1の比率</param>
void PhysicsSystem::ApplyKinematicTargets(float interpolationAmount) {

	for (Body &body : m_bodies) {

		// 外した物体（無効）へは目標を渡さない。PhysXはReleaseで確認を省くため、Simulationの外の物体へ渡すと落ちる。
		if (body.actor == nullptr || body.settings.bodyType != PhysicsBodyType::Kinematic ||
		    !body.hasPendingKinematicTarget || !body.enabled) {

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
/// <param name="count">通知されたTriggerの組の数</param>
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
