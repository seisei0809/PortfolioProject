#include "pch.h"

#include <Core/CoreAPI.h>

#include "AssetPack.h"
#include "CoreBuildSettings.h"
#include "CoreRuntime.h"
#include "CoreUtilities.h"
#include "EffekseerSystem.h"
#include "GameTypes.h"
#include "InputManager.h"

namespace {

// Core Version Majorを保持する。
constexpr std::uint32_t CoreVersionMajor = 1;
// Core Version Minorを保持する。
constexpr std::uint32_t CoreVersionMinor = 0;
// Core Version Patchを保持する。
constexpr std::uint32_t CoreVersionPatch = 0;
// 現在の公開C言語APIの互換性番号。
constexpr std::uint32_t CoreApiVersion = 38;
// Minimum Compatible Api Versionを保持する。
constexpr std::uint32_t MinimumCompatibleApiVersion = CoreApiVersion;

/// <summary>
/// CoreBuilderStateで受け渡すDataをまとめる構造体。
/// </summary>
struct CoreBuilderState {

	// Settingsを保持する。
	CoreBuildSettings settings;

};

/// <summary>
/// ModelHandleStateで受け渡すDataをまとめる構造体。
/// </summary>
struct ModelHandleState {

	// Coreを保持する。
	CoreRuntime *core = nullptr;
	// Idを保持する。
	std::uint64_t id = 0;

};

/// <summary>
/// MaterialHandleStateで受け渡すDataをまとめる構造体。
/// </summary>
struct MaterialHandleState {

	// Coreを保持する。
	CoreRuntime *core = nullptr;
	// Idを保持する。
	std::uint64_t id = 0;

};

/// <summary>
/// SpriteHandleStateで受け渡すDataをまとめる構造体。
/// </summary>
struct SpriteHandleState {

	// Coreを保持する。
	CoreRuntime *core = nullptr;
	// Idを保持する。
	std::uint64_t id = 0;

};

/// <summary>
/// FontHandleStateで受け渡すDataをまとめる構造体。
/// </summary>
struct FontHandleState {

	// Coreを保持する。
	CoreRuntime *core = nullptr;
	// Idを保持する。
	std::uint64_t id = 0;

};

/// <summary>
/// TextHandleStateで受け渡すDataをまとめる構造体。
/// </summary>
struct TextHandleState {

	// Coreを保持する。
	CoreRuntime *core = nullptr;
	// Idを保持する。
	std::uint64_t id = 0;

};

/// <summary>
/// AudioSourceHandleStateで受け渡すDataをまとめる構造体。
/// </summary>
struct AudioSourceHandleState {

	// Coreを保持する。
	CoreRuntime *core = nullptr;
	// Idを保持する。
	std::uint64_t id = 0;

};

/// <summary>
/// LightHandleStateで受け渡すDataをまとめる構造体。
/// </summary>
struct LightHandleState {

	// Coreを保持する。
	CoreRuntime *core = nullptr;
	// Idを保持する。
	std::uint64_t id = 0;

};

/// <summary>
/// PhysicsBodyHandleStateで受け渡すDataをまとめる構造体。
/// </summary>
struct PhysicsBodyHandleState {

	// Coreを保持する。
	CoreRuntime *core = nullptr;
	// Idを保持する。
	std::uint64_t id = 0;

};

/// <summary>
/// ParticleEffectHandleStateで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleEffectHandleState {

	// Coreを保持する。
	CoreRuntime *core = nullptr;
	// Effect Handleを保持する。
	int effectHandle = -1;

};

/// <summary>
/// EffekseerEffectHandleStateで受け渡すDataをまとめる構造体。
/// </summary>
struct EffekseerEffectHandleState {

	// Coreを保持する。
	CoreRuntime *core = nullptr;
	// エフェクト素材の識別子を保持する。
	std::uint32_t effectId = 0;

};

/// <summary>
/// EffekseerInstanceHandleStateで受け渡すDataをまとめる構造体。
/// </summary>
struct EffekseerInstanceHandleState {

	// Coreを保持する。
	CoreRuntime *core = nullptr;
	// Effekseer再生Instance IDを保持する。
	std::int32_t instanceId = -1;

};

// Last Errorを保持する。
thread_local std::string g_lastError;
// Handle Mutexを保持する。
std::mutex g_handleMutex;
// Builder Handlesを保持する。
std::unordered_set<CoreBuilderState *> g_builderHandles;
// Core Handlesを保持する。
std::unordered_set<CoreRuntime *> g_coreHandles;
// Model Handlesを保持する。
std::unordered_set<ModelHandleState *> g_modelHandles;
// Material Handlesを保持する。
std::unordered_set<MaterialHandleState *> g_materialHandles;
// Sprite Handlesを保持する。
std::unordered_set<SpriteHandleState *> g_spriteHandles;
// Font Handlesを保持する。
std::unordered_set<FontHandleState *> g_fontHandles;
// Text Handlesを保持する。
std::unordered_set<TextHandleState *> g_textHandles;
// Audio Source Handlesを保持する。
std::unordered_set<AudioSourceHandleState *> g_audioSourceHandles;
// Light Handlesを保持する。
std::unordered_set<LightHandleState *> g_lightHandles;
// Physics Body Handlesを保持する。
std::unordered_set<PhysicsBodyHandleState *> g_physicsBodyHandles;
// Particle Effect Handlesを保持する。
std::unordered_set<ParticleEffectHandleState *> g_particleEffectHandles;
// Effekseer Effect Handlesを保持する。
std::unordered_set<EffekseerEffectHandleState *> g_effekseerEffectHandles;
// Effekseer Instance Handlesを保持する。
std::unordered_set<EffekseerInstanceHandleState *> g_effekseerInstanceHandles;
// Core Build In Progressかどうかを保持する。
bool g_coreBuildInProgress = false;

/// <summary>
/// Last Errorを設定する。
/// </summary>
/// <param name="message">C ABIから取得できるUTF-8 Error Message</param>
void SetLastError(std::string message) {

	g_lastError = std::move(message);

}

/// <summary>
/// Last Errorをクリアする。
/// </summary>
void ClearLastError() {

	g_lastError.clear();

}

/// <summary>
/// 現在捕捉中のC++例外をCoreResultとUTF-8 LastErrorへ変換する。
/// </summary>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult TranslateCurrentException() {

	try {

		throw;

	} catch (const std::invalid_argument &exception) {

		SetLastError(exception.what());
		return CoreResult_InvalidArgument;

	} catch (const AssetNotFoundError &exception) {

		SetLastError(exception.what());
		return CoreResult_FileNotFound;

	} catch (const nlohmann::json::exception &exception) {

		SetLastError(std::string("JSONの読み込みまたは変換に失敗しました。詳細: ") + exception.what());
		return CoreResult_NativeError;

	} catch (const std::exception &exception) {

		SetLastError(exception.what());
		return CoreResult_NativeError;

	} catch (...) {

		SetLastError("Coreで原因を特定できない例外が発生しました。");
		return CoreResult_NativeError;

	}

}

