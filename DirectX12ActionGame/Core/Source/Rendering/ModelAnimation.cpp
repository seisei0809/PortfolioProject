#include "pch.h"
#include "ModelAnimation.h"

#include "CoreUtilities.h"

/// <summary>
/// Animation Clip名を大小文字差を吸収して照合する。
/// </summary>
/// <param name="importedName">対象を識別するimported名</param>
/// <param name="requestedName">対象を識別するrequested名</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool MatchesAnimationClipName(const std::string &importedName, const std::string &requestedName) {

	if (importedName == requestedName) {

		return true;

	}
	const size_t separatorIndex = importedName.find_last_of("|:");
	return separatorIndex != std::string::npos && importedName.substr(separatorIndex + 1) == requestedName;

}

/// <summary>
/// Vector Key配列をAnimation時刻で補間する。
/// </summary>
/// <param name="keys">Animation ChannelのKey一覧</param>
/// <param name="timeTicks">Animation Clip内の時刻（tick）</param>
/// <param name="fallbackValue">設定がない場合に使用する既定値</param>
/// <returns>SamplingしたVector Keysを返す。</returns>
DirectX::XMVECTOR SampleVectorKeys(const std::vector<AnimationVectorKey> &keys, double timeTicks,
                                   DirectX::XMVECTOR fallbackValue) {

	if (keys.empty()) {

		return fallbackValue;

	}

	if (timeTicks <= keys.front().time || keys.size() == 1) {

		return DirectX::XMLoadFloat3(&keys.front().value);

	}

	for (size_t keyIndex = 0; keyIndex + 1 < keys.size(); ++keyIndex) {

		const AnimationVectorKey &currentKey = keys[keyIndex];
		const AnimationVectorKey &nextKey = keys[keyIndex + 1];
		if (timeTicks > nextKey.time) {

			continue;

		}

		const double interval = nextKey.time - currentKey.time;
		const float blend = interval > 0.0 ? static_cast<float>((timeTicks - currentKey.time) / interval) : 0.0f;
		return DirectX::XMVectorLerp(DirectX::XMLoadFloat3(&currentKey.value), DirectX::XMLoadFloat3(&nextKey.value),
		                             blend);

	}

	return DirectX::XMLoadFloat3(&keys.back().value);

}

/// <summary>
/// Quaternion Key配列をAnimation時刻でSlerpする。
/// </summary>
/// <param name="keys">Animation ChannelのKey一覧</param>
/// <param name="timeTicks">Animation Clip内の時刻（tick）</param>
/// <param name="fallbackValue">設定がない場合に使用する既定値</param>
/// <returns>SamplingしたQuaternion Keysを返す。</returns>
DirectX::XMVECTOR SampleQuaternionKeys(const std::vector<AnimationQuaternionKey> &keys, double timeTicks,
                                       DirectX::XMVECTOR fallbackValue) {

	if (keys.empty()) {

		return fallbackValue;

	}

	if (timeTicks <= keys.front().time || keys.size() == 1) {

		return DirectX::XMQuaternionNormalize(DirectX::XMLoadFloat4(&keys.front().value));

	}

	for (size_t keyIndex = 0; keyIndex + 1 < keys.size(); ++keyIndex) {

		const AnimationQuaternionKey &currentKey = keys[keyIndex];
		const AnimationQuaternionKey &nextKey = keys[keyIndex + 1];
		if (timeTicks > nextKey.time) {

			continue;

		}

		const double interval = nextKey.time - currentKey.time;
		const float blend = interval > 0.0 ? static_cast<float>((timeTicks - currentKey.time) / interval) : 0.0f;
		return DirectX::XMQuaternionSlerp(DirectX::XMLoadFloat4(&currentKey.value),
		                                  DirectX::XMLoadFloat4(&nextKey.value), blend);

	}

	return DirectX::XMQuaternionNormalize(DirectX::XMLoadFloat4(&keys.back().value));

}

