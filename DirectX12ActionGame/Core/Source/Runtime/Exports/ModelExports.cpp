#include "pch.h"

#include <Core/CoreAPI.h>

#include "ExportSupport.h"
#include "AssetPack.h"
#include "CoreBuildSettings.h"
#include "CoreRuntime.h"
#include "CoreUtilities.h"
#include "EffekseerSystem.h"
#include "MaterialTypes.h"
#include "InputManager.h"

/// <summary>
/// Model Handleの所有Coreを検証してから指定Native操作を実行する。
/// </summary>
/// <param name="handle">操作対象ModelのOpaque Handle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function> CoreResult InvokeModel(ModelHandle handle, Function &&function) {

	return InvokeHandle(handle, g_modelHandles, "モデルのハンドルが不正か、所属するCoreが破棄されています。", std::forward<Function>(function));

}

/// <summary>
/// Modelの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="createData">作るModelの設定</param>
/// <param name="outModelHandle">ModelHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_Create(CoreHandle coreHandle, const CoreModelCreateData *createData,
                                  ModelHandle *outModelHandle) {

	if (outModelHandle == nullptr || createData == nullptr || createData->configAssetPathUtf8 == nullptr ||
	    createData->configAssetPathUtf8[0] == '\0') {

		SetLastError("モデル設定のパス、作成データ、ハンドルの出力先を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	*outModelHandle = nullptr;
	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}

	try {

		auto model = std::make_unique<ModelHandleState>();
		model->core = core;
		model->id = core->Rendering().CreateModel(*createData, ToNativeTransform(createData->transform));
		ModelHandleState *modelPointer = model.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_modelHandles.insert(modelPointer);

		}
		*outModelHandle = model.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// ModelのTransformを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="transform">新しい位置・向き・大きさ</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_SetTransform(ModelHandle modelHandle, const CoreTransformData *transform) {

	if (transform == nullptr) {

		SetLastError("transformにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	ModelHandleState *model = FindModelHandle(modelHandle);
	if (model == nullptr || FindCore(model->core) == nullptr) {

		SetLastError("モデルのハンドルが不正か、所属するCoreが破棄されています。");
		return CoreResult_InvalidHandle;

	}

	try {

		model->core->Rendering().SetModelTransform(model->id, ToNativeTransform(*transform));
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// ModelのMaterialを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_SetMaterial(ModelHandle modelHandle, uint32_t materialSlot, MaterialHandle materialHandle) {

	ModelHandleState *model = FindModelHandle(modelHandle);
	MaterialHandleState *material = FindMaterialHandle(materialHandle);
	if (model == nullptr || material == nullptr || model->core != material->core || FindCore(model->core) == nullptr) {

		SetLastError("モデルとマテリアルのハンドルは有効で、同じCoreに属している必要があります。");
		return CoreResult_InvalidHandle;

	}
	try {

		model->core->Rendering().SetModelMaterial(model->id, materialSlot, material->id);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// ModelのMaterialを初期状態へ戻す。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_ResetMaterial(ModelHandle modelHandle, uint32_t materialSlot) {

	ModelHandleState *model = FindModelHandle(modelHandle);
	if (model == nullptr || FindCore(model->core) == nullptr) {

		SetLastError("モデルのハンドルが不正か、所属するCoreが破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		model->core->Rendering().ResetModelMaterial(model->id, materialSlot);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// ModelのEnabledを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="enabled">有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_SetEnabled(ModelHandle modelHandle, int32_t enabled) {

	ModelHandleState *model = FindModelHandle(modelHandle);
	if (model == nullptr || FindCore(model->core) == nullptr) {

		SetLastError("モデルのハンドルが不正か、所属するCoreが破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		model->core->Rendering().SetModelEnabled(model->id, enabled != 0);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// ModelのAnimationを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="clipNameUtf8">UTF-8で渡すAnimation Clip名</param>
/// <param name="restart">先頭から再開する場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_SetAnimation(ModelHandle modelHandle, const char *clipNameUtf8, int32_t restart) {

	ModelHandleState *model = FindModelHandle(modelHandle);
	if (model == nullptr || clipNameUtf8 == nullptr || clipNameUtf8[0] == '\0' || FindCore(model->core) == nullptr) {

		SetLastError("モデルのハンドルとアニメーション名を正しく指定してください。");
		return model == nullptr ? CoreResult_InvalidHandle : CoreResult_InvalidArgument;

	}
	try {

		model->core->Rendering().SetModelAnimation(model->id, clipNameUtf8, restart != 0);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// ModelのAnimation Playbackを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="loop">Loop再生する場合はtrue</param>
/// <param name="speed">再生の速さの倍率</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_SetAnimationPlayback(ModelHandle modelHandle, int32_t loop, float speed) {

	if (!std::isfinite(speed) || speed < 0.0f) {

		SetLastError("アニメーションの再生速度には0以上の有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [loop, speed](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetModelAnimationPlayback(id, loop != 0, speed);

	});

}

/// <summary>
/// 現在Clipの指定秒へ移り、補間と揺れ物を再同期する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="seconds">0以上の有限秒</param>
/// <returns>成功またはHandle・入力の検証結果</returns>
CoreResult CORE_CALL Model_SetAnimationTime(ModelHandle modelHandle, float seconds) {

	if (!std::isfinite(seconds) || seconds < 0.0f) {

		SetLastError("アニメーション時刻には0以上の有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [seconds](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetModelAnimationTime(id, seconds);

	});

}

/// <summary>
/// 再生中Clipの現在秒と全長を取得する。
/// </summary>
/// <param name="modelHandle">対象ModelのOpaque Handle</param>
/// <param name="outClock">時刻と尺を書き込む出力先</param>
/// <returns>Handleと出力先の検証結果</returns>
CoreResult CORE_CALL Model_GetAnimationClock(ModelHandle modelHandle, CoreAnimationClock *outClock) {

	if (outClock == nullptr) {

		SetLastError("アニメーション時刻の出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	*outClock = {};
	return InvokeModel(modelHandle, [outClock](CoreRuntime &core, std::uint64_t id) {

		const auto [time, duration] = core.Rendering().GetModelAnimationClock(id);
		outClock->timeSeconds = time;
		outClock->durationSeconds = duration;

	});

}

/// <summary>
/// ModelのAnimation Finishedかどうかを確認する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="outFinished">Finishedの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_IsAnimationFinished(ModelHandle modelHandle, int32_t *outFinished) {

	if (outFinished == nullptr) {

		SetLastError("アニメーション完了状態の出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [outFinished](CoreRuntime &core, std::uint64_t id) {

		*outFinished = core.Rendering().IsModelAnimationFinished(id) ? 1 : 0;

	});

}

/// <summary>
/// 現在のAnimation時刻でのSkeleton NodeのModel空間位置を取得する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="nodeNameUtf8">UTF-8で渡すSkeleton Node名</param>
/// <param name="outPosition">X / Y / Zの3要素を書き込む出力先</param>
/// <param name="outFound">見つかった場合は1、それ以外は0を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_TryGetNodePosition(ModelHandle modelHandle, const char *nodeNameUtf8, float *outPosition,
                                              int32_t *outFound) {

	if (nodeNameUtf8 == nullptr || nodeNameUtf8[0] == '\0' || outPosition == nullptr || outFound == nullptr) {

		SetLastError("ノード名と出力先を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [nodeNameUtf8, outPosition, outFound](CoreRuntime &core, std::uint64_t id) {

		DirectX::XMFLOAT3 position{};
		const bool found = core.Rendering().TryGetModelNodePosition(id, nodeNameUtf8, position);
		outPosition[0] = position.x;
		outPosition[1] = position.y;
		outPosition[2] = position.z;
		*outFound = found ? 1 : 0;

	});

}

/// <summary>
/// Skeleton NodeのLocal回転へ、Animationの上から重ねる回転Offsetを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="nodeNameUtf8">UTF-8で渡すSkeleton Node名</param>
/// <param name="x">QuaternionのX成分</param>
/// <param name="y">QuaternionのY成分</param>
/// <param name="z">QuaternionのZ成分</param>
/// <param name="w">QuaternionのW成分</param>
/// <param name="outFound">見つかった場合は1、それ以外は0を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_SetNodeRotationOffset(ModelHandle modelHandle, const char *nodeNameUtf8, float x, float y,
                                                 float z, float w, int32_t *outFound) {

	const float lengthSquared = x * x + y * y + z * z + w * w;
	if (nodeNameUtf8 == nullptr || nodeNameUtf8[0] == 0 || outFound == nullptr || !std::isfinite(lengthSquared) ||
	    lengthSquared < 0.000001f) {

		SetLastError("ノード名、出力先、および長さが0以外の有限なクォータニオンが必要です。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [nodeNameUtf8, x, y, z, w, outFound](CoreRuntime &core, std::uint64_t id) {

		*outFound = core.Rendering().SetModelNodeRotationOffset(id, nodeNameUtf8, DirectX::XMFLOAT4(x, y, z, w)) ? 1 : 0;

	});

}

/// <summary>
/// Animationの上から重ねた回転Offsetをすべて外す。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_ClearNodeRotationOffsets(ModelHandle modelHandle) {

	return InvokeModel(modelHandle, [](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().ClearModelNodeRotationOffsets(id);

	});

}

/// <summary>
/// 次のClip切り替えから使うCrossfadeの秒数を設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="seconds">補間にかける秒数</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_SetAnimationCrossfade(ModelHandle modelHandle, float seconds) {

	if (!std::isfinite(seconds) || seconds < 0.0f) {

		SetLastError("アニメーションの切り替え時間には0以上の有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [seconds](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetModelAnimationCrossfade(id, seconds);

	});

}

/// <summary>
/// 同一Modelの表示Poseを別Instanceへ複写して固定する。
/// </summary>
/// <param name="destinationHandle">Sway・Physics・Instancingなしの固定先</param>
/// <param name="sourceHandle">同じCore・Import Modelの取得元</param>
/// <returns>成功または引数・Handle・Thread違反の結果</returns>
CoreResult CORE_CALL Model_CopyPoseFrom(ModelHandle destinationHandle, ModelHandle sourceHandle) {

	ModelHandleState *source = FindModelHandle(sourceHandle);
	if (source == nullptr || FindCore(source->core) == nullptr) {

		SetLastError("元モデルのハンドルが不正か、所属するCoreが破棄されています。");
		return CoreResult_InvalidHandle;

	}
	return InvokeModel(destinationHandle, [sourceHandle, destinationHandle](CoreRuntime &core, std::uint64_t id) {

		ModelHandleState *source = FindModelHandle(sourceHandle);
		if (source == nullptr || FindCore(source->core) == nullptr) {

			throw std::invalid_argument("元モデルのハンドルが不正です。");

		}
		if (source->core != &core || destinationHandle == sourceHandle) {

			throw std::invalid_argument("姿勢のコピー元には、同じCoreに属する別のモデルを指定してください。");

		}
		core.Rendering().CopyModelPoseFrom(id, source->id);

	});

}

/// <summary>
/// 非Instanced Modelのパス（番号0が本体、1以降は同じ姿勢のまま重ねて描くパス）を設定する。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="passIndex">パスの番号</param>
/// <param name="pass">パスの設定</param>
/// <returns>引数・Handle・Main Thread検証の結果</returns>
CoreResult CORE_CALL Model_SetPass(ModelHandle modelHandle, uint32_t passIndex, const CoreModelPassData *pass) {

	if (pass == nullptr || (pass->enabled != 0 && pass->enabled != 1) || (pass->tintEnabled != 0 && pass->tintEnabled != 1) ||
	    (pass->writesDepth != 0 && pass->writesDepth != 1) ||
	    pass->tintBlendMode < CoreBlendMode_Opaque || pass->tintBlendMode > CoreBlendMode_Additive) {

		SetLastError("パスの設定が不正です。有効・色の上書きは0か1、深度を書くかは0か1、合成方法は定義済みの値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	const float values[] = {pass->tint[0], pass->tint[1], pass->tint[2], pass->tint[3], pass->offset[0], pass->offset[1],
	                        pass->offset[2], pass->scale, pass->anchor[0], pass->anchor[1], pass->anchor[2], pass->screenMarginPixels};
	if (std::any_of(std::begin(values), std::end(values), [](float value) { return !std::isfinite(value); }) ||
	    pass->tint[0] < 0.0f || pass->tint[1] < 0.0f || pass->tint[2] < 0.0f || pass->tint[3] < 0.0f || pass->tint[3] > 1.0f ||
	    pass->scale <= 0.0f || pass->screenMarginPixels < 0.0f || pass->screenMarginPixels > 8.0f) {

		SetLastError("パスの色・位置・拡大率・画面処理の幅には有限値を指定してください。色は0以上、画面処理の幅は0から8、アルファ値は0から1、拡大率は0より大きい値が必要です。");
		return CoreResult_InvalidArgument;

	}
	ModelHandleState *model = FindModelHandle(modelHandle);
	MaterialHandleState *material = pass->material != nullptr ? FindMaterialHandle(pass->material) : nullptr;
	if (model == nullptr || (pass->material != nullptr && (material == nullptr || material->core != model->core))) {

		SetLastError("モデルとマテリアルは有効で、同じCoreに属している必要があります。");
		return CoreResult_InvalidHandle;

	}
	ModelPassState state;
	state.enabled = pass->enabled != 0;
	state.layers = pass->layers;
	state.writesDepth = pass->writesDepth != 0;
	state.drawOrder = pass->drawOrder;
	state.allSlotsMaterialId = material != nullptr ? material->id : 0;
	state.tintEnabled = pass->tintEnabled != 0;
	state.tint = {pass->tint[0], pass->tint[1], pass->tint[2], pass->tint[3]};
	state.blendMode = static_cast<BlendMode>(pass->tintBlendMode);
	state.offset = {pass->offset[0], pass->offset[1], pass->offset[2]};
	state.scale = pass->scale;
	state.anchor = {pass->anchor[0], pass->anchor[1], pass->anchor[2]};
	state.screenMarginPixels = pass->screenMarginPixels;
	return InvokeModel(modelHandle, [passIndex, state](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetModelPass(id, passIndex, state);

	});

}

/// <summary>
/// 非Instanced Modelのパスで描かない元Slotを設定する。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="passIndex">パスの番号</param>
/// <param name="slotsJsonUtf8">描かないSlot名のUTF-8 JSON配列。空配列で解除</param>
/// <returns>成功または検証Error</returns>
CoreResult CORE_CALL Model_SetPassHiddenSourceSlots(ModelHandle modelHandle, uint32_t passIndex, const char *slotsJsonUtf8) {

	if (slotsJsonUtf8 == nullptr) {

		SetLastError("描かない元スロットにはJSONの文字列配列を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [passIndex, slotsJsonUtf8](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetModelPassHiddenSourceSlots(id, passIndex, ReadSourceSlotNames(slotsJsonUtf8));

	});

}

/// <summary>
/// 通常・骨変形・Instanced共通で、属するレイヤー（ビットの組）を設定する。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="layers">属するレイヤー（ビットの組）</param>
/// <returns>Handle・Main Thread検証の結果</returns>
CoreResult CORE_CALL Model_SetLayers(ModelHandle modelHandle, uint32_t layers) {

	return InvokeModel(modelHandle, [layers](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetModelLayers(id, layers);

	});

}

/// <summary>
/// 通常・骨変形・Instanced共通で平行光源の影を落とすかを設定する。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="castsShadows">落とす場合1、落とさない場合0</param>
/// <returns>引数・Handle・Main Thread検証の結果</returns>
CoreResult CORE_CALL Model_SetCastsShadows(ModelHandle modelHandle, int32_t castsShadows) {

	if (castsShadows != 0 && castsShadows != 1) {

		SetLastError("CastsShadowsには0または1を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [castsShadows](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetModelCastsShadows(id, castsShadows != 0);

	});

}

/// <summary>
/// 複数Morphを独立したWeightで合成する。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="weights">入力配列</param>
/// <param name="count">配列要素数</param>
/// <returns>検証結果</returns>
CoreResult CORE_CALL Model_SetMorphWeights(ModelHandle modelHandle, const CoreMorphWeightData *weights,
                                           uint32_t count) {

	if (count > 8 || (count > 0 && weights == nullptr)) {

		SetLastError("モーフの重みには有効な配列を指定してください。対象は8個まで指定できます。");
		return CoreResult_InvalidArgument;

	}
	std::vector<std::pair<std::string, float>> requests;
	for (uint32_t i = 0; i < count; ++i) {

		if (weights[i].targetNameUtf8 == nullptr || weights[i].targetNameUtf8[0] == '\0' ||
		    !std::isfinite(weights[i].weight) || weights[i].weight < 0 || weights[i].weight > 1) {

			SetLastError("モーフ名と0から1の重みを正しく指定してください。");
			return CoreResult_InvalidArgument;

		}
		if (std::any_of(requests.begin(), requests.end(),
		                [&](const auto &value) { return value.first == weights[i].targetNameUtf8; })) {

			SetLastError("モーフの名前が重複しています。");
			return CoreResult_InvalidArgument;

		}
		requests.emplace_back(weights[i].targetNameUtf8, weights[i].weight);

	}
	return InvokeModel(modelHandle,
	                   [&](CoreRuntime &core, std::uint64_t id) { core.Rendering().SetModelMorphWeights(id, requests); });

}

/// <summary>
/// Modelの実際のMorph名を呼出元Bufferへコピーする。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="buffer">出力Buffer</param>
/// <param name="capacity">容量Byte数</param>
/// <param name="requiredBytes">必要Byte数</param>
/// <returns>検証結果</returns>
CoreResult CORE_CALL Model_GetMorphNames(ModelHandle modelHandle, char *buffer, uint32_t capacity,
                                         uint32_t *requiredBytes) {

	if (requiredBytes == nullptr || (capacity > 0 && buffer == nullptr)) {

		SetLastError("モーフ名の出力先を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [&](CoreRuntime &core, std::uint64_t id) {

		std::string names = core.Rendering().GetModelMorphNames(id);
		*requiredBytes = static_cast<uint32_t>(names.size() + 1);
		if (capacity == 0) {

			return;

		}
		if (capacity < *requiredBytes) {

			throw std::invalid_argument("モーフ名のバッファが小さすぎます。");

		}
		std::memcpy(buffer, names.c_str(), names.size() + 1);

	});

}

/// <summary>
/// ModelのMorphを設定する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="targetNameUtf8">UTF-8で渡すMorph Target名</param>
/// <param name="weight">Morphの重み</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_SetMorph(ModelHandle modelHandle, const char *targetNameUtf8, float weight) {

	ModelHandleState *model = FindModelHandle(modelHandle);
	if (model == nullptr || targetNameUtf8 == nullptr || targetNameUtf8[0] == '\0' || !std::isfinite(weight) ||
	    FindCore(model->core) == nullptr) {

		SetLastError("モデルのハンドル、モーフの対象名、重みを正しく指定してください。");
		return model == nullptr ? CoreResult_InvalidHandle : CoreResult_InvalidArgument;

	}
	try {

		model->core->Rendering().SetModelMorph(model->id, targetNameUtf8, weight);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// ModelのMorphsをクリアする。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_ClearMorphs(ModelHandle modelHandle) {

	ModelHandleState *model = FindModelHandle(modelHandle);
	if (model == nullptr || FindCore(model->core) == nullptr) {

		SetLastError("モデルのハンドルが不正か、所属するCoreが破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		model->core->Rendering().ClearModelMorphs(model->id);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Modelの対象を破棄する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
void CORE_CALL Model_Destroy(ModelHandle modelHandle) {

	ModelHandleState *model = static_cast<ModelHandleState *>(modelHandle);
	if (model == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_modelHandles.erase(model) == 0) {

			return;

		}

	}
	if (FindCore(model->core) != nullptr) {

		try {

			model->core->Rendering().DestroyModel(model->id);

		} catch (...) {

		}

	}
	delete model;

}
