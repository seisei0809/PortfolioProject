#include "pch.h"
#include "ModelPhysics.h"

#include "ModelAnimation.h"
#include "PhysicsSystem.h"
#include "CoreUtilities.h"

// 揺れ物の剛体の、めり込みを解く計算の反復回数。
constexpr std::uint32_t SwaySolverPositionIterationCount = 8;
// 揺れ物の剛体の、速度を合わせる計算の反復回数。
constexpr std::uint32_t SwaySolverVelocityIterationCount = 2;
// 揺れ物の剛体がめり込みを解く速さの上限（m/秒）。
constexpr float SwayMaximumDepenetrationVelocity = 3.0f;
// Root移動の不連続判定に使う最大移動量を保持する。
constexpr float SwayRootInertiaMaximumTranslationDiscontinuity = 1.0f;
// Root回転の不連続判定に使う最大回転量を保持する。
constexpr float SwayRootInertiaMaximumRotationDiscontinuity = DirectX::XM_PIDIV2;
// 1Frameで慣性へ変換するRoot速度変化の最大量を保持する。
constexpr float SwayRootInertiaMaximumLinearVelocityChange = 4.0f;
// 1Frameで慣性へ変換するRoot角速度変化の最大量を保持する。
constexpr float SwayRootInertiaMaximumAngularVelocityChange = 8.0f;
// 1FrameでSwayへ加える角速度変化の最大量を保持する。
constexpr float SwayRootInertiaMaximumAngularKick = 3.0f;
// Sway Bodyへ許可する角速度の最大量を保持する。
constexpr float SwayRootInertiaMaximumAngularSpeed = 8.0f;
// 1FrameのAttach Bone移動をTeleportとみなし、揺れ物を全量運ぶ距離を保持する。
constexpr float SwayAttachTeleportDistance = 0.3f;
// 1FrameのAttach Bone回転をTeleportとみなし、揺れ物を全量運ぶ角度を保持する。
constexpr float SwayAttachTeleportAngle = 1.0f;
// Root移動を角速度へ変換するときに使う最小Bone長を保持する。
constexpr float SwayRootInertiaMinimumBoneLength = 0.02f;

/// <summary>
/// Model一覧とPhysicsの生成先を接続する。
/// </summary>
/// <param name="physics">Physicsの生成・解除先</param>
/// <param name="models">参照するModel一覧</param>
void ModelPhysics::Bind(PhysicsSystem &physics, std::vector<ModelInstance> &models) {

	m_physicsSystem = &physics;
	m_models = &models;

}
/// <summary>
/// Swayの評価状態を変更する。
/// </summary>
/// <param name="enabled">評価するならtrue</param>
void ModelPhysics::SetEnabled(bool enabled) {

	m_enabled = enabled;

}
/// <summary>
/// Swayの評価状態を取得する。
/// </summary>
/// <returns>有効ならtrue</returns>
bool ModelPhysics::IsEnabled() const {

	return m_enabled;

}
/// <summary>
/// Swayの補間秒数を変更する。
/// </summary>
/// <param name="seconds">現在Frameの秒数</param>
void ModelPhysics::SetFrameDelta(float seconds) {

	m_frameDeltaSeconds = seconds;

}
/// <summary>
/// 接続済みのModel一覧を取得し、未接続の実行を拒否する。
/// </summary>
/// <returns>接続したModel一覧</returns>
std::vector<ModelInstance> &ModelPhysics::Models() const {

	if (m_models == nullptr) {

		throw std::runtime_error("ModelPhysicsは接続されていません。");

	}
	return *m_models;

}
/// <summary>
/// 揺れ物とModelの当たり判定を物理世界へ作る。
/// </summary>
void ModelPhysics::InitializeModelPhysics() {

	if (m_physicsSystem == nullptr) {

		throw std::runtime_error("PhysicsSystemは接続されていません。");

	}

	for (UINT modelIndex = 0; modelIndex < static_cast<UINT>(Models().size()); ++modelIndex) {

		ModelInstance &model = Models()[modelIndex];
		model.physicsBodyHandle = m_physicsSystem->AddBody(model.transform, model.physics);

	}

	InitializeSwayChains();

}

/// <summary>
/// このRendererが作った揺れ物の物体とJointを捨てる。Gameの物体は残す。
/// </summary>
void ModelPhysics::ReleaseModelPhysics() {

	if (m_physicsSystem == nullptr) {

		return;

	}

	for (ModelInstance &model : Models()) {

		for (SwayChainRuntime &chain : model.swayChains) {

			for (SwayBoneRuntime &swayBone : chain.bones) {

				if (swayBone.jointHandle != PhysicsSystem::InvalidJointHandle) {

					m_physicsSystem->RemoveJoint(swayBone.jointHandle);
					swayBone.jointHandle = PhysicsSystem::InvalidJointHandle;

				}

			}

		}

		for (SwayColliderRuntime &collider : model.swayColliders) {

			if (collider.physicsBodyHandle != PhysicsSystem::InvalidBodyHandle) {

				m_physicsSystem->RemoveBody(collider.physicsBodyHandle);
				collider.physicsBodyHandle = PhysicsSystem::InvalidBodyHandle;

			}

		}

		for (SwayChainRuntime &chain : model.swayChains) {

			for (SwayBoneRuntime &swayBone : chain.bones) {

				if (swayBone.physicsBodyHandle != PhysicsSystem::InvalidBodyHandle) {

					m_physicsSystem->RemoveBody(swayBone.physicsBodyHandle);
					swayBone.physicsBodyHandle = PhysicsSystem::InvalidBodyHandle;

				}

			}
			if (chain.attachBodyHandle != PhysicsSystem::InvalidBodyHandle) {

				m_physicsSystem->RemoveBody(chain.attachBodyHandle);
				chain.attachBodyHandle = PhysicsSystem::InvalidBodyHandle;

			}

		}

		if (model.physicsBodyHandle != PhysicsSystem::InvalidBodyHandle) {

			m_physicsSystem->RemoveBody(model.physicsBodyHandle);
			model.physicsBodyHandle = PhysicsSystem::InvalidBodyHandle;

		}

	}

}

