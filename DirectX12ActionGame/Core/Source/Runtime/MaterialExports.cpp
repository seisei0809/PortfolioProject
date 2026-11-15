#include "pch.h"

#include <Core/CoreAPI.h>

#include "ExportSupport.h"
#include "AssetPack.h"
#include "CoreBuildSettings.h"
#include "CoreRuntime.h"
#include "CoreUtilities.h"
#include "EffekseerSystem.h"
#include "MaterialTypes.h"
#include "InputManager.h"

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
		material->id = core->Rendering().CreateMaterial();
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
/// <param name="handle">操作対象MaterialのOpaque Handle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function> CoreResult InvokeMaterial(MaterialHandle handle, Function &&function) {

	return InvokeHandle(handle, g_materialHandles, "マテリアルのハンドルが不正か、所属するCoreが破棄されています。", std::forward<Function>(function));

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

		core.Rendering().SetMaterialBuiltinShader(id, shaderNameUtf8);

	});

}

/// <summary>
/// Materialの影を描く時に使うCustom Pixel Shaderを設定する。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="shaderAssetPathUtf8">UTF-8で渡す影用shaderAssetのLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Material_SetCustomShadowShader(MaterialHandle materialHandle, const char *shaderAssetPathUtf8) {

	if (shaderAssetPathUtf8 == nullptr || shaderAssetPathUtf8[0] == '\0') {

		SetLastError("影用の独自シェーダーのアセットパスは空にできません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [shaderAssetPathUtf8](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetMaterialCustomShadowShader(id, shaderAssetPathUtf8);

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

		core.Rendering().SetMaterialCustomShader(id, shaderAssetPathUtf8);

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

		core.Rendering().SetMaterialFloat(id, parameterNameUtf8, value);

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

		core.Rendering().SetMaterialVector4(id, parameterNameUtf8, {x, y, z, w});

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

		core.Rendering().SetMaterialTexture(id, textureNameUtf8, CoreUtilities::PathFromUtf8(textureAssetPathUtf8));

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

		core.Rendering().SetMaterialVisible(id, visible != 0);

	});

}

/// <summary>
/// 元Slotの質感をどこまで引き継ぐかを設定する。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="inheritance">引き継ぐ範囲</param>
/// <returns>成功または検証Error</returns>
CoreResult CORE_CALL Material_SetSurfaceInheritance(MaterialHandle materialHandle, CoreSurfaceInheritance inheritance) {

	if (inheritance != CoreSurfaceInheritance_None && inheritance != CoreSurfaceInheritance_BaseColor &&
	    inheritance != CoreSurfaceInheritance_Lighting) {

		SetLastError("面の設定を継承する範囲にはNone、BaseColor、Lightingのいずれかを指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [inheritance](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetMaterialSurfaceInheritance(id, inheritance);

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

		core.Rendering().SetMaterialSurfaceSelection(id, opaqueOnly != 0, ReadSourceSlotNames(excludedSlotsJsonUtf8));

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

		core.Rendering().PrepareMaterial(id, useSkinning != 0, usage);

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

		core.Rendering().SetMaterialBlendMode(id, blendMode);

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

			material->core->Rendering().DestroyMaterial(material->id);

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

	return InvokeCore(coreHandle, [](CoreRuntime &core) { core.Rendering().ClearPostProcess(); });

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

		core->Rendering().AddPostProcess(material->id);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}