/// <summary>
/// Builderを検索する。
/// </summary>
/// <param name="builderHandle">設定対象CoreBuilderのOpaque Handle</param>
/// <returns>検索したBuilderを返す。</returns>
CoreBuilderState *FindBuilder(CoreBuilderHandle builderHandle) {

	if (builderHandle == nullptr) {

		return nullptr;

	}

	CoreBuilderState *builder = static_cast<CoreBuilderState *>(builderHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_builderHandles.contains(builder) ? builder : nullptr;

}

/// <summary>
/// Coreを検索する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <returns>検索したCoreを返す。</returns>
CoreRuntime *FindCore(CoreHandle coreHandle) {

	if (coreHandle == nullptr) {

		return nullptr;

	}

	CoreRuntime *core = static_cast<CoreRuntime *>(coreHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_coreHandles.contains(core) ? core : nullptr;

}

/// <summary>
/// Model Handleを検索する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <returns>検索したModel Handleを返す。</returns>
ModelHandleState *FindModelHandle(ModelHandle modelHandle) {

	if (modelHandle == nullptr) {

		return nullptr;

	}

	ModelHandleState *model = static_cast<ModelHandleState *>(modelHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_modelHandles.contains(model) ? model : nullptr;

}

/// <summary>
/// Material Handleを検索する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <returns>検索したMaterial Handleを返す。</returns>
MaterialHandleState *FindMaterialHandle(MaterialHandle materialHandle) {

	if (materialHandle == nullptr) {

		return nullptr;

	}
	MaterialHandleState *material = static_cast<MaterialHandleState *>(materialHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_materialHandles.contains(material) ? material : nullptr;

}

/// <summary>
/// Sprite Handleを検索する。
/// </summary>
/// <param name="spriteHandle">操作対象SpriteのOpaque Handle</param>
/// <returns>検索したSprite Handleを返す。</returns>
SpriteHandleState *FindSpriteHandle(SpriteHandle spriteHandle) {

	if (spriteHandle == nullptr) {

		return nullptr;

	}
	SpriteHandleState *sprite = static_cast<SpriteHandleState *>(spriteHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_spriteHandles.contains(sprite) ? sprite : nullptr;

}

/// <summary>
/// Font Handleを検索する。
/// </summary>
/// <param name="fontHandle">操作対象FontのOpaque Handle</param>
/// <returns>検索したFont Handleを返す。</returns>
FontHandleState *FindFontHandle(CoreFontHandle fontHandle) {

	if (fontHandle == nullptr) {

		return nullptr;

	}
	FontHandleState *font = static_cast<FontHandleState *>(fontHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_fontHandles.contains(font) ? font : nullptr;

}

/// <summary>
/// Text Handleを検索する。
/// </summary>
/// <param name="textHandle">操作対象TextのOpaque Handle</param>
/// <returns>検索したText Handleを返す。</returns>
TextHandleState *FindTextHandle(CoreTextHandle textHandle) {

	if (textHandle == nullptr) {

		return nullptr;

	}
	TextHandleState *text = static_cast<TextHandleState *>(textHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_textHandles.contains(text) ? text : nullptr;

}

/// <summary>
/// Audio Source Handleを検索する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>検索したAudio Source Handleを返す。</returns>
AudioSourceHandleState *FindAudioSourceHandle(CoreAudioSourceHandle sourceHandle) {

	if (sourceHandle == nullptr) {

		return nullptr;

	}
	AudioSourceHandleState *source = static_cast<AudioSourceHandleState *>(sourceHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_audioSourceHandles.contains(source) ? source : nullptr;

}

/// <summary>
/// Light Handleを検索する。
/// </summary>
/// <param name="lightHandle">操作対象LightのOpaque Handle</param>
/// <returns>検索したLight Handleを返す。</returns>
LightHandleState *FindLightHandle(CoreLightHandle lightHandle) {

	if (lightHandle == nullptr) {

		return nullptr;

	}
	LightHandleState *light = static_cast<LightHandleState *>(lightHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_lightHandles.contains(light) ? light : nullptr;

}

/// <summary>
/// Physics Body Handleを検索する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <returns>検索したPhysics Body Handleを返す。</returns>
PhysicsBodyHandleState *FindPhysicsBodyHandle(CorePhysicsBodyHandle bodyHandle) {

	if (bodyHandle == nullptr) {

		return nullptr;

	}
	PhysicsBodyHandleState *body = static_cast<PhysicsBodyHandleState *>(bodyHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_physicsBodyHandles.contains(body) ? body : nullptr;

}

/// <summary>
/// Particle Effect Handleを検索する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <returns>検索したParticle Effect Handleを返す。</returns>
ParticleEffectHandleState *FindParticleEffectHandle(CoreParticleEffectHandle effectHandle) {

	if (effectHandle == nullptr) {

		return nullptr;

	}
	ParticleEffectHandleState *effect = static_cast<ParticleEffectHandleState *>(effectHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_particleEffectHandles.contains(effect) ? effect : nullptr;

}

/// <summary>
/// Effekseer Effect Handleを検索する。
/// </summary>
/// <param name="effectHandle">対象Effect Asset Handle</param>
/// <returns>検索したHandle状態。無効ならnullptr</returns>
EffekseerEffectHandleState *FindEffekseerEffectHandle(CoreEffekseerEffectHandle effectHandle) {

	if (effectHandle == nullptr) {

		return nullptr;

	}
	EffekseerEffectHandleState *effect = static_cast<EffekseerEffectHandleState *>(effectHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_effekseerEffectHandles.contains(effect) ? effect : nullptr;

}

/// <summary>
/// Effekseer Instance Handleを検索する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <returns>検索したHandle状態。無効ならnullptr</returns>
EffekseerInstanceHandleState *FindEffekseerInstanceHandle(CoreEffekseerInstanceHandle instanceHandle) {

	if (instanceHandle == nullptr) {

		return nullptr;

	}
	EffekseerInstanceHandleState *instance = static_cast<EffekseerInstanceHandleState *>(instanceHandle);
	std::scoped_lock lock(g_handleMutex);
	return g_effekseerInstanceHandles.contains(instance) ? instance : nullptr;

}

/// <summary>
/// Native Transform形式へ値を変換する。
/// </summary>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
Transform ToNativeTransform(const CoreTransformData &transform) {

	Transform nativeTransform;
	nativeTransform.position = {transform.position[0], transform.position[1], transform.position[2]};
	nativeTransform.rotation = {DirectX::XMConvertToRadians(transform.rotation[0]),
	                            DirectX::XMConvertToRadians(transform.rotation[1]),
	                            DirectX::XMConvertToRadians(transform.rotation[2])};
	nativeTransform.scale = {transform.scale[0], transform.scale[1], transform.scale[2]};
	return nativeTransform;

}

/// <summary>
/// Core Transform形式へ値を変換する。
/// </summary>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
CoreTransformData ToCoreTransform(const Transform &transform) {

	CoreTransformData result{};
	result.position[0] = transform.position.x;
	result.position[1] = transform.position.y;
	result.position[2] = transform.position.z;
	result.scale[0] = transform.scale.x;
	result.scale[1] = transform.scale.y;
	result.scale[2] = transform.scale.z;

	DirectX::XMFLOAT3 rotation = transform.rotation;
	if (transform.useQuaternion) {

		const float x = transform.rotationQuaternion.x;
		const float y = transform.rotationQuaternion.y;
		const float z = transform.rotationQuaternion.z;
		const float w = transform.rotationQuaternion.w;
		const float pitchSin = std::clamp(2.0f * (w * x - y * z), -1.0f, 1.0f);
		rotation.x = std::asin(pitchSin);
		rotation.y = std::atan2(2.0f * (w * y + x * z), 1.0f - 2.0f * (x * x + y * y));
		rotation.z = std::atan2(2.0f * (w * z + x * y), 1.0f - 2.0f * (x * x + z * z));

	}
	result.rotation[0] = DirectX::XMConvertToDegrees(rotation.x);
	result.rotation[1] = DirectX::XMConvertToDegrees(rotation.y);
	result.rotation[2] = DirectX::XMConvertToDegrees(rotation.z);
	return result;

}

/// <summary>
/// Core Handleの有効性を検証してから指定Runtime操作を実行する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function> CoreResult InvokeCore(CoreHandle coreHandle, Function &&function) {

	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}

	try {

		function(*core);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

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

		core.SetEnvironment(*environment);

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
		core.SetDecals(resolved);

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

		core.SetRenderSettings(*renderSettings);

	});

}

/// <summary>
/// C ABIから指定したPack内PathのAsset存在確認をCoreRuntimeへ転送する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="assetPathUtf8">AssetPack内のPath</param>
/// <param name="outExists">Existsの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_AssetExists(CoreHandle coreHandle, const char *assetPathUtf8, int32_t *outExists) {

	if (assetPathUtf8 == nullptr || outExists == nullptr) {

		SetLastError("アセットのパスと出力値にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [assetPathUtf8, outExists](CoreRuntime &core) {

		*outExists = core.AssetExists(assetPathUtf8) ? 1 : 0;

	});

}

/// <summary>
/// 指定フォルダ以下のPath一覧をUTF-8のNUL区切りで返す。空Buffer指定で必要Byte数を問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="directoryUtf8">UTF-8の基準フォルダ。空ならPack全体</param>
/// <param name="destination">Path一覧の書込先。Size問い合わせ時はnull</param>
/// <param name="capacity">書込先のByte数。Size問い合わせ時は0</param>
/// <param name="outSize">末尾のNULを含む必要Byte数</param>
/// <returns>成功時はSuccess、引数・Buffer不足時はInvalidArgument</returns>
CoreResult CORE_CALL Core_AssetList(CoreHandle coreHandle, const char *directoryUtf8, uint8_t *destination,
                                    uint64_t capacity, uint64_t *outSize) {

	if (outSize != nullptr) {

		*outSize = 0;

	}
	if (directoryUtf8 == nullptr || outSize == nullptr || (destination == nullptr && capacity != 0)) {

		SetLastError("アセットのディレクトリ、出力サイズ、バッファ容量を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [directoryUtf8, destination, capacity, outSize](CoreRuntime &core) {

		std::string encoded;
		for (const std::string &path : core.ListAssets(directoryUtf8)) {

			encoded.append(path);
			encoded.push_back('\0');

		}
		*outSize = static_cast<std::uint64_t>(encoded.size());
		if (destination == nullptr) {

			return;

		}
		if (capacity < encoded.size()) {

			throw std::invalid_argument("アセット一覧のバッファが小さすぎます。");

		}
		if (!encoded.empty()) {

			std::memcpy(destination, encoded.data(), encoded.size());

		}

	});

}

/// <summary>
/// C ABIからPack内AssetのByte数を問い合わせ、呼出側Buffer確保に使えるSizeを返す。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="assetPathUtf8">AssetPack内のPath</param>
/// <param name="outSize">取得したByte数を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_AssetGetSize(CoreHandle coreHandle, const char *assetPathUtf8, uint64_t *outSize) {

	if (assetPathUtf8 == nullptr || outSize == nullptr) {

		SetLastError("アセットのパスと出力サイズにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [assetPathUtf8, outSize](CoreRuntime &core) {

		*outSize = static_cast<std::uint64_t>(core.ReadAsset(assetPathUtf8).size);

	});

}

/// <summary>
/// C ABIからPack内Assetを呼出側BufferへCopyする。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="assetPathUtf8">AssetPack内のPath</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <param name="destinationSize">書込先領域のByte Size</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_AssetRead(CoreHandle coreHandle, const char *assetPathUtf8, uint8_t *destination,
                                    uint64_t destinationSize) {

	if (assetPathUtf8 == nullptr || destination == nullptr) {

		SetLastError("アセットのパスと書き込み先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [assetPathUtf8, destination, destinationSize](CoreRuntime &core) {

		const AssetView asset = core.ReadAsset(assetPathUtf8);
		if (destinationSize < asset.size) {

			throw std::invalid_argument("アセットの書き込み先バッファが小さすぎます。");

		}
		std::memcpy(destination, asset.data, asset.size);

	});

}

/// <summary>
/// C ABIからModel ImportのCPU準備要求をPreparedAssetCacheへ転送する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="configAssetPathUtf8">UTF-8で渡すModel設定JSONのLogical Asset Path</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_AssetPrepareModel(CoreHandle coreHandle, const char *configAssetPathUtf8, int32_t useSkinning,
                                            int32_t useMorphTargets) {

	if (configAssetPathUtf8 == nullptr || configAssetPathUtf8[0] == '\0') {

		SetLastError("モデルのアセットパスは空にできません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [configAssetPathUtf8, useSkinning, useMorphTargets](CoreRuntime &core) {

		core.PrepareModelAsset(CoreUtilities::Utf8ToWideString(configAssetPathUtf8), useSkinning != 0,
		                       useMorphTargets != 0);

	});

}

/// <summary>
/// C ABIからTexture DecodeのCPU準備要求をPreparedAssetCacheへ転送する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="textureAssetPathUtf8">UTF-8で渡すtextureAssetのLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_AssetPrepareTexture(CoreHandle coreHandle, const char *textureAssetPathUtf8) {

	if (textureAssetPathUtf8 == nullptr || textureAssetPathUtf8[0] == '\0') {

		SetLastError("テクスチャアセットのパスは空にできません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [textureAssetPathUtf8](CoreRuntime &core) {

		core.PrepareTextureAsset(CoreUtilities::Utf8ToWideString(textureAssetPathUtf8));

	});

}

/// <summary>
/// C ABIからAudio DecodeのCPU準備要求をAudioSystemへ転送する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="audioAssetPathUtf8">UTF-8で渡すaudioAssetのLogical Path</param>
/// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_AssetPrepareAudio(CoreHandle coreHandle, const char *audioAssetPathUtf8, int32_t spatial) {

	if (audioAssetPathUtf8 == nullptr || audioAssetPathUtf8[0] == '\0') {

		SetLastError("音声アセットのパスは空にできません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [audioAssetPathUtf8, spatial](CoreRuntime &core) {

		core.PrepareAudioAsset(CoreUtilities::Utf8ToWideString(audioAssetPathUtf8), spatial != 0);

	});

}

/// <summary>
/// C ABIからTTF解析とSDF Atlas生成のCPU準備要求をPreparedAssetCacheへ転送する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="fontData">Font生成に使用する設定Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_AssetPrepareFont(CoreHandle coreHandle, const CoreFontCreateData *fontData) {

	if (fontData == nullptr) {

		SetLastError("フォントの準備データにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [fontData](CoreRuntime &core) {

		core.PrepareFontAsset(*fontData);

	});

}

/// <summary>
/// C ABIから現在のKeyboard押下状態をInputManagerへ問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <param name="outIsDown">IsDownの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputIsKeyDown(CoreHandle coreHandle, int32_t virtualKey, int32_t *outIsDown) {

	if (outIsDown == nullptr) {

		SetLastError("outIsDownにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [virtualKey, outIsDown](CoreRuntime &core) {

		*outIsDown = core.IsKeyDown(virtualKey) ? 1 : 0;

	});

}

/// <summary>
/// C ABIからこのFrameのKeyboard押下開始をInputManagerへ問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <param name="outIsPressed">IsPressedの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputIsKeyPressed(CoreHandle coreHandle, int32_t virtualKey, int32_t *outIsPressed) {

	if (outIsPressed == nullptr) {

		SetLastError("outIsPressedにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [virtualKey, outIsPressed](CoreRuntime &core) {

		*outIsPressed = core.IsKeyPressed(virtualKey) ? 1 : 0;

	});

}

