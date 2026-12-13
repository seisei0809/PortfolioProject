#include "pch.h"

#include <Core/CoreAPI.h>

#include "ExportSupport.h"
#include "AssetPack.h"
#include "CoreBuildSettings.h"
#include "CoreRuntime.h"
#include "CoreUtilities.h"
#include "SceneTypes.h"

namespace {

// Coreの版の大きな番号。
constexpr std::uint32_t CoreVersionMajor = 1;
// Coreの版の中の番号。
constexpr std::uint32_t CoreVersionMinor = 0;
// Coreの版の小さな番号。
constexpr std::uint32_t CoreVersionPatch = 0;
// 現在の公開C言語APIの互換性番号。
constexpr std::uint32_t CoreApiVersion = 58;
// このCoreを使えるC APIの版の下限。
constexpr std::uint32_t MinimumCompatibleApiVersion = CoreApiVersion;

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
/// Windowの題名を設定する。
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
/// Windowの描画領域の大きさを設定する。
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
/// 通常のWindowかFullscreenかを設定する。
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
/// Back Bufferの枚数を設定する。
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
/// 影のTextureの解像度を設定する。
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
/// 描画の容量（読み込めるTextureの数と、1Frameに描けるSpriteと文字の数）を設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="textureCapacity">読み込めるTextureの数（16〜65536）</param>
/// <param name="spriteCapacity">1Frameに描けるSpriteと文字の数（16〜1048576）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_SetRenderCapacity(CoreBuilderHandle builderHandle, uint32_t textureCapacity,
                                                   uint32_t spriteCapacity) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (textureCapacity < 16 || textureCapacity > 65536 || spriteCapacity < 16 || spriteCapacity > 1048576) {

		SetLastError("Textureの数は16から65536、Spriteと文字の数は16から1048576の範囲で指定してください。");
		return CoreResult_InvalidArgument;

	}

	builder->settings.textureCapacity = textureCapacity;
	builder->settings.spriteCapacity = spriteCapacity;
	ClearLastError();
	return CoreResult_Success;

}

/// <summary>
/// 効果の容量（自前の粒子とEffekseer）を設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="particleInstanceCapacity">同時に再生できる粒子の効果の数（1〜65536）</param>
/// <param name="particlesPerInstance">1つの粒子の効果が持てる粒の数（1〜65536）</param>
/// <param name="particleDrawCapacity">1Frameに描ける粒の数（16〜65536）</param>
/// <param name="effekseerInstanceCapacity">同時に再生できるEffekseerのInstance数（16〜100000）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_SetEffectCapacity(CoreBuilderHandle builderHandle, uint32_t particleInstanceCapacity,
                                                   uint32_t particlesPerInstance, uint32_t particleDrawCapacity,
                                                   uint32_t effekseerInstanceCapacity) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (particleInstanceCapacity < 1 || particleInstanceCapacity > 65536 || particlesPerInstance < 1 ||
	    particlesPerInstance > 65536 || particleDrawCapacity < 16 || particleDrawCapacity > 65536 ||
	    effekseerInstanceCapacity < 16 || effekseerInstanceCapacity > 100000) {

		SetLastError("粒子の効果の数と1効果の粒の数は1から65536、1Frameの粒の数は16から65536、"
		             "EffekseerのInstance数は16から100000の範囲で指定してください。");
		return CoreResult_InvalidArgument;

	}

	builder->settings.particleInstanceCapacity = particleInstanceCapacity;
	builder->settings.particlesPerInstance = particlesPerInstance;
	builder->settings.particleDrawCapacity = particleDrawCapacity;
	builder->settings.effekseerInstanceCapacity = effekseerInstanceCapacity;
	ClearLastError();
	return CoreResult_Success;

}

/// <summary>
/// 重力と物理の固定の更新間隔を設定する。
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
/// Core Builderの音声の全体設定を設定する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <param name="dopplerFactor">音源・聞く位置の速さで音の高さを変える強さ。0で無効、1で現実と同じ強さ</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL CoreBuilder_SetAudioSettings(CoreBuilderHandle builderHandle, float dopplerFactor) {

	CoreBuilderState *builder = FindBuilder(builderHandle);
	if (builder == nullptr) {

		SetLastError("CoreBuilderのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (!std::isfinite(dopplerFactor) || dopplerFactor < 0.0f) {

		SetLastError("ドップラーの強さには0以上の有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}

	builder->settings.dopplerFactor = dopplerFactor;
	ClearLastError();
	return CoreResult_Success;

}

/// <summary>
/// Bloomなどの描画設定の初期値を設定する。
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
/// 読み込むPackのPathを設定する。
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
/// 設定した内容からCoreを作る。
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
