#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

/// <summary>
/// Modelの定義を登録し、実行時IDを返す。GPU資源は次のFrameの前にまとめて作る。
/// </summary>
/// <param name="createData">作るModelの設定</param>
/// <param name="transform">Modelを置く位置・向き・大きさ</param>
/// <returns>作ったModelのID</returns>
std::uint64_t D3D12Renderer::CreateModel(const CoreModelCreateData &createData, const Transform &transform) {

	ModelLoadSettings settings =
	    ModelLoader::LoadModelConfig(CoreUtilities::Utf8ToWideString(createData.configAssetPathUtf8));
	const std::uint64_t modelId = m_nextRuntimeResourceId++;
	const std::string requestedName =
	    createData.instanceNameUtf8 == nullptr ? "Model" : createData.instanceNameUtf8;
	settings.runtimeId = modelId;
	settings.name = requestedName + "#" + std::to_string(modelId);
	settings.transform = transform;
	settings.useInstancing = createData.useInstancing != 0;
	if (!std::isfinite(createData.sourceUnitScale) || createData.sourceUnitScale < 0) {

		throw std::invalid_argument("モデルのsourceUnitScaleには0以上の有限値を指定してください。");

	}
	if (createData.sourceUnitScale > 0) {

		settings.sourceUnitScale = createData.sourceUnitScale;

	}
	ModelLoader::ApplyRuntimeImportOptions(settings, createData.useSkinning != 0, createData.useMorphTargets != 0);
	settings.useSway = createData.useSway != 0;
	if (createData.initialAnimationUtf8 != nullptr) {

		settings.initialAnimationName = createData.initialAnimationUtf8;

	}
	m_runtimeModelDefinitions.push_back({modelId, std::move(settings)});
	m_modelResourcesDirty = true;
	return modelId;

}

/// <summary>
/// Modelを破棄する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void D3D12Renderer::DestroyModel(std::uint64_t modelId) {

	const auto iterator = FindRuntimeEntry(m_runtimeModelDefinitions, modelId, "モデル");
	m_runtimeModelDefinitions.erase(iterator);
	m_modelResourcesDirty = true;

}

/// <summary>
/// Model Materialを初期状態へ戻す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
void D3D12Renderer::ResetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.materialOverrides.size() <= materialSlot) {

		return;

	}
	definition.materialOverrides[materialSlot] = 0;
	m_modelResourcesDirty = true;

}

/// <summary>
/// Modelを描くかを切り替える。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void D3D12Renderer::SetModelEnabled(std::uint64_t modelId, bool enabled) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.enabled == enabled) {

		return;

	}
	definition.enabled = enabled;
	// 固定配置は非表示個体も同じBufferへ残し、Cameraと影の可視範囲だけを更新する。
	if (definition.settings.useInstancing) {

		if (!m_modelResourcesDirty) {

			for (InstancedModelGroup &group : m_instancedModelGroups) {

				if (!IsStaticShadowCaster(group)) {

					continue;

				}
				const auto found = std::find(group.instanceIds.begin(), group.instanceIds.end(), modelId);
				if (found != group.instanceIds.end()) {

					const size_t index = static_cast<size_t>(found - group.instanceIds.begin());
					group.instanceEnabled[index] = enabled ? 1 : 0;
					group.visibility.SetEnabled(index, enabled);
					m_cascadedShadowMap.InvalidateStatic();
					return;

				}

			}

		}
		// 変形・半透明・境界未準備の群は描画資源の再構築で整合させる。
		m_modelResourcesDirty = true;

	} else {

		if (ModelInstance *model = FindModelInstance(modelId)) {

			model->enabled = enabled;

		}

	}

}

