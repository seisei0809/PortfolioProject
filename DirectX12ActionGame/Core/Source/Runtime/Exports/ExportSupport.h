#pragma once

#include <Core/CoreAPI.h>

#include "CoreBuildSettings.h"
#include "CoreRuntime.h"
#include "Transform.h"

class EffekseerSystem;

// C APIの各Exportファイルが共有する、Handleの表・検証・エラー文・型の変換。
// C ABIの境界はここで「Handleが生きているか」「所属するCoreが生きているか」を確かめ、
// 例外をCoreResultとLastErrorへ直す。操作の本体は各サブシステムが持つ。

/// <summary>
/// CoreBuilderの設定を保持する。
/// </summary>
struct CoreBuilderState {

	// 起動設定を保持する。
	CoreBuildSettings settings;

};

/// <summary>
/// 所属するCoreと、そのCoreの中の識別子を組にしたHandleの中身。種類ごとにTagで別の型にする。
/// </summary>
/// <typeparam name="Tag">Handleの種類を区別する型</typeparam>
/// <typeparam name="Key">Core内の識別子の型</typeparam>
template <typename Tag, typename Key = std::uint64_t, Key InvalidKey = Key{}> struct RuntimeHandleState {

	// 所属するCoreを保持する。
	CoreRuntime *core = nullptr;
	// Core内の識別子を保持する。
	Key id = InvalidKey;

};

// Modelの描画個体のHandle。
using ModelHandleState = RuntimeHandleState<struct ModelHandleTag>;
// MaterialのHandle。
using MaterialHandleState = RuntimeHandleState<struct MaterialHandleTag>;
// SpriteのHandle。
using SpriteHandleState = RuntimeHandleState<struct SpriteHandleTag>;
// FontのHandle。
using FontHandleState = RuntimeHandleState<struct FontHandleTag>;
// TextのHandle。
using TextHandleState = RuntimeHandleState<struct TextHandleTag>;
// 音源のHandle。
using AudioSourceHandleState = RuntimeHandleState<struct AudioSourceHandleTag>;
// LightのHandle。
using LightHandleState = RuntimeHandleState<struct LightHandleTag>;
// Physics BodyのHandle。
using PhysicsBodyHandleState = RuntimeHandleState<struct PhysicsBodyHandleTag>;
// 自前ParticleのHandle。識別子はParticleの管理が配る番号で、無効は-1。
using ParticleEffectHandleState = RuntimeHandleState<struct ParticleEffectHandleTag, int, -1>;
// Effekseerの素材のHandle。
using EffekseerEffectHandleState = RuntimeHandleState<struct EffekseerEffectHandleTag, std::uint32_t>;
// Effekseerの再生のHandle。無効は-1。
using EffekseerInstanceHandleState = RuntimeHandleState<struct EffekseerInstanceHandleTag, std::int32_t, -1>;
// ゲーム側の描画先のHandle。
using RenderTextureHandleState = RuntimeHandleState<struct RenderTextureHandleTag>;

// 呼出したThreadの最後のエラー文を保持する。
extern thread_local std::string g_lastError;
// Handleの表を守る排他を保持する。
extern std::mutex g_handleMutex;
// 生きているBuilderのHandleを保持する。
extern std::unordered_set<CoreBuilderState *> g_builderHandles;
// 生きているCoreのHandleを保持する。
extern std::unordered_set<CoreRuntime *> g_coreHandles;
// 生きているModelのHandleを保持する。
extern std::unordered_set<ModelHandleState *> g_modelHandles;
// 生きているMaterialのHandleを保持する。
extern std::unordered_set<MaterialHandleState *> g_materialHandles;
// 生きているSpriteのHandleを保持する。
extern std::unordered_set<SpriteHandleState *> g_spriteHandles;
// 生きているFontのHandleを保持する。
extern std::unordered_set<FontHandleState *> g_fontHandles;
// 生きているTextのHandleを保持する。
extern std::unordered_set<TextHandleState *> g_textHandles;
// 生きている音源のHandleを保持する。
extern std::unordered_set<AudioSourceHandleState *> g_audioSourceHandles;
// 生きているLightのHandleを保持する。
extern std::unordered_set<LightHandleState *> g_lightHandles;
// 生きているPhysics BodyのHandleを保持する。
extern std::unordered_set<PhysicsBodyHandleState *> g_physicsBodyHandles;
// 生きている自前ParticleのHandleを保持する。
extern std::unordered_set<ParticleEffectHandleState *> g_particleEffectHandles;
// 生きているEffekseerの素材のHandleを保持する。
extern std::unordered_set<EffekseerEffectHandleState *> g_effekseerEffectHandles;
// 生きているEffekseerの再生のHandleを保持する。
extern std::unordered_set<EffekseerInstanceHandleState *> g_effekseerInstanceHandles;
// 生きているゲーム側の描画先のHandleを保持する。
extern std::unordered_set<RenderTextureHandleState *> g_renderTextureHandles;
// Coreを組み立てている途中かを保持する。同時に2つ組み立てない。
extern bool g_coreBuildInProgress;