/// <summary>
/// Character Rootの位置・回転変化をSway Physics全体へ剛体的に適用し、
/// 不安定な座標ずれを発生させず相対PoseとVelocityを維持する。
/// </summary>
/// <param name="model">更新対象Sway Model</param>
/// <param name="newTransform">同期する新しいModel Root Transform</param>
void ModelPhysics::RebaseSwayRootTransform(ModelInstance &model, const Transform &newTransform) {

	if (m_physicsSystem == nullptr || (model.swayChains.empty() && model.swayColliders.empty())) {

		return;

	}

	const bool positionUnchanged = model.transform.position.x == newTransform.position.x &&
	                               model.transform.position.y == newTransform.position.y &&
	                               model.transform.position.z == newTransform.position.z;
	const bool rotationUnchanged =
	    model.transform.useQuaternion == newTransform.useQuaternion &&
	    (model.transform.useQuaternion
	         ? model.transform.rotationQuaternion.x == newTransform.rotationQuaternion.x &&
	               model.transform.rotationQuaternion.y == newTransform.rotationQuaternion.y &&
	               model.transform.rotationQuaternion.z == newTransform.rotationQuaternion.z &&
	               model.transform.rotationQuaternion.w == newTransform.rotationQuaternion.w
	         : model.transform.rotation.x == newTransform.rotation.x &&
	               model.transform.rotation.y == newTransform.rotation.y &&
	               model.transform.rotation.z == newTransform.rotation.z);
	if (positionUnchanged && rotationUnchanged) {

		return;

	}
	for (SwayChainRuntime &chain : model.swayChains) {

		m_physicsSystem->RebaseBody(chain.attachBodyHandle, model.transform, newTransform);
		for (SwayBoneRuntime &swayBone : chain.bones) {

			m_physicsSystem->RebaseBody(swayBone.physicsBodyHandle, model.transform, newTransform);

		}

	}
	for (SwayColliderRuntime &collider : model.swayColliders) {

		m_physicsSystem->RebaseBody(collider.physicsBodyHandle, model.transform, newTransform);

	}

}

namespace {

/// <summary>
/// 前のFrameから今のFrameまでのRootの移動と回転。
/// </summary>
struct RootMotionDelta {

	// Rootの移動量を保持する。
	DirectX::XMVECTOR translation;
	// 移動量の長さを保持する。
	float translationLength = 0.0f;
	// 回転の軸（長さ1）を保持する。回転が無ければ0。
	DirectX::XMVECTOR rotationAxis;
	// 回転の角度（ラジアン、0からπ）を保持する。
	float rotationAngle = 0.0f;

};

/// <summary>
/// Transformの回転を、長さ1のQuaternionとして読む。
/// </summary>
/// <param name="transform">読むTransform</param>
/// <returns>回転のQuaternion</returns>
DirectX::XMVECTOR LoadRootRotationQuaternion(const Transform &transform) {

	if (transform.useQuaternion) {

		return DirectX::XMQuaternionNormalize(DirectX::XMLoadFloat4(&transform.rotationQuaternion));

	}
	return DirectX::XMQuaternionRotationRollPitchYaw(transform.rotation.x, transform.rotation.y, transform.rotation.z);

}

/// <summary>
/// ベクトルの長さが上限を超えていれば、向きを保って上限の長さへ縮める。
/// </summary>
/// <param name="value">縮めるベクトル</param>
/// <param name="maximumLength">長さの上限</param>
/// <returns>上限以内のベクトル</returns>
DirectX::XMVECTOR ClampVectorLength(DirectX::XMVECTOR value, float maximumLength) {

	const float length = DirectX::XMVectorGetX(DirectX::XMVector3Length(value));
	if (length > maximumLength && length > 0.000001f) {

		return DirectX::XMVectorScale(value, maximumLength / length);

	}
	return value;

}

/// <summary>
/// 2つのTransformの間の移動と回転を求める。回転は短い向き（0からπ）の軸と角度にする。
/// </summary>
/// <param name="previous">前のFrameのRoot</param>
/// <param name="current">今のFrameのRoot</param>
/// <returns>移動と回転</returns>
RootMotionDelta MeasureRootMotion(const Transform &previous, const Transform &current) {

	RootMotionDelta delta{};
	delta.translation =
	    DirectX::XMVectorSubtract(DirectX::XMLoadFloat3(&current.position), DirectX::XMLoadFloat3(&previous.position));
	delta.translationLength = DirectX::XMVectorGetX(DirectX::XMVector3Length(delta.translation));
	DirectX::XMVECTOR rotationDelta = DirectX::XMQuaternionNormalize(DirectX::XMQuaternionMultiply(
	    DirectX::XMQuaternionInverse(LoadRootRotationQuaternion(previous)), LoadRootRotationQuaternion(current)));
	if (DirectX::XMVectorGetW(rotationDelta) < 0.0f) {

		rotationDelta = DirectX::XMVectorNegate(rotationDelta);

	}
	DirectX::XMQuaternionToAxisAngle(&delta.rotationAxis, &delta.rotationAngle, rotationDelta);
	delta.rotationAxis = DirectX::XMVectorSetW(delta.rotationAxis, 0.0f);
	delta.rotationAxis = DirectX::XMVectorGetX(DirectX::XMVector3LengthSq(delta.rotationAxis)) > 0.000001f
	                         ? DirectX::XMVector3Normalize(delta.rotationAxis)
	                         : DirectX::XMVectorZero();
	return delta;

}

/// <summary>
/// Rootの動きの記録を消す。次に動きを測る時は、今の位置から始める。
/// </summary>
/// <param name="model">記録を消すModel</param>
/// <param name="initialized">今のTransformを前のFrameとして記録済みにする場合はtrue</param>
void ResetSwayRootMotion(ModelInstance &model, bool initialized) {

	if (initialized) {

		model.previousSwayRootTransform = model.transform;

	}
	model.previousSwayRootVelocity = {0.0f, 0.0f, 0.0f};
	model.previousSwayRootAngularVelocity = {0.0f, 0.0f, 0.0f};
	model.swayRootMotionInitialized = initialized;

}

} // namespace