/// <summary>
/// Modelの位置・回転・拡大を設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="transform">新しい位置・向き・大きさ</param>
void D3D12Renderer::SetModelTransform(std::uint64_t modelId, const Transform &transform) {

	const auto finiteFloat3 = [](const DirectX::XMFLOAT3 &value) {

		return std::isfinite(value.x) && std::isfinite(value.y) && std::isfinite(value.z);

	};
	if (!finiteFloat3(transform.position) || !finiteFloat3(transform.rotation) || !finiteFloat3(transform.scale)) {

		throw std::invalid_argument("モデルのTransformには有限値を指定してください。");

	}

	const auto definitionIterator = FindRuntimeEntry(m_runtimeModelDefinitions, modelId, "モデル");
	definitionIterator->settings.transform = transform;
	if (!definitionIterator->enabled && definitionIterator->settings.useInstancing) {

		// 隠している間に座標が変わった場合も、再表示時に古い固定Worldを使わない。
		m_modelResourcesDirty = true;
		return;

	}
	if (ModelInstance *model = FindModelInstance(modelId)) {

		m_modelPhysics.RebaseSwayRootTransform(*model, transform);
		model->transform = transform;
		return;

	}
	for (InstancedModelGroup &group : m_instancedModelGroups) {

		const auto idIterator = std::find(group.instanceIds.begin(), group.instanceIds.end(), modelId);
		if (idIterator == group.instanceIds.end()) {

			continue;

		}
		const size_t instanceIndex = static_cast<size_t>(std::distance(group.instanceIds.begin(), idIterator));
		DirectX::XMStoreFloat4x4(&group.instances[instanceIndex].world, CreateWorldMatrix(transform));
		return;

	}
	if (!m_modelResourcesDirty) {

		throw std::runtime_error("実行時IDに対応するモデルが見つかりません: " + std::to_string(modelId));

	}

}

/// <summary>
/// ModelのSlotのMaterialを差し替える。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void D3D12Renderer::SetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot, std::uint64_t materialId) {

	const RuntimeMaterialResource &runtimeMaterial = FindRuntimeMaterial(materialId);
	if (!runtimeMaterial.customShader && CoreUtilities::ToLowerAscii(runtimeMaterial.builtinShader) != "phong") {

		throw std::invalid_argument(
		    "モデルのマテリアルには組み込みのPhongか独自のモデル用PixelShaderを指定してください。");

	}
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.materialOverrides.size() <= materialSlot) {

		definition.materialOverrides.resize(static_cast<size_t>(materialSlot) + 1, 0);

	}
	definition.materialOverrides[materialSlot] = materialId;
	// Material Slot変更はInstancing GroupとDraw Listの分類にも影響するため、
	// 次のFrame開始時にModel Resourceを安全に組み直す。
	m_modelResourcesDirty = true;

}

/// <summary>
/// Modelで再生するAnimationを切り替える。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="clipName">再生するAnimation Clip名</param>
/// <param name="restart">先頭から再開する場合はtrue</param>
void D3D12Renderer::SetModelAnimation(std::uint64_t modelId, std::string_view clipName, bool restart) {

	if (clipName.empty()) {

		throw std::invalid_argument("アニメーション名は空にできません。");

	}
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("実行時のアニメーション制御には、インスタンシングを使わないモデルが必要です。");

	}
	// 最初のGPU再構築前でも要求を失わないよう、Clip名とRestart時の
	// 再生位置をRuntime Definitionへ保存してから既存Instanceへ反映する。
	definition.settings.initialAnimationName = std::string(clipName);
	if (restart) {

		definition.animationPlayback.timeSeconds = 0.0;

	}
	for (ModelInstance &model : m_modelInstances) {

		if (model.runtimeId != modelId) {

			continue;

		}
		const size_t nextClipIndex = FindAnimationClipIndex(model, clipName);
		const bool poseDiscontinuous = restart || model.animationPlayback.activeClipIndex != nextClipIndex;
		const bool swayResetAnimation = IsSwayResetTransition(model, model.animationPlayback.activeClipIndex, nextClipIndex);
		const bool crossfade = poseDiscontinuous && model.animationPlayback.crossfadeSeconds > 0.0f;
		if (crossfade) {

			BeginAnimationCrossfade(model.animationPlayback);

		}
		model.animationPlayback.activeClipIndex = nextClipIndex;
		if (restart) {

			model.animationPlayback.timeSeconds = 0.0;

		}
		// 姿勢が補間でつながる場合は揺れ物を再同期せず、そのまま揺れを続ける。
		if (poseDiscontinuous && swayResetAnimation && !crossfade &&
		    (!model.swayChains.empty() || !model.swayColliders.empty())) {

			model.swayPoseResetPending = true;

		}
		definition.animationPlayback = model.animationPlayback;
		return;

	}
	if (!m_modelResourcesDirty) {

		throw std::runtime_error("実行時IDに対応するモデルが見つかりません: " + std::to_string(modelId));

	}

}

