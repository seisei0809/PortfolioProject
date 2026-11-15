#pragma once

#include "ModelTypes.h"

/// <summary>
/// Animation Clip名を大小文字差を吸収して照合する。
/// </summary>
/// <param name="importedName">対象を識別するimported名</param>
/// <param name="requestedName">対象を識別するrequested名</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool MatchesAnimationClipName(const std::string &importedName, const std::string &requestedName);

/// <summary>
/// 名前の合うAnimation Clipの番号を返す。大文字と小文字の違いは無視する。
/// </summary>
/// <param name="model">Clipを探すModel</param>
/// <param name="clipName">探すClipの名前</param>
/// <returns>Clipの番号</returns>
size_t FindAnimationClipIndex(const ModelInstance &model, std::string_view clipName);

/// <summary>
/// Clipの切り替えで揺れ物を再同期するかを返す。
/// Model JSONのswayResetAnimationsにあるClipへ入る時と、そこから別のClipへ移る時だけ再同期し、
/// Idle / Walk同士のような切り替えでは髪や尻尾の揺れを保つ。
/// </summary>
/// <param name="model">切り替えるModel</param>
/// <param name="previousClipIndex">今のClipの番号</param>
/// <param name="nextClipIndex">次のClipの番号</param>
/// <returns>再同期するならtrue</returns>
bool IsSwayResetTransition(const ModelInstance &model, size_t previousClipIndex, size_t nextClipIndex);

/// <summary>
/// 切り替える直前の再生状態を、Crossfadeの補間元として残す。
/// </summary>
/// <param name="playback">切り替えるAnimationの再生状態</param>
void BeginAnimationCrossfade(AnimationPlaybackState &playback);

/// <summary>
/// Vector Key配列をAnimation時刻で補間する。
/// </summary>
/// <param name="keys">Animation ChannelのKey一覧</param>
/// <param name="timeTicks">Animation Clip内の時刻（tick）</param>
/// <param name="fallbackValue">設定がない場合に使用する既定値</param>
/// <returns>SamplingしたVector Keysを返す。</returns>
DirectX::XMVECTOR SampleVectorKeys(const std::vector<AnimationVectorKey> &keys, double timeTicks,
                                   DirectX::XMVECTOR fallbackValue);

/// <summary>
/// Quaternion Key配列をAnimation時刻でSlerpする。
/// </summary>
/// <param name="keys">Animation ChannelのKey一覧</param>
/// <param name="timeTicks">Animation Clip内の時刻（tick）</param>
/// <param name="fallbackValue">設定がない場合に使用する既定値</param>
/// <returns>SamplingしたQuaternion Keysを返す。</returns>
DirectX::XMVECTOR SampleQuaternionKeys(const std::vector<AnimationQuaternionKey> &keys, double timeTicks,
                                       DirectX::XMVECTOR fallbackValue);

/// <summary>
/// Animation ChannelのPosition / Rotation / Scale Keyを現在時刻で補間する。
/// </summary>
/// <param name="channel">Animation変換対象のAssimp NodeAnim Channel</param>
/// <param name="timeTicks">Animation Clip内の時刻（tick）</param>
/// <param name="bindLocalTransform">Model Bind Pose時のBone Local Transform</param>
/// <returns>SamplingしたAnimation Local Transformを返す。</returns>
DirectX::XMMATRIX SampleAnimationLocalTransform(const AnimationNodeChannel &channel, double timeTicks,
                                                const DirectX::XMMATRIX &bindLocalTransform);

/// <summary>
/// Skeleton Node Indexを検索する。
/// </summary>
/// <param name="skeletonNodes">Skeleton階層を構成するNode一覧</param>
/// <param name="nodeName">対象を識別するnode名</param>
/// <returns>検索したSkeleton Node Indexを返す。</returns>
int FindSkeletonNodeIndex(const std::vector<SkeletonNode> &skeletonNodes, const std::string &nodeName);

/// <summary>
/// 行列を位置・回転・拡大へ分ける。
/// </summary>
/// <param name="matrix">変換またはGPUへ転送する4x4 Matrix</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
Transform CreateTransformFromMatrix(DirectX::FXMMATRIX matrix);

/// <summary>
/// 揺れ物の骨の、親から見た姿勢を作る。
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
                                           bool &outClamped);

/// <summary>
/// Morphの分類（口・目など）の番号を返す。
/// </summary>
/// <param name="category">Morph Targetを排他的にまとめるCategory名</param>
/// <returns>MorphTargetCategoryIndexの現在値を返す。</returns>
size_t GetMorphTargetCategoryIndex(MorphTargetCategory category);

