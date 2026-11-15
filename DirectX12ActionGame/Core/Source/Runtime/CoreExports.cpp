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

// Coreの版の大きな番号。
constexpr std::uint32_t CoreVersionMajor = 1;
// Coreの版の中の番号。
constexpr std::uint32_t CoreVersionMinor = 0;
// Coreの版の小さな番号。
constexpr std::uint32_t CoreVersionPatch = 0;
// 現在の公開C言語APIの互換性番号。
constexpr std::uint32_t CoreApiVersion = 42;
// このCoreを使えるC APIの版の下限。
constexpr std::uint32_t MinimumCompatibleApiVersion = CoreApiVersion;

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
/// CoreのVersion Majorを取得する。
/// </summary>
/// <returns>取得したVersion Majorを返す。</returns>
uint32_t CORE_CALL Core_GetVersionMajor(void) {

	return CoreVersionMajor;

}

/// <summary>
/// CoreのVersion Minorを取得する。
/// </summary>
/// <returns>取得したVersion Minorを返す。</returns>
uint32_t CORE_CALL Core_GetVersionMinor(void) {

	return CoreVersionMinor;

}

/// <summary>
/// CoreのVersion Patchを取得する。
/// </summary>
/// <returns>取得したVersion Patchを返す。</returns>
uint32_t CORE_CALL Core_GetVersionPatch(void) {

	return CoreVersionPatch;

}

/// <summary>
/// CoreのApi Versionを取得する。
/// </summary>
/// <returns>取得したApi Versionを返す。</returns>
uint32_t CORE_CALL Core_GetApiVersion(void) {

	return CoreApiVersion;

}

/// <summary>
/// CoreのApi Compatibleかどうかを確認する。
/// </summary>
/// <param name="requestedApiVersion">Main側が要求するC ABI Version</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
int32_t CORE_CALL Core_IsApiCompatible(uint32_t requestedApiVersion) {

	return requestedApiVersion >= MinimumCompatibleApiVersion && requestedApiVersion <= CoreApiVersion;

}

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
/// Core Builderの対象を生成する。
/// </summary>
/// <param name="outBuilderHandle">BuilderHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_Create(CoreBuilderHandle *outBuilderHandle) {

	if (outBuilderHandle == nullptr) {

		SetLastError("outBuilderHandleにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}

	try {

		auto builder = std::make_unique<CoreBuilderState>();
		CoreBuilderState *builderPointer = builder.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_builderHandles.insert(builderPointer);

		}
		*outBuilderHandle = builder.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		*outBuilderHandle = nullptr;
		return TranslateCurrentException();

	}

}

/// <summary>
/// Core BuilderのWindow Titleを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="titleUtf8">UTF-8で渡すWindow Title</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_SetWindowTitle(CoreBuilderHandle builderHandle, const char *titleUtf8) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (titleUtf8 == nullptr || titleUtf8[0] == '\0') {

		SetLastError("ウィンドウのタイトルは空にできません。");
		return CoreResult_InvalidArgument;

	}

	builder->settings.windowTitle = titleUtf8;
	ClearLastError();
	return CoreResult_Success;

}

/// <summary>
/// Window Iconに使うPack内PNGを指定する。空文字なら既定表示を使う。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="logicalPathUtf8">Pack内のPNG Path。nullptrは不可</param>
/// <returns>成功時はSuccess、不正Handle/Pathなら対応するError</returns>
CoreResult CORE_CALL CoreBuilder_SetWindowIcon(CoreBuilderHandle builderHandle, const char *logicalPathUtf8) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (logicalPathUtf8 == nullptr) {

		SetLastError("ウィンドウアイコンのパスにはnullを指定できません。標準のアイコンを使う場合は空のパスを指定してください。");
		return CoreResult_InvalidArgument;

	}
	try {

		std::string path(logicalPathUtf8);
		if (!path.empty()) {

			path = AssetPack::NormalizeLogicalPath(path);
			if (!path.ends_with(".png")) {

				throw std::invalid_argument("ウィンドウアイコンにはパック内のPNG画像を指定してください。");

			}
			CoreUtilities::Utf8ToWideString(path);

		}
		builder->settings.windowIcon = std::move(path);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Core BuilderのWindow Sizeを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_SetWindowSize(CoreBuilderHandle builderHandle, uint32_t width, uint32_t height) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (width == 0 || height == 0) {

		SetLastError("ウィンドウの幅と高さには正の値を指定してください。");
		return CoreResult_InvalidArgument;

	}

	builder->settings.windowWidth = width;
	builder->settings.windowHeight = height;
	ClearLastError();
	return CoreResult_Success;

}

