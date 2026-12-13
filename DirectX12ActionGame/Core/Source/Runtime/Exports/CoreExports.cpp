#include "pch.h"

#include <Core/CoreAPI.h>

#include "ExportSupport.h"
#include "AssetPack.h"
#include "CoreBuildSettings.h"
#include "CoreRuntime.h"
#include "CoreUtilities.h"
#include "EffekseerSystem.h"
#include "SceneTypes.h"
#include "InputManager.h"

namespace {

/// <summary>
/// Handleの表から、指定Coreに属するHandleを外し、所有を呼出し側へ渡す。g_handleMutexを持った状態で呼ぶ。
/// </summary>
/// <param name="handles">外す元の表</param>
/// <param name="core">破棄するCore</param>
/// <returns>外したHandle</returns>
template <typename State>
std::vector<std::unique_ptr<State>> TakeHandlesOfCore(std::unordered_set<State *> &handles, const CoreRuntime *core) {

	std::vector<std::unique_ptr<State>> taken;
	for (auto iterator = handles.begin(); iterator != handles.end();) {

		if ((*iterator)->core == core) {

			taken.emplace_back(*iterator);
			iterator = handles.erase(iterator);

		} else {

			++iterator;

		}

	}
	return taken;

}

} // namespace

/// <summary>
/// CoreのLast Errorを取得する。
/// </summary>
/// <param name="destination">読込結果を書き込む領域</param>
/// <param name="destinationSize">書込先領域のByte Size</param>
/// <returns>Null終端を含めてLast Errorを格納するために必要なByte数を返す。</returns>
uint32_t CORE_CALL Core_GetLastError(char *destination, uint32_t destinationSize) {

	const std::size_t requiredSize = g_lastError.size() + 1;
	const std::uint32_t requiredSize32 =
	    requiredSize > UINT32_MAX ? UINT32_MAX : static_cast<std::uint32_t>(requiredSize);
	if (destination == nullptr || destinationSize == 0) {

		return requiredSize32;

	}

	const std::size_t copySize =
	    std::min<std::size_t>(g_lastError.size(), static_cast<std::size_t>(destinationSize - 1));
	std::memcpy(destination, g_lastError.data(), copySize);
	destination[copySize] = '\0';
	return requiredSize32;

}

/// <summary>
/// CoreのEventsを処理する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outShouldContinue">ShouldContinueの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_PumpEvents(CoreHandle coreHandle, int32_t *outShouldContinue) {

	if (outShouldContinue == nullptr) {

		SetLastError("outShouldContinueにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}

	return InvokeCore(coreHandle, [outShouldContinue](CoreRuntime &core) {

		*outShouldContinue = core.PumpEvents() ? 1 : 0;

	});

}

/// <summary>
/// Coreの対象を更新する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_Update(CoreHandle coreHandle, float deltaSeconds) {

	return InvokeCore(coreHandle, [deltaSeconds](CoreRuntime &core) {

		core.Update(deltaSeconds);

	});

}

/// <summary>
/// CoreのFrameを開始する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_BeginFrame(CoreHandle coreHandle) {

	return InvokeCore(coreHandle, [](CoreRuntime &core) {

		core.BeginFrame();

	});

}

/// <summary>
/// CoreのFrameを終了する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_EndFrame(CoreHandle coreHandle) {

	return InvokeCore(coreHandle, [](CoreRuntime &core) {

		core.EndFrame();

	});

}

/// <summary>
/// CoreのWindow Modeを設定する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_SetWindowMode(CoreHandle coreHandle, CoreWindowMode windowMode) {

	if (windowMode != CoreWindowMode_Windowed && windowMode != CoreWindowMode_Fullscreen) {

		SetLastError("ウィンドウの表示モードが不正です。");
		return CoreResult_InvalidArgument;

	}

	return InvokeCore(coreHandle, [windowMode](CoreRuntime &core) {

		core.SetWindowMode(windowMode);

	});

}

/// <summary>
/// Windowedの描画領域の大きさを変更し、SwapChainを同期する。
/// </summary>
/// <param name="coreHandle">操作するCore</param>
/// <param name="width">Client領域の横幅</param>
/// <param name="height">Client領域の縦幅</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_SetWindowSize(CoreHandle coreHandle, uint32_t width, uint32_t height) {

	if (width < 640 || height < 360 || width > 7680 || height > 4320) {

		SetLastError("ウィンドウの大きさが対応範囲外です。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [width, height](CoreRuntime &core) {

		core.SetWindowSize(width, height);

	});

}