/// <summary>
/// Animation ChannelのPosition / Rotation / Scale Keyを現在時刻で補間する。
/// </summary>
/// <param name="channel">Animation変換対象のAssimp NodeAnim Channel</param>
/// <param name="timeTicks">Animation Clip内の時刻（tick）</param>
/// <param name="bindLocalTransform">Model Bind Pose時のBone Local Transform</param>
/// <returns>SamplingしたAnimation Local Transformを返す。</returns>
DirectX::XMMATRIX SampleAnimationLocalTransform(const AnimationNodeChannel &channel, double timeTicks,
                                                const DirectX::XMMATRIX &bindLocalTransform) {

	DirectX::XMVECTOR scale{};
	DirectX::XMVECTOR rotation{};
	DirectX::XMVECTOR translation{};
	if (!DirectX::XMMatrixDecompose(&scale, &rotation, &translation, bindLocalTransform)) {

		scale = DirectX::XMVectorSet(1.0f, 1.0f, 1.0f, 0.0f);
		rotation = DirectX::XMQuaternionIdentity();
		translation = bindLocalTransform.r[3];

	}

	const DirectX::XMVECTOR sampledTranslation = SampleVectorKeys(channel.positionKeys, timeTicks, translation);
	const DirectX::XMVECTOR sampledRotation = SampleQuaternionKeys(channel.rotationKeys, timeTicks, rotation);
	const DirectX::XMVECTOR sampledScale = SampleVectorKeys(channel.scalingKeys, timeTicks, scale);

	return DirectX::XMMatrixScalingFromVector(sampledScale) * DirectX::XMMatrixRotationQuaternion(sampledRotation) *
	       DirectX::XMMatrixTranslationFromVector(sampledTranslation);

}

/// <summary>
/// Skeleton Node Indexを検索する。
/// </summary>
/// <param name="skeletonNodes">Skeleton階層を構成するNode一覧</param>
/// <param name="nodeName">対象を識別するnode名</param>
/// <returns>検索したSkeleton Node Indexを返す。</returns>
int FindSkeletonNodeIndex(const std::vector<SkeletonNode> &skeletonNodes, const std::string &nodeName) {

	for (size_t nodeIndex = 0; nodeIndex < skeletonNodes.size(); ++nodeIndex) {

		if (skeletonNodes[nodeIndex].name == nodeName) {

			return static_cast<int>(nodeIndex);

		}

	}

	return -1;

}

/// <summary>
/// Transform From Matrixを生成する。
/// </summary>
/// <param name="matrix">変換またはGPUへ転送する4x4 Matrix</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
Transform CreateTransformFromMatrix(DirectX::FXMMATRIX matrix) {

	DirectX::XMVECTOR scale{};
	DirectX::XMVECTOR rotation{};
	DirectX::XMVECTOR translation{};
	if (!DirectX::XMMatrixDecompose(&scale, &rotation, &translation, matrix)) {

		throw std::runtime_error("ボーンの変換行列を分解できませんでした。");

	}

	Transform transform;
	DirectX::XMStoreFloat3(&transform.position, translation);
	DirectX::XMStoreFloat4(&transform.rotationQuaternion, DirectX::XMQuaternionNormalize(rotation));
	DirectX::XMStoreFloat3(&transform.scale, scale);
	transform.useQuaternion = true;
	return transform;

}