/// <summary>
/// Character Rootの加減速と旋回を安全に制限した角速度としてSway Boneへ戻す。
/// 瞬間移動や大きな向きの変更は加減速として扱わず、記録だけを今のRootへ合わせる。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void ModelPhysics::ApplySwayRootInertia(double deltaSeconds) {

	if (m_physicsSystem == nullptr) {

		return;

	}
	const float frameDeltaSeconds = static_cast<float>(std::clamp(deltaSeconds, 1.0 / 1000.0, 0.1));
	for (ModelInstance &model : Models()) {

		if (model.swayChains.empty() || !m_enabled) {

			ResetSwayRootMotion(model, false);
			continue;

		}
		if (!model.swayRootMotionInitialized) {

			ResetSwayRootMotion(model, true);
			continue;

		}
		const RootMotionDelta motion = MeasureRootMotion(model.previousSwayRootTransform, model.transform);
		if (motion.translationLength > SwayRootInertiaMaximumTranslationDiscontinuity ||
		    motion.rotationAngle > SwayRootInertiaMaximumRotationDiscontinuity) {

			ResetSwayRootMotion(model, true);
			continue;

		}

		// 前のFrameからの速度の変化だけを、上限で抑えて揺れ物へ渡す。
		const DirectX::XMVECTOR rootVelocity = DirectX::XMVectorScale(motion.translation, 1.0f / frameDeltaSeconds);
		const DirectX::XMVECTOR rootAngularVelocity =
		    DirectX::XMVectorScale(motion.rotationAxis, motion.rotationAngle / frameDeltaSeconds);
		const DirectX::XMVECTOR rootVelocityChange =
		    ClampVectorLength(DirectX::XMVectorSubtract(rootVelocity, DirectX::XMLoadFloat3(&model.previousSwayRootVelocity)),
		                      SwayRootInertiaMaximumLinearVelocityChange);
		const DirectX::XMVECTOR rootAngularVelocityChange = ClampVectorLength(
		    DirectX::XMVectorSubtract(rootAngularVelocity, DirectX::XMLoadFloat3(&model.previousSwayRootAngularVelocity)),
		    SwayRootInertiaMaximumAngularVelocityChange);
		model.previousSwayRootTransform = model.transform;
		DirectX::XMStoreFloat3(&model.previousSwayRootVelocity, rootVelocity);
		DirectX::XMStoreFloat3(&model.previousSwayRootAngularVelocity, rootAngularVelocity);

		const std::size_t chainCount = std::min(model.swayChains.size(), model.swayChainSettings.size());
		for (std::size_t chainIndex = 0; chainIndex < chainCount; ++chainIndex) {

			KickSwayChain(model.swayChains[chainIndex], model.swayChainSettings[chainIndex], rootVelocityChange,
			              rootAngularVelocityChange);

		}

	}

}