/// <summary>
/// Core BuilderのWindow Modeを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_SetWindowMode(CoreBuilderHandle builderHandle, CoreWindowMode windowMode) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (windowMode != CoreWindowMode_Windowed && windowMode != CoreWindowMode_Fullscreen) {

		SetLastError("ウィンドウの表示モードが不正です。");
		return CoreResult_InvalidArgument;

	}

	builder->settings.windowMode = windowMode;
	ClearLastError();
	return CoreResult_Success;

}

/// <summary>
/// Core BuilderのVSyncを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="enabled">有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_SetVSync(CoreBuilderHandle builderHandle, int32_t enabled) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}

	builder->settings.vsyncEnabled = enabled != 0;
	ClearLastError();
	return CoreResult_Success;

}

/// <summary>
/// Core BuilderのBack Buffer Countを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="backBufferCount">backBufferの要素数</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_SetBackBufferCount(CoreBuilderHandle builderHandle, uint32_t backBufferCount) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (backBufferCount < 2 || backBufferCount > 3) {

		SetLastError("バックバッファの数は2または3にしてください。");
		return CoreResult_InvalidArgument;

	}

	builder->settings.backBufferCount = backBufferCount;
	ClearLastError();
	return CoreResult_Success;

}

/// <summary>
/// Core BuilderのShadow Map Sizeを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="shadowMapSize">shadowMapのSize</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_SetShadowMapSize(CoreBuilderHandle builderHandle, uint32_t shadowMapSize) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (shadowMapSize < 256 || shadowMapSize > 8192) {

		SetLastError("シャドウマップの大きさは256から8192の範囲で指定してください。");
		return CoreResult_InvalidArgument;

	}

	builder->settings.shadowMapSize = shadowMapSize;
	ClearLastError();
	return CoreResult_Success;

}

/// <summary>
/// Core BuilderのPhysics Settingsを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="gravityX">World GravityのX成分</param>
/// <param name="gravityY">World GravityのY成分</param>
/// <param name="gravityZ">World GravityのZ成分</param>
/// <param name="fixedDeltaSeconds">Physics Simulationの固定更新間隔（秒）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_SetPhysicsSettings(CoreBuilderHandle builderHandle, float gravityX, float gravityY,
                                                    float gravityZ, float fixedDeltaSeconds) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (!std::isfinite(gravityX) || !std::isfinite(gravityY) || !std::isfinite(gravityZ) ||
	    !std::isfinite(fixedDeltaSeconds) || fixedDeltaSeconds <= 0.0f) {

		SetLastError("物理の重力と固定更新の時間幅には有効な有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}

	builder->settings.gravity = {gravityX, gravityY, gravityZ};
	builder->settings.physicsFixedDeltaSeconds = fixedDeltaSeconds;
	ClearLastError();
	return CoreResult_Success;

}

/// <summary>
/// Core BuilderのRender Settingsを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="renderSettings">描画へ反映する設定Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_SetRenderSettings(CoreBuilderHandle builderHandle,
                                                   const CoreRenderSettingsData *renderSettings) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (renderSettings == nullptr) {

		SetLastError("描画の設定にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}

	builder->settings.renderSettings = *renderSettings;
	ClearLastError();
	return CoreResult_Success;

}

/// <summary>
/// Core BuilderのAsset Pack Pathを設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="assetPackPathUtf8">UTF-8で渡すassetPackのLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_SetAssetPackPath(CoreBuilderHandle builderHandle, const char *assetPackPathUtf8) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (assetPackPathUtf8 == nullptr || assetPackPathUtf8[0] == '\0') {

		SetLastError("アセットパックのパスは空にできません。");
		return CoreResult_InvalidArgument;

	}

	builder->settings.assetPackPath = assetPackPathUtf8;
	ClearLastError();
	return CoreResult_Success;

}

