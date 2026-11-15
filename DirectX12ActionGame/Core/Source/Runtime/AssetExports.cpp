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

		core.Audio().PrepareAudioAsset(CoreUtilities::Utf8ToWideString(audioAssetPathUtf8), spatial != 0);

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