/// <summary>
/// Morphの名前から、口・目などの分類を決める。
/// </summary>
/// <param name="targetName">AnimationまたはMorphの対象名</param>
/// <returns>取得したMorph Target Categoryを返す。</returns>
MorphTargetCategory GetMorphTargetCategory(const std::string &targetName);

/// <summary>
/// Morph Categoryをクリアする。
/// </summary>
/// <param name="categoryState">同一Morph Category内で適用中のTarget状態</param>
void ClearMorphCategory(MorphCategoryPlaybackState &categoryState);

/// <summary>
/// Morphの要求を、分類ごとの再生状態へ反映する。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="targetName">AnimationまたはMorphの対象名</param>
/// <param name="weight">Morph Targetへ適用するWeight</param>
void ApplyMorphTargetRequest(ModelInstance &model, std::string_view targetName, float weight);

/// <summary>
/// GPUの既存8 Slotへ名前と独立したWeightを解決する。
/// </summary>
/// <param name="model">対象Instance</param>
/// <param name="requests">名前とWeightの一覧</param>
void ApplyIndependentMorphs(ModelInstance &model, const std::vector<std::pair<std::string, float>> &requests);

/// <summary>
/// 位置・回転・拡大からWorld行列を作る。
/// </summary>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
DirectX::XMMATRIX CreateWorldMatrix(const Transform &transform);

/// <summary>
/// 骨の姿勢を、Modelの原点から見た行列にする。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="globalNodeTransform">Assimp Node階層から累積したTransform</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
DirectX::XMMATRIX CreateBoneModelMatrix(const ModelInstance &model, const DirectX::XMMATRIX &globalNodeTransform);

/// <summary>
/// 骨の姿勢を、World座標の行列にする。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="globalNodeTransform">Assimp Node階層から累積したTransform</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
DirectX::XMMATRIX CreateBoneWorldMatrix(const ModelInstance &model, const DirectX::XMMATRIX &globalNodeTransform);

/// <summary>
/// 揺れ物の当たり判定を、付いている骨の今の姿勢へ合わせる。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="globalNodeTransform">Assimp Node階層から累積したTransform</param>
/// <param name="localPosition">親座標系のPosition</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
Transform CreateSwayColliderTransform(const ModelInstance &model, const DirectX::XMMATRIX &globalNodeTransform,
                                      const DirectX::XMFLOAT3 &localPosition);

/// <summary>
/// 指定ClipをSampleし、Animation ChannelのあるNodeのLocal Transformを上書きする。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="clipIndex">SampleするClipの番号</param>
/// <param name="timeSeconds">Clip上の秒</param>
/// <param name="loop">Loop再生として時刻を折り返す場合はtrue</param>
/// <param name="localNodeTransforms">上書きするLocal Transform一覧</param>
template <typename SkinningSource>
void SampleClipLocalTransforms(const SkinningSource &model, size_t clipIndex, double timeSeconds, bool loop,
                               std::vector<DirectX::XMMATRIX> &localNodeTransforms) {

	const AnimationClip &clip = model.animationClips[std::min(clipIndex, model.animationClips.size() - 1)];
	double timeTicks = timeSeconds * clip.ticksPerSecond;
	if (loop && clip.durationTicks > 0.0) {

		timeTicks = std::fmod(timeTicks, clip.durationTicks);

	} else {

		timeTicks = std::min(timeTicks, clip.durationTicks);

	}

	for (const AnimationNodeChannel &channel : clip.channels) {

		if (channel.nodeIndex < 0 || channel.nodeIndex >= static_cast<int>(localNodeTransforms.size())) {

			continue;

		}

		localNodeTransforms[channel.nodeIndex] =
		    SampleAnimationLocalTransform(channel, timeTicks, localNodeTransforms[channel.nodeIndex]);

	}

}