/// <summary>
/// C ABIからこのFrameのKeyboard押下終了をInputManagerへ問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <param name="outIsReleased">IsReleasedの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputIsKeyReleased(CoreHandle coreHandle, int32_t virtualKey, int32_t *outIsReleased) {

	if (outIsReleased == nullptr) {

		SetLastError("outIsReleasedにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [virtualKey, outIsReleased](CoreRuntime &core) {

		*outIsReleased = core.IsKeyReleased(virtualKey) ? 1 : 0;

	});

}

/// <summary>
/// C ABIから前Frame比のMouse移動量をInputManagerへ問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outDeltaX">DeltaXの取得結果を書き込む出力先</param>
/// <param name="outDeltaY">DeltaYの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputGetMouseDelta(CoreHandle coreHandle, float *outDeltaX, float *outDeltaY) {

	if (outDeltaX == nullptr || outDeltaY == nullptr) {

		SetLastError("マウスの移動量の出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [outDeltaX, outDeltaY](CoreRuntime &core) {

		const DirectX::XMFLOAT2 mouseDelta = core.GetMouseDelta();
		*outDeltaX = mouseDelta.x;
		*outDeltaY = mouseDelta.y;

	});

}

/// <summary>
/// 指定Gamepad Slotの現在状態とこのFrameのButton変化を取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="gamepadIndex">0始まりのGamepad Slot</param>
/// <param name="outState">Gamepad状態を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputGetGamepadState(CoreHandle coreHandle, int32_t gamepadIndex,
                                               CoreGamepadState *outState) {

	if (outState == nullptr || gamepadIndex < 0 || gamepadIndex >= InputManager::MaxGamepadCount) {

		SetLastError("コントローラー状態の出力先にはnullを指定せず、gamepadIndexは0から3の範囲で指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [gamepadIndex, outState](CoreRuntime &core) {

		*outState = core.GetGamepadState(gamepadIndex);

	});

}

/// <summary>
/// 接続中の全Gamepadを指定の強さで振動させる。強さ0で止まる。Main Threadで呼ぶ。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="lowFrequency">低周波モーターの強さ。0から1までの有限値</param>
/// <param name="highFrequency">高周波モーターの強さ。0から1までの有限値</param>
/// <param name="durationMilliseconds">振動の持続時間（ミリ秒）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputSetGamepadRumble(CoreHandle coreHandle, float lowFrequency, float highFrequency,
                                                uint32_t durationMilliseconds) {

	const bool lowValid = std::isfinite(lowFrequency) && lowFrequency >= 0.0f && lowFrequency <= 1.0f;
	const bool highValid = std::isfinite(highFrequency) && highFrequency >= 0.0f && highFrequency <= 1.0f;
	if (!lowValid || !highValid) {

		SetLastError("コントローラーの振動の強さには0から1の有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [lowFrequency, highFrequency, durationMilliseconds](CoreRuntime &core) {

		core.SetGamepadRumble(lowFrequency, highFrequency, durationMilliseconds);

	});

}

/// <summary>
/// Model Handleの所有Coreを検証してから指定Native操作を実行する。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function> CoreResult InvokeModel(ModelHandle modelHandle, Function &&function) {

	ModelHandleState *model = FindModelHandle(modelHandle);
	if (model == nullptr || FindCore(model->core) == nullptr) {

		SetLastError("モデルのハンドルが不正か、所属するCoreが破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		function(*model->core, model->id);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Modelの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="createData">createへ適用するData</param>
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
		model->id = core->CreateModel(*createData, ToNativeTransform(createData->transform));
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
/// <param name="transform">対象Objectへ適用するTransform</param>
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

		model->core->SetModelTransform(model->id, ToNativeTransform(*transform));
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

		model->core->SetModelMaterial(model->id, materialSlot, material->id);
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

		model->core->ResetModelMaterial(model->id, materialSlot);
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

		model->core->SetModelEnabled(model->id, enabled != 0);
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

		model->core->SetModelAnimation(model->id, clipNameUtf8, restart != 0);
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
/// <param name="speed">再生または移動に使用するSpeed</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_SetAnimationPlayback(ModelHandle modelHandle, int32_t loop, float speed) {

	if (!std::isfinite(speed) || speed < 0.0f) {

		SetLastError("アニメーションの再生速度には0以上の有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [loop, speed](CoreRuntime &core, std::uint64_t id) {

		core.SetModelAnimationPlayback(id, loop != 0, speed);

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

		core.SetModelAnimationTime(id, seconds);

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

		const auto [time, duration] = core.GetModelAnimationClock(id);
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

		*outFinished = core.IsModelAnimationFinished(id) ? 1 : 0;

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
		const bool found = core.TryGetModelNodePosition(id, nodeNameUtf8, position);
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

		*outFound = core.SetModelNodeRotationOffset(id, nodeNameUtf8, DirectX::XMFLOAT4(x, y, z, w)) ? 1 : 0;

	});

}

/// <summary>
/// Animationの上から重ねた回転Offsetをすべて外す。
/// </summary>
/// <param name="modelHandle">操作対象ModelのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_ClearNodeRotationOffsets(ModelHandle modelHandle) {

	return InvokeModel(modelHandle, [](CoreRuntime &core, std::uint64_t id) {

		core.ClearModelNodeRotationOffsets(id);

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

		core.SetModelAnimationCrossfade(id, seconds);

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
		core.CopyModelPoseFrom(id, source->id);

	});

}

/// <summary>
/// UTF-8 JSON配列から、NULを含まない元Slot名を検証して読む。
/// </summary>
/// <param name="namesJsonUtf8">UTF-8の文字列配列</param>
/// <returns>検証済みのSlot名</returns>
static std::vector<std::string> ReadSourceSlotNames(const char *namesJsonUtf8) {

	const auto names = nlohmann::json::parse(namesJsonUtf8, nullptr, false);
	if (!names.is_array()) {

		throw std::invalid_argument("元スロットにはJSONの文字列配列を指定してください。");

	}
	std::vector<std::string> slots;
	for (const auto &name : names) {

		if (!name.is_string() || name.get_ref<const std::string &>().empty() ||
		    name.get_ref<const std::string &>().find('\0') != std::string::npos) {

			throw std::invalid_argument("元スロットの名前は空にせず、NUL文字を含めないでください。");

		}
		slots.push_back(name.get<std::string>());

	}
	return slots;

}

/// <summary>
/// 指定した元Slotをこの非Instanced Modelだけ非表示にする。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="slotsJsonUtf8">非表示にするSlot名のUTF-8 JSON配列。空配列で解除</param>
/// <returns>成功または検証Error</returns>
CoreResult CORE_CALL Model_SetHiddenSourceSlots(ModelHandle modelHandle, const char *slotsJsonUtf8) {

	if (slotsJsonUtf8 == nullptr) {

		SetLastError("非表示にする元スロットにはJSONの文字列配列を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [slotsJsonUtf8](CoreRuntime &core, std::uint64_t id) {

		core.SetModelHiddenSourceSlots(id, ReadSourceSlotNames(slotsJsonUtf8));

	});

}

/// <summary>
/// 非Instanced Modelの全Slotを共有Materialで上書きする。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="materialHandle">同じCoreのMaterial。nullで解除</param>
/// <returns>Handle・Main Thread検証の結果</returns>
CoreResult CORE_CALL Model_SetMaterialForAllSlots(ModelHandle modelHandle, MaterialHandle materialHandle) {

	ModelHandleState *model = FindModelHandle(modelHandle);
	MaterialHandleState *material = materialHandle != nullptr ? FindMaterialHandle(materialHandle) : nullptr;
	if (model == nullptr || (materialHandle != nullptr && (material == nullptr || material->core != model->core))) {

		SetLastError("モデルとマテリアルは有効で、同じCoreに属している必要があります。");
		return CoreResult_InvalidHandle;

	}
	return InvokeModel(modelHandle, [material](CoreRuntime &core, std::uint64_t id) {

		core.SetModelMaterialForAllSlots(id, material != nullptr ? material->id : 0);

	});

}

/// <summary>
/// ModelをSceneまたは画面効果後へ分類する。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="renderLayer">描画層</param>
/// <returns>Handle・Main Thread・引数検証の結果</returns>
CoreResult CORE_CALL Model_SetRenderLayer(ModelHandle modelHandle, CoreRenderLayer renderLayer) {

	if (renderLayer != CoreRenderLayer_Scene && renderLayer != CoreRenderLayer_AfterPostProcess) {

		SetLastError("描画レイヤーにはSceneまたはAfterPostProcessを指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [renderLayer](CoreRuntime &core, std::uint64_t id) {

		core.SetModelRenderLayer(id, renderLayer);

	});

}

/// <summary>
/// 通常・骨変形・Instanced共通でデカールの受信を設定する。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="receivesDecals">受ける場合1、除外する場合0</param>
/// <returns>引数・Handle・Main Thread検証の結果</returns>
CoreResult CORE_CALL Model_SetReceivesDecals(ModelHandle modelHandle, int32_t receivesDecals) {

	if (receivesDecals != 0 && receivesDecals != 1) {

		SetLastError("ReceivesDecalsには0または1を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [receivesDecals](CoreRuntime &core, std::uint64_t id) {

		core.SetModelReceivesDecals(id, receivesDecals != 0);

	});

}

