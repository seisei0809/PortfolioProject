#include "pch.h"

#include <Core/CoreAPI.h>

#include "ExportSupport.h"
#include "AssetPack.h"
#include "CoreBuildSettings.h"
#include "CoreRuntime.h"
#include "CoreUtilities.h"
#include "EffekseerSystem.h"
#include "InputManager.h"

namespace {

/// <summary>
/// Particleを再生し、再生できなかった時は例外にする。
/// </summary>
/// <param name="particles">再生するParticleの管理</param>
/// <param name="effectAssetPath">Particle設定AssetのPath</param>
/// <param name="position">再生するWorld位置</param>
/// <returns>再生したParticleのHandle</returns>
int PlayParticleEffect(ParticleEffectManager &particles, const std::filesystem::path &effectAssetPath, const DirectX::XMFLOAT3 &position) {

	const int handle = particles.PlayAsset(effectAssetPath, position);
	if (handle < 0) {

		throw std::runtime_error("パーティクルエフェクトを再生できませんでした。");

	}
	return handle;

}

/// <summary>
/// ParticleのFlagを設定する。空の名前は例外にする。
/// </summary>
/// <param name="particles">Particleの管理</param>
/// <param name="effectHandle">対象ParticleのHandle</param>
/// <param name="flagName">Flagの名前</param>
/// <param name="value">設定する値</param>
void SetParticleEffectFlag(ParticleEffectManager &particles, int effectHandle, std::string_view flagName, bool value) {

	if (flagName.empty()) {

		throw std::invalid_argument("パーティクルエフェクトのフラグ名は空にできません。");

	}
	particles.SetFlag(effectHandle, std::string(flagName), value);

}

} // namespace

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
		effect->id =
		    PlayParticleEffect(core->Particles(), CoreUtilities::PathFromUtf8(effectAssetPathUtf8),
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
/// <param name="handle">対象Particle EffectのHandle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function> CoreResult InvokeParticleEffect(CoreParticleEffectHandle handle, Function &&function) {

	return InvokeHandle(handle, g_particleEffectHandles, "パーティクルエフェクトのハンドルが不正です。", std::forward<Function>(function));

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

		core.Particles().SetPosition(handle, {x, y, z});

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

		core.Particles().SetScale(handle, scale);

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

		core.Particles().SetRotation(handle, {xDegrees, yDegrees, zDegrees});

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

		core.Particles().SetTimeScale(handle, timeScale);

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

		SetParticleEffectFlag(core.Particles(), handle, flagNameUtf8, value != 0);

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

		*outIsPlaying = core.Particles().IsPlaying(handle) ? 1 : 0;

	});

}

/// <summary>
/// Particle Effectの対象を停止する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL ParticleEffect_Stop(CoreParticleEffectHandle effectHandle) {

	return InvokeParticleEffect(effectHandle, [](CoreRuntime &core, int handle) {

		core.Particles().Stop(handle);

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

			effect->core->Particles().Stop(effect->id);

		} catch (...) {

		}

	}
	delete effect;

}
