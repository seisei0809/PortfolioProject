#pragma once

#include "GameTypes.h"

/// <summary>
/// PhysicsSystem Subsystemの初期化、更新、Resource解放を担当する。
/// </summary>
class PhysicsSystem : private physx::PxSimulationEventCallback {
public:
	// Physics Bodyを識別するHandle型。
	using BodyHandle = int;
	// Physics Jointを識別するHandle型。
	using JointHandle = int;
	// 無効なPhysics Body Handleを表す値。
	static constexpr BodyHandle InvalidBodyHandle = -1;
	// 無効なPhysics Joint Handleを表す値。
	static constexpr JointHandle InvalidJointHandle = -1;
	/// <summary>
	/// Scene Query Raycastの入力設定を保持する。
	/// </summary>
	struct RaycastQuery {

		// レイの始点を保持する。
		DirectX::XMFLOAT3 origin{};
		// Normalized Ray Directionを保持する。
		DirectX::XMFLOAT3 direction{};
		// レイが届く最大距離を保持する。
		float distance = 0.0f;
		// Query Collision Layerを保持する。
		std::uint32_t collisionLayer = PhysicsCollisionLayerDefault;
		// Query Collision Maskを保持する。
		std::uint32_t collisionMask = PhysicsCollisionMaskAll;
		// Query Collision Idを保持する。
		std::uint32_t collisionId = 0;
		// Queryで無視するCollision Id bit列を保持する。
		std::uint32_t ignoredCollisionIds = 0;
		// Trigger ShapeをHit対象に含める場合はtrue。
		bool hitTriggers = false;
		// Static ActorをHit対象に含める場合はtrue。
		bool hitStatic = true;
		// Dynamic / Kinematic ActorをHit対象に含める場合はtrue。
		bool hitDynamic = true;

	};
	/// <summary>
	/// Scene Query RaycastのHit情報を保持する。
	/// </summary>
	struct RaycastHit {