/// <summary>
/// 共有Materialを変更せずModel Instanceの色・Alpha・合成を上書きする。
/// </summary>
/// <param name="modelHandle">対象Model</param>
/// <param name="r">有限で0以上の赤倍率</param>
/// <param name="g">有限で0以上の緑倍率</param>
/// <param name="b">有限で0以上の青倍率</param>
/// <param name="a">0〜1のAlpha倍率</param>
/// <param name="blendMode">Opaque・Transparent・Additive</param>
/// <returns>成功または引数・Handle・Thread違反の結果</returns>
CoreResult CORE_CALL Model_SetTintOverride(ModelHandle modelHandle, float r, float g, float b, float a,
                                           CoreBlendMode blendMode) {

	if (!std::isfinite(r) || !std::isfinite(g) || !std::isfinite(b) || !std::isfinite(a) || r < 0.0f || g < 0.0f ||
	    b < 0.0f || a < 0.0f || a > 1.0f || blendMode < CoreBlendMode_Opaque || blendMode > CoreBlendMode_Additive) {

		SetLastError("色調整には有限値を指定してください。RGBは0以上、アルファ値は0から1、合成方法は定義済みの値が必要です。");
		return CoreResult_InvalidArgument;

	}
	return InvokeModel(modelHandle, [r, g, b, a, blendMode](CoreRuntime &core, std::uint64_t id) {

		core.SetModelTintOverride(id, {r, g, b, a}, blendMode);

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
	                   [&](CoreRuntime &core, std::uint64_t id) { core.SetModelMorphWeights(id, requests); });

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

		std::string names = core.GetModelMorphNames(id);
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
/// <param name="weight">Morph Targetへ適用するWeight</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Model_SetMorph(ModelHandle modelHandle, const char *targetNameUtf8, float weight) {

	ModelHandleState *model = FindModelHandle(modelHandle);
	if (model == nullptr || targetNameUtf8 == nullptr || targetNameUtf8[0] == '\0' || !std::isfinite(weight) ||
	    FindCore(model->core) == nullptr) {

		SetLastError("モデルのハンドル、モーフの対象名、重みを正しく指定してください。");
		return model == nullptr ? CoreResult_InvalidHandle : CoreResult_InvalidArgument;

	}
	try {

		model->core->SetModelMorph(model->id, targetNameUtf8, weight);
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

		model->core->ClearModelMorphs(model->id);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Materialの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outMaterialHandle">MaterialHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Material_Create(CoreHandle coreHandle, MaterialHandle *outMaterialHandle) {

	if (outMaterialHandle == nullptr) {

		SetLastError("outMaterialHandleにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	*outMaterialHandle = nullptr;
	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		auto material = std::make_unique<MaterialHandleState>();
		material->core = core;
		material->id = core->CreateMaterial();
		MaterialHandleState *pointer = material.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_materialHandles.insert(pointer);

		}
		*outMaterialHandle = material.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Material Handleの所有Coreを検証してから指定Native操作を実行する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function> CoreResult InvokeMaterial(MaterialHandle materialHandle, Function &&function) {

	MaterialHandleState *material = FindMaterialHandle(materialHandle);
	if (material == nullptr || FindCore(material->core) == nullptr) {

		SetLastError("マテリアルのハンドルが不正か、所属するCoreが破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		function(*material->core, material->id);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// MaterialのBuiltin Shaderを設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="shaderNameUtf8">UTF-8で渡すShader名</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Material_SetBuiltinShader(MaterialHandle materialHandle, const char *shaderNameUtf8) {

	if (shaderNameUtf8 == nullptr || shaderNameUtf8[0] == '\0') {

		SetLastError("組み込みシェーダー名は空にできません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [shaderNameUtf8](CoreRuntime &core, std::uint64_t id) {

		core.SetMaterialBuiltinShader(id, shaderNameUtf8);

	});

}

/// <summary>
/// MaterialのCustom Shaderを設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="shaderAssetPathUtf8">UTF-8で渡すshaderAssetのLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Material_SetCustomShader(MaterialHandle materialHandle, const char *shaderAssetPathUtf8) {

	if (shaderAssetPathUtf8 == nullptr || shaderAssetPathUtf8[0] == '\0') {

		SetLastError("独自シェーダーのアセットパスは空にできません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [shaderAssetPathUtf8](CoreRuntime &core, std::uint64_t id) {

		core.SetMaterialCustomShader(id, shaderAssetPathUtf8);

	});

}

/// <summary>
/// MaterialのFloatを設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="parameterNameUtf8">UTF-8で渡すMaterial Parameter名</param>
/// <param name="value">Material float Parameterへ設定する値</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Material_SetFloat(MaterialHandle materialHandle, const char *parameterNameUtf8, float value) {

	if (parameterNameUtf8 == nullptr || parameterNameUtf8[0] == '\0' || !std::isfinite(value)) {

		SetLastError("マテリアルのパラメーター名と値を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [parameterNameUtf8, value](CoreRuntime &core, std::uint64_t id) {

		core.SetMaterialFloat(id, parameterNameUtf8, value);

	});

}

/// <summary>
/// MaterialのVector4を設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="parameterNameUtf8">UTF-8で渡すMaterial Parameter名</param>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <param name="w">float4 ParameterのW成分</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Material_SetVector4(MaterialHandle materialHandle, const char *parameterNameUtf8, float x, float y,
                                         float z, float w) {

	if (parameterNameUtf8 == nullptr || parameterNameUtf8[0] == '\0' || !std::isfinite(x) || !std::isfinite(y) ||
	    !std::isfinite(z) || !std::isfinite(w)) {

		SetLastError("マテリアルのベクトルパラメーターを正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [=](CoreRuntime &core, std::uint64_t id) {

		core.SetMaterialVector4(id, parameterNameUtf8, {x, y, z, w});

	});

}

/// <summary>
/// MaterialのTextureを設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="textureNameUtf8">UTF-8で渡すTexture Slot名</param>
/// <param name="textureAssetPathUtf8">UTF-8で渡すtextureAssetのLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Material_SetTexture(MaterialHandle materialHandle, const char *textureNameUtf8,
                                         const char *textureAssetPathUtf8) {

	if (textureNameUtf8 == nullptr || textureNameUtf8[0] == '\0' || textureAssetPathUtf8 == nullptr ||
	    textureAssetPathUtf8[0] == '\0') {

		SetLastError("マテリアルのテクスチャスロットとアセットパスを正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [=](CoreRuntime &core, std::uint64_t id) {

		core.SetMaterialTexture(id, textureNameUtf8, CoreUtilities::PathFromUtf8(textureAssetPathUtf8));

	});

}

/// <summary>
/// MaterialのVisibleを設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="visible">描画対象にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Material_SetVisible(MaterialHandle materialHandle, int32_t visible) {

	return InvokeMaterial(materialHandle, [visible](CoreRuntime &core, std::uint64_t id) {

		core.SetMaterialVisible(id, visible != 0);

	});

}

/// <summary>
/// 元SlotのTextureとDiffuse色を引き継ぐか設定する。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="enabled">0または1</param>
/// <returns>成功または検証Error</returns>
CoreResult CORE_CALL Material_SetSurfaceInheritance(MaterialHandle materialHandle, int32_t enabled) {

	if (enabled != 0 && enabled != 1) {

		SetLastError("面の設定を継承するフラグには0または1を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [enabled](CoreRuntime &core, std::uint64_t id) {

		core.SetMaterialSurfaceInheritance(id, enabled != 0);

	});

}

/// <summary>
/// 元Slotの合成と名前で演出の対象を選別する。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="opaqueOnly">Opaqueだけを対象にする場合は1、全合成なら0</param>
/// <param name="excludedSlotsJsonUtf8">除外名のUTF-8 JSON配列。空配列で解除</param>
/// <returns>成功または検証Error</returns>
CoreResult CORE_CALL Material_SetSurfaceSelection(MaterialHandle materialHandle, int32_t opaqueOnly,
                                                  const char *excludedSlotsJsonUtf8) {

	if ((opaqueOnly != 0 && opaqueOnly != 1) || excludedSlotsJsonUtf8 == nullptr) {

		SetLastError("面の選択には真偽値のフラグとJSONの文字列配列を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [opaqueOnly, excludedSlotsJsonUtf8](CoreRuntime &core, std::uint64_t id) {

		core.SetMaterialSurfaceSelection(id, opaqueOnly != 0, ReadSourceSlotNames(excludedSlotsJsonUtf8));

	});

}

/// <summary>
/// ModelまたはFullscreenのPSOを再生前にCacheへ用意する。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="useSkinning">Skinningありなら1、なしなら0</param>
/// <param name="usage">Model・Fullscreen・Decalの準備用途</param>
/// <returns>成功または検証Error</returns>
CoreResult CORE_CALL Material_Prepare(MaterialHandle materialHandle, int32_t useSkinning, CoreMaterialUsage usage) {

	if ((useSkinning != 0 && useSkinning != 1) ||
	    (usage != CoreMaterialUsage_Model && usage != CoreMaterialUsage_Fullscreen &&
	     usage != CoreMaterialUsage_Decal) ||
	    (useSkinning != 0 && usage != CoreMaterialUsage_Model)) {

		SetLastError("マテリアルの用途とスキニングの真偽値を正しく指定してください。スキニングを使えるのはModelだけです。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [useSkinning, usage](CoreRuntime &core, std::uint64_t id) {

		core.PrepareMaterial(id, useSkinning != 0, usage);

	});

}

/// <summary>
/// Materialの合成方法を設定する。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="blendMode">合成方法</param>
/// <returns>成功または検証Error</returns>
CoreResult CORE_CALL Material_SetBlendMode(MaterialHandle materialHandle, CoreBlendMode blendMode) {

	if (blendMode != CoreBlendMode_Opaque && blendMode != CoreBlendMode_Transparent &&
	    blendMode != CoreBlendMode_Additive) {

		SetLastError("MaterialのBlendModeが不正です。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [blendMode](CoreRuntime &core, std::uint64_t id) {

		core.SetMaterialBlendMode(id, blendMode);

	});

}

/// <summary>
/// Materialの対象を破棄する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
void CORE_CALL Material_Destroy(MaterialHandle materialHandle) {

	MaterialHandleState *material = static_cast<MaterialHandleState *>(materialHandle);
	if (material == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_materialHandles.erase(material) == 0) {

			return;

		}

	}
	if (FindCore(material->core) != nullptr) {

		try {

			material->core->DestroyMaterial(material->id);

		} catch (...) {

		}

	}
	delete material;

}

/// <summary>
/// C ABIから現在のPostProcess Material Stackを空にする。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_PostProcessClear(CoreHandle coreHandle) {

	return InvokeCore(coreHandle, [](CoreRuntime &core) { core.ClearPostProcess(); });

}

