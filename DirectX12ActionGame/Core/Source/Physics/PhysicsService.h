#pragma once

#include <Core/CoreAPI.h>

#include "ModelTypes.h"
#include "PhysicsSystem.h"

/// <summary>
/// C APIのPhysics Bodyの識別子と、物理世界（PhysicsSystem）を所有する。
/// </summary>
class PhysicsService final {
public:
	/// <summary>
	/// 物理世界を作る前の状態で作る。
	/// </summary>
	PhysicsService() = default;
	/// <summary>
	/// Physics Bodyと物理世界を解放する。
	/// </summary>
	~PhysicsService();
	/// <summary>
	/// Physics Bodyの識別子の表を複製しないよう、Copyを禁止する。
	/// </summary>
	PhysicsService(const PhysicsService &) = delete;
	/// <summary>
	/// Physics Bodyの識別子の表を複製しないよう、Copy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	PhysicsService &operator=(const PhysicsService &) = delete;
	/// <summary>
	/// 物理世界を作る。
	/// </summary>
	/// <param name="gravity">Worldへ適用するGravity Vector</param>
	void Initialize(const DirectX::XMFLOAT3 &gravity);
	/// <summary>
	/// Physics Bodyの一覧を消し、物理世界を終了する。
	/// </summary>
	void Shutdown();
	/// <summary>
	/// 固定の時間刻みで物理を進める。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	/// <param name="fixedDeltaSeconds">Physics Simulationの固定更新間隔（秒）</param>
	void UpdatePhysics(double deltaSeconds, double fixedDeltaSeconds);
	/// <summary>
	/// 描画側のSway / Debug Draw連携にPhysicsSystemを参照させ、所有権はPhysicsServiceに保持する。
	/// </summary>
	/// <returns>所有権を移さずPhysicsSystemへの参照を返す。</returns>
	PhysicsSystem &Physics();
	/// <summary>
	/// 描画側のSway / Debug Draw連携にPhysicsSystemを参照させ、所有権はPhysicsServiceに保持する。
	/// </summary>
	/// <returns>所有権を移さずPhysicsSystemへのconst参照を返す。</returns>
	const PhysicsSystem &Physics() const;
	/// <summary>
	/// C APIの指定から物体を作り、実行時IDを返す。
	/// </summary>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
	/// <returns>生成したPhysics Bodyを返す。</returns>
	std::uint64_t CreatePhysicsBody(const Transform &transform, const CorePhysicsBodyData &bodyData);
	/// <summary>
	/// 物体の位置と向きを直接動かす。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	void SetPhysicsBodyTransform(std::uint64_t bodyId, const Transform &transform);
	/// <summary>
	/// 物体の形・大きさ・衝突の設定を変える。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
	void SetPhysicsBodyData(std::uint64_t bodyId, const CorePhysicsBodyData &bodyData);
	/// <summary>
	/// 物体を物理世界へ出す・外す。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="enabled">有効にする場合はtrue</param>
	void SetPhysicsBodyEnabled(std::uint64_t bodyId, bool enabled);
	/// <summary>
	/// Gameが動かす物体の、次の更新での目標の姿勢を設定する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	void SetPhysicsBodyKinematicTarget(std::uint64_t bodyId, const Transform &transform);
	/// <summary>
	/// Dynamic Physics Bodyを初期状態へ戻す。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	void ResetDynamicPhysicsBody(std::uint64_t bodyId, const Transform &transform);
	/// <summary>
	/// 物体の速度を設定する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
	void SetPhysicsBodyLinearVelocity(std::uint64_t bodyId, const DirectX::XMFLOAT3 &velocity);
	/// <summary>
	/// 物体の速度を返す。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <returns>取得したPhysics Body Linear Velocityを返す。</returns>
	DirectX::XMFLOAT3 GetPhysicsBodyLinearVelocity(std::uint64_t bodyId) const;
	/// <summary>
	/// 物体へ瞬間的な力を加える。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="impulse">Dynamic Bodyへ加えるImpulse</param>
	void AddPhysicsBodyImpulse(std::uint64_t bodyId, const DirectX::XMFLOAT3 &impulse);
	/// <summary>
	/// 物体の今の位置と向きを返す。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <returns>取得したPhysics Body Transformを返す。</returns>
	Transform GetPhysicsBodyTransform(std::uint64_t bodyId) const;
	/// <summary>
	/// Actorを維持して形状の寸法を更新する。
	/// </summary>
	/// <param name="bodyId">更新するBody</param>
	/// <param name="size">正の有限な全寸法</param>
	void ResizePhysicsBody(std::uint64_t bodyId, const DirectX::XMFLOAT3 &size);
	/// <summary>
	/// 最新のPhysX形状を移動前から現在位置まで掃引する。
	/// </summary>
	/// <param name="triggerBodyId">移動するTrigger</param>
	/// <param name="otherBodyId">検査するBody</param>
	/// <param name="previousPosition">移動前の中心</param>
	/// <param name="fraction">最初の接触割合</param>
	/// <returns>接触した場合はtrue</returns>
	[[nodiscard]] bool SweepPhysicsBody(std::uint64_t triggerBodyId, std::uint64_t otherBodyId,
	                      const DirectX::XMFLOAT3 &previousPosition, float &fraction) const;
	/// <summary>
	/// Physics Body Trigger Overlappingかどうかを確認する。
	/// </summary>
	/// <param name="triggerBodyId">重なりだけを調べる判定の物体の実行時ID</param>
	/// <param name="otherBodyId">重なりを調べる相手の物体の実行時ID</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsPhysicsBodyTriggerOverlapping(std::uint64_t triggerBodyId, std::uint64_t otherBodyId) const;
	/// <summary>
	/// PhysX SceneへRaycastする。
	/// </summary>
	/// <param name="raycastData">RayとCollision Filter設定</param>
	/// <param name="outHit">Hit結果を書き込む出力先</param>
	/// <returns>Hitした場合はtrueを返す。</returns>
	[[nodiscard]] bool RaycastPhysics(const CorePhysicsRaycastData &raycastData, CorePhysicsRaycastHit &outHit) const;
	/// <summary>
	/// Scene内のカプセルとの重なりを調べ、配列へ書き込み必要数を返す。
	/// </summary>
	/// <param name="query">カプセルと衝突条件</param>
	/// <param name="hits">結果の書き込み先。容量を超えた分は件数だけ数える</param>
	/// <returns>重なりの解消方向を求められた接触面の総数</returns>
	[[nodiscard]] std::uint32_t CapsulePenetrations(const CorePhysicsCapsuleQuery &query,
		std::span<CorePhysicsPenetration> hits) const;
	/// <summary>
	/// Physics Bodyを破棄する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	void DestroyPhysicsBody(std::uint64_t bodyId);

private:
	/// <summary>
	/// RuntimePhysicsBodyで受け渡すDataをまとめる構造体。
	/// </summary>
	struct RuntimePhysicsBody {