/// <summary>
/// Animationの速さと繰り返しを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="loop">Loop再生する場合はtrue</param>
/// <param name="speed">再生の速さの倍率</param>
void D3D12Renderer::SetModelAnimationPlayback(std::uint64_t modelId, bool loop, float speed) {

	// Playback設定はRuntime Definitionにも保存し、無関係なModel追加や
	// Material変更でModel Resourceを組み直しても同じ状態を復元する。
	if (!std::isfinite(speed) || speed < 0.0f) {

		throw std::invalid_argument("アニメーションの再生速度には0以上の有限値を指定してください。");

	}
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("実行時のアニメーション制御には、インスタンシングを使わないモデルが必要です。");

	}
	definition.animationPlayback.loop = loop;
	definition.animationPlayback.speed = speed;
	if (ModelInstance *model = FindModelInstance(modelId)) {

		model->animationPlayback.loop = loop;
		model->animationPlayback.speed = speed;
		return;

	}
	if (!m_modelResourcesDirty) {

		throw std::runtime_error("実行時IDに対応するモデルが見つかりません: " + std::to_string(modelId));

	}

}

/// <summary>
/// 現在Clipの指定秒へ移り、切替中の補間と揺れ物を再同期する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="seconds">0以上の有限秒。準備済みClipの終端を超える値は終端へ収める</param>
void D3D12Renderer::SetModelAnimationTime(std::uint64_t modelId, float seconds) {

	if (!std::isfinite(seconds) || seconds < 0.0f) {

		throw std::invalid_argument("アニメーション時刻には0以上の有限値を指定してください。");

	}
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("実行時のアニメーション制御には、インスタンシングを使わないモデルが必要です。");

	}
	for (ModelInstance &model : m_modelInstances) {

		if (model.runtimeId != modelId) {

			continue;

		}
		if (model.animationPlayback.activeClipIndex >= model.animationClips.size()) {

			throw std::invalid_argument("アニメーション時刻の設定には再生中のアニメーションが必要です。");

		}
		const AnimationClip &clip = model.animationClips[model.animationPlayback.activeClipIndex];
		const double duration =
		    clip.ticksPerSecond > 0.0 ? std::max(0.0, clip.durationTicks / clip.ticksPerSecond) : 0.0;
		// 古いPoseを混ぜず指定時刻を評価し、次の通常のClip切替用の設定は残す。
		model.animationPlayback.timeSeconds = std::clamp(static_cast<double>(seconds), 0.0, duration);
		model.animationPlayback.blendDuration = 0.0f;
		model.animationPlayback.blendElapsed = 0.0f;
		model.swayPoseResetPending = !model.swayChains.empty() || !model.swayColliders.empty();
		definition.animationPlayback = model.animationPlayback;
		return;

	}
	throw std::runtime_error("アニメーション時刻の設定には準備済みのモデルが必要です。");

}

