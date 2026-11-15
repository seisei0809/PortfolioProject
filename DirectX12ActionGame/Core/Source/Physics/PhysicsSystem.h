#pragma once

#include "PhysicsTypes.h"

/// <summary>
/// PhysXの作成物を、作成した側がrelease()で解放するためのDeleter。
/// </summary>
struct PhysXReleaser {

	/// <summary>
	/// 対象をrelease()で解放する。
	/// </summary>
	/// <param name="object">解放する対象</param>
	template <class T> void operator()(T *object) const noexcept {

		if (object != nullptr) {

			object->release();

		}

	}

};

// release()で解放するPhysXの作成物を所有するPointer。
template <class T> using PhysXPtr = std::unique_ptr<T, PhysXReleaser>;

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
		// Rayの向き。長さは問わない。
		DirectX::XMFLOAT3 direction{};
		// レイが届く最大距離を保持する。
		float distance = 0.0f;
		// Rayの衝突Layerのビット。
		std::uint32_t collisionLayer = PhysicsCollisionLayerDefault;
		// Rayが当たる相手のLayerのビット。
		std::uint32_t collisionMask = PhysicsCollisionMaskAll;
		// Rayの個体のビット。相手のignoredCollisionIdsで除外される。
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

		// 当たった点のWorldの位置。
		DirectX::XMFLOAT3 position{};
		// 当たった面の法線。
		DirectX::XMFLOAT3 normal{};
		// レイの始点からHit Pointまでの距離を保持する。
		float distance = 0.0f;
		// Hit ShapeのCollision Idを保持する。
		std::uint32_t collisionId = 0;
		// 命中したBodyの所有者の識別番号を保持する。
		std::uint64_t userId = 0;

	};
	/// <summary>
	/// 未初期化の状態で作る。物理世界はInitializeで作る。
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
	/// 設定から物体を作って物理世界へ加え、実行時IDを返す。
	/// </summary>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <param name="settings">AddBodyへ適用する設定Data</param>
	/// <returns>対象Resourceの現在Transformを返す。</returns>
	BodyHandle AddBody(Transform &transform, const PhysicsSettings &settings);
	/// <summary>
	/// 物体を物理世界から外して捨てる。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	void RemoveBody(BodyHandle handle);
	/// <summary>
	/// 物体を物理世界へ出す・外す。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="enabled">有効にする場合はtrue</param>
	void SetBodyEnabled(BodyHandle handle, bool enabled);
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
	/// 物体同士をつなぐJointを捨てる。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	void RemoveJoint(JointHandle handle);
	/// <summary>
	/// 物体の移動と回転の減衰を設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="linearDamping">Linear Velocityへ適用する減衰係数</param>
	/// <param name="angularDamping">Angular Velocityへ適用する減衰係数</param>
	void SetBodyDamping(BodyHandle handle, float linearDamping, float angularDamping);
	/// <summary>
	/// 物体の位置と向きを直接動かす。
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
	/// Gameが動かす物体の、次の更新での目標の姿勢を設定する。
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
	/// 物体の速度を設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
	void SetLinearVelocity(BodyHandle handle, const DirectX::XMFLOAT3 &velocity);
	/// <summary>
	/// 物体の速度を返す。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <returns>現在状態から求めたベクトル値を返す。</returns>
	DirectX::XMFLOAT3 GetLinearVelocity(BodyHandle handle) const;
	/// <summary>
	/// 物体の回転の速さを設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="velocity">Dynamic Bodyへ適用する角速度</param>
	void SetAngularVelocity(BodyHandle handle, const DirectX::XMFLOAT3 &velocity);
	/// <summary>
	/// 物体の回転の速さを返す。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <returns>現在状態から求めた角速度を返す。</returns>
	DirectX::XMFLOAT3 GetAngularVelocity(BodyHandle handle) const;
	/// <summary>
	/// 物体へ瞬間的な力を加える。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="impulse">Dynamic Bodyへ加えるImpulse</param>
	void AddImpulse(BodyHandle handle, const DirectX::XMFLOAT3 &impulse);
	/// <summary>
	/// Trigger Overlappingかどうかを確認する。
	/// </summary>
	/// <param name="triggerHandle">重なりだけを調べる判定の物体</param>
	/// <param name="otherHandle">重なりを調べる相手の物体</param>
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
	[[nodiscard]] bool SweepTrigger(BodyHandle triggerHandle, BodyHandle otherHandle, const DirectX::XMFLOAT3 &previousPosition,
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
	[[nodiscard]] bool Raycast(const RaycastQuery &query, RaycastHit &hit) const;
	/// <summary>
	/// Scene内のカプセルとの重なりを調べ、配列へ書き込み必要数を返す。
	/// </summary>
	/// <param name="query">カプセルと衝突条件</param>
	/// <param name="hits">結果の書き込み先。容量を超えた分は件数だけ数える</param>
	/// <returns>重なりの解消方向を求められた接触面の総数</returns>
	[[nodiscard]] std::uint32_t CapsulePenetrations(const CorePhysicsCapsuleQuery &query,
		std::span<CorePhysicsPenetration> hits) const;
	/// <summary>
	/// Debug表示で線を描く物体の形の一覧を返す。
	/// </summary>
	/// <param name="debugShapes">描画するPhysics Debug Shape一覧</param>
	void GetDebugShapes(std::vector<PhysicsDebugShape> &debugShapes) const;
	/// <summary>
	/// 表示が有効な間だけQueryの線を記録する。無効にしたら前Frameの線も破棄する。
	/// </summary>
	/// <param name="enabled">コライダーのDebug表示が有効か</param>
	void SetDebugDrawEnabled(bool enabled);
	/// <summary>
	/// 前回の描画以降に発射したRayの線を取得し、記録を空にする。
	/// </summary>
	/// <param name="lines">今回描画するWorld空間の線</param>
	void TakeDebugLines(std::vector<PhysicsDebugLine> &lines);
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
	/// 有効な時だけ、Rayを命中点まで、外れた時は指定距離まで記録する。
	/// </summary>
	/// <param name="query">発射したRay</param>
	/// <param name="hit">命中情報。外れた時はnull</param>
	void RecordDebugRay(const RaycastQuery &query, const RaycastHit *hit) const;
	/// <summary>
	/// 寸法からPhysXの解析形状を作る。
	/// </summary>
	/// <param name="type">形状の種類</param>
	/// <param name="size">World Scale適用済みの全寸法</param>
	/// <returns>形状を所有するGeometry Holder</returns>
	physx::PxGeometryHolder CreateGeometry(PhysicsShapeType type, const DirectX::XMFLOAT3 &size) const;
	/// <summary>
	/// 設定の形状からPhysXの形状を作る。TriangleMeshはCooking済みMeshへScaleを掛ける。
	/// </summary>
	/// <param name="settings">形状の種類と三角形を含む設定</param>
	/// <param name="size">World Scale適用済みの全寸法。TriangleMeshでは各軸の倍率</param>
	/// <returns>形状を所有するGeometry Holder</returns>
	physx::PxGeometryHolder CreateBodyGeometry(const PhysicsSettings &settings, const DirectX::XMFLOAT3 &size);
	/// <summary>
	/// 三角形DataをCookingしたPhysX Meshを取得する。同じDataは一度だけCookingする。
	/// </summary>
	/// <param name="data">MeshColliderの三角形Data</param>
	/// <returns>Physicsが所有するTriangle Mesh</returns>
	physx::PxTriangleMesh &GetTriangleMesh(const PhysicsTriangleMeshData &data);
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

		// PhysXの剛体。削除するまでこの表が所有する。
		physx::PxRigidActor *actor = nullptr;
		// Simulation後の姿勢を書き込むTransformを借りて保持する。剛体の削除まで生きる必要がある。
		Transform *transform = nullptr;
		// 作った時の設定。
		PhysicsSettings settings;
		// 直前のSimulationの姿勢。描画の時刻へ補間するのに使う。
		physx::PxTransform previousSimulationPose = physx::PxTransform(physx::PxIdentity);
		// 今回のSimulationの姿勢。
		physx::PxTransform currentSimulationPose = physx::PxTransform(physx::PxIdentity);
		// Kinematicの剛体の、前のFrameの目標の姿勢。
		physx::PxTransform previousKinematicTarget = physx::PxTransform(physx::PxIdentity);
		// Kinematicの剛体の、今のFrameの目標の姿勢。固定Stepの間で補間する。
		physx::PxTransform pendingKinematicTarget = physx::PxTransform(physx::PxIdentity);
		// 次の物理の更新で移す目標の姿勢を受け取っているか。
		bool hasPendingKinematicTarget = false;
		// Simulation / Trigger / Debug Drawへ参加する場合はtrue。
		bool enabled = true;

	};
	/// <summary>
	/// 位置と回転を、PhysXの姿勢へ変換する。
	/// </summary>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <returns>対象Resourceの現在Transformを返す。</returns>
	physx::PxTransform CreatePhysicsTransform(const Transform &transform) const;
	/// <summary>
	/// 形の大きさに物体の拡大率を掛けた大きさを返す。
	/// </summary>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <param name="settings">CalculateScaledShapeSizeへ適用する設定Data</param>
	/// <returns>対象Resourceの現在Transformを返す。</returns>
	DirectX::XMFLOAT3 CalculateScaledShapeSize(const Transform &transform, const PhysicsSettings &settings) const;
	/// <summary>
	/// 設定に合う形（箱・球・Capsule・Mesh）を作る。
	/// </summary>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <param name="settings">CreateShapeへ適用する設定Data</param>
	/// <param name="actor">操作対象PhysX Actor</param>
	/// <returns>対象Resourceの現在Transformを返す。</returns>
	physx::PxShape *CreateShape(const Transform &transform, const PhysicsSettings &settings,
	                            physx::PxRigidActor &actor);
	/// <summary>
	/// 形へ衝突の層・重なりだけの判定・先読みの衝突判定を設定する。
	/// </summary>
	/// <param name="actor">操作対象PhysX Actor</param>
	/// <param name="settings">ApplyBodyCollisionSettingsへ適用する設定Data</param>
	void ApplyBodyCollisionSettings(physx::PxRigidActor &actor, const PhysicsSettings &settings);
	/// <summary>
	/// 重力の倍率が1でない物体へ、通常の重力との差だけ力を加える。
	/// </summary>
	void ApplyGravityScales();
	/// <summary>
	/// 受け取ったGameの目標の姿勢を、物理を進める前に反映する。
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
	/// 実行時IDの物体を返す。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <returns>取得したBodyを返す。</returns>
	const Body &GetBody(BodyHandle handle) const;
	/// <summary>
	/// 実行時IDの物体を返す。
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

	/// <summary>
	/// 剛体の設定が、PhysXで作れる値かを確かめる。
	/// </summary>
	/// <param name="settings">確かめる設定</param>
	static void ValidateBodySettings(const PhysicsSettings &settings);
	/// <summary>
	/// 種類に合わせて、形状を持たない剛体を作る。
	/// </summary>
	/// <param name="transform">剛体の初期位置</param>
	/// <param name="settings">剛体の種類</param>
	/// <returns>作った剛体。呼出し側が所有する</returns>
	[[nodiscard]] physx::PxRigidActor *CreateActor(const Transform &transform, const PhysicsSettings &settings) const;
	/// <summary>
	/// 動く剛体へ、Kinematicの指定か質量と慣性、重力・CCD・ソルバーの設定を適用する。
	/// </summary>
	/// <param name="actor">形状を付けた後の剛体</param>
	/// <param name="settings">適用する設定</param>
	static void ConfigureDynamicActor(physx::PxRigidDynamic &actor, const PhysicsSettings &settings);
	/// <summary>
	/// 剛体をSceneへ追加し、Handleの表へ登録する。
	/// </summary>
	/// <param name="actor">登録する剛体。所有をこの表へ移す</param>
	/// <param name="transform">Simulation後の姿勢の書き込み先</param>
	/// <param name="settings">剛体の設定</param>
	/// <returns>登録した剛体のHandle</returns>
	BodyHandle RegisterBody(physx::PxRigidActor *actor, Transform &transform, const PhysicsSettings &settings);
	/// <summary>
	/// Rayの値を確かめ、長さ1の方向を返す。
	/// </summary>
	/// <param name="query">確かめるRay</param>
	/// <returns>長さ1の方向</returns>
	[[nodiscard]] static physx::PxVec3 GetRayDirection(const RaycastQuery &query);
	/// <summary>
	/// 静止物・動く物の指定とCollision Filterで、Sceneへ1本のRayを飛ばす。
	/// </summary>
	/// <param name="query">RayとCollision Filter設定</param>
	/// <param name="direction">長さ1の方向</param>
	/// <param name="hitBuffer">結果の書き込み先</param>
	/// <returns>遮るHitがあればtrue</returns>
	[[nodiscard]] bool CastRay(const RaycastQuery &query, const physx::PxVec3 &direction, physx::PxRaycastBuffer &hitBuffer) const;
	/// <summary>
	/// 揺れ物のJointをすべて解放する。
	/// </summary>
	void ReleaseJoints();
	/// <summary>
	/// 剛体をすべて解放する。剛体が持つ形状も一緒に解放される。
	/// </summary>
	void ReleaseBodies();
	/// <summary>
	/// Cooking済みのTriangle Meshをすべて解放する。参照する形状を解放した後に呼ぶ。
	/// </summary>
	void ReleaseTriangleMeshes();

	// PhysXが使うMemoryの確保。
	physx::PxDefaultAllocator m_allocator;
	// PhysXのエラーの受け取り。
	physx::PxDefaultErrorCallback m_errorCallback;
	// PhysX全体の基盤を所有する。他のPhysXの作成物より後に解放する。
	PhysXPtr<physx::PxFoundation> m_foundation;
	// 形状・剛体・Sceneを作るPhysicsを所有する。
	PhysXPtr<physx::PxPhysics> m_physics;
	// Simulationを実行するWorker Threadを所有する。Sceneより後に解放する。
	PhysXPtr<physx::PxDefaultCpuDispatcher> m_cpuDispatcher;
	// 剛体とJointを入れるSceneを所有する。
	PhysXPtr<physx::PxScene> m_scene;
	// Handleの番号順に、剛体と設定・同期先を保持する。削除した番号は空のまま残す。
	std::vector<Body> m_bodies;
	// 揺れ物のJointを保持する。剛体より先にShutdownで解放する。
	std::vector<physx::PxJoint *> m_joints;
	// 三角形Dataごとに一度だけCookingしたTriangle Meshを保持する。
	std::unordered_map<const PhysicsTriangleMeshData *, physx::PxTriangleMesh *> m_triangleMeshes;
	// Debug表示中だけ収集する、次の描画へ渡すRayの線を保持する。
	mutable std::vector<PhysicsDebugLine> m_debugLines;
	// QueryのDebug線を記録するかを保持する。
	bool m_debugDrawEnabled = false;
	// 固定Stepに満たず、次のFrameへ持ち越した時間（秒）。
	double m_accumulatorSeconds = 0.0;

};