		// Hit Positionを保持する。
		DirectX::XMFLOAT3 position{};
		// Hit Surface Normalを保持する。
		DirectX::XMFLOAT3 normal{};
		// レイの始点からHit Pointまでの距離を保持する。
		float distance = 0.0f;
		// Hit ShapeのCollision Idを保持する。
		std::uint32_t collisionId = 0;

	};
	/// <summary>
	/// Physics Systemを初期化する。
	/// </summary>
	PhysicsSystem() = default;
	/// <summary>
	/// Physics Systemを破棄する。
	/// </summary>
	~PhysicsSystem();
	/// <summary>
	/// Physics SystemのCopyを禁止する。
	/// </summary>
	PhysicsSystem(const PhysicsSystem &) = delete;
	/// <summary>
	/// Physics SystemのCopy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	PhysicsSystem &operator=(const PhysicsSystem &) = delete;
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	/// <param name="gravity">Worldへ適用するGravity Vector</param>
	void Initialize(const DirectX::XMFLOAT3 &gravity);
	/// <summary>
	/// Bodyを追加する。
	/// </summary>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <param name="settings">AddBodyへ適用する設定Data</param>
	/// <returns>対象Resourceの現在Transformを返す。</returns>
	BodyHandle AddBody(Transform &transform, const PhysicsSettings &settings);
	/// <summary>
	/// Bodyを削除する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	void RemoveBody(BodyHandle handle);
	/// <summary>
	/// Body Enabledを設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="enabled">有効にする場合はtrue</param>
	void SetBodyEnabled(BodyHandle handle, bool enabled);
	/// <summary>
	/// D6 Sway Jointを生成する。
	/// </summary>
	/// <param name="parentHandle">操作対象parentのOpaque Handle</param>
	/// <param name="childHandle">操作対象childのOpaque Handle</param>
	/// <param name="driveStiffness">D6 Driveのばね強度</param>
	/// <param name="driveDamping">D6 Driveの減衰係数</param>
	/// <param name="twistLimit">D6 JointのTwist可動角制限</param>
	/// <param name="swingLimit">D6 JointのSwing可動角制限</param>
	/// <returns>生成したD6 Sway Jointを返す。</returns>
	JointHandle CreateD6SwayJoint(BodyHandle parentHandle, BodyHandle childHandle, float driveStiffness,
	                              float driveDamping, float twistLimit, float swingLimit);
	/// <summary>
	/// Sway JointのLocal Frameを現在のParent / Child Poseへ合わせる。
	/// </summary>
	/// <param name="jointHandle">再同期するJoint Handle</param>
	/// <param name="parentHandle">親となる剛体のハンドル</param>
	/// <param name="childHandle">子となる剛体のハンドル</param>
	void ResetSwayJointFrames(JointHandle jointHandle, BodyHandle parentHandle, BodyHandle childHandle);
	/// <summary>
	/// Jointを削除する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	void RemoveJoint(JointHandle handle);
	/// <summary>
	/// Body Dampingを設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="linearDamping">Linear Velocityへ適用する減衰係数</param>
	/// <param name="angularDamping">Angular Velocityへ適用する減衰係数</param>
	void SetBodyDamping(BodyHandle handle, float linearDamping, float angularDamping);
	/// <summary>
	/// Body Transformを設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	void SetBodyTransform(BodyHandle handle, const Transform &transform);
	/// <summary>
	/// 親Root座標系の変化をBodyへ剛体変換として適用し、相対PoseとVelocityを維持する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="previousRootTransform">変化前の親Root Transform</param>
	/// <param name="currentRootTransform">変化後の親Root Transform</param>
	void RebaseBody(BodyHandle handle, const Transform &previousRootTransform, const Transform &currentRootTransform);
	/// <summary>
	/// Kinematic Targetを設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="targetTransform">KinematicまたはSway Bodyへ適用する目標Transform</param>
	void SetKinematicTarget(BodyHandle handle, const Transform &targetTransform);
	/// <summary>
	/// Dynamic Bodyを初期状態へ戻す。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="resetTransform">Dynamic BodyをTeleportで戻すTransform</param>
	void ResetDynamicBody(BodyHandle handle, const Transform &resetTransform);
	/// <summary>
	/// Linear Velocityを設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
	void SetLinearVelocity(BodyHandle handle, const DirectX::XMFLOAT3 &velocity);
	/// <summary>
	/// Linear Velocityを取得する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <returns>現在状態から求めたベクトル値を返す。</returns>
	DirectX::XMFLOAT3 GetLinearVelocity(BodyHandle handle) const;
	/// <summary>
	/// Angular Velocityを設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="velocity">Dynamic Bodyへ適用する角速度</param>
	void SetAngularVelocity(BodyHandle handle, const DirectX::XMFLOAT3 &velocity);
	/// <summary>
	/// Angular Velocityを取得する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <returns>現在状態から求めた角速度を返す。</returns>
	DirectX::XMFLOAT3 GetAngularVelocity(BodyHandle handle) const;
	/// <summary>
	/// Impulseを追加する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="impulse">Dynamic Bodyへ加えるImpulse</param>
	void AddImpulse(BodyHandle handle, const DirectX::XMFLOAT3 &impulse);
	/// <summary>
	/// Trigger Overlappingかどうかを確認する。
	/// </summary>
	/// <param name="triggerHandle">操作対象triggerのOpaque Handle</param>
	/// <param name="otherHandle">操作対象otherのOpaque Handle</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsTriggerOverlapping(BodyHandle triggerHandle, BodyHandle otherHandle) const;
	/// <summary>
	/// Triggerを以前の中心から現在位置まで掃引し、最初の接触割合を求める。
	/// </summary>
	/// <param name="triggerHandle">移動するTrigger</param>
	/// <param name="otherHandle">検査するBody</param>
	/// <param name="previousPosition">掃引開始位置</param>
	/// <param name="fraction">接触までの移動割合</param>
	/// <returns>接触した場合はtrue</returns>
	bool SweepTrigger(BodyHandle triggerHandle, BodyHandle otherHandle, const DirectX::XMFLOAT3 &previousPosition,
	                  float &fraction) const;
	/// <summary>
	/// Actorを維持したまま形状の寸法を更新する。
	/// </summary>
	/// <param name="handle">更新するBody</param>
	/// <param name="size">正の有限な全寸法</param>
	void ResizeBody(BodyHandle handle, const DirectX::XMFLOAT3 &size);
	/// <summary>
	/// PhysX SceneへRaycastし、最も近いBlocking Hitを取得する。
	/// </summary>
	/// <param name="query">RayとCollision Filter設定</param>
	/// <param name="hit">Hit時の位置・法線・距離・Collision ID出力先</param>
	/// <returns>Hitした場合はtrueを返す。</returns>
	bool Raycast(const RaycastQuery &query, RaycastHit &hit) const;
	/// <summary>
	/// Debug Shapesを取得する。
	/// </summary>
	/// <param name="debugShapes">描画するPhysics Debug Shape一覧</param>
	void GetDebugShapes(std::vector<PhysicsDebugShape> &debugShapes) const;
	/// <summary>
	/// 1Frame分の状態を更新する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	/// <param name="fixedDeltaSeconds">Physics Simulationの固定更新間隔（秒）</param>
	void Update(double deltaSeconds, double fixedDeltaSeconds);
	/// <summary>
	/// 所有するResourceを終了処理して解放する。
	/// </summary>
	void Shutdown();

private:
	/// <summary>
	/// 寸法からPhysXの解析形状を作る。
	/// </summary>
	/// <param name="type">形状の種類</param>
	/// <param name="size">World Scale適用済みの全寸法</param>
	/// <returns>形状を所有するGeometry Holder</returns>
	physx::PxGeometryHolder CreateGeometry(PhysicsShapeType type, const DirectX::XMFLOAT3 &size) const;
	/// <summary>
	/// Trigger問合せにもSimulationと同じFilterを適用する。
	/// </summary>
	/// <param name="triggerHandle">TriggerのHandle</param>
	/// <param name="otherHandle">対象のHandle</param>
	/// <returns>検査可能ならtrue</returns>
	bool CanQueryTrigger(BodyHandle triggerHandle, BodyHandle otherHandle) const;
	/// <summary>
	/// Bodyで受け渡すDataをまとめる構造体。
	/// </summary>
	struct Body {