/// <summary>
/// 現在のAnimation時刻でのSkeleton NodeのModel空間位置を取得する。
/// Skinningと同じ順でNodeのGlobal Transformを組み立て、Root逆行列と正規化を掛けた原点を返す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="nodeName">Skeleton Node名</param>
/// <param name="outPosition">見つかった場合のModel空間位置</param>
/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
bool D3D12Renderer::TryGetModelNodePosition(std::uint64_t modelId, std::string_view nodeName, DirectX::XMFLOAT3 &outPosition) {

	FindRuntimeModelDefinition(modelId);
	for (const ModelInstance &model : m_modelInstances) {

		if (model.runtimeId != modelId) {

			continue;

		}
		const int nodeIndex = FindSkeletonNodeIndex(model.skeletonNodes, std::string(nodeName));
		if (nodeIndex < 0) {

			return false;

		}

		// Skinning Matrixと同じ空間へ揃えるため、Root逆行列と正規化を同じ順で掛ける。
		const std::vector<DirectX::XMMATRIX> globalNodeTransforms =
		    BuildGlobalNodeTransforms(model, EvaluateAnimatedLocalTransforms(model));
		const DirectX::XMMATRIX nodeToModel = globalNodeTransforms[nodeIndex] *
		                                      DirectX::XMLoadFloat4x4(&model.rootInverseTransform) *
		                                      DirectX::XMLoadFloat4x4(&model.normalizationTransform);
		DirectX::XMStoreFloat3(&outPosition,
		                       DirectX::XMVector3TransformCoord(DirectX::XMVectorZero(), nodeToModel));
		return true;

	}
	return false;

}

/// <summary>
/// 次のClip切り替えから使うCrossfadeの秒数を設定する。0ならカットで切り替える。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="seconds">補間にかける秒数</param>
void D3D12Renderer::SetModelAnimationCrossfade(std::uint64_t modelId, float seconds) {

	if (!std::isfinite(seconds) || seconds < 0.0f) {

		throw std::invalid_argument("アニメーションの切り替え時間には0以上の有限値を指定してください。");

	}
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	definition.animationPlayback.crossfadeSeconds = seconds;
	if (ModelInstance *model = FindModelInstance(modelId)) {

		model->animationPlayback.crossfadeSeconds = seconds;

	}

}

/// <summary>
/// Skeleton NodeのLocal回転へ、Animationの上から重ねる回転Offsetを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="nodeName">Skeleton Node名</param>
/// <param name="rotation">重ねる回転（Quaternion）</param>
/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
bool D3D12Renderer::SetModelNodeRotationOffset(std::uint64_t modelId, std::string_view nodeName,
                                const DirectX::XMFLOAT4 &rotation) {

	FindRuntimeModelDefinition(modelId);
	for (ModelInstance &model : m_modelInstances) {

		if (model.runtimeId != modelId) {

			continue;

		}
		const int nodeIndex = FindSkeletonNodeIndex(model.skeletonNodes, std::string(nodeName));
		if (nodeIndex < 0) {

			return false;

		}
		if (model.poseRotationEnabled.size() != model.skeletonNodes.size()) {

			model.poseRotationEnabled.assign(model.skeletonNodes.size(), 0);
			model.poseRotationOffsets.assign(model.skeletonNodes.size(), DirectX::XMFLOAT4(0.0f, 0.0f, 0.0f, 1.0f));

		}
		DirectX::XMStoreFloat4(&model.poseRotationOffsets[nodeIndex],
		                       DirectX::XMQuaternionNormalize(DirectX::XMLoadFloat4(&rotation)));
		model.poseRotationEnabled[nodeIndex] = 1;
		return true;

	}
	return false;

}

/// <summary>
/// Animationの上から重ねた回転Offsetをすべて外す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void D3D12Renderer::ClearModelNodeRotationOffsets(std::uint64_t modelId) {

	FindRuntimeModelDefinition(modelId);
	if (ModelInstance *model = FindModelInstance(modelId)) {

		std::fill(model->poseRotationEnabled.begin(), model->poseRotationEnabled.end(), 0);

	}

}

/// <summary>
/// 再生中Clipの現在秒と全長を取得する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>現在秒と全長秒の組。繰返し時の現在秒はClip内へ戻る</returns>
std::pair<double, double> D3D12Renderer::GetModelAnimationClock(std::uint64_t modelId) {

	FindRuntimeModelDefinition(modelId);
	for (const ModelInstance &model : m_modelInstances) {

		if (model.runtimeId != modelId) {

			continue;

		}
		if (model.animationPlayback.activeClipIndex >= model.animationClips.size()) {

			throw std::invalid_argument("アニメーション時刻の取得には、再生中のアニメーションが必要です。");

		}
		const AnimationClip &clip = model.animationClips[model.animationPlayback.activeClipIndex];
		const double duration =
		    clip.ticksPerSecond > 0.0 ? std::max(0.0, clip.durationTicks / clip.ticksPerSecond) : 0.0;
		return {model.animationPlayback.timeSeconds, duration};

	}
	throw std::invalid_argument("アニメーション時刻の取得には、準備済みでインスタンシングを使わないモデルが必要です。");

}