		// C APIへ返した実行時ID。
		std::uint64_t id = 0;
		// 物理世界が書き込む姿勢。物理世界が参照するので、剛体を消すまで移動しない。
		Transform transform;
		// 作った時の設定。
		PhysicsSettings settings;
		// 物理世界の剛体のHandle。
		PhysicsSystem::BodyHandle physicsHandle = PhysicsSystem::InvalidBodyHandle;
		// 移動の減衰。
		float linearDamping = 0.0f;
		// 回転の減衰。
		float angularDamping = 0.0f;
		// Component無効中はPhysX Simulationから外す。
		bool enabled = true;
		// 無効化前または無効中に指定されたDynamic速度を再有効化まで保持する。
		DirectX::XMFLOAT3 suspendedLinearVelocity{};

	};
	/// <summary>
	/// Physics Bodyを検索する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <returns>検索したPhysics Bodyを返す。</returns>
	RuntimePhysicsBody &FindPhysicsBody(std::uint64_t bodyId);
	/// <summary>
	/// Physics Bodyを検索する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <returns>検索したPhysics Bodyを返す。</returns>
	const RuntimePhysicsBody &FindPhysicsBody(std::uint64_t bodyId) const;
	/// <summary>
	/// C APIの物体の指定を、内部の設定へ変換する。
	/// </summary>
	/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
	/// <returns>生成したPhysics Settingsを返す。</returns>
	PhysicsSettings CreatePhysicsSettings(const CorePhysicsBodyData &bodyData);
	/// <summary>
	/// MeshCollider用にModel設定JSONの三角形を読み込む。同じPathは一度だけ読み込む。
	/// </summary>
	/// <param name="pathUtf8">Model設定JSONのPack内UTF-8 Path</param>
	/// <returns>描画と同じModel空間の三角形Data</returns>
	std::shared_ptr<const PhysicsTriangleMeshData> LoadPhysicsTriangleMesh(const std::string &pathUtf8);
	/// <summary>
	/// C APIの指定を、物理世界の物体の設定へ変換して作る。
	/// </summary>
	/// <param name="body">操作対象Physics Body</param>
	void CreatePhysicsActor(RuntimePhysicsBody &body);

	// PhysXの物理世界。
	PhysicsSystem m_physicsSystem;
	// C APIから作った剛体。姿勢の場所を変えないようPointerで所有する。
	std::vector<std::unique_ptr<RuntimePhysicsBody>> m_physicsBodies;
	// Model設定JSONのPathごとに読み込んだMeshColliderの三角形を保持する。
	std::unordered_map<std::string, std::shared_ptr<const PhysicsTriangleMeshData>> m_physicsTriangleMeshes;
	// 次に配るPhysics Bodyの識別子を保持する。
	std::uint64_t m_nextRuntimeResourceId = 1;
	// 初期化が済んでいるか。
	bool m_initialized = false;

};