		// Actorを保持する。
		physx::PxRigidActor *actor = nullptr;
		// Transformを保持する。
		Transform *transform = nullptr;
		// Settingsを保持する。
		PhysicsSettings settings;
		// Previous Simulation Poseを保持する。
		physx::PxTransform previousSimulationPose = physx::PxTransform(physx::PxIdentity);
		// Current Simulation Poseを保持する。
		physx::PxTransform currentSimulationPose = physx::PxTransform(physx::PxIdentity);
		// Previous Kinematic Targetを保持する。
		physx::PxTransform previousKinematicTarget = physx::PxTransform(physx::PxIdentity);
		// Pending Kinematic Targetを保持する。
		physx::PxTransform pendingKinematicTarget = physx::PxTransform(physx::PxIdentity);
		// Has Pending Kinematic Targetかどうかを保持する。
		bool hasPendingKinematicTarget = false;
		// Simulation / Trigger / Debug Drawへ参加する場合はtrue。
		bool enabled = true;

	};
	/// <summary>
	/// Physics Transformを生成する。
	/// </summary>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <returns>対象Resourceの現在Transformを返す。</returns>
	physx::PxTransform CreatePhysicsTransform(const Transform &transform) const;
	/// <summary>
	/// Scaled Shape Sizeを計算する。
	/// </summary>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <param name="settings">CalculateScaledShapeSizeへ適用する設定Data</param>
	/// <returns>対象Resourceの現在Transformを返す。</returns>
	DirectX::XMFLOAT3 CalculateScaledShapeSize(const Transform &transform, const PhysicsSettings &settings) const;
	/// <summary>
	/// Shapeを生成する。
	/// </summary>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <param name="settings">CreateShapeへ適用する設定Data</param>
	/// <param name="actor">操作対象PhysX Actor</param>
	/// <returns>対象Resourceの現在Transformを返す。</returns>
	physx::PxShape *CreateShape(const Transform &transform, const PhysicsSettings &settings,
	                            physx::PxRigidActor &actor);
	/// <summary>
	/// Body Collision Settingsを適用する。
	/// </summary>
	/// <param name="actor">操作対象PhysX Actor</param>
	/// <param name="settings">ApplyBodyCollisionSettingsへ適用する設定Data</param>
	void ApplyBodyCollisionSettings(physx::PxRigidActor &actor, const PhysicsSettings &settings);
	/// <summary>
	/// Gravity Scalesを適用する。
	/// </summary>
	void ApplyGravityScales();
	/// <summary>
	/// Kinematic Targetsを適用する。
	/// </summary>
	/// <param name="interpolationAmount">前後Physics Poseを補間する0〜1の比率</param>
	void ApplyKinematicTargets(float interpolationAmount);
	/// <summary>
	/// PhysX Step後のBody PoseをInterpolation用の前後状態へ保存する。
	/// </summary>
	void CaptureSimulationPoses();
	/// <summary>
	/// PhysX Simulation結果をRuntime BodyのEngine Transformへ同期する。
	/// </summary>
	/// <param name="interpolationAmount">前後Physics Poseを補間する0〜1の比率</param>
	void SynchronizeMovingBodies(float interpolationAmount);
	/// <summary>
	/// Bodyを取得する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <returns>取得したBodyを返す。</returns>
	const Body &GetBody(BodyHandle handle) const;
	/// <summary>
	/// Bodyを取得する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <returns>取得したBodyを返す。</returns>
	Body &GetBody(BodyHandle handle);
	/// <summary>
	/// Constraint Break通知を受け、必要な内部状態を同期する。
	/// </summary>
	/// <param name="constraints">PhysXから通知された破断Constraint情報の先頭</param>
	/// <param name="count">通知されたConstraint情報の要素数</param>
	void onConstraintBreak(physx::PxConstraintInfo *constraints, physx::PxU32 count) override;
	/// <summary>
	/// Wake通知を受け、必要な内部状態を同期する。
	/// </summary>
	/// <param name="actors">Sleep状態から復帰したPhysX Actor配列</param>
	/// <param name="count">通知されたActorの要素数</param>
	void onWake(physx::PxActor **actors, physx::PxU32 count) override;
	/// <summary>
	/// Sleep通知を受け、必要な内部状態を同期する。
	/// </summary>
	/// <param name="actors">Sleep状態へ入ったPhysX Actor配列</param>
	/// <param name="count">通知されたActorの要素数</param>
	void onSleep(physx::PxActor **actors, physx::PxU32 count) override;
	/// <summary>
	/// Contact通知を受け、必要な内部状態を同期する。
	/// </summary>
	/// <param name="pairHeader">Contactを発生させたActor Pairの共通情報</param>
	/// <param name="pairs">PhysXから通知されたContact Pair配列</param>
	/// <param name="pairCount">通知されたContact Pairの要素数</param>
	void onContact(const physx::PxContactPairHeader &pairHeader, const physx::PxContactPair *pairs,
	               physx::PxU32 pairCount) override;
	/// <summary>
	/// Trigger通知を受け、必要な内部状態を同期する。
	/// </summary>
	/// <param name="pairs">PhysXから通知されたTrigger Pair配列</param>
	/// <param name="count">通知されたTrigger Pairの要素数</param>
	void onTrigger(physx::PxTriggerPair *pairs, physx::PxU32 count) override;
	/// <summary>
	/// Advance通知を受け、必要な内部状態を同期する。
	/// </summary>
	/// <param name="bodyBuffer">Advance通知対象のRigidBody配列</param>
	/// <param name="poseBuffer">各RigidBodyに対応するSimulation後Pose配列</param>
	/// <param name="count">通知されたRigidBody / Pose Pairの要素数</param>
	void onAdvance(const physx::PxRigidBody *const *bodyBuffer, const physx::PxTransform *poseBuffer,
	               physx::PxU32 count) override;

	// Allocatorを保持する。
	physx::PxDefaultAllocator m_allocator;
	// Error Callbackを保持する。
	physx::PxDefaultErrorCallback m_errorCallback;
	// Foundationを保持する。
	physx::PxFoundation *m_foundation = nullptr;
	// Physicsを保持する。
	physx::PxPhysics *m_physics = nullptr;
	// Cpu Dispatcherを保持する。
	physx::PxDefaultCpuDispatcher *m_cpuDispatcher = nullptr;
	// Sceneを保持する。
	physx::PxScene *m_scene = nullptr;
	// Bodiesを保持する。
	std::vector<Body> m_bodies;
	// Jointsを保持する。
	std::vector<physx::PxJoint *> m_joints;
	// Accumulator Secondsを保持する。
	double m_accumulatorSeconds = 0.0;

};