/// <summary>
/// Rootの速度の変化と逆向きの慣性を、揺れ物の各Boneの角速度へ足す。移動の分は親からBoneへの向きとの外積で回す量へ直す。
/// </summary>
/// <param name="chain">揺れ物の列</param>
/// <param name="chainSettings">列の慣性の強さ</param>
/// <param name="rootVelocityChange">Rootの速度の変化</param>
/// <param name="rootAngularVelocityChange">Rootの角速度の変化</param>
void ModelPhysics::KickSwayChain(SwayChainRuntime &chain, const SwayChainSettings &chainSettings,
                                 DirectX::FXMVECTOR rootVelocityChange, DirectX::FXMVECTOR rootAngularVelocityChange) {

	DirectX::XMVECTOR parentPosition = DirectX::XMLoadFloat3(&chain.attachTransform.position);
	for (SwayBoneRuntime &swayBone : chain.bones) {

		const DirectX::XMVECTOR childPosition = DirectX::XMLoadFloat3(&swayBone.bodyTransform.position);
		const DirectX::XMVECTOR parentToChild = DirectX::XMVectorSubtract(childPosition, parentPosition);
		const float parentToChildLengthSquared =
		    std::max(DirectX::XMVectorGetX(DirectX::XMVector3LengthSq(parentToChild)),
		             SwayRootInertiaMinimumBoneLength * SwayRootInertiaMinimumBoneLength);
		const DirectX::XMVECTOR inertialLinearVelocity =
		    DirectX::XMVectorScale(rootVelocityChange, -chainSettings.rootTranslationInertia);
		const DirectX::XMVECTOR translationAngularKick = DirectX::XMVectorScale(
		    DirectX::XMVector3Cross(parentToChild, inertialLinearVelocity), 1.0f / parentToChildLengthSquared);
		const DirectX::XMVECTOR rotationAngularKick =
		    DirectX::XMVectorScale(rootAngularVelocityChange, -chainSettings.rootRotationInertia);
		const DirectX::XMVECTOR angularKick =
		    ClampVectorLength(DirectX::XMVectorAdd(translationAngularKick, rotationAngularKick), SwayRootInertiaMaximumAngularKick);

		const DirectX::XMFLOAT3 currentAngularVelocity = m_physicsSystem->GetAngularVelocity(swayBone.physicsBodyHandle);
		const DirectX::XMVECTOR resultingAngularVelocity = ClampVectorLength(
		    DirectX::XMVectorAdd(DirectX::XMLoadFloat3(&currentAngularVelocity), angularKick), SwayRootInertiaMaximumAngularSpeed);
		DirectX::XMFLOAT3 resultingAngularVelocityValue;
		DirectX::XMStoreFloat3(&resultingAngularVelocityValue, resultingAngularVelocity);
		m_physicsSystem->SetAngularVelocity(swayBone.physicsBodyHandle, resultingAngularVelocityValue);
		parentPosition = childPosition;

	}

}

namespace {

/// <summary>
/// ModelのColliderへ、衝突Filterで使う1ビットずつの番号を割り当てる。番号は全Modelを通して数え、上限を超えたら例外にする。
/// </summary>
/// <param name="model">Colliderの設定を持つModel</param>
/// <param name="nextSwayColliderId">次に使うビットの位置。割り当てた数だけ進める</param>
/// <returns>Collider名ごとのビット</returns>
std::unordered_map<std::string, std::uint32_t> AssignSwayColliderIds(const ModelInstance &model, UINT &nextSwayColliderId) {

	if (nextSwayColliderId + model.swayColliderSettings.size() > SwayColliderMaximumCount) {

		throw std::runtime_error("衝突フィルターで扱える揺れ物コライダーの数を超えています。");

	}
	std::unordered_map<std::string, std::uint32_t> swayColliderIds;
	for (const SwayColliderSettings &colliderSettings : model.swayColliderSettings) {

		if (!swayColliderIds.emplace(colliderSettings.name, 1u << nextSwayColliderId).second) {

			throw std::runtime_error("揺れ物のコライダー名が重複して設定されています: " + colliderSettings.name);

		}
		++nextSwayColliderId;

	}
	return swayColliderIds;

}

/// <summary>
/// 揺れ物の1つのBoneの剛体の設定を作る。頭や体のColliderと当てる指定があればそのLayerとだけ衝突し、除外したColliderとは当たらない。
/// </summary>
/// <param name="chainSettings">揺れ物の列の設定</param>
/// <param name="boneSettings">Boneの設定</param>
/// <param name="swayColliderIds">Collider名ごとのビット</param>
/// <returns>剛体の設定</returns>
PhysicsSettings CreateSwayBonePhysics(const SwayChainSettings &chainSettings, const SwayBoneSettings &boneSettings,
                                      const std::unordered_map<std::string, std::uint32_t> &swayColliderIds) {

	PhysicsSettings bonePhysics;
	bonePhysics.bodyType = PhysicsBodyType::Dynamic;
	bonePhysics.shapeType = chainSettings.shapeType;
	bonePhysics.size = chainSettings.size;
	bonePhysics.density = chainSettings.density;
	bonePhysics.gravityScale = chainSettings.gravityScale;
	bonePhysics.debugDraw = chainSettings.debugDraw;
	// Root移動はSway全体をRebaseするため、Sway Boneは離散Collisionで解決する。
	// Speculative CCDは今回のRebase構成でPhysX Bounds Assertの経路になったため使用しない。
	bonePhysics.enableSpeculativeCcd = false;
	bonePhysics.solverPositionIterations = SwaySolverPositionIterationCount;
	bonePhysics.solverVelocityIterations = SwaySolverVelocityIterationCount;
	bonePhysics.maximumDepenetrationVelocity = SwayMaximumDepenetrationVelocity;
	std::uint32_t collisionMask = 0;
	if (chainSettings.collideWithHeadCollider) {

		collisionMask |= PhysicsCollisionLayerSwayHeadCollider;

	}
	if (chainSettings.collideWithBodyCollider) {

		collisionMask |= PhysicsCollisionLayerSwayBodyCollider;

	}
	bonePhysics.disableCollision = collisionMask == 0;
	if (collisionMask != 0) {

		bonePhysics.collisionLayer = PhysicsCollisionLayerSway;
		bonePhysics.collisionMask = collisionMask;

	}
	for (const std::string &ignoredColliderName : boneSettings.ignoredColliderNames) {

		const auto colliderIterator = swayColliderIds.find(ignoredColliderName);
		if (colliderIterator == swayColliderIds.end()) {

			throw std::runtime_error("除外する揺れ物のコライダーが見つかりません: " + ignoredColliderName);

		}
		bonePhysics.ignoredCollisionIds |= colliderIterator->second;

	}
	return bonePhysics;

}

} // namespace