/// <summary>
/// Core Builderの現在設定からCore Runtimeを構築する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="requestedApiVersion">Main側が要求するC ABI Version</param>
/// <param name="outCoreHandle">CoreHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_Build(CoreBuilderHandle builderHandle, uint32_t requestedApiVersion,
                                       CoreHandle *outCoreHandle) {

	if (outCoreHandle == nullptr) {

		SetLastError("outCoreHandleにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	*outCoreHandle = nullptr;

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (Core_IsApiCompatible(requestedApiVersion) == 0) {

		SetLastError("要求されたCoreのAPIバージョンに互換性がありません。");
		return CoreResult_IncompatibleApi;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_coreBuildInProgress || !g_coreHandles.empty()) {

			SetLastError("一つのプロセスで作成できるCoreは一つだけです。");
			return CoreResult_AlreadyInitialized;

		}
		g_coreBuildInProgress = true;

	}

	try {

		auto core = std::make_unique<CoreRuntime>(builder->settings);
		core->Initialize();
		CoreRuntime *corePointer = core.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_coreHandles.insert(corePointer);
			g_coreBuildInProgress = false;

		}
		*outCoreHandle = core.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		{

			std::scoped_lock lock(g_handleMutex);
			g_coreBuildInProgress = false;

		}
		return TranslateCurrentException();

	}

}

/// <summary>
/// Core Builderの対象を破棄する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
void CORE_CALL CoreBuilder_Destroy(CoreBuilderHandle builderHandle) {

	CoreBuilderState *builder = static_cast<CoreBuilderState *>(builderHandle);
	if (builder == nullptr) {

		return;

	}

	{

		std::scoped_lock lock(g_handleMutex);
		if (g_builderHandles.erase(builder) == 0) {

			return;

		}

	}
	delete builder;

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
/// CoreのCameraを設定する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_SetCamera(CoreHandle coreHandle, const CoreCameraData *camera) {

	if (camera == nullptr) {

		SetLastError("cameraにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [camera](CoreRuntime &core) {

		core.SetCamera(*camera);

	});

}

/// <summary>
/// Main Thread上で環境設定を検証し描画担当へ配送する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="environment">SkyboxとFogの設定</param>
/// <returns>成功時はCoreResult_Success。</returns>
CoreResult CORE_CALL Core_SetEnvironment(CoreHandle coreHandle, const CoreEnvironmentData *environment) {

	if (environment == nullptr) {

		SetLastError("environmentにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [environment](CoreRuntime &core) {

		core.Rendering().SetEnvironment(*environment);

	});

}

/// <summary>
/// 呼出し元のMaterialを同じCoreのIDへ解決し、一覧を原子的に置き換える。
/// </summary>
/// <param name="coreHandle">描画先Core</param>
/// <param name="decals">呼出し中だけ参照する配列</param>
/// <param name="count">最大128件の要素数</param>
/// <returns>処理の成否</returns>
CoreResult CORE_CALL Core_SetDecals(CoreHandle coreHandle, const CoreDecalData *decals, uint32_t count) {

	if (count > 128 || (count > 0 && decals == nullptr)) {

		SetLastError("デカールの数は1個から128個とし、配列にはnullを指定しないでください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [decals, count](CoreRuntime &core) {

		std::vector<DecalDrawData> resolved;
		resolved.reserve(count);
		for (uint32_t index = 0; index < count; ++index) {

			const auto &source = decals[index];
			const auto *material = FindMaterialHandle(source.material);
			if (material == nullptr || material->core != &core) {

				throw std::invalid_argument("対象のCoreに属する有効なデカールマテリアルを指定してください。");

			}
			resolved.push_back({material->id, ToNativeTransform(source.transform), source.opacity,
			                    source.normalThreshold, source.shape, source.sectorAngleDegrees,
			                    source.sectorDirectionDegrees, source.renderLayer});

		}
		core.Rendering().SetDecals(resolved);

	});

}

/// <summary>
/// CoreのRender Settingsを設定する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="renderSettings">描画へ反映する設定Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_SetRenderSettings(CoreHandle coreHandle, const CoreRenderSettingsData *renderSettings) {

	if (renderSettings == nullptr) {

		SetLastError("描画の設定にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [renderSettings](CoreRuntime &core) {

		core.Rendering().SetRenderSettings(*renderSettings);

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

	}

}

/// <summary>
/// 0/1を検証して垂直同期へ反映する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="enabled">0か1</param>
/// <returns>処理結果</returns>
CoreResult CORE_CALL Core_SetVSync(CoreHandle coreHandle, int32_t enabled) {

	if (enabled != 0 && enabled != 1) {

		SetLastError("VSyncには0または1を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		core.Rendering().SetVSync(enabled != 0);

	});

}

/// <summary>
/// 現在の垂直同期を返す。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="outEnabled">有効なら1</param>
/// <returns>処理結果</returns>
CoreResult CORE_CALL Core_GetVSync(CoreHandle coreHandle, int32_t *outEnabled) {

	if (outEnabled == nullptr) {

		SetLastError("VSyncの出力先が必要です。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		*outEnabled = core.Rendering().GetVSync() ? 1 : 0;

	});

}