/// <summary>
/// CoreのClient Sizeを取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outWidth">Widthの取得結果を書き込む出力先</param>
/// <param name="outHeight">Heightの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_GetClientSize(CoreHandle coreHandle, uint32_t *outWidth, uint32_t *outHeight) {

	if (outWidth == nullptr || outHeight == nullptr) {

		SetLastError("outWidthとoutHeightにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}

	return InvokeCore(coreHandle, [outWidth, outHeight](CoreRuntime &core) {

		core.GetClientSize(*outWidth, *outHeight);

	});

}

/// <summary>
/// Cursor Lock状態を設定する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="locked">Window内へ固定して非表示にする場合は1</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_SetCursorLocked(CoreHandle coreHandle, int32_t locked) {

	return InvokeCore(coreHandle, [locked](CoreRuntime &core) {

		core.SetCursorLocked(locked != 0);

	});

}

/// <summary>
/// Cursor Lock要求中か取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outLocked">Cursor Lock要求中なら1を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_IsCursorLocked(CoreHandle coreHandle, int32_t *outLocked) {

	if (outLocked == nullptr) {

		SetLastError("outLockedにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [outLocked](CoreRuntime &core) {

		*outLocked = core.IsCursorLocked() ? 1 : 0;

	});

}

/// <summary>
/// Debug UIが表示中か取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outVisible">Debug UIが表示中なら1を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_IsDebugUiVisible(CoreHandle coreHandle, int32_t *outVisible) {

	if (outVisible == nullptr) {

		SetLastError("outVisibleにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [outVisible](CoreRuntime &core) {

		*outVisible = core.IsDebugUiVisible() ? 1 : 0;

	});

}

/// <summary>
/// Coreが計測しているFrames Per Secondを取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outFps">Frames Per Secondの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_GetFps(CoreHandle coreHandle, double *outFps) {

	if (outFps == nullptr) {

		SetLastError("outFpsにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}

	return InvokeCore(coreHandle, [outFps](CoreRuntime &core) {

		*outFps = core.GetFps();

	});

}

/// <summary>
/// Coreと、そのCoreで作った全種類のHandleを破棄する。登録されていないCoreは無視する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
void CORE_CALL Core_Destroy(CoreHandle coreHandle) {

	CoreRuntime *core = static_cast<CoreRuntime *>(coreHandle);
	if (core == nullptr) {

		return;

	}

	// 表から外すのはLockの中、解放はLockを離してから行う。Handleは宣言の逆順、Coreは最後に解放される。
	std::unique_ptr<CoreRuntime> ownedCore;
	std::vector<std::unique_ptr<ModelHandleState>> models;
	std::vector<std::unique_ptr<MaterialHandleState>> materials;
	std::vector<std::unique_ptr<SpriteHandleState>> sprites;
	std::vector<std::unique_ptr<FontHandleState>> fonts;
	std::vector<std::unique_ptr<TextHandleState>> texts;
	std::vector<std::unique_ptr<AudioSourceHandleState>> audioSources;
	std::vector<std::unique_ptr<LightHandleState>> lights;
	std::vector<std::unique_ptr<PhysicsBodyHandleState>> physicsBodies;
	std::vector<std::unique_ptr<ParticleEffectHandleState>> particleEffects;
	std::vector<std::unique_ptr<EffekseerEffectHandleState>> effekseerEffects;
	std::vector<std::unique_ptr<EffekseerInstanceHandleState>> effekseerInstances;
	std::vector<std::unique_ptr<RenderTextureHandleState>> renderTextures;
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_coreHandles.erase(core) == 0) {

			return;

		}
		ownedCore.reset(core);
		models = TakeHandlesOfCore(g_modelHandles, core);
		materials = TakeHandlesOfCore(g_materialHandles, core);
		sprites = TakeHandlesOfCore(g_spriteHandles, core);
		fonts = TakeHandlesOfCore(g_fontHandles, core);
		texts = TakeHandlesOfCore(g_textHandles, core);
		audioSources = TakeHandlesOfCore(g_audioSourceHandles, core);
		lights = TakeHandlesOfCore(g_lightHandles, core);
		physicsBodies = TakeHandlesOfCore(g_physicsBodyHandles, core);
		particleEffects = TakeHandlesOfCore(g_particleEffectHandles, core);
		effekseerEffects = TakeHandlesOfCore(g_effekseerEffectHandles, core);
		effekseerInstances = TakeHandlesOfCore(g_effekseerInstanceHandles, core);
		renderTextures = TakeHandlesOfCore(g_renderTextureHandles, core);

	}

}