/// <summary>
/// 揺れ物を持つModelごとに、今の姿勢から付け先・揺れるBone・Colliderの剛体とJointを作る。Bone名や親子関係の誤りは例外にする。
/// </summary>
void ModelPhysics::InitializeSwayChains() {

	UINT nextSwayColliderId = 0;
	for (ModelInstance &model : Models()) {

		if (model.swayChainSettings.empty() && model.swayColliderSettings.empty()) {

			continue;

		}
		if (!model.useSkinning) {

			throw std::runtime_error("揺れ物のボーン列にはスキニングモデルが必要です。");

		}
		model.swayLocalOverrideEnabled.assign(model.skeletonNodes.size(), 0);
		model.swayLocalOverrides.resize(model.skeletonNodes.size());
		for (DirectX::XMFLOAT4X4 &overrideMatrix : model.swayLocalOverrides) {

			DirectX::XMStoreFloat4x4(&overrideMatrix, DirectX::XMMatrixIdentity());

		}
		const std::vector<DirectX::XMMATRIX> globalNodeTransforms =
		    BuildGlobalNodeTransforms(model, EvaluateAnimatedLocalTransforms(model));
		const std::unordered_map<std::string, std::uint32_t> swayColliderIds = AssignSwayColliderIds(model, nextSwayColliderId);

		// AddBody は渡した Transform へのポインタを保持するため、ベクタへ後から移動させると不正参照になる。
		// あらかじめ領域を確保し、その場で確定した要素へ AddBody するようにする。
		model.swayChains.reserve(model.swayChainSettings.size());
		std::vector<char> configuredSwayNodes(model.skeletonNodes.size(), 0);
		for (const SwayChainSettings &chainSettings : model.swayChainSettings) {

			InitializeSwayChain(model, chainSettings, globalNodeTransforms, swayColliderIds, configuredSwayNodes);

		}
		InitializeSwayColliders(model, globalNodeTransforms, swayColliderIds);

	}

}

/// <summary>
/// 揺れ物の1つの列を作る。付け先は動かすだけの剛体にし、揺れるBoneを親から順にD6 Jointでつなぐ。
/// Boneは直接の親子の順で並び、他の列と重ならないことを確かめる。
/// </summary>
/// <param name="model">揺れ物を持つModel</param>
/// <param name="chainSettings">列の設定</param>
/// <param name="globalNodeTransforms">今の姿勢のNodeの全体Transform</param>
/// <param name="swayColliderIds">Collider名ごとのビット</param>
/// <param name="configuredSwayNodes">揺れ物に使ったNodeの印。重複の検出に使い、この列のBoneを書き足す</param>
void ModelPhysics::InitializeSwayChain(ModelInstance &model, const SwayChainSettings &chainSettings,
                                       const std::vector<DirectX::XMMATRIX> &globalNodeTransforms,
                                       const std::unordered_map<std::string, std::uint32_t> &swayColliderIds,
                                       std::vector<char> &configuredSwayNodes) {

	SwayChainRuntime &chain = model.swayChains.emplace_back();
	chain.attachNodeIndex = FindSkeletonNodeIndex(model.skeletonNodes, chainSettings.attachBoneName);
	if (chain.attachNodeIndex < 0) {

		throw std::runtime_error("揺れ物のattachBoneが見つかりません: " + chainSettings.attachBoneName);

	}
	chain.attachTransform =
	    CreateTransformFromMatrix(CreateBoneWorldMatrix(model, globalNodeTransforms[chain.attachNodeIndex]));
	chain.attachTransform.scale = {1.0f, 1.0f, 1.0f};
	PhysicsSettings attachPhysics;
	attachPhysics.bodyType = PhysicsBodyType::Kinematic;
	attachPhysics.shapeType = chainSettings.shapeType;
	attachPhysics.size = chainSettings.size;
	attachPhysics.debugDraw = chainSettings.debugDraw;
	attachPhysics.disableCollision = true;
	chain.attachBodyHandle = m_physicsSystem->AddBody(chain.attachTransform, attachPhysics);

	PhysicsSystem::BodyHandle previousBodyHandle = chain.attachBodyHandle;
	int expectedParentNodeIndex = chain.attachNodeIndex;
	chain.bones.reserve(chainSettings.bones.size());
	for (const SwayBoneSettings &boneSettings : chainSettings.bones) {

		SwayBoneRuntime &swayBone = chain.bones.emplace_back();
		swayBone.nodeIndex = FindSkeletonNodeIndex(model.skeletonNodes, boneSettings.boneName);
		if (swayBone.nodeIndex < 0) {

			throw std::runtime_error("揺れ物のボーンが見つかりません: " + boneSettings.boneName);

		}
		if (model.skeletonNodes[swayBone.nodeIndex].parentIndex != expectedParentNodeIndex) {

			throw std::runtime_error("揺れ物のボーンは直接の親子関係の順に並べてください: " + boneSettings.boneName);

		}
		if (configuredSwayNodes[swayBone.nodeIndex]) {

			throw std::runtime_error("揺れ物のボーンが重複して設定されています: " + boneSettings.boneName);

		}
		configuredSwayNodes[swayBone.nodeIndex] = 1;
		swayBone.bodyTransform =
		    CreateTransformFromMatrix(CreateBoneWorldMatrix(model, globalNodeTransforms[swayBone.nodeIndex]));
		swayBone.bodyTransform.scale = {1.0f, 1.0f, 1.0f};
		swayBone.physicsBodyHandle =
		    m_physicsSystem->AddBody(swayBone.bodyTransform, CreateSwayBonePhysics(chainSettings, boneSettings, swayColliderIds));
		m_physicsSystem->SetBodyDamping(swayBone.physicsBodyHandle, chainSettings.linearDamping, chainSettings.angularDamping);
		swayBone.jointHandle = m_physicsSystem->CreateD6SwayJoint(previousBodyHandle, swayBone.physicsBodyHandle,
		                                                          chainSettings.driveStiffness, chainSettings.driveDamping,
		                                                          chainSettings.twistLimit, chainSettings.swingLimit);
		previousBodyHandle = swayBone.physicsBodyHandle;
		expectedParentNodeIndex = swayBone.nodeIndex;

	}

}