/// <summary>
/// C ABIからFullscreen MaterialをPostProcess Stack末尾へ追加する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_PostProcessAdd(CoreHandle coreHandle, MaterialHandle materialHandle) {

	CoreRuntime *core = FindCore(coreHandle);
	MaterialHandleState *material = FindMaterialHandle(materialHandle);
	if (core == nullptr || material == nullptr || material->core != core) {

		SetLastError("ポストプロセスのマテリアルは対象のCoreに属している必要があります。");
		return CoreResult_InvalidHandle;

	}
	try {

		core->AddPostProcess(material->id);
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

			model->core->DestroyModel(model->id);

		} catch (...) {

		}

	}
	delete model;

}

namespace {

/// <summary>
/// Spriteの扇形と9分割の設定値・併用条件を検証する。
/// </summary>
/// <param name="spriteData">検証するSpriteの描画Data</param>
/// <returns>有効ならtrueを返す。</returns>
bool IsValidSpriteLayout(const CoreSpriteData &spriteData) {

	// 切り取りの有効フラグは0か1だけを受け付ける。
	if (spriteData.radialFillEnabled != 0 && spriteData.radialFillEnabled != 1) {

		return false;

	}
	// 画像に依存しない値を入口で検査し、画像寸法との比較はRendererで行う。
	if (spriteData.sliced != 0 && spriteData.sliced != 1) {

		return false;

	}
	if (spriteData.sliced != 0) {

		if (spriteData.radialFillEnabled != 0) {

			return false;

		}
		for (float border : spriteData.sliceBorders) {

			if (!std::isfinite(border) || border < 0.0f) {

				return false;

			}

		}
		for (float scale : spriteData.sliceScale) {

			if (!std::isfinite(scale) || scale <= 0.0f) {

				return false;

			}

		}

	}
	// 無効な時は割合を参照しないため、有効な時だけ有限な0から1の範囲を確認する。
	if (spriteData.radialFillEnabled == 1) {

		return std::isfinite(spriteData.radialFill) && spriteData.radialFill >= 0.0f && spriteData.radialFill <= 1.0f;

	}
	return true;

}

} // namespace