/// <summary>
/// 繰り返さないClipが最後まで再生されたかを調べる。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool D3D12Renderer::IsModelAnimationFinished(std::uint64_t modelId) const {

	// 存在しないIDは例外にする。個体がまだ作られていない（再構築待ちの）Modelは終わっていない扱いにする。
	FindRuntimeEntry(m_runtimeModelDefinitions, modelId, "モデル");
	const ModelInstance *model = FindModelInstance(modelId);
	if (model == nullptr || model->animationPlayback.loop || model->animationClips.empty()) {

		return false;

	}
	const size_t clipIndex = std::min(model->animationPlayback.activeClipIndex, model->animationClips.size() - 1);
	const AnimationClip &clip = model->animationClips[clipIndex];
	if (clip.durationTicks <= 0.0 || clip.ticksPerSecond <= 0.0) {

		return true;

	}
	return model->animationPlayback.timeSeconds >= clip.durationTicks / clip.ticksPerSecond;

}

/// <summary>
/// TargetごとのWeightを一括で置き換える。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="requests">最大8個の名前とWeight</param>
void D3D12Renderer::SetModelMorphWeights(std::uint64_t modelId, const std::vector<std::pair<std::string, float>> &requests) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing || !definition.settings.useMorphTargets ||
	    requests.size() > MorphTargetSlotCount) {

		throw std::invalid_argument(
		    "個別のモーフ制御にはインスタンシングを使わないモーフモデルが必要です。対象は8個まで指定できます。");

	}
	if (ModelInstance *model = FindModelInstance(modelId)) {

		ApplyIndependentMorphs(*model, requests);
		definition.morphRequests = requests;
		definition.independentMorphs = true;
		return;

	}
	if (m_modelResourcesDirty && m_preparedAssets != nullptr) {

		const auto prepared = m_preparedAssets->FindModel(definition.settings.modelKey);
		if (prepared != nullptr) {

			ModelInstance validationModel;
			validationModel.morphTargetNames = prepared->morphTargetNames;
			ApplyIndependentMorphs(validationModel, requests);
			definition.morphRequests = requests;
			definition.independentMorphs = true;
			return;

		}

	}
	throw std::runtime_error("モーフモデルの準備が完了していません。");

}

/// <summary>
/// 読み込み済みのModelからMorph名を改行区切りで取得する。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <returns>UTF-8の名前一覧</returns>
std::string D3D12Renderer::GetModelMorphNames(std::uint64_t modelId) {

	const RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (const ModelInstance *model = FindModelInstance(modelId)) {

		std::string result;
		for (const std::string &name : model->morphTargetNames) {

			result += name + "\n";

		}
		return result;

	}
	if (m_preparedAssets != nullptr) {

		const auto prepared = m_preparedAssets->FindModel(definition.settings.modelKey);
		if (prepared != nullptr) {

			std::string result;
			for (const std::string &name : prepared->morphTargetNames) {

				result += name + "\n";

			}
			return result;

		}

	}
	throw std::runtime_error("モーフモデルの準備が完了していません。");

}