/// <summary>
/// 揺れ物が当たる頭と体のColliderを、動かすだけの剛体として作る。揺れ物のLayerとだけ衝突する。
/// </summary>
/// <param name="model">Colliderの設定を持つModel</param>
/// <param name="globalNodeTransforms">今の姿勢のNodeの全体Transform</param>
/// <param name="swayColliderIds">Collider名ごとのビット</param>
void ModelPhysics::InitializeSwayColliders(ModelInstance &model, const std::vector<DirectX::XMMATRIX> &globalNodeTransforms,
                                           const std::unordered_map<std::string, std::uint32_t> &swayColliderIds) {

	model.swayColliders.reserve(model.swayColliderSettings.size());
	for (const SwayColliderSettings &colliderSettings : model.swayColliderSettings) {

		const int nodeIndex = FindSkeletonNodeIndex(model.skeletonNodes, colliderSettings.boneName);
		if (nodeIndex < 0) {

			throw std::runtime_error("揺れ物のコライダーのボーンが見つかりません: " + colliderSettings.boneName);

		}
		SwayColliderRuntime &collider = model.swayColliders.emplace_back();
		collider.nodeIndex = nodeIndex;
		collider.localPosition = colliderSettings.localPosition;
		collider.bodyTransform = CreateSwayColliderTransform(model, globalNodeTransforms[nodeIndex], collider.localPosition);
		PhysicsSettings colliderPhysics;
		colliderPhysics.bodyType = PhysicsBodyType::Kinematic;
		colliderPhysics.shapeType = colliderSettings.shapeType;
		colliderPhysics.size = colliderSettings.size;
		colliderPhysics.debugDraw = colliderSettings.debugDraw;
		// Kinematic Sway ColliderもSway Boneと同じ理由でSpeculative CCDを使用しない。
		colliderPhysics.enableSpeculativeCcd = false;
		colliderPhysics.collisionLayer = colliderSettings.group == SwayColliderGroup::Head
		                                     ? PhysicsCollisionLayerSwayHeadCollider
		                                     : PhysicsCollisionLayerSwayBodyCollider;
		colliderPhysics.collisionMask = PhysicsCollisionLayerSway;
		colliderPhysics.collisionId = swayColliderIds.at(colliderSettings.name);
		collider.physicsBodyHandle = m_physicsSystem->AddBody(collider.bodyTransform, colliderPhysics);

	}

}

/// <summary>
/// 物理の結果を、揺れ物の骨の姿勢へ戻す。
/// </summary>
void ModelPhysics::UpdateSwayChains() {

	for (ModelInstance &model : Models()) {

		if (model.swayChains.empty()) {

			continue;

		}

		std::vector<DirectX::XMMATRIX> localNodeTransforms = EvaluateAnimatedLocalTransforms(model);
		const std::size_t chainSettingsCount = std::min(model.swayChains.size(), model.swayChainSettings.size());
		for (std::size_t chainIndex = 0; chainIndex < chainSettingsCount; ++chainIndex) {

			SwayChainRuntime &chain = model.swayChains[chainIndex];
			const SwayChainSettings &chainSettings = model.swayChainSettings[chainIndex];
			// animationFollowは60FPS換算の1Frameあたりの割合。Frame時間が変わっても同じ追従速度になるよう変換する。
			const float animationFollowFactor =
			    chainSettings.animationFollow <= 0.0f
			        ? 0.0f
			        : 1.0f -
			              std::pow(1.0f - std::min(chainSettings.animationFollow, 0.999f), m_frameDeltaSeconds * 60.0f);
			// 平滑化の時定数(秒)から、このFrameで目標へ近づける割合を求める。
			const float smoothingFactor =
			    chainSettings.displaySmoothingSeconds <= 0.0f
			        ? 1.0f
			        : 1.0f - std::exp(-m_frameDeltaSeconds / chainSettings.displaySmoothingSeconds);
			DirectX::XMMATRIX parentWorld = CreateWorldMatrix(chain.attachTransform);

			for (SwayBoneRuntime &swayBone : chain.bones) {

				const DirectX::XMMATRIX boneWorld = CreateWorldMatrix(swayBone.bodyTransform);
				DirectX::XMVECTOR parentDeterminant{};
				const DirectX::XMMATRIX simulatedLocalTransform =
				    boneWorld * DirectX::XMMatrixInverse(&parentDeterminant, parentWorld);
				bool clamped = false;
				const DirectX::XMMATRIX localTransform = CreateSwayLocalTransform(
				    localNodeTransforms[swayBone.nodeIndex], simulatedLocalTransform, animationFollowFactor,
				    chainSettings.maxAngleFromAnimation, smoothingFactor, swayBone.displayRotation,
				    swayBone.hasDisplayRotation, clamped);
				// 描画だけ制限しても物理Bodyが暴れ続けるため、制限に当たったBodyは角速度を半分へ落として制限内へ収まりやすくする。
				if (clamped) {

					const DirectX::XMFLOAT3 angularVelocity =
					    m_physicsSystem->GetAngularVelocity(swayBone.physicsBodyHandle);
					m_physicsSystem->SetAngularVelocity(
					    swayBone.physicsBodyHandle,
					    {angularVelocity.x * 0.5f, angularVelocity.y * 0.5f, angularVelocity.z * 0.5f});

				}
				DirectX::XMStoreFloat4x4(&model.swayLocalOverrides[swayBone.nodeIndex], localTransform);
				model.swayLocalOverrideEnabled[swayBone.nodeIndex] = 1;
				localNodeTransforms[swayBone.nodeIndex] = localTransform;
				parentWorld = boneWorld;

			}

		}

	}

}

