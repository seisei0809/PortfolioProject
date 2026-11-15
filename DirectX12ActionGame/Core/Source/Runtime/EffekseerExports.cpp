#include "pch.h"

#include <Core/CoreAPI.h>

#include "ExportSupport.h"
#include "AssetPack.h"
#include "CoreBuildSettings.h"
#include "CoreRuntime.h"
#include "CoreUtilities.h"
#include "EffekseerSystem.h"
#include "InputManager.h"

/// <summary>
/// Effekseer Effect Assetを読み込む。Pack内のFileだけを読み、同じPathとmagnificationはCacheを共有する。Main Threadで呼ぶ。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="effectAssetPathUtf8">UTF-8で渡すEffect FileのLogical Asset Path（.efkefcまたは.efk）</param>
/// <param name="magnification">読込時にEffect全体へ掛ける拡大率（0より大きい値）</param>
/// <param name="outEffectHandle">生成したEffect Asset Handleを書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL EffekseerEffect_Load(CoreHandle coreHandle, const char *effectAssetPathUtf8, float magnification,
                                          CoreEffekseerEffectHandle *outEffectHandle) {

	if (effectAssetPathUtf8 == nullptr || effectAssetPathUtf8[0] == '\0' || outEffectHandle == nullptr ||
	    !std::isfinite(magnification) || magnification <= 0.0f) {

		SetLastError("Effekseerのエフェクトパス、倍率、ハンドルの出力先を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	*outEffectHandle = nullptr;
	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		auto effect = std::make_unique<EffekseerEffectHandleState>();
		effect->core = core;
		effect->id =
		    core->Rendering().Effekseer().LoadEffect(CoreUtilities::PathFromUtf8(effectAssetPathUtf8), magnification);
		EffekseerEffectHandleState *effectPointer = effect.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_effekseerEffectHandles.insert(effectPointer);

		}
		*outEffectHandle = effect.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// 読み込み済みEffekseer Effectを再生し、操作用のInstance Handleを返す。Main Threadで呼ぶ。
/// </summary>
/// <param name="effectHandle">再生するEffect Asset Handle</param>
/// <param name="playData">再生位置・回転・拡大率・速度</param>
/// <param name="outInstanceHandle">再生Instance Handleを書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL EffekseerEffect_Play(CoreEffekseerEffectHandle effectHandle, const CoreEffekseerPlayData *playData,
                                          CoreEffekseerInstanceHandle *outInstanceHandle) {

	if (playData == nullptr || outInstanceHandle == nullptr) {

		SetLastError("Effekseerの再生データとハンドルの出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	*outInstanceHandle = nullptr;
	for (int index = 0; index < 3; ++index) {

		if (!std::isfinite(playData->position[index]) || !std::isfinite(playData->rotationDegrees[index]) ||
		    !std::isfinite(playData->scale[index]) || playData->scale[index] <= 0.0f) {

			SetLastError("Effekseerの位置と回転には有限値を、拡大率には正の値を指定してください。");
			return CoreResult_InvalidArgument;

		}

	}
	if (!std::isfinite(playData->speed) || playData->speed < 0.0f) {

		SetLastError("Effekseerの再生速度には0以上の有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	EffekseerEffectHandleState *effect = FindEffekseerEffectHandle(effectHandle);
	if (effect == nullptr || FindCore(effect->core) == nullptr) {

		SetLastError("Effekseerエフェクトのハンドルが不正です。");
		return CoreResult_InvalidHandle;

	}
	try {

		auto instance = std::make_unique<EffekseerInstanceHandleState>();
		instance->core = effect->core;
		instance->id = effect->core->Rendering().Effekseer().Play(
		    effect->id, {playData->position[0], playData->position[1], playData->position[2]},
		    {playData->rotationDegrees[0], playData->rotationDegrees[1], playData->rotationDegrees[2]},
		    {playData->scale[0], playData->scale[1], playData->scale[2]}, playData->speed);
		EffekseerInstanceHandleState *instancePointer = instance.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_effekseerInstanceHandles.insert(instancePointer);

		}
		*outInstanceHandle = instance.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Effekseer Effect Assetの参照を手放す。再生中のInstanceは終了まで再生を続ける。
/// </summary>
/// <param name="effectHandle">対象Effect Asset Handle</param>
void CORE_CALL EffekseerEffect_Destroy(CoreEffekseerEffectHandle effectHandle) {

	EffekseerEffectHandleState *effect = static_cast<EffekseerEffectHandleState *>(effectHandle);
	if (effect == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_effekseerEffectHandles.erase(effect) == 0) {

			return;

		}

	}
	if (FindCore(effect->core) != nullptr) {

		try {

			effect->core->Rendering().Effekseer().ReleaseEffect(effect->id);

		} catch (...) {

		}

	}
	delete effect;

}

/// <summary>
/// Effekseer Instance Handleの所有Coreを検証してから指定Native操作を実行する。
/// </summary>
/// <param name="handle">対象Instance Handle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function> CoreResult InvokeEffekseerInstance(CoreEffekseerInstanceHandle handle, Function &&function) {

	return InvokeHandle(handle, g_effekseerInstanceHandles, "Effekseerの再生ハンドルが不正です。", [&function](CoreRuntime &core, std::int32_t id) {

		function(core.Rendering().Effekseer(), id);

	});

}

/// <summary>
/// Effekseer Instanceの位置を設定する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL EffekseerInstance_SetPosition(CoreEffekseerInstanceHandle instanceHandle, float x, float y,
                                                   float z) {

	if (!std::isfinite(x) || !std::isfinite(y) || !std::isfinite(z)) {

		SetLastError("Effekseerの位置には有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeEffekseerInstance(instanceHandle, [=](EffekseerSystem &effekseer, std::int32_t id) {

		effekseer.SetLocation(id, {x, y, z});

	});

}

/// <summary>
/// Effekseer InstanceのEuler角を設定する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <param name="xDegrees">X軸のEuler角、度</param>
/// <param name="yDegrees">Y軸のEuler角、度</param>
/// <param name="zDegrees">Z軸のEuler角、度</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL EffekseerInstance_SetRotation(CoreEffekseerInstanceHandle instanceHandle, float xDegrees,
                                                   float yDegrees, float zDegrees) {

	if (!std::isfinite(xDegrees) || !std::isfinite(yDegrees) || !std::isfinite(zDegrees)) {

		SetLastError("Effekseerの回転角には有限値を度単位で指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeEffekseerInstance(instanceHandle, [=](EffekseerSystem &effekseer, std::int32_t id) {

		effekseer.SetRotation(id, {xDegrees, yDegrees, zDegrees});

	});

}

/// <summary>
/// Effekseer Instanceの拡大率を設定する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <param name="x">X方向の拡大率（0より大きい値）</param>
/// <param name="y">Y方向の拡大率（0より大きい値）</param>
/// <param name="z">Z方向の拡大率（0より大きい値）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL EffekseerInstance_SetScale(CoreEffekseerInstanceHandle instanceHandle, float x, float y, float z) {

	if (!std::isfinite(x) || !std::isfinite(y) || !std::isfinite(z) || x <= 0.0f || y <= 0.0f || z <= 0.0f) {

		SetLastError("Effekseerの拡大率には正の有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeEffekseerInstance(instanceHandle, [=](EffekseerSystem &effekseer, std::int32_t id) {

		effekseer.SetScale(id, {x, y, z});

	});

}

/// <summary>
/// Effekseer Instance単位の再生速度を設定する。0で停止し、1が通常速度。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <param name="speed">再生速度（有限で0以上）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL EffekseerInstance_SetSpeed(CoreEffekseerInstanceHandle instanceHandle, float speed) {

	if (!std::isfinite(speed) || speed < 0.0f) {

		SetLastError("Effekseerの再生速度には0以上の有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeEffekseerInstance(instanceHandle, [=](EffekseerSystem &effekseer, std::int32_t id) {

		effekseer.SetSpeed(id, speed);

	});

}