/// <summary>
/// 表情などのMorphの要求を、分類ごとの再生状態へ渡す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="targetName">Morph Targetの名前</param>
/// <param name="weight">Morphの重み</param>
void D3D12Renderer::SetModelMorph(std::uint64_t modelId, std::string_view targetName, float weight) {

	if (targetName.empty() || !std::isfinite(weight)) {

		throw std::invalid_argument("モーフの対象名と重みを正しく指定してください。");

	}
	weight = std::clamp(weight, 0.0f, 1.0f);
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("実行時のモーフ制御には、インスタンシングを使わないモデルが必要です。");

	}
	if (!definition.settings.useMorphTargets) {

		throw std::invalid_argument("このモデルにはモーフの対象がありません。");

	}
	definition.morphRequests.erase(std::remove_if(definition.morphRequests.begin(), definition.morphRequests.end(),
	                                              [targetName](const auto &request) {

		                                              return request.first == targetName;

	                                              }),
	                               definition.morphRequests.end());
	definition.morphRequests.emplace_back(std::string(targetName), weight);
	definition.independentMorphs = false;
	for (ModelInstance &model : m_modelInstances) {

		if (model.runtimeId != modelId) {

			continue;

		}
		ApplyMorphTargetRequest(model, targetName, weight);
		return;

	}
	if (!m_modelResourcesDirty) {

		throw std::runtime_error("実行時IDに対応するモデルが見つかりません: " + std::to_string(modelId));

	}

}

/// <summary>
/// Model Morphsをクリアする。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void D3D12Renderer::ClearModelMorphs(std::uint64_t modelId) {

	// Clear要求もDefinitionへ保存し、後続のModel Resource再構築で
	// 破棄済みMorph状態が復活しないようにする。
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("実行時のモーフ制御には、インスタンシングを使わないモデルが必要です。");

	}
	definition.morphRequests.clear();
	definition.independentMorphs = false;
	if (ModelInstance *model = FindModelInstance(modelId)) {

		ClearMorphTargets(*model);
		return;

	}
	if (!m_modelResourcesDirty) {

		throw std::runtime_error("実行時IDに対応するモデルが見つかりません: " + std::to_string(modelId));

	}

}

/// <summary>
/// 同一Import Modelの表示Poseを固定先へ複写する。
/// </summary>
/// <param name="destinationId">SwayとInstancingを使用しない固定先</param>
/// <param name="sourceId">取得元のRuntime ID</param>
void D3D12Renderer::CopyModelPoseFrom(std::uint64_t destinationId, std::uint64_t sourceId) {

	RuntimeModelDefinition &destination = FindRuntimeModelDefinition(destinationId);
	const RuntimeModelDefinition &source = FindRuntimeModelDefinition(sourceId);
	if (destinationId == sourceId || destination.settings.modelKey != source.settings.modelKey ||
	    destination.settings.useInstancing || source.settings.useInstancing || !destination.settings.useSkinning ||
	    !source.settings.useSkinning || destination.settings.useSway ||
	    destination.settings.physics.bodyType != PhysicsBodyType::None) {

		throw std::invalid_argument(
		    "姿勢のコピーには同じ構造のスキニングモデルが必要です。コピー先は別のモデルとし、物理、揺れ物、インスタンシングを使わないでください。");

	}
	// 初回生成・再構築を済ませてから、物理を反映済みの表示Bone行列を取得する。
	RebuildModelResourcesIfNeeded();
	auto findInstance = [this](std::uint64_t id) -> ModelInstance & {

		ModelInstance *model = FindModelInstance(id);
		if (model == nullptr) {

			throw std::invalid_argument("姿勢をコピーするモデルが見つかりません。");

		}
		return *model;

	};
	const ModelInstance &sourceModel = findInstance(sourceId);
	ModelInstance &destinationModel = findInstance(destinationId);
	if (sourceModel.visual.poseFrozen) {

		destination.visual.frozenPose = sourceModel.visual.frozenPose;

	} else {

		BuildSkinningConstantBuffer(sourceModel, destination.visual.frozenPose);

	}
	destination.visual.poseFrozen = true;
	destinationModel.visual = destination.visual;
	// Morphも固定し、再構築後も同じShapeを維持する。
	destination.morphRequests = source.morphRequests;
	destination.independentMorphs = source.independentMorphs;
	destinationModel.morphPlayback = sourceModel.morphPlayback;

}