/// <summary>
/// Animation Clipの不連続切替後にSway Physicsを新しいAnimation Poseへ再同期する。
/// </summary>
void ModelPhysics::ResetDiscontinuousSwayPoses() {

	if (m_physicsSystem == nullptr) {

		return;

	}
	for (ModelInstance &model : Models()) {

		if (!model.swayPoseResetPending) {

			continue;

		}
		model.swayPoseResetPending = false;
		std::fill(model.swayLocalOverrideEnabled.begin(), model.swayLocalOverrideEnabled.end(), 0);
		const std::vector<DirectX::XMMATRIX> animatedLocalTransforms = EvaluateAnimatedLocalTransforms(model);
		const std::vector<DirectX::XMMATRIX> animatedGlobalTransforms =
		    BuildGlobalNodeTransforms(model, animatedLocalTransforms);

		// 旧Clipの速度やConstraint誤差を新Clipへ持ち越さないよう、
		// Chain全体を同じAnimation Poseへ移してDynamic Bodyの運動を消す。
		for (SwayChainRuntime &chain : model.swayChains) {

			chain.attachTransform = CreateTransformFromMatrix(
			    CreateBoneWorldMatrix(model, animatedGlobalTransforms[chain.attachNodeIndex]));
			chain.attachTransform.scale = {1.0f, 1.0f, 1.0f};
			m_physicsSystem->SetBodyTransform(chain.attachBodyHandle, chain.attachTransform);
			PhysicsSystem::BodyHandle previousBodyHandle = chain.attachBodyHandle;

			for (SwayBoneRuntime &swayBone : chain.bones) {

				swayBone.bodyTransform = CreateTransformFromMatrix(
				    CreateBoneWorldMatrix(model, animatedGlobalTransforms[swayBone.nodeIndex]));
				swayBone.bodyTransform.scale = {1.0f, 1.0f, 1.0f};
				swayBone.hasDisplayRotation = false;
				m_physicsSystem->ResetDynamicBody(swayBone.physicsBodyHandle, swayBone.bodyTransform);
				m_physicsSystem->ResetSwayJointFrames(swayBone.jointHandle, previousBodyHandle,
				                                      swayBone.physicsBodyHandle);
				previousBodyHandle = swayBone.physicsBodyHandle;

			}

		}
		for (SwayColliderRuntime &collider : model.swayColliders) {

			collider.bodyTransform = CreateSwayColliderTransform(model, animatedGlobalTransforms[collider.nodeIndex],
			                                                     collider.localPosition);
			m_physicsSystem->SetBodyTransform(collider.physicsBodyHandle, collider.bodyTransform);

		}
		model.previousSwayRootVelocity = {0.0f, 0.0f, 0.0f};
		model.previousSwayRootAngularVelocity = {0.0f, 0.0f, 0.0f};
		model.swayRootMotionInitialized = false;
		for (SwayChainRuntime &chain : model.swayChains) {

			chain.hasPreviousAttachModel = false;

		}

	}

}