/// <summary>
/// Sway Local Transformを生成する。
/// </summary>
/// <param name="animatedLocalTransform">Animation Sampling後のBone Local Transform</param>
/// <param name="simulatedLocalTransform">Physics Sway結果を反映したBone Local Transform</param>
/// <param name="animationFollowFactor">このFrameでAnimationの回転へ戻す割合(0〜1)</param>
/// <param name="maxAngleFromAnimation">Animationの回転から離れてよい最大角度(ラジアン)</param>
/// <param name="smoothingFactor">前Frameの描画回転から今Frameの目標回転へ近づける割合(0〜1)。1なら平滑化しない</param>
/// <param name="displayRotation">前Frameの描画回転を読み、今Frameの描画回転を書き戻す入出力</param>
/// <param name="hasDisplayRotation">displayRotationが有効かの入出力</param>
/// <param name="outClamped">最大角度で制限した場合はtrueを書き込む出力先</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
DirectX::XMMATRIX CreateSwayLocalTransform(DirectX::FXMMATRIX animatedLocalTransform,
                                           DirectX::CXMMATRIX simulatedLocalTransform, float animationFollowFactor,
                                           float maxAngleFromAnimation, float smoothingFactor,
                                           DirectX::XMFLOAT4 &displayRotation, bool &hasDisplayRotation,
                                           bool &outClamped) {

	DirectX::XMVECTOR animatedScale{};
	DirectX::XMVECTOR animatedRotation{};
	DirectX::XMVECTOR animatedTranslation{};
	if (!DirectX::XMMatrixDecompose(&animatedScale, &animatedRotation, &animatedTranslation, animatedLocalTransform)) {

		throw std::runtime_error("アニメーションによる揺れ物ボーンの変換行列を分解できませんでした。");

	}

	DirectX::XMVECTOR simulatedScale{};
	DirectX::XMVECTOR simulatedRotation{};
	DirectX::XMVECTOR simulatedTranslation{};
	if (!DirectX::XMMatrixDecompose(&simulatedScale, &simulatedRotation, &simulatedTranslation,
	                                simulatedLocalTransform)) {

		throw std::runtime_error("物理計算による揺れ物ボーンの変換行列を分解できませんでした。");

	}

	// 物理結果を、Animationの回転へ向けて拘束してから描画へ使う。
	// Joint Driveは1つ前の物理Bodyとの相対Poseを保つだけで、頭や胴の急な動きで起きる共振や衝突のばたつきを
	// Animationの姿勢へ戻す力にはならない。そこで物理Bodyの運動はそのままにし、描画するBone回転だけを
	// 「Animationからの最大角度で制限」→「Animationへ一定割合で戻す」→「前Frameの描画回転へ平滑化」の順で拘束する。
	// Joint Drive(SLERP Drive)は休止Poseへ向かう設定のままにし、Animationの姿勢への引き戻しは物理へ力を足さない描画側の拘束だけで行う。
	DirectX::XMVECTOR resultRotation = DirectX::XMQuaternionNormalize(simulatedRotation);
	const DirectX::XMVECTOR animatedRotationNormalized = DirectX::XMQuaternionNormalize(animatedRotation);
	const float dot = DirectX::XMVectorGetX(DirectX::XMQuaternionDot(resultRotation, animatedRotationNormalized));
	const float angle = 2.0f * std::acos(std::clamp(std::fabs(dot), 0.0f, 1.0f));
	outClamped = false;
	if (maxAngleFromAnimation < DirectX::XM_PI && angle > maxAngleFromAnimation && angle > 1.0e-5f) {

		outClamped = true;
		resultRotation =
		    DirectX::XMQuaternionSlerp(animatedRotationNormalized, resultRotation, maxAngleFromAnimation / angle);

	}
	if (animationFollowFactor > 0.0f) {

		resultRotation = DirectX::XMQuaternionSlerp(resultRotation, animatedRotationNormalized,
		                                            std::clamp(animationFollowFactor, 0.0f, 1.0f));

	}

	// 前Frameの描画回転から目標回転へ時定数で近づけ、物理の1Frame単位のばたつきが描画へ出ないようにする。
	// 目標がAnimationから最大角度以内にあるため、補間結果も最大角度以内に収まる。
	if (smoothingFactor < 1.0f && hasDisplayRotation) {

		resultRotation = DirectX::XMQuaternionSlerp(DirectX::XMLoadFloat4(&displayRotation),
		                                            DirectX::XMQuaternionNormalize(resultRotation), smoothingFactor);

	}
	DirectX::XMStoreFloat4(&displayRotation, DirectX::XMQuaternionNormalize(resultRotation));
	hasDisplayRotation = true;

	return DirectX::XMMatrixScalingFromVector(animatedScale) *
	       DirectX::XMMatrixRotationQuaternion(DirectX::XMQuaternionNormalize(resultRotation)) *
	       DirectX::XMMatrixTranslationFromVector(animatedTranslation);

}