/// <summary>
/// 現在Animation時刻とSway OverrideからSkeleton NodeのLocal Transform一覧を構築する。
/// Clipの切り替え直後は、補間元Clipの姿勢から現在のClipの姿勢へNodeごとに補間する。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
template <typename SkinningSource>
std::vector<DirectX::XMMATRIX> EvaluateAnimatedLocalTransforms(const SkinningSource &model) {

	std::vector<DirectX::XMMATRIX> localNodeTransforms;
	localNodeTransforms.reserve(model.skeletonNodes.size());
	for (const SkeletonNode &node : model.skeletonNodes) {

		localNodeTransforms.push_back(DirectX::XMLoadFloat4x4(&node.localTransform));

	}

	if (!model.animationClips.empty()) {

		const AnimationPlaybackState &playback = model.animationPlayback;
		std::vector<DirectX::XMMATRIX> fromTransforms;
		const bool blending = playback.blendDuration > 0.0f && playback.blendElapsed < playback.blendDuration;
		if (blending) {

			fromTransforms = localNodeTransforms;
			SampleClipLocalTransforms(model, playback.blendFromClipIndex, playback.blendFromTimeSeconds,
			                          playback.blendFromLoop, fromTransforms);

		}
		SampleClipLocalTransforms(model, playback.activeClipIndex, playback.timeSeconds, playback.loop,
		                          localNodeTransforms);

		// 補間元と現在のClipを、拡大・回転・移動に分けてNodeごとに補間する。重みはSmoothstepで出入りをなめらかにする。
		if (blending) {

			float weight = std::clamp(playback.blendElapsed / playback.blendDuration, 0.0f, 1.0f);
			weight = weight * weight * (3.0f - 2.0f * weight);
			for (size_t nodeIndex = 0; nodeIndex < localNodeTransforms.size(); ++nodeIndex) {

				DirectX::XMVECTOR fromScale{};
				DirectX::XMVECTOR fromRotation{};
				DirectX::XMVECTOR fromTranslation{};
				DirectX::XMVECTOR toScale{};
				DirectX::XMVECTOR toRotation{};
				DirectX::XMVECTOR toTranslation{};
				if (!DirectX::XMMatrixDecompose(&fromScale, &fromRotation, &fromTranslation,
				                                fromTransforms[nodeIndex]) ||
				    !DirectX::XMMatrixDecompose(&toScale, &toRotation, &toTranslation,
				                                localNodeTransforms[nodeIndex])) {

					continue;

				}
				localNodeTransforms[nodeIndex] =
				    DirectX::XMMatrixScalingFromVector(DirectX::XMVectorLerp(fromScale, toScale, weight)) *
				    DirectX::XMMatrixRotationQuaternion(DirectX::XMQuaternionSlerp(fromRotation, toRotation, weight)) *
				    DirectX::XMMatrixTranslationFromVector(
				        DirectX::XMVectorLerp(fromTranslation, toTranslation, weight));

			}

		}

	}

	// Gameplay側から重ねた回転は、Animationを読んだ後のBone Local空間で先に掛ける。
	if (model.poseRotationEnabled.size() == model.skeletonNodes.size() &&
	    model.poseRotationOffsets.size() == model.skeletonNodes.size()) {

		for (size_t nodeIndex = 0; nodeIndex < model.skeletonNodes.size(); ++nodeIndex) {

			if (model.poseRotationEnabled[nodeIndex]) {

				localNodeTransforms[nodeIndex] =
				    DirectX::XMMatrixRotationQuaternion(DirectX::XMLoadFloat4(&model.poseRotationOffsets[nodeIndex])) *
				    localNodeTransforms[nodeIndex];

			}

		}

	}

	if (model.swayLocalOverrideEnabled.size() == model.skeletonNodes.size() &&
	    model.swayLocalOverrides.size() == model.skeletonNodes.size()) {

		for (size_t nodeIndex = 0; nodeIndex < model.skeletonNodes.size(); ++nodeIndex) {

			if (model.swayLocalOverrideEnabled[nodeIndex]) {

				localNodeTransforms[nodeIndex] = DirectX::XMLoadFloat4x4(&model.swayLocalOverrides[nodeIndex]);

			}

		}

	}

	return localNodeTransforms;

}

/// <summary>
/// Animationの姿勢から、全骨のModel空間の行列を親から順に求める。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="localNodeTransforms">Skeleton Nodeごとの現在Local Transform一覧</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
template <typename SkinningSource>
std::vector<DirectX::XMMATRIX> BuildGlobalNodeTransforms(const SkinningSource &model,
                                                         const std::vector<DirectX::XMMATRIX> &localNodeTransforms) {

	std::vector<DirectX::XMMATRIX> globalNodeTransforms(model.skeletonNodes.size());
	for (size_t nodeIndex = 0; nodeIndex < model.skeletonNodes.size(); ++nodeIndex) {

		const SkeletonNode &node = model.skeletonNodes[nodeIndex];
		globalNodeTransforms[nodeIndex] = localNodeTransforms[nodeIndex];
		if (node.parentIndex >= 0) {

			globalNodeTransforms[nodeIndex] *= globalNodeTransforms[node.parentIndex];

		}

	}

	return globalNodeTransforms;

}