/// <summary>
/// Attach Boneの前FrameからのModel空間の動きのうち、慣性として残さない分だけ揺れ物を剛体的に運ぶ。
/// 攻撃などで頭が素早く動いても、揺れ物へ伝わる加速を一部に抑え、Joint Driveが急に引っ張られるのを防ぐ。
/// </summary>
/// <param name="chain">運ぶSway Chain</param>
/// <param name="settings">Chainの物理設定</param>
/// <param name="currentAttachModel">今FrameのAttach BoneのModel空間Matrix</param>
/// <param name="modelWorld">ModelのWorld Matrix</param>
void ModelPhysics::CarrySwayChainWithAttach(SwayChainRuntime &chain, const SwayChainSettings &settings,
                                            const DirectX::XMMATRIX &currentAttachModel,
                                            const DirectX::XMMATRIX &modelWorld) {

	DirectX::XMVECTOR previousScale{};
	DirectX::XMVECTOR previousRotation{};
	DirectX::XMVECTOR previousTranslation{};
	DirectX::XMVECTOR currentScale{};
	DirectX::XMVECTOR currentRotation{};
	DirectX::XMVECTOR currentTranslation{};
	if (!DirectX::XMMatrixDecompose(&previousScale, &previousRotation, &previousTranslation,
	                                DirectX::XMLoadFloat4x4(&chain.previousAttachModel)) ||
	    !DirectX::XMMatrixDecompose(&currentScale, &currentRotation, &currentTranslation, currentAttachModel)) {

		return;

	}

	// 慣性として残す割合以外を運ぶ。Teleportのような大きな動きは全量運び、揺れ物が置いて行かれないようにする。
	float carry = 1.0f - settings.attachInertia;
	const float distance = DirectX::XMVectorGetX(
	    DirectX::XMVector3Length(DirectX::XMVectorSubtract(currentTranslation, previousTranslation)));
	const float cosine = std::clamp(
	    std::fabs(DirectX::XMVectorGetX(DirectX::XMQuaternionDot(previousRotation, currentRotation))), 0.0f, 1.0f);
	const float angle = 2.0f * std::acos(cosine);
	if (distance > SwayAttachTeleportDistance || angle > SwayAttachTeleportAngle) {

		carry = 1.0f;

	}
	if (carry <= 0.0f) {

		return;

	}

	const DirectX::XMMATRIX fromModel = DirectX::XMMatrixRotationQuaternion(previousRotation) *
	                                    DirectX::XMMatrixTranslationFromVector(previousTranslation);
	const DirectX::XMMATRIX toModel =
	    DirectX::XMMatrixRotationQuaternion(DirectX::XMQuaternionSlerp(previousRotation, currentRotation, carry)) *
	    DirectX::XMMatrixTranslationFromVector(DirectX::XMVectorLerp(previousTranslation, currentTranslation, carry));
	Transform fromWorld = CreateTransformFromMatrix(fromModel * modelWorld);
	Transform toWorld = CreateTransformFromMatrix(toModel * modelWorld);
	fromWorld.scale = {1.0f, 1.0f, 1.0f};
	toWorld.scale = {1.0f, 1.0f, 1.0f};
	for (SwayBoneRuntime &swayBone : chain.bones) {

		m_physicsSystem->RebaseBody(swayBone.physicsBodyHandle, fromWorld, toWorld);

		// 残った慣性でも暴れすぎないよう、移動速度に上限を設ける。
		if (settings.maxLinearSpeed > 0.0f) {

			const DirectX::XMFLOAT3 velocity = m_physicsSystem->GetLinearVelocity(swayBone.physicsBodyHandle);
			const DirectX::XMVECTOR velocityVector = DirectX::XMLoadFloat3(&velocity);
			const float speed = DirectX::XMVectorGetX(DirectX::XMVector3Length(velocityVector));
			if (speed > settings.maxLinearSpeed) {

				DirectX::XMFLOAT3 clamped{};
				DirectX::XMStoreFloat3(&clamped,
				                       DirectX::XMVectorScale(velocityVector, settings.maxLinearSpeed / speed));
				m_physicsSystem->SetLinearVelocity(swayBone.physicsBodyHandle, clamped);

			}

		}

	}

}

/// <summary>
/// Animationの姿勢を、揺れ物の根元の目標として物理へ渡す。
/// </summary>
void ModelPhysics::UpdateSwayKinematicTargets() {

	for (ModelInstance &model : Models()) {

		if (model.swayChains.empty() && model.swayColliders.empty()) {

			continue;

		}

		std::fill(model.swayLocalOverrideEnabled.begin(), model.swayLocalOverrideEnabled.end(), 0);
		const std::vector<DirectX::XMMATRIX> animatedLocalTransforms = EvaluateAnimatedLocalTransforms(model);
		const std::vector<DirectX::XMMATRIX> animatedGlobalTransforms =
		    BuildGlobalNodeTransforms(model, animatedLocalTransforms);

		const DirectX::XMMATRIX modelWorld = CreateWorldMatrix(model.transform);
		const std::size_t chainCount = std::min(model.swayChains.size(), model.swayChainSettings.size());
		for (std::size_t chainIndex = 0; chainIndex < chainCount; ++chainIndex) {

			SwayChainRuntime &chain = model.swayChains[chainIndex];
			const SwayChainSettings &chainSettings = model.swayChainSettings[chainIndex];

			// Attach Boneの動きの大半を揺れ物ごと運び、慣性として残す分だけJoint Driveに追わせる。
			const DirectX::XMMATRIX attachModel =
			    CreateBoneModelMatrix(model, animatedGlobalTransforms[chain.attachNodeIndex]);
			if (m_enabled && chain.hasPreviousAttachModel && chainSettings.attachInertia < 1.0f) {

				CarrySwayChainWithAttach(chain, chainSettings, attachModel, modelWorld);

			}
			DirectX::XMStoreFloat4x4(&chain.previousAttachModel, attachModel);
			chain.hasPreviousAttachModel = true;

			chain.attachTransform = CreateTransformFromMatrix(
			    CreateBoneWorldMatrix(model, animatedGlobalTransforms[chain.attachNodeIndex]));
			chain.attachTransform.scale = {1.0f, 1.0f, 1.0f};
			m_physicsSystem->SetKinematicTarget(chain.attachBodyHandle, chain.attachTransform);

		}

		for (SwayColliderRuntime &collider : model.swayColliders) {

			collider.bodyTransform = CreateSwayColliderTransform(model, animatedGlobalTransforms[collider.nodeIndex],
			                                                     collider.localPosition);
			m_physicsSystem->SetKinematicTarget(collider.physicsBodyHandle, collider.bodyTransform);

		}

	}

}