/// <summary>
/// Morph Target Category Indexを取得する。
/// </summary>
/// <param name="category">Morph Targetを排他的にまとめるCategory名</param>
/// <returns>MorphTargetCategoryIndexの現在値を返す。</returns>
size_t GetMorphTargetCategoryIndex(MorphTargetCategory category) {

	return static_cast<size_t>(category);

}

/// <summary>
/// Morph Target Categoryを取得する。
/// </summary>
/// <param name="targetName">AnimationまたはMorphの対象名</param>
/// <returns>取得したMorph Target Categoryを返す。</returns>
MorphTargetCategory GetMorphTargetCategory(const std::string &targetName) {

	if (targetName.find("_Eye") != std::string::npos) {

		return MorphTargetCategory::Eye;

	}
	if (targetName.find("_BR_") != std::string::npos) {

		return MorphTargetCategory::Brow;

	}
	if (targetName.find("_Tongue_") != std::string::npos) {

		return MorphTargetCategory::Tongue;

	}

	return MorphTargetCategory::Mouth;

}

/// <summary>
/// Morph Categoryをクリアする。
/// </summary>
/// <param name="categoryState">同一Morph Category内で適用中のTarget状態</param>
void ClearMorphCategory(MorphCategoryPlaybackState &categoryState) {

	categoryState.activeVariantIndex = InvalidMorphTargetIndex;
	categoryState.targetIndices.fill(InvalidMorphTargetIndex);
	categoryState.targetCount = 0;

}

/// <summary>
/// Morph Target Requestを適用する。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="targetName">AnimationまたはMorphの対象名</param>
/// <param name="weight">Morph Targetへ適用するWeight</param>
void ApplyMorphTargetRequest(ModelInstance &model, std::string_view targetName, float weight) {

	// Target名をModel固有Indexへ解決し、存在しない要求は再構築後も黙って捨てない。
	const auto iterator = std::find(model.morphTargetNames.begin(), model.morphTargetNames.end(), targetName);
	if (iterator == model.morphTargetNames.end()) {

		throw std::runtime_error("モーフの対象が見つかりません: " + std::string(targetName));

	}

	// 同じCategoryでは最後に設定したTargetを有効にする既存契約を維持する。
	model.morphPlayback.independent = false;
	const size_t targetIndex = static_cast<size_t>(std::distance(model.morphTargetNames.begin(), iterator));
	const MorphTargetCategory category = GetMorphTargetCategory(*iterator);
	MorphCategoryPlaybackState &state = model.morphPlayback.categories[GetMorphTargetCategoryIndex(category)];
	state.targetIndices = {targetIndex, InvalidMorphTargetIndex};
	state.targetCount = 1;
	state.weight = weight;
	state.activeVariantIndex = 0;

}

/// <summary>
/// GPUの既存8 Slotへ名前と独立したWeightを解決する。
/// </summary>
/// <param name="model">対象Instance</param>
/// <param name="requests">名前とWeightの一覧</param>
void ApplyIndependentMorphs(ModelInstance &model, const std::vector<std::pair<std::string, float>> &requests) {

	MorphPlaybackState next = model.morphPlayback;
	next.independent = true;
	next.independentCount = 0;
	for (const auto &request : requests) {

		const auto found = std::find(model.morphTargetNames.begin(), model.morphTargetNames.end(), request.first);
		if (found == model.morphTargetNames.end()) {

			std::string available;
			for (const auto &name : model.morphTargetNames) {

				available += name + ", ";

			}
			throw std::invalid_argument("モーフが見つかりません: " + request.first + "。指定できる値: " + available);

		}
		next.independentIndices[next.independentCount] = std::distance(model.morphTargetNames.begin(), found);
		next.independentWeights[next.independentCount] = request.second;
		++next.independentCount;

	}
	model.morphPlayback = next;

}