/// <summary>
/// Modelのパス（番号0が本体、1以降は同じ姿勢のまま重ねて描くパス）の設定をResource再構築なしで変える。
/// Material・描画層・色の上書きが変わった時だけ描く一覧を作り直し、点け消し・順番・位置のずれは毎Frame変えてよい。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="passIndex">パスの番号</param>
/// <param name="pass">パスの設定（元Slotの非表示は別の関数で設定する）</param>
void D3D12Renderer::SetModelPass(std::uint64_t modelId, std::uint32_t passIndex, const ModelPassState &pass) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("パスの設定には、インスタンシングを使わないモデルが必要です。");

	}
	if (passIndex >= MaxModelPasses) {

		throw std::invalid_argument("パスの番号は0〜" + std::to_string(MaxModelPasses - 1) + "で指定してください。");

	}
	if (pass.allSlotsMaterialId != 0) {

		const RuntimeMaterialResource &material = FindRuntimeMaterial(pass.allSlotsMaterialId);
		if (!material.customShader && CoreUtilities::ToLowerAscii(material.builtinShader) != "phong") {

			throw std::invalid_argument("モデルのマテリアルにはPhongか独自のモデル用PixelShaderが必要です。");

		}

	}
	bool listsChanged = false;
	auto apply = [&](ModelVisualState &visual) {

		if (visual.passes.size() <= passIndex) {

			visual.passes.resize(passIndex + 1);
			listsChanged = true;

		}
		ModelPassState &target = visual.passes[passIndex];
		listsChanged = listsChanged || target.allSlotsMaterialId != pass.allSlotsMaterialId ||
		               target.writesDepth != pass.writesDepth || target.tintEnabled != pass.tintEnabled ||
		               (pass.tintEnabled && target.blendMode != pass.blendMode);
		std::unordered_set<std::string> hidden = std::move(target.hiddenSourceSlots);
		target = pass;
		target.hiddenSourceSlots = std::move(hidden);

	};
	apply(definition.visual);
	if (ModelInstance *model = FindModelInstance(modelId)) {

		apply(model->visual);

	}
	if (listsChanged && !m_modelInstances.empty()) {

		CreateDrawItemLists();

	}

}

/// <summary>
/// Modelのパスで描かない元Slotを設定する。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="passIndex">パスの番号</param>
/// <param name="slots">描かない元Slot名</param>
void D3D12Renderer::SetModelPassHiddenSourceSlots(std::uint64_t modelId, std::uint32_t passIndex,
                                                  const std::vector<std::string> &slots) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("元スロットの非表示には、インスタンシングを使わないモデルが必要です。");

	}
	if (passIndex >= MaxModelPasses) {

		throw std::invalid_argument("パスの番号は0〜" + std::to_string(MaxModelPasses - 1) + "で指定してください。");

	}
	std::unordered_set<std::string> hidden;
	for (const std::string &slot : slots) {

		hidden.insert(CoreUtilities::ToLowerAscii(slot));

	}
	auto apply = [&](ModelVisualState &visual) {

		if (visual.passes.size() <= passIndex) {

			visual.passes.resize(passIndex + 1);

		}
		visual.passes[passIndex].hiddenSourceSlots = hidden;

	};
	apply(definition.visual);
	if (ModelInstance *model = FindModelInstance(modelId)) {

		apply(model->visual);

	}
	if (!m_modelInstances.empty()) {

		CreateDrawItemLists();

	}

}

/// <summary>
/// 属するレイヤーを保持し、通常Modelは即時、Instanced Modelは次の再構築で描画群を分ける。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="layers">属するレイヤー（ビットの組）</param>
void D3D12Renderer::SetModelLayers(std::uint64_t modelId, std::uint32_t layers) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.visual.layers == layers) {

		return;

	}
	definition.visual.layers = layers;
	if (ModelInstance *model = FindModelInstance(modelId)) {

		model->visual.layers = layers;

	}
	if (definition.settings.useInstancing) {

		// 異なるレイヤーの配置を同じDrawへ混ぜない。毎Frameでなく設定変更時だけ再構築する。
		m_modelResourcesDirty = true;

	}

}