/// <summary>
/// 頂点の変形に使う骨の行列を、Shaderへ渡す形に並べる。
/// </summary>
/// <param name="model">更新または描画対象Model</param>
/// <param name="skinningConstantBuffer">Bone MatrixをGPU Skinningへ渡すConstant Buffer</param>
template <typename SkinningSource>
void BuildSkinningConstantBuffer(const SkinningSource &model, SkinningConstantBuffer &skinningConstantBuffer) {

	const std::vector<DirectX::XMMATRIX> localNodeTransforms = EvaluateAnimatedLocalTransforms(model);
	const std::vector<DirectX::XMMATRIX> globalNodeTransforms = BuildGlobalNodeTransforms(model, localNodeTransforms);

	const DirectX::XMMATRIX rootInverseTransform = DirectX::XMLoadFloat4x4(&model.rootInverseTransform);
	const DirectX::XMMATRIX normalizationTransform = DirectX::XMLoadFloat4x4(&model.normalizationTransform);
	for (UINT boneIndex = 0; boneIndex < model.bones.size(); ++boneIndex) {

		const BoneInfo &bone = model.bones[boneIndex];
		if (bone.nodeIndex < 0) {

			DirectX::XMStoreFloat4x4(&skinningConstantBuffer.boneMatrices[boneIndex], DirectX::XMMatrixIdentity());
			continue;

		}

		const DirectX::XMMATRIX offsetMatrix = DirectX::XMLoadFloat4x4(&bone.offsetMatrix);
		const DirectX::XMMATRIX skinMatrix =
		    offsetMatrix * globalNodeTransforms[bone.nodeIndex] * rootInverseTransform * normalizationTransform;
		DirectX::XMStoreFloat4x4(&skinningConstantBuffer.boneMatrices[boneIndex],
		                         DirectX::XMMatrixTranspose(skinMatrix));

	}

	for (UINT boneIndex = static_cast<UINT>(model.bones.size()); boneIndex < MaxSkinBoneCount; ++boneIndex) {

		DirectX::XMStoreFloat4x4(&skinningConstantBuffer.boneMatrices[boneIndex], DirectX::XMMatrixIdentity());

	}

}

/// <summary>
/// Animationの時刻を進め、繰り返しと終わりを処理する。
/// </summary>
/// <param name="source">変換または再生元となるSource Resource</param>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
template <typename AnimationSource> void UpdateAnimationPlayback(AnimationSource &source, double deltaSeconds) {

	if (source.animationClips.empty()) {

		return;

	}

	source.animationPlayback.activeClipIndex =
	    std::min(source.animationPlayback.activeClipIndex, source.animationClips.size() - 1);
	const AnimationClip &clip = source.animationClips[source.animationPlayback.activeClipIndex];
	if (clip.durationTicks <= 0.0 || clip.ticksPerSecond <= 0.0) {

		source.animationPlayback.timeSeconds = 0.0;
		return;

	}

	// 補間中は補間元Clipの時刻も進める。補間の経過は再生速度に関係なく実時間で進める。
	AnimationPlaybackState &playback = source.animationPlayback;
	if (playback.blendDuration > 0.0f && playback.blendElapsed < playback.blendDuration) {

		playback.blendElapsed += static_cast<float>(deltaSeconds);
		const AnimationClip &fromClip =
		    source.animationClips[std::min(playback.blendFromClipIndex, source.animationClips.size() - 1)];
		if (fromClip.durationTicks > 0.0 && fromClip.ticksPerSecond > 0.0) {

			const double fromDuration = fromClip.durationTicks / fromClip.ticksPerSecond;
			playback.blendFromTimeSeconds += deltaSeconds * static_cast<double>(playback.blendFromSpeed);
			playback.blendFromTimeSeconds = playback.blendFromLoop
			                                    ? std::fmod(playback.blendFromTimeSeconds, fromDuration)
			                                    : std::min(playback.blendFromTimeSeconds, fromDuration);

		}

	}

	source.animationPlayback.timeSeconds += deltaSeconds * static_cast<double>(source.animationPlayback.speed);
	const double durationSeconds = clip.durationTicks / clip.ticksPerSecond;
	if (source.animationPlayback.loop) {

		source.animationPlayback.timeSeconds = std::fmod(source.animationPlayback.timeSeconds, durationSeconds);

	} else {

		source.animationPlayback.timeSeconds = std::min(source.animationPlayback.timeSeconds, durationSeconds);

	}

}

/// <summary>
/// Morph Targetsをクリアする。
/// </summary>
/// <param name="source">変換または再生元となるSource Resource</param>
template <typename MorphSource> void ClearMorphTargets(MorphSource &source) {

	for (MorphCategoryPlaybackState &categoryState : source.morphPlayback.categories) {

		ClearMorphCategory(categoryState);

	}
	source.morphPlayback.selectedCategory = MorphTargetCategory::Mouth;
	source.morphPlayback.independent = false;
	source.morphPlayback.independentCount = 0;

}