/// <summary>
/// 呼出したThreadの最後のエラー文を設定する。
/// </summary>
/// <param name="message">C ABIから取得できるUTF-8 Error Message</param>
void SetLastError(std::string message);
/// <summary>
/// 呼出したThreadの最後のエラー文を消す。
/// </summary>
void ClearLastError();
/// <summary>
/// 現在捕捉中のC++例外をCoreResultとUTF-8 LastErrorへ変換する。
/// </summary>
/// <returns>例外の種類に対応するCoreResult</returns>
CoreResult TranslateCurrentException();
/// <summary>
/// C APIのTransformを、Native（角度はRadian）のTransformへ変換する。
/// </summary>
/// <param name="transform">C APIのTransform（角度はDegree）</param>
/// <returns>NativeのTransform</returns>
Transform ToNativeTransform(const CoreTransformData &transform);
/// <summary>
/// NativeのTransformを、C API（角度はDegree）のTransformへ変換する。
/// </summary>
/// <param name="transform">NativeのTransform</param>
/// <returns>C APIのTransform</returns>
CoreTransformData ToCoreTransform(const Transform &transform);

/// <summary>
/// UTF-8 JSON配列から、NULを含まない元Slot名を検証して読む。
/// </summary>
/// <param name="namesJsonUtf8">UTF-8の文字列配列</param>
/// <returns>検証済みのSlot名</returns>
std::vector<std::string> ReadSourceSlotNames(const char *namesJsonUtf8);