/// <summary>
/// 影を落とすかを保持し、通常Modelは即時、Instanced Modelは次の再構築で描画群を分ける。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="castsShadows">影を落とすか</param>
void D3D12Renderer::SetModelCastsShadows(std::uint64_t modelId, bool castsShadows) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.visual.castsShadows == castsShadows) {

		return;

	}
	definition.visual.castsShadows = castsShadows;
	if (ModelInstance *model = FindModelInstance(modelId)) {

		model->visual.castsShadows = castsShadows;

	}
	if (definition.settings.useInstancing) {

		// 影を落とす群と落とさない群を分ける。静止影の比較Dataも再構築後の群から作り直される。
		m_modelResourcesDirty = true;

	}

}

/// <summary>
/// 実行時IDのModelの個体を返す。まだ個体を作っていない（再構築待ちの）Modelはnullptrを返す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>個体。無ければnullptr</returns>
ModelInstance *D3D12Renderer::FindModelInstance(std::uint64_t modelId) {

	const auto iterator = std::find_if(m_modelInstances.begin(), m_modelInstances.end(),
	                                   [modelId](const ModelInstance &model) { return model.runtimeId == modelId; });
	return iterator != m_modelInstances.end() ? &*iterator : nullptr;

}

/// <summary>
/// 実行時IDのModelの個体を返す。まだ個体を作っていない（再構築待ちの）Modelはnullptrを返す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>個体。無ければnullptr</returns>
const ModelInstance *D3D12Renderer::FindModelInstance(std::uint64_t modelId) const {

	const auto iterator = std::find_if(m_modelInstances.begin(), m_modelInstances.end(),
	                                   [modelId](const ModelInstance &model) { return model.runtimeId == modelId; });
	return iterator != m_modelInstances.end() ? &*iterator : nullptr;

}

/// <summary>
/// 実行時IDからModelの定義を引く。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>検索したRuntime Model Definitionを返す。</returns>
RuntimeModelDefinition &D3D12Renderer::FindRuntimeModelDefinition(std::uint64_t modelId) {

	const auto iterator = FindRuntimeEntry(m_runtimeModelDefinitions, modelId, "モデル");
	return *iterator;

}

/// <summary>
/// GPU Model再構築前にAnimation時刻などRuntime Playback状態を定義Mapへ退避する。
/// </summary>
void D3D12Renderer::CaptureModelRuntimeState() {

	// Animationの経過時間は毎Frame ModelInstance側で進むため、
	// Runtime IDでDefinitionへ戻してからGPU Resourceを破棄する。
	for (const ModelInstance &model : m_modelInstances) {

		auto definitionIterator = std::find_if(m_runtimeModelDefinitions.begin(), m_runtimeModelDefinitions.end(),
		                                       [&model](const RuntimeModelDefinition &definition) {

			                                       return definition.id == model.runtimeId;

		                                       });
		if (definitionIterator != m_runtimeModelDefinitions.end()) {

			definitionIterator->animationPlayback = model.animationPlayback;

		}

	}

}

/// <summary>
/// Modelの一覧が変わっていれば、GPUの頂点・Texture・描画の一覧を作り直す。
/// </summary>
void D3D12Renderer::RebuildModelResourcesIfNeeded() {

	// DirtyでないFrameはGPU待機を発生させず、そのまま描画を継続する。
	if (!m_modelResourcesDirty) {

		return;

	}
	CaptureModelRuntimeState();
	m_cascadedShadowMap.InvalidateStatic();
	WaitForGpu();
	// Modelの非同期Load完了時はModel / Instance用Bufferだけを作り直す。
	// Particle Vertex / Constant BufferはFrame Resourceとして使い続ける。
	UnmapConstantBuffers(false);
	m_modelPhysics.ReleaseModelPhysics();
	m_uploader.BeginBatch();
	CreateMeshBuffers(m_runtimeModelDefinitions);
	CreateDrawItemLists();
	CreateInstanceBuffers();
	CreateConstantBuffer();
	m_uploader.EndBatch();
	// 旧FrameのFenceは完了済みなので、現在のRuntime Resourceから参照されない
	// Path Textureを解放し、SRV Descriptor Slotを次回生成へ再利用する。
	CollectUnusedPathTexturesAfterGpuWait();
	m_modelPhysics.InitializeModelPhysics();
	m_modelResourcesDirty = false;

}
