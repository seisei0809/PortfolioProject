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
		source->id = core->Audio().CreateAudioSource(CoreUtilities::Utf8ToWideString(audioAssetPathUtf8), *sourceData);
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
/// <param name="handle">対象Audio SourceのHandle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function> CoreResult InvokeAudioSource(CoreAudioSourceHandle handle, Function &&function) {

	return InvokeHandle(handle, g_audioSourceHandles, "AudioSourceのハンドルが不正です。", std::forward<Function>(function));

}

/// <summary>
/// Audio Sourceの対象を再生する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL AudioSource_Play(CoreAudioSourceHandle sourceHandle) {

	return InvokeAudioSource(sourceHandle, [](CoreRuntime &core, std::uint64_t id) {

		core.Audio().PlayAudioSource(id);

	});

}

/// <summary>
/// Audio Sourceの対象を一時停止する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL AudioSource_Pause(CoreAudioSourceHandle sourceHandle) {

	return InvokeAudioSource(sourceHandle, [](CoreRuntime &core, std::uint64_t id) {

		core.Audio().PauseAudioSource(id);

	});

}

/// <summary>
/// Audio Sourceの対象を停止する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL AudioSource_Stop(CoreAudioSourceHandle sourceHandle) {

	return InvokeAudioSource(sourceHandle, [](CoreRuntime &core, std::uint64_t id) {

		core.Audio().StopAudioSource(id);

	});

}

/// <summary>
/// 音源の素材内の再生位置を取得する。
/// </summary>
/// <param name="sourceHandle">対象の音源</param>
/// <param name="outSeconds">素材内の秒数の出力先</param>
/// <returns>成功または入力・ハンドルの検証結果</returns>
CoreResult CORE_CALL AudioSource_GetPlaybackSeconds(CoreAudioSourceHandle sourceHandle, float *outSeconds) {

	if (outSeconds == nullptr) {

		SetLastError("音声の再生位置の出力先がありません。");
		return CoreResult_InvalidArgument;

	}

	return InvokeAudioSource(sourceHandle, [outSeconds](CoreRuntime &core, std::uint64_t id) {

		*outSeconds = core.Audio().GetAudioSourcePlaybackSeconds(id);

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

		core.Audio().SetAudioSourceData(id, *sourceData);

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

			source->core->Audio().DestroyAudioSource(source->id);

		} catch (...) {

		}

	}
	delete source;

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

			for (const auto &name : core.Audio().GetAudioOutputDevices()) {

				encoded.append(name);
				encoded.push_back('\0');

			}

		} else {

			encoded = core.Audio().GetCurrentAudioOutputDevice();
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

		core.Audio().SetAudioOutputDevice(deviceNameUtf8);

	});

}