/// <summary>
/// Spriteの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="textureAssetPathUtf8">UTF-8で渡すtextureAssetのLogical Path</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
/// <param name="outSpriteHandle">SpriteHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Sprite_Create(CoreHandle coreHandle, const char *textureAssetPathUtf8,
                                   const CoreSpriteData *spriteData, SpriteHandle *outSpriteHandle) {

	if (textureAssetPathUtf8 == nullptr || spriteData == nullptr || outSpriteHandle == nullptr) {

		SetLastError("Spriteのテクスチャ、作成データ、ハンドルの出力先を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	if (!IsValidSpriteLayout(*spriteData)) {

		SetLastError(
		    "Spriteの配置には有効なフラグ、0以上の有限な境界幅、正の有限なスライス倍率が必要です。円形の塗りとスライスは併用できません。");
		return CoreResult_InvalidArgument;

	}
	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		auto sprite = std::make_unique<SpriteHandleState>();
		sprite->core = core;
		sprite->id = core->CreateSprite(CoreUtilities::Utf8ToWideString(textureAssetPathUtf8), *spriteData);
		SpriteHandleState *spritePointer = sprite.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_spriteHandles.insert(spritePointer);

		}
		*outSpriteHandle = sprite.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// SpriteのDataを設定する。
/// </summary>
/// <param name="spriteHandle">操作対象SpriteのOpaque Handle</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Sprite_SetData(SpriteHandle spriteHandle, const CoreSpriteData *spriteData) {

	SpriteHandleState *sprite = FindSpriteHandle(spriteHandle);
	if (sprite == nullptr || spriteData == nullptr || FindCore(sprite->core) == nullptr) {

		SetLastError("Spriteのハンドルまたはデータが不正です。");
		return CoreResult_InvalidHandle;

	}
	if (!IsValidSpriteLayout(*spriteData)) {

		SetLastError(
		    "Spriteの配置には有効なフラグ、0以上の有限な境界幅、正の有限なスライス倍率が必要です。円形の塗りとスライスは併用できません。");
		return CoreResult_InvalidArgument;

	}
	try {

		sprite->core->SetSpriteData(sprite->id, *spriteData);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Spriteの対象を破棄する。
/// </summary>
/// <param name="spriteHandle">操作対象SpriteのOpaque Handle</param>
void CORE_CALL Sprite_Destroy(SpriteHandle spriteHandle) {

	SpriteHandleState *sprite = static_cast<SpriteHandleState *>(spriteHandle);
	if (sprite == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_spriteHandles.erase(sprite) == 0) {

			return;

		}

	}
	if (FindCore(sprite->core) != nullptr) {

		try {

			sprite->core->DestroySprite(sprite->id);

		} catch (...) {

		}

	}
	delete sprite;

}

/// <summary>
/// Fontの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="fontData">Font生成に使用する設定Data</param>
/// <param name="outFontHandle">FontHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Font_Create(CoreHandle coreHandle, const CoreFontCreateData *fontData,
                                 CoreFontHandle *outFontHandle) {

	if (fontData == nullptr || outFontHandle == nullptr) {

		SetLastError("フォントデータとハンドルの出力先を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	*outFontHandle = nullptr;
	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		auto font = std::make_unique<FontHandleState>();
		font->core = core;
		font->id = core->CreateFontResource(*fontData);
		FontHandleState *fontPointer = font.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_fontHandles.insert(fontPointer);

		}
		*outFontHandle = font.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Fontの対象を破棄する。
/// </summary>
/// <param name="fontHandle">操作対象FontのOpaque Handle</param>
void CORE_CALL Font_Destroy(CoreFontHandle fontHandle) {

	FontHandleState *font = static_cast<FontHandleState *>(fontHandle);
	if (font == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_fontHandles.erase(font) == 0) {

			return;

		}

	}
	if (FindCore(font->core) != nullptr) {

		try {

			font->core->DestroyFont(font->id);

		} catch (...) {

		}

	}
	delete font;

}

/// <summary>
/// Textの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="fontHandle">操作対象FontのOpaque Handle</param>
/// <param name="textUtf8">UTF-8で渡すText文字列</param>
/// <param name="textData">Textへ適用する描画Data</param>
/// <param name="outTextHandle">TextHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Text_Create(CoreHandle coreHandle, CoreFontHandle fontHandle, const char *textUtf8,
                                 const CoreTextData *textData, CoreTextHandle *outTextHandle) {

	if (textUtf8 == nullptr || textData == nullptr || outTextHandle == nullptr) {

		SetLastError("テキストの内容、作成データ、ハンドルの出力先を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	*outTextHandle = nullptr;
	CoreRuntime *core = FindCore(coreHandle);
	FontHandleState *font = FindFontHandle(fontHandle);
	if (core == nullptr || font == nullptr || font->core != core) {

		SetLastError("テキストのフォントは対象のCoreに属している必要があります。");
		return CoreResult_InvalidHandle;

	}
	try {

		auto text = std::make_unique<TextHandleState>();
		text->core = core;
		text->id = core->CreateText(font->id, textUtf8, *textData);
		TextHandleState *textPointer = text.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_textHandles.insert(textPointer);

		}
		*outTextHandle = text.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// TextのTextを設定する。
/// </summary>
/// <param name="textHandle">操作対象TextのOpaque Handle</param>
/// <param name="textUtf8">UTF-8で渡すText文字列</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Text_SetText(CoreTextHandle textHandle, const char *textUtf8) {

	TextHandleState *text = FindTextHandle(textHandle);
	if (text == nullptr || FindCore(text->core) == nullptr) {

		SetLastError("テキストのハンドルが不正か、所属するCoreが破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (textUtf8 == nullptr) {

		SetLastError("テキストの内容にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	try {

		text->core->SetTextContent(text->id, textUtf8);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// TextのDataを設定する。
/// </summary>
/// <param name="textHandle">操作対象TextのOpaque Handle</param>
/// <param name="textData">Textへ適用する描画Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Text_SetData(CoreTextHandle textHandle, const CoreTextData *textData) {

	TextHandleState *text = FindTextHandle(textHandle);
	if (text == nullptr || FindCore(text->core) == nullptr) {

		SetLastError("テキストのハンドルが不正か、所属するCoreが破棄されています。");
		return CoreResult_InvalidHandle;

	}
	if (textData == nullptr) {

		SetLastError("テキストのデータにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	try {

		text->core->SetTextData(text->id, *textData);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Textの対象を破棄する。
/// </summary>
/// <param name="textHandle">操作対象TextのOpaque Handle</param>
void CORE_CALL Text_Destroy(CoreTextHandle textHandle) {

	TextHandleState *text = static_cast<TextHandleState *>(textHandle);
	if (text == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_textHandles.erase(text) == 0) {

			return;

		}

	}
	if (FindCore(text->core) != nullptr) {

		try {

			text->core->DestroyText(text->id);

		} catch (...) {

		}

	}
	delete text;

}

/// <summary>
/// Audio Sourceの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="audioAssetPathUtf8">UTF-8で渡すaudioAssetのLogical Path</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
/// <param name="outAudioSourceHandle">AudioSourceHandleの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL AudioSource_Create(CoreHandle coreHandle, const char *audioAssetPathUtf8,
                                        const CoreAudioSourceData *sourceData,
                                        CoreAudioSourceHandle *outAudioSourceHandle) {

	if (audioAssetPathUtf8 == nullptr || sourceData == nullptr || outAudioSourceHandle == nullptr) {

		SetLastError("音声アセット、作成データ、ハンドルの出力先を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		auto source = std::make_unique<AudioSourceHandleState>();
		source->core = core;
		source->id = core->CreateAudioSource(CoreUtilities::Utf8ToWideString(audioAssetPathUtf8), *sourceData);
		AudioSourceHandleState *sourcePointer = source.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_audioSourceHandles.insert(sourcePointer);

		}
		*outAudioSourceHandle = source.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Audio Source Handleの所有Coreを検証してから指定Native操作を実行する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function> CoreResult InvokeAudioSource(CoreAudioSourceHandle sourceHandle, Function &&function) {

	AudioSourceHandleState *source = FindAudioSourceHandle(sourceHandle);
	if (source == nullptr || FindCore(source->core) == nullptr) {

		SetLastError("AudioSourceのハンドルが不正です。");
		return CoreResult_InvalidHandle;

	}
	try {

		function(*source->core, source->id);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Audio Sourceの対象を再生する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL AudioSource_Play(CoreAudioSourceHandle sourceHandle) {

	return InvokeAudioSource(sourceHandle, [](CoreRuntime &core, std::uint64_t id) {

		core.PlayAudioSource(id);

	});

}

/// <summary>
/// Audio Sourceの対象を一時停止する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL AudioSource_Pause(CoreAudioSourceHandle sourceHandle) {

	return InvokeAudioSource(sourceHandle, [](CoreRuntime &core, std::uint64_t id) {

		core.PauseAudioSource(id);

	});

}

/// <summary>
/// Audio Sourceの対象を停止する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL AudioSource_Stop(CoreAudioSourceHandle sourceHandle) {

	return InvokeAudioSource(sourceHandle, [](CoreRuntime &core, std::uint64_t id) {

		core.StopAudioSource(id);

	});

}

/// <summary>
/// Audio SourceのDataを設定する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL AudioSource_SetData(CoreAudioSourceHandle sourceHandle, const CoreAudioSourceData *sourceData) {

	if (sourceData == nullptr) {

		SetLastError("AudioSourceのデータにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeAudioSource(sourceHandle, [sourceData](CoreRuntime &core, std::uint64_t id) {

		core.SetAudioSourceData(id, *sourceData);

	});

}

/// <summary>
/// Audio Sourceの対象を破棄する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
void CORE_CALL AudioSource_Destroy(CoreAudioSourceHandle sourceHandle) {

	AudioSourceHandleState *source = static_cast<AudioSourceHandleState *>(sourceHandle);
	if (source == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_audioSourceHandles.erase(source) == 0) {

			return;

		}

	}
	if (FindCore(source->core) != nullptr) {

		try {

			source->core->DestroyAudioSource(source->id);

		} catch (...) {

		}

	}
	delete source;

}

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
		light->id = core->CreateLight(*lightData);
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

		light->core->SetLightData(light->id, *lightData);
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

		light->core->SetLightEnabled(light->id, enabled != 0);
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

			light->core->DestroyLight(light->id);

		} catch (...) {

		}

	}
	delete light;

}

/// <summary>
/// Physics Bodyの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
/// <param name="outBodyHandle">生成したPhysics Body Handleを書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_Create(CoreHandle coreHandle, const CoreTransformData *transform,
                                        const CorePhysicsBodyData *bodyData, CorePhysicsBodyHandle *outBodyHandle) {

	if (transform == nullptr || bodyData == nullptr || outBodyHandle == nullptr) {

		SetLastError("PhysicsBodyのTransform、作成データ、ハンドルの出力先を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		auto body = std::make_unique<PhysicsBodyHandleState>();
		body->core = core;
		body->id = core->CreatePhysicsBody(ToNativeTransform(*transform), *bodyData);
		PhysicsBodyHandleState *bodyPointer = body.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_physicsBodyHandles.insert(bodyPointer);

		}
		*outBodyHandle = body.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		*outBodyHandle = nullptr;
		return TranslateCurrentException();

	}

}

/// <summary>
/// Physics Body Handleの所有Coreを検証してから指定Native操作を実行する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function> CoreResult InvokePhysicsBody(CorePhysicsBodyHandle bodyHandle, Function &&function) {

	PhysicsBodyHandleState *body = FindPhysicsBodyHandle(bodyHandle);
	if (body == nullptr || FindCore(body->core) == nullptr) {

		SetLastError("PhysicsBodyのハンドルが不正です。");
		return CoreResult_InvalidHandle;

	}
	try {

		function(*body->core, body->id);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Physics BodyのTransformを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_SetTransform(CorePhysicsBodyHandle bodyHandle, const CoreTransformData *transform) {

	if (transform == nullptr) {

		SetLastError("PhysicsBodyのTransformにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	const Transform nativeTransform = ToNativeTransform(*transform);
	return InvokePhysicsBody(bodyHandle, [&nativeTransform](CoreRuntime &core, std::uint64_t id) {

		core.SetPhysicsBodyTransform(id, nativeTransform);

	});

}

/// <summary>
/// Physics BodyのDataを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_SetData(CorePhysicsBodyHandle bodyHandle, const CorePhysicsBodyData *bodyData) {

	if (bodyData == nullptr) {

		SetLastError("PhysicsBodyのデータにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	const CorePhysicsBodyData data = *bodyData;
	return InvokePhysicsBody(bodyHandle, [&data](CoreRuntime &core, std::uint64_t id) {

		core.SetPhysicsBodyData(id, data);

	});

}

/// <summary>
/// Physics BodyのEnabledを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="enabled">有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_SetEnabled(CorePhysicsBodyHandle bodyHandle, int32_t enabled) {

	return InvokePhysicsBody(bodyHandle, [enabled](CoreRuntime &core, std::uint64_t id) {

		core.SetPhysicsBodyEnabled(id, enabled != 0);

	});

}

/// <summary>
/// Physics BodyのKinematic Targetを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_SetKinematicTarget(CorePhysicsBodyHandle bodyHandle,
                                                    const CoreTransformData *transform) {

	if (transform == nullptr) {

		SetLastError("PhysicsBodyのKinematicの移動先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	const Transform nativeTransform = ToNativeTransform(*transform);
	return InvokePhysicsBody(bodyHandle, [&nativeTransform](CoreRuntime &core, std::uint64_t id) {

		core.SetPhysicsBodyKinematicTarget(id, nativeTransform);

	});

}

/// <summary>
/// Physics BodyのDynamicを初期状態へ戻す。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_ResetDynamic(CorePhysicsBodyHandle bodyHandle, const CoreTransformData *transform) {

	if (transform == nullptr) {

		SetLastError("PhysicsBodyの復元先Transformにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	const Transform nativeTransform = ToNativeTransform(*transform);
	return InvokePhysicsBody(bodyHandle, [&nativeTransform](CoreRuntime &core, std::uint64_t id) {

		core.ResetDynamicPhysicsBody(id, nativeTransform);

	});

}

/// <summary>
/// Physics BodyのLinear Velocityを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_SetLinearVelocity(CorePhysicsBodyHandle bodyHandle, float x, float y, float z) {

	if (!std::isfinite(x) || !std::isfinite(y) || !std::isfinite(z)) {

		SetLastError("PhysicsBodyの直線速度には有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	const DirectX::XMFLOAT3 velocity = {x, y, z};
	return InvokePhysicsBody(bodyHandle, [&velocity](CoreRuntime &core, std::uint64_t id) {

		core.SetPhysicsBodyLinearVelocity(id, velocity);

	});

}

/// <summary>
/// Physics BodyのLinear Velocityを取得する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="outX">Xの取得結果を書き込む出力先</param>
/// <param name="outY">Yの取得結果を書き込む出力先</param>
/// <param name="outZ">Zの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_GetLinearVelocity(CorePhysicsBodyHandle bodyHandle, float *outX, float *outY,
                                                   float *outZ) {

	if (outX == nullptr || outY == nullptr || outZ == nullptr) {

		SetLastError("PhysicsBodyの直線速度の出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokePhysicsBody(bodyHandle, [outX, outY, outZ](CoreRuntime &core, std::uint64_t id) {

		const DirectX::XMFLOAT3 velocity = core.GetPhysicsBodyLinearVelocity(id);
		*outX = velocity.x;
		*outY = velocity.y;
		*outZ = velocity.z;

	});

}

/// <summary>
/// Physics BodyのImpulseを追加する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_AddImpulse(CorePhysicsBodyHandle bodyHandle, float x, float y, float z) {

	if (!std::isfinite(x) || !std::isfinite(y) || !std::isfinite(z)) {

		SetLastError("PhysicsBodyの衝撃には有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	const DirectX::XMFLOAT3 impulse = {x, y, z};
	return InvokePhysicsBody(bodyHandle, [&impulse](CoreRuntime &core, std::uint64_t id) {

		core.AddPhysicsBodyImpulse(id, impulse);

	});

}

/// <summary>
/// Physics BodyのTransformを取得する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="outTransform">Transformの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_GetTransform(CorePhysicsBodyHandle bodyHandle, CoreTransformData *outTransform) {

	if (outTransform == nullptr) {

		SetLastError("PhysicsBodyのTransformの出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokePhysicsBody(bodyHandle, [outTransform](CoreRuntime &core, std::uint64_t id) {

		*outTransform = ToCoreTransform(core.GetPhysicsBodyTransform(id));

	});

}

/// <summary>
/// Physics BodyのTrigger Overlappingかどうかを確認する。
/// </summary>
/// <param name="triggerHandle">操作対象triggerのOpaque Handle</param>
/// <param name="otherHandle">操作対象otherのOpaque Handle</param>
/// <param name="outOverlapping">Overlap中なら1を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_IsTriggerOverlapping(CorePhysicsBodyHandle triggerHandle,
                                                      CorePhysicsBodyHandle otherHandle, int32_t *outOverlapping) {

	if (outOverlapping == nullptr) {

		SetLastError("PhysicsBodyの重なり判定の出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	PhysicsBodyHandleState *trigger = FindPhysicsBodyHandle(triggerHandle);
	PhysicsBodyHandleState *other = FindPhysicsBodyHandle(otherHandle);
	if (trigger == nullptr || other == nullptr || trigger->core != other->core || FindCore(trigger->core) == nullptr) {

		SetLastError("重なり判定のPhysicsBodyは、同じ有効なCoreに属している必要があります。");
		return CoreResult_InvalidHandle;

	}
	try {

		*outOverlapping = trigger->core->IsPhysicsBodyTriggerOverlapping(trigger->id, other->id) ? 1 : 0;
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Actorを作り直さず全寸法を更新する。
/// </summary>
/// <param name="bodyHandle">更新するBody</param>
/// <param name="x">X全寸法</param>
/// <param name="y">Y全寸法</param>
/// <param name="z">Z全寸法</param>
/// <returns>処理結果</returns>
CoreResult CORE_CALL PhysicsBody_SetSize(CorePhysicsBodyHandle bodyHandle, float x, float y, float z) {

	PhysicsBodyHandleState *body = FindPhysicsBodyHandle(bodyHandle);
	if (body == nullptr || FindCore(body->core) == nullptr) {

		SetLastError("大きさを変更する物理ボディのハンドルが無効です。");
		return CoreResult_InvalidHandle;

	}
	try {

		body->core->ResizePhysicsBody(body->id, {x, y, z});
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Triggerを以前の中心から現在位置まで掃引する。
/// </summary>
/// <param name="triggerHandle">移動するTrigger</param>
/// <param name="otherHandle">検査するBody</param>
/// <param name="x">以前の中心X</param>
/// <param name="y">以前の中心Y</param>
/// <param name="z">以前の中心Z</param>
/// <param name="outFraction">最初の接触割合</param>
/// <param name="outHit">接触時は1</param>
/// <returns>処理結果</returns>
CoreResult CORE_CALL PhysicsBody_Sweep(CorePhysicsBodyHandle triggerHandle, CorePhysicsBodyHandle otherHandle, float x,
                                       float y, float z, float *outFraction, int32_t *outHit) {

	if (outFraction == nullptr || outHit == nullptr || !std::isfinite(x) || !std::isfinite(y) || !std::isfinite(z)) {

		SetLastError("スイープ判定には有限の座標とnull以外の出力先が必要です。");
		return CoreResult_InvalidArgument;

	}
	*outFraction = 1.0f;
	*outHit = 0;
	PhysicsBodyHandleState *a = FindPhysicsBodyHandle(triggerHandle);
	PhysicsBodyHandleState *b = FindPhysicsBodyHandle(otherHandle);
	if (a == nullptr || b == nullptr || a->core != b->core || FindCore(a->core) == nullptr) {

		SetLastError("スイープ判定の物体は、同じ有効なCoreに属している必要があります。");
		return CoreResult_InvalidHandle;

	}
	try {

		*outHit = a->core->SweepPhysicsBody(a->id, b->id, {x, y, z}, *outFraction) ? 1 : 0;
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// PhysX SceneへRaycastし、最も近いBlocking Hitを取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="raycastData">RayとCollision Filter設定</param>
/// <param name="outHit">Hit結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_PhysicsRaycast(CoreHandle coreHandle, const CorePhysicsRaycastData *raycastData,
                                         CorePhysicsRaycastHit *outHit) {

	if (raycastData == nullptr || outHit == nullptr) {

		SetLastError("物理レイ判定のデータと出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	const std::array<float, 7> finiteValues = {

	    raycastData->origin[0],    raycastData->origin[1],    raycastData->origin[2], raycastData->direction[0],
	    raycastData->direction[1], raycastData->direction[2], raycastData->distance};
	if (std::any_of(finiteValues.begin(), finiteValues.end(),
	                [](float value) {

		                return !std::isfinite(value);

	                }) ||
	    raycastData->distance <= 0.0f) {

		SetLastError("物理レイ判定のデータには有限値を、距離には正の値を指定してください。");
		return CoreResult_InvalidArgument;

	}

	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正です。");
		return CoreResult_InvalidHandle;

	}
	try {

		CorePhysicsRaycastHit hit{};
		core->RaycastPhysics(*raycastData, hit);
		*outHit = hit;
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Physics Bodyの対象を破棄する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
void CORE_CALL PhysicsBody_Destroy(CorePhysicsBodyHandle bodyHandle) {

	PhysicsBodyHandleState *body = static_cast<PhysicsBodyHandleState *>(bodyHandle);
	if (body == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_physicsBodyHandles.erase(body) == 0) {

			return;

		}

	}
	if (FindCore(body->core) != nullptr) {

		try {

			body->core->DestroyPhysicsBody(body->id);

		} catch (...) {

		}

	}
	delete body;

}

/// <summary>
/// Particle Effectの対象を再生する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="effectAssetPathUtf8">UTF-8で渡すParticle Effect JSONのLogical Asset Path</param>
/// <param name="effectData">effectへ適用するData</param>
/// <param name="outEffectHandle">生成したParticle Effect Handleを書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL ParticleEffect_Play(CoreHandle coreHandle, const char *effectAssetPathUtf8,
                                         const CoreParticleEffectData *effectData,
                                         CoreParticleEffectHandle *outEffectHandle) {

	if (effectAssetPathUtf8 == nullptr || effectAssetPathUtf8[0] == '\0' || effectData == nullptr ||
	    outEffectHandle == nullptr || !std::isfinite(effectData->position[0]) ||
	    !std::isfinite(effectData->position[1]) || !std::isfinite(effectData->position[2])) {

		SetLastError("パーティクルエフェクトのアセット、位置、ハンドルの出力先を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		auto effect = std::make_unique<ParticleEffectHandleState>();
		effect->core = core;
		effect->effectHandle =
		    core->PlayParticleEffect(CoreUtilities::PathFromUtf8(effectAssetPathUtf8),
		                             {effectData->position[0], effectData->position[1], effectData->position[2]});
		ParticleEffectHandleState *effectPointer = effect.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_particleEffectHandles.insert(effectPointer);

		}
		*outEffectHandle = effect.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		*outEffectHandle = nullptr;
		return TranslateCurrentException();

	}

}

/// <summary>
/// Particle Effect Handleの所有Coreを検証してから指定Native操作を実行する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function>
CoreResult InvokeParticleEffect(CoreParticleEffectHandle effectHandle, Function &&function) {

	ParticleEffectHandleState *effect = FindParticleEffectHandle(effectHandle);
	if (effect == nullptr || FindCore(effect->core) == nullptr) {

		SetLastError("パーティクルエフェクトのハンドルが不正です。");
		return CoreResult_InvalidHandle;

	}
	try {

		function(*effect->core, effect->effectHandle);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Particle EffectのPositionを設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL ParticleEffect_SetPosition(CoreParticleEffectHandle effectHandle, float x, float y, float z) {

	if (!std::isfinite(x) || !std::isfinite(y) || !std::isfinite(z)) {

		SetLastError("パーティクルエフェクトの位置には有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeParticleEffect(effectHandle, [=](CoreRuntime &core, int handle) {

		core.SetParticleEffectPosition(handle, {x, y, z});

	});

}

/// <summary>
/// Particle Effectの広がりと粒の大きさへ掛ける倍率を設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="scale">倍率</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL ParticleEffect_SetScale(CoreParticleEffectHandle effectHandle, float scale) {

	if (!std::isfinite(scale) || scale <= 0.0f) {

		SetLastError("パーティクルエフェクトの拡大率には正の有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeParticleEffect(effectHandle, [=](CoreRuntime &core, int handle) {

		core.SetParticleEffectScale(handle, scale);

	});

}

/// <summary>
/// Instance位置を中心にParticle本体とTrailを回転する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="xDegrees">X軸のEuler角、度</param>
/// <param name="yDegrees">Y軸のEuler角、度</param>
/// <param name="zDegrees">Z軸のEuler角、度</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL ParticleEffect_SetRotation(CoreParticleEffectHandle effectHandle, float xDegrees, float yDegrees,
                                                float zDegrees) {

	if (!std::isfinite(xDegrees) || !std::isfinite(yDegrees) || !std::isfinite(zDegrees)) {

		SetLastError("パーティクルエフェクトの回転角には有限値を度単位で指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeParticleEffect(effectHandle, [=](CoreRuntime &core, int handle) {

		core.SetParticleEffectRotation(handle, {xDegrees, yDegrees, zDegrees});

	});

}

/// <summary>
/// Particle Effect Instance単位の時間倍率を設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="timeScale">時間倍率</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL ParticleEffect_SetTimeScale(CoreParticleEffectHandle effectHandle, float timeScale) {

	if (!std::isfinite(timeScale) || timeScale < 0.0f) {

		SetLastError("パーティクルエフェクトの時間倍率には0以上の有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeParticleEffect(effectHandle, [=](CoreRuntime &core, int handle) {

		core.SetParticleEffectTimeScale(handle, timeScale);

	});

}

/// <summary>
/// Particle EffectのFlagを設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="flagNameUtf8">UTF-8で渡すParticle Flag名</param>
/// <param name="value">Particle Flagへ設定するbool値</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL ParticleEffect_SetFlag(CoreParticleEffectHandle effectHandle, const char *flagNameUtf8,
                                            int32_t value) {

	if (flagNameUtf8 == nullptr || flagNameUtf8[0] == '\0') {

		SetLastError("パーティクルエフェクトのフラグ名は空にできません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeParticleEffect(effectHandle, [flagNameUtf8, value](CoreRuntime &core, int handle) {

		core.SetParticleEffectFlag(handle, flagNameUtf8, value != 0);

	});

}

/// <summary>
/// Particle EffectのPlayingかどうかを確認する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="outIsPlaying">IsPlayingの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL ParticleEffect_IsPlaying(CoreParticleEffectHandle effectHandle, int32_t *outIsPlaying) {

	if (outIsPlaying == nullptr) {

		SetLastError("パーティクルエフェクトの再生状態の出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeParticleEffect(effectHandle, [outIsPlaying](CoreRuntime &core, int handle) {

		*outIsPlaying = core.IsParticleEffectPlaying(handle) ? 1 : 0;

	});

}

/// <summary>
/// Particle Effectの対象を停止する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL ParticleEffect_Stop(CoreParticleEffectHandle effectHandle) {

	return InvokeParticleEffect(effectHandle, [](CoreRuntime &core, int handle) {

		core.StopParticleEffect(handle);

	});

}

/// <summary>
/// Particle Effectの対象を破棄する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
void CORE_CALL ParticleEffect_Destroy(CoreParticleEffectHandle effectHandle) {

	ParticleEffectHandleState *effect = static_cast<ParticleEffectHandleState *>(effectHandle);
	if (effect == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_particleEffectHandles.erase(effect) == 0) {

			return;

		}

	}
	if (FindCore(effect->core) != nullptr) {

		try {

			effect->core->StopParticleEffect(effect->effectHandle);

		} catch (...) {

		}

	}
	delete effect;

}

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
		effect->effectId =
		    core->Effekseer().LoadEffect(CoreUtilities::PathFromUtf8(effectAssetPathUtf8), magnification);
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
		instance->instanceId = effect->core->Effekseer().Play(
		    effect->effectId, {playData->position[0], playData->position[1], playData->position[2]},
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

			effect->core->Effekseer().ReleaseEffect(effect->effectId);

		} catch (...) {

		}

	}
	delete effect;

}

/// <summary>
/// Effekseer Instance Handleの所有Coreを検証してから指定Native操作を実行する。
/// </summary>
/// <param name="instanceHandle">対象Instance Handle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function>
CoreResult InvokeEffekseerInstance(CoreEffekseerInstanceHandle instanceHandle, Function &&function) {

	EffekseerInstanceHandleState *instance = FindEffekseerInstanceHandle(instanceHandle);
	if (instance == nullptr || FindCore(instance->core) == nullptr) {

		SetLastError("Effekseerの再生ハンドルが不正です。");
		return CoreResult_InvalidHandle;

	}
	try {

		function(instance->core->Effekseer(), instance->instanceId);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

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

		core->Effekseer().StopAll();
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

		core->Effekseer().SetAllPaused(paused != 0);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Coreの対象を破棄する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
void CORE_CALL Core_Destroy(CoreHandle coreHandle) {

	CoreRuntime *core = static_cast<CoreRuntime *>(coreHandle);
	if (core == nullptr) {

		return;

	}

	std::vector<ModelHandleState *> modelsToDelete;
	std::vector<MaterialHandleState *> materialsToDelete;
	std::vector<SpriteHandleState *> spritesToDelete;
	std::vector<FontHandleState *> fontsToDelete;
	std::vector<TextHandleState *> textsToDelete;
	std::vector<AudioSourceHandleState *> audioSourcesToDelete;
	std::vector<LightHandleState *> lightsToDelete;
	std::vector<PhysicsBodyHandleState *> physicsBodiesToDelete;
	std::vector<ParticleEffectHandleState *> particleEffectsToDelete;
	std::vector<EffekseerEffectHandleState *> effekseerEffectsToDelete;
	std::vector<EffekseerInstanceHandleState *> effekseerInstancesToDelete;
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_coreHandles.erase(core) == 0) {

			return;

		}
		for (auto iterator = g_modelHandles.begin(); iterator != g_modelHandles.end();) {

			ModelHandleState *model = *iterator;
			if (model->core == core) {

				modelsToDelete.push_back(model);
				iterator = g_modelHandles.erase(iterator);

			} else {

				++iterator;

			}

		}
		for (auto iterator = g_materialHandles.begin(); iterator != g_materialHandles.end();) {

			MaterialHandleState *material = *iterator;
			if (material->core == core) {

				materialsToDelete.push_back(material);
				iterator = g_materialHandles.erase(iterator);

			} else {

				++iterator;

			}

		}
		for (auto iterator = g_spriteHandles.begin(); iterator != g_spriteHandles.end();) {

			SpriteHandleState *sprite = *iterator;
			if (sprite->core == core) {

				spritesToDelete.push_back(sprite);
				iterator = g_spriteHandles.erase(iterator);

			} else {

				++iterator;

			}

		}
		for (auto iterator = g_fontHandles.begin(); iterator != g_fontHandles.end();) {

			FontHandleState *font = *iterator;
			if (font->core == core) {

				fontsToDelete.push_back(font);
				iterator = g_fontHandles.erase(iterator);

			} else {

				++iterator;

			}

		}
		for (auto iterator = g_textHandles.begin(); iterator != g_textHandles.end();) {

			TextHandleState *text = *iterator;
			if (text->core == core) {

				textsToDelete.push_back(text);
				iterator = g_textHandles.erase(iterator);

			} else {

				++iterator;

			}

		}
		for (auto iterator = g_audioSourceHandles.begin(); iterator != g_audioSourceHandles.end();) {

			AudioSourceHandleState *source = *iterator;
			if (source->core == core) {

				audioSourcesToDelete.push_back(source);
				iterator = g_audioSourceHandles.erase(iterator);

			} else {

				++iterator;

			}

		}
		for (auto iterator = g_lightHandles.begin(); iterator != g_lightHandles.end();) {

			LightHandleState *light = *iterator;
			if (light->core == core) {

				lightsToDelete.push_back(light);
				iterator = g_lightHandles.erase(iterator);

			} else {

				++iterator;

			}

		}
		for (auto iterator = g_physicsBodyHandles.begin(); iterator != g_physicsBodyHandles.end();) {

			PhysicsBodyHandleState *body = *iterator;
			if (body->core == core) {

				physicsBodiesToDelete.push_back(body);
				iterator = g_physicsBodyHandles.erase(iterator);

			} else {

				++iterator;

			}

		}
		for (auto iterator = g_effekseerEffectHandles.begin(); iterator != g_effekseerEffectHandles.end();) {

			if ((*iterator)->core == core) {

				effekseerEffectsToDelete.push_back(*iterator);
				iterator = g_effekseerEffectHandles.erase(iterator);

			} else {

				++iterator;

			}

		}
		for (auto iterator = g_effekseerInstanceHandles.begin(); iterator != g_effekseerInstanceHandles.end();) {

			if ((*iterator)->core == core) {

				effekseerInstancesToDelete.push_back(*iterator);
				iterator = g_effekseerInstanceHandles.erase(iterator);

			} else {

				++iterator;

			}

		}
		for (auto iterator = g_particleEffectHandles.begin(); iterator != g_particleEffectHandles.end();) {

			ParticleEffectHandleState *effect = *iterator;
			if (effect->core == core) {

				particleEffectsToDelete.push_back(effect);
				iterator = g_particleEffectHandles.erase(iterator);

			} else {

				++iterator;

			}

		}

	}
	for (ModelHandleState *model : modelsToDelete) {

		delete model;

	}
	for (MaterialHandleState *material : materialsToDelete) {

		delete material;

	}
	for (SpriteHandleState *sprite : spritesToDelete) {

		delete sprite;

	}
	for (TextHandleState *text : textsToDelete) {

		delete text;

	}
	for (FontHandleState *font : fontsToDelete) {

		delete font;

	}
	for (AudioSourceHandleState *source : audioSourcesToDelete) {

		delete source;

	}
	for (LightHandleState *light : lightsToDelete) {

		delete light;

	}
	for (PhysicsBodyHandleState *body : physicsBodiesToDelete) {

		delete body;

	}
	for (ParticleEffectHandleState *effect : particleEffectsToDelete) {

		delete effect;

	}
	for (EffekseerEffectHandleState *effect : effekseerEffectsToDelete) {

		delete effect;

	}
	for (EffekseerInstanceHandleState *instance : effekseerInstancesToDelete) {

		delete instance;

	}
	delete core;

}

/// <summary>
/// Client領域の左上を基準にしたマウス位置を取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outX">X座標の書込先</param>
/// <param name="outY">Y座標の書込先</param>
/// <returns>成功時はSuccess、null出力時はInvalidArgument</returns>
CoreResult CORE_CALL Core_InputGetMousePosition(CoreHandle coreHandle, float *outX, float *outY) {

	if (outX == nullptr || outY == nullptr) {

		SetLastError("マウスの位置の出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [outX, outY](CoreRuntime &core) {

		const auto position = core.GetMousePosition();
		*outX = position.x;
		*outY = position.y;

	});

}

/// <summary>
/// 物理Slotの機器情報を検証して返す。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="gamepadIndex">物理Slot</param>
/// <param name="outInfo">機器情報の出力先</param>
/// <returns>処理結果</returns>
CoreResult CORE_CALL Core_InputGetGamepadInfo(CoreHandle coreHandle, int32_t gamepadIndex, CoreGamepadInfo *outInfo) {

	if (outInfo == nullptr || gamepadIndex < 0 || gamepadIndex >= 4) {

		SetLastError("有効なコントローラー番号と情報の出力先が必要です。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		*outInfo = core.GetGamepadInfo(gamepadIndex);

	});

}

/// <summary>
/// 物理的な識別子で選択を維持し、接続順の変化による乗っ取りを防ぐ。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="identityUtf8">UTF-8識別子</param>
/// <returns>処理結果</returns>
CoreResult CORE_CALL Core_InputSelectGamepad(CoreHandle coreHandle, const char *identityUtf8) {

	if (identityUtf8 == nullptr || std::strlen(identityUtf8) >= 1024) {

		SetLastError("コントローラーの識別子がUTF-8の識別子バッファに収まりません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		core.SelectGamepad(identityUtf8);

	});

}

/// <summary>
/// 選択中の機器の接続先だけを返す。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="outIndex">現在のSlotまたは-1</param>
/// <returns>処理結果</returns>
CoreResult CORE_CALL Core_InputGetSelectedGamepadIndex(CoreHandle coreHandle, int32_t *outIndex) {

	if (outIndex == nullptr) {

		SetLastError("選択中のコントローラー番号の出力先が必要です。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		*outIndex = core.GetSelectedGamepadIndex();

	});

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

		core.SetVSync(enabled != 0);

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

		*outEnabled = core.GetVSync() ? 1 : 0;

	});

}

namespace {

/// <summary>
/// Main ThreadとHandleを検証し、機器名を呼出側Bufferへ複写する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="destination">UTF-8文字列の書込先、問い合わせならnull</param>
/// <param name="capacity">書込先Byte数</param>
/// <param name="outSize">必要Byte数の出力先</param>
/// <param name="list">接続一覧ならtrue、使用中の名前だけならfalse</param>
/// <returns>検証と処理の結果</returns>
CoreResult CopyAudioOutputText(CoreHandle coreHandle, uint8_t *destination, uint64_t capacity, uint64_t *outSize,
                               bool list) {

	if (outSize != nullptr) {

		*outSize = 0;

	}
	if (outSize == nullptr || (destination == nullptr && capacity != 0)) {

		SetLastError("音声出力のサイズとバッファ容量を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		std::string encoded;
		if (list) {

			for (const auto &name : core.GetAudioOutputDevices()) {

				encoded.append(name);
				encoded.push_back('\0');

			}

		} else {

			encoded = core.GetCurrentAudioOutputDevice();
			encoded.push_back('\0');

		}
		*outSize = static_cast<uint64_t>(encoded.size());
		if (destination == nullptr) {

			return;

		}
		if (capacity < encoded.size()) {

			throw std::invalid_argument("音声デバイスのバッファが小さすぎます。");

		}
		if (!encoded.empty()) {

			std::memcpy(destination, encoded.data(), encoded.size());

		}

	});

}

} // namespace

/// <summary>
/// 接続中の機器名一覧を呼出側へ返す。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="destination">UTF-8文字列の書込先、問い合わせならnull</param>
/// <param name="capacity">書込先Byte数</param>
/// <param name="outSize">必要Byte数の出力先</param>
/// <returns>検証と処理の結果</returns>
CoreResult CORE_CALL Core_AudioGetOutputDevices(CoreHandle coreHandle, uint8_t *destination, uint64_t capacity,
                                                uint64_t *outSize) {

	return CopyAudioOutputText(coreHandle, destination, capacity, outSize, true);

}

/// <summary>
/// 実際に使用中の機器名を呼出側へ返す。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="destination">UTF-8文字列の書込先、問い合わせならnull</param>
/// <param name="capacity">書込先Byte数</param>
/// <param name="outSize">必要Byte数の出力先</param>
/// <returns>検証と処理の結果</returns>
CoreResult CORE_CALL Core_AudioGetCurrentOutputDevice(CoreHandle coreHandle, uint8_t *destination, uint64_t capacity,
                                                      uint64_t *outSize) {

	return CopyAudioOutputText(coreHandle, destination, capacity, outSize, false);

}

/// <summary>
/// 機器名と所有Coreを検証して出力切替を実行する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="deviceNameUtf8">UTF-8名。空ならシステム既定</param>
/// <returns>検証と処理の結果</returns>
CoreResult CORE_CALL Core_AudioSetOutputDevice(CoreHandle coreHandle, const char *deviceNameUtf8) {

	if (deviceNameUtf8 == nullptr || std::strlen(deviceNameUtf8) >= 4096) {

		SetLastError("音声出力名が終端NULを含むUTF-8バッファに収まりません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		core.SetAudioOutputDevice(deviceNameUtf8);

	});

}