/// <summary>
/// World Matrixを生成する。
/// </summary>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
DirectX::XMMATRIX CreateWorldMatrix(const Transform &transform) {

	// Transformのscale、rotation、positionをWorld行列にまとめる。
	const DirectX::XMMATRIX scale = DirectX::XMMatrixScaling(transform.scale.x, transform.scale.y, transform.scale.z);

	DirectX::XMMATRIX rotation;
	if (transform.useQuaternion) {

		const DirectX::XMVECTOR rotationQuaternion = DirectX::XMLoadFloat4(&transform.rotationQuaternion);
		rotation = DirectX::XMMatrixRotationQuaternion(DirectX::XMQuaternionNormalize(rotationQuaternion));

	} else {

		rotation =
		    DirectX::XMMatrixRotationRollPitchYaw(transform.rotation.x, transform.rotation.y, transform.rotation.z);

	}

	const DirectX::XMMATRIX translation =
	    DirectX::XMMatrixTranslation(transform.position.x, transform.position.y, transform.position.z);

	return scale * rotation * translation;

}

/// <summary>
/// Bone Model Matrixを生成する。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="globalNodeTransform">Assimp Node階層から累積したTransform</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
DirectX::XMMATRIX CreateBoneModelMatrix(const ModelInstance &model, const DirectX::XMMATRIX &globalNodeTransform) {

	const DirectX::XMMATRIX rootInverseTransform = DirectX::XMLoadFloat4x4(&model.rootInverseTransform);
	const DirectX::XMMATRIX normalizationTransform = DirectX::XMLoadFloat4x4(&model.normalizationTransform);
	return globalNodeTransform * rootInverseTransform * normalizationTransform;

}

/// <summary>
/// Bone World Matrixを生成する。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="globalNodeTransform">Assimp Node階層から累積したTransform</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
DirectX::XMMATRIX CreateBoneWorldMatrix(const ModelInstance &model, const DirectX::XMMATRIX &globalNodeTransform) {

	return CreateBoneModelMatrix(model, globalNodeTransform) * CreateWorldMatrix(model.transform);

}

/// <summary>
/// Sway Collider Transformを生成する。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="globalNodeTransform">Assimp Node階層から累積したTransform</param>
/// <param name="localPosition">親座標系のPosition</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
Transform CreateSwayColliderTransform(const ModelInstance &model, const DirectX::XMMATRIX &globalNodeTransform,
                                      const DirectX::XMFLOAT3 &localPosition) {

	Transform transform = CreateTransformFromMatrix(CreateBoneWorldMatrix(model, globalNodeTransform));
	const DirectX::XMVECTOR scaledLocalPosition =
	    DirectX::XMVectorSet(localPosition.x * model.transform.scale.x, localPosition.y * model.transform.scale.y,
	                         localPosition.z * model.transform.scale.z, 0.0f);
	const DirectX::XMVECTOR rotation = DirectX::XMLoadFloat4(&transform.rotationQuaternion);
	const DirectX::XMVECTOR rotatedOffset = DirectX::XMVector3Rotate(scaledLocalPosition, rotation);
	const DirectX::XMVECTOR position = DirectX::XMVectorAdd(DirectX::XMLoadFloat3(&transform.position), rotatedOffset);
	DirectX::XMStoreFloat3(&transform.position, position);
	transform.scale = {1.0f, 1.0f, 1.0f};
	return transform;

}
