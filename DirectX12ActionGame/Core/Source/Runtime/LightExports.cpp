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
/// Lightの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="lightData">Lightへ適用する描画Data</param>
/// <param name="outLightHandle">LightHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Light_Create(CoreHandle coreHandle, const CoreLightData *lightData,
                                  CoreLightHandle *outLightHandle) {

	if (lightData == nullptr || outLightHandle == nullptr) {

		SetLastError("ライトのデータとハンドルの出力先を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		auto light = std::make_unique<LightHandleState>();
		light->core = core;
		light->id = core->Rendering().CreateLight(*lightData);
		LightHandleState *lightPointer = light.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_lightHandles.insert(lightPointer);

		}
		*outLightHandle = light.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		*outLightHandle = nullptr;
		return TranslateCurrentException();

	}

}

/// <summary>
/// LightのDataを設定する。
/// </summary>
/// <param name="lightHandle">操作対象LightのOpaque Handle</param>
/// <param name="lightData">Lightへ適用する描画Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Light_SetData(CoreLightHandle lightHandle, const CoreLightData *lightData) {

	LightHandleState *light = FindLightHandle(lightHandle);
	if (light == nullptr || lightData == nullptr || FindCore(light->core) == nullptr) {

		SetLastError("ライトのハンドルまたはデータが不正です。");
		return CoreResult_InvalidHandle;

	}
	try {

		light->core->Rendering().SetLightData(light->id, *lightData);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// LightのEnabledを設定する。
/// </summary>
/// <param name="lightHandle">操作対象LightのOpaque Handle</param>
/// <param name="enabled">有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Light_SetEnabled(CoreLightHandle lightHandle, int32_t enabled) {

	LightHandleState *light = FindLightHandle(lightHandle);
	if (light == nullptr || FindCore(light->core) == nullptr) {

		SetLastError("ライトのハンドルが不正か、所属するCoreが破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		light->core->Rendering().SetLightEnabled(light->id, enabled != 0);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Lightの対象を破棄する。
/// </summary>
/// <param name="lightHandle">操作対象LightのOpaque Handle</param>
void CORE_CALL Light_Destroy(CoreLightHandle lightHandle) {

	LightHandleState *light = static_cast<LightHandleState *>(lightHandle);
	if (light == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_lightHandles.erase(light) == 0) {

			return;

		}

	}
	if (FindCore(light->core) != nullptr) {

		try {

			light->core->Rendering().DestroyLight(light->id);

		} catch (...) {

		}

	}
	delete light;

}