/// <summary>
/// 表に登録された生きているHandleなら中身を返す。
/// </summary>
/// <typeparam name="State">Handleの中身の型</typeparam>
/// <param name="handle">C APIのOpaque Handle</param>
/// <param name="handles">生きているHandleの表</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
template <typename State> State *FindHandle(void *handle, const std::unordered_set<State *> &handles) {

	if (handle == nullptr) {

		return nullptr;

	}
	State *state = static_cast<State *>(handle);
	std::scoped_lock lock(g_handleMutex);
	return handles.contains(state) ? state : nullptr;

}
/// <summary>
/// 生きているBuilderのHandleなら中身を返す。
/// </summary>
/// <param name="builderHandle">CoreBuilderのOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline CoreBuilderState *FindBuilder(CoreBuilderHandle builderHandle) {

	return FindHandle(builderHandle, g_builderHandles);

}
/// <summary>
/// 生きているCoreのHandleならCoreを返す。
/// </summary>
/// <param name="coreHandle">CoreのOpaque Handle</param>
/// <returns>生きていればCore、そうでなければnullptr</returns>
inline CoreRuntime *FindCore(CoreHandle coreHandle) {

	return FindHandle(coreHandle, g_coreHandles);

}
/// <summary>
/// 生きているModelの描画個体のHandleなら中身を返す。
/// </summary>
/// <param name="handle">Modelの描画個体のOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline ModelHandleState *FindModelHandle(ModelHandle handle) {

	return FindHandle(handle, g_modelHandles);

}
/// <summary>
/// 生きているMaterialのHandleなら中身を返す。
/// </summary>
/// <param name="handle">MaterialのOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline MaterialHandleState *FindMaterialHandle(MaterialHandle handle) {

	return FindHandle(handle, g_materialHandles);

}
/// <summary>
/// 生きているゲーム側の描画先のHandleなら中身を返す。
/// </summary>
/// <param name="handle">描画先のOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline RenderTextureHandleState *FindRenderTextureHandle(CoreRenderTextureHandle handle) {

	return FindHandle(handle, g_renderTextureHandles);

}
/// <summary>
/// 生きているSpriteのHandleなら中身を返す。
/// </summary>
/// <param name="handle">SpriteのOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline SpriteHandleState *FindSpriteHandle(SpriteHandle handle) {

	return FindHandle(handle, g_spriteHandles);

}
/// <summary>
/// 生きているFontのHandleなら中身を返す。
/// </summary>
/// <param name="handle">FontのOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline FontHandleState *FindFontHandle(CoreFontHandle handle) {

	return FindHandle(handle, g_fontHandles);

}
/// <summary>
/// 生きているTextのHandleなら中身を返す。
/// </summary>
/// <param name="handle">TextのOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline TextHandleState *FindTextHandle(CoreTextHandle handle) {

	return FindHandle(handle, g_textHandles);

}
/// <summary>
/// 生きている音源のHandleなら中身を返す。
/// </summary>
/// <param name="handle">音源のOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline AudioSourceHandleState *FindAudioSourceHandle(CoreAudioSourceHandle handle) {

	return FindHandle(handle, g_audioSourceHandles);

}
/// <summary>
/// 生きているLightのHandleなら中身を返す。
/// </summary>
/// <param name="handle">LightのOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline LightHandleState *FindLightHandle(CoreLightHandle handle) {

	return FindHandle(handle, g_lightHandles);

}
/// <summary>
/// 生きているPhysics BodyのHandleなら中身を返す。
/// </summary>
/// <param name="handle">Physics BodyのOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline PhysicsBodyHandleState *FindPhysicsBodyHandle(CorePhysicsBodyHandle handle) {

	return FindHandle(handle, g_physicsBodyHandles);

}
/// <summary>
/// 生きている自前ParticleのHandleなら中身を返す。
/// </summary>
/// <param name="handle">自前ParticleのOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline ParticleEffectHandleState *FindParticleEffectHandle(CoreParticleEffectHandle handle) {

	return FindHandle(handle, g_particleEffectHandles);

}
/// <summary>
/// 生きているEffekseerの素材のHandleなら中身を返す。
/// </summary>
/// <param name="handle">Effekseerの素材のOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline EffekseerEffectHandleState *FindEffekseerEffectHandle(CoreEffekseerEffectHandle handle) {

	return FindHandle(handle, g_effekseerEffectHandles);

}
/// <summary>
/// 生きているEffekseerの再生のHandleなら中身を返す。
/// </summary>
/// <param name="handle">Effekseerの再生のOpaque Handle</param>
/// <returns>生きていれば中身、そうでなければnullptr</returns>
inline EffekseerInstanceHandleState *FindEffekseerInstanceHandle(CoreEffekseerInstanceHandle handle) {

	return FindHandle(handle, g_effekseerInstanceHandles);

}
/// <summary>
/// Coreを確かめてから操作を行い、例外をCoreResultへ直す。
/// </summary>
/// <param name="coreHandle">CoreのOpaque Handle</param>
/// <param name="function">Coreを受け取る操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResult</returns>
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
/// <summary>
/// Handleと所属するCoreが生きているかを確かめてから操作を行い、例外をCoreResultへ直す。
/// </summary>
/// <param name="handle">C APIのOpaque Handle</param>
/// <param name="handles">生きているHandleの表</param>
/// <param name="invalidMessage">Handleが不正な時のエラー文</param>
/// <param name="function">所属するCoreとCore内の識別子を受け取る操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResult</returns>
template <typename State, typename Function>
CoreResult InvokeHandle(void *handle, const std::unordered_set<State *> &handles, const char *invalidMessage, Function &&function) {

	State *state = FindHandle(handle, handles);
	if (state == nullptr || FindCore(state->core) == nullptr) {

		SetLastError(invalidMessage);
		return CoreResult_InvalidHandle;

	}

	try {

		function(*state->core, state->id);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}