/// <summary>
/// Effekseer Instanceが再生中かどうかを確認する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <param name="outIsPlaying">再生中なら1を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL EffekseerInstance_IsPlaying(CoreEffekseerInstanceHandle instanceHandle, int32_t *outIsPlaying) {

	if (outIsPlaying == nullptr) {

		SetLastError("Effekseerの再生状態の出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeEffekseerInstance(instanceHandle, [outIsPlaying](EffekseerSystem &effekseer, std::int32_t id) {

		*outIsPlaying = effekseer.IsPlaying(id) ? 1 : 0;

	});

}

/// <summary>
/// Effekseer Instanceを即座に停止する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL EffekseerInstance_Stop(CoreEffekseerInstanceHandle instanceHandle) {

	return InvokeEffekseerInstance(instanceHandle, [](EffekseerSystem &effekseer, std::int32_t id) {

		effekseer.Stop(id);

	});

}

/// <summary>
/// Effekseer Instanceの操作用Handleを破棄する。再生は止めないため、終了まで流す演出ではStopを呼ばずに破棄する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
void CORE_CALL EffekseerInstance_Destroy(CoreEffekseerInstanceHandle instanceHandle) {

	EffekseerInstanceHandleState *instance = static_cast<EffekseerInstanceHandleState *>(instanceHandle);
	if (instance == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_effekseerInstanceHandles.erase(instance) == 0) {

			return;

		}

	}
	delete instance;

}

/// <summary>
/// Effekseerで再生中のInstanceをすべて停止する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Effekseer_StopAll(CoreHandle coreHandle) {

	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		core->Rendering().Effekseer().StopAll();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Effekseerで再生中のすべてのInstanceを一時停止または再開する（ヒットストップ用）。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="paused">一時停止する場合は1、再開する場合は0</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Effekseer_SetAllPaused(CoreHandle coreHandle, int32_t paused) {

	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		core->Rendering().Effekseer().SetAllPaused(paused != 0);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}
