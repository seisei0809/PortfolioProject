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
/// <param name="value">設定する値</param>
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
/// MaterialのTexture枠へ、ゲーム側の描画先を割り当てる。
/// </summary>
/// <param name="materialHandle">操作対象MaterialのOpaque Handle</param>
/// <param name="textureNameUtf8">UTF-8で渡すTexture枠の名前</param>
/// <param name="renderTextureHandle">読む描画先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Material_SetRenderTexture(MaterialHandle materialHandle, const char *textureNameUtf8,
                                               CoreRenderTextureHandle renderTextureHandle) {

	if (textureNameUtf8 == nullptr || textureNameUtf8[0] == '\0') {

		SetLastError("マテリアルのテクスチャ枠の名前を指定してください。");
		return CoreResult_InvalidArgument;

	}
	std::uint64_t renderTextureId = 0;
	CoreRuntime *renderTextureCore = nullptr;
	{

		const RenderTextureHandleState *renderTexture = FindRenderTextureHandle(renderTextureHandle);
		if (renderTexture == nullptr) {

			SetLastError("描画先のハンドルが不正か、すでに破棄されています。");
			return CoreResult_InvalidHandle;

		}
		renderTextureId = renderTexture->id;
		renderTextureCore = renderTexture->core;

	}
	return InvokeMaterial(materialHandle, [=](CoreRuntime &core, std::uint64_t id) {

		if (&core != renderTextureCore) {

			throw std::invalid_argument("マテリアルと描画先は同じCoreの物を指定してください。");

		}
		core.Rendering().SetMaterialRenderTexture(id, textureNameUtf8, renderTextureId);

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
/// Materialが読むレイヤーの深度（段の番号のビットの組、段0がt7）を設定する。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="stages">読む段の番号のビットの組。0なら読まない</param>
/// <returns>成功または検証Error</returns>
CoreResult CORE_CALL Material_SetLayerDepthReads(MaterialHandle materialHandle, uint32_t stages) {

	if (stages >= (1u << MaxLayerDepths)) {

		SetLastError("読むレイヤーの深度の段は0〜1番で指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [stages](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetMaterialLayerDepthReads(id, stages);

	});

}

/// <summary>
/// 深度テストをするかを設定する。独自PixelShaderのMaterialだけに効く。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="enabled">深度テストをするなら1、しないなら0</param>
/// <returns>成功または検証Error</returns>
CoreResult CORE_CALL Material_SetDepthTest(MaterialHandle materialHandle, int32_t enabled) {

	if (enabled != 0 && enabled != 1) {

		SetLastError("深度テストの指定には0か1を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [enabled](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetMaterialDepthTest(id, enabled != 0);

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
	     usage != CoreMaterialUsage_Decal && usage != CoreMaterialUsage_ModelScreen) ||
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
/// Materialのステンシルの比較と書き込みを設定する。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="stencil">ステンシルの設定</param>
/// <returns>成功または検証Error</returns>
CoreResult CORE_CALL Material_SetStencil(MaterialHandle materialHandle, const CoreStencilData *stencil) {

	if (stencil == nullptr || (stencil->enabled != 0 && stencil->enabled != 1)) {

		SetLastError("ステンシルの設定を指定し、enabledには0か1を指定してください。");
		return CoreResult_InvalidArgument;

	}
	const auto validOperation = [](CoreStencilOperation operation) {

		return operation >= CoreStencilOperation_Keep && operation <= CoreStencilOperation_DecrementWrap;

	};
	if (stencil->reference > 255 || stencil->readMask > 255 || stencil->writeMask > 255 ||
	    stencil->compare < CoreCompareFunction_Never || stencil->compare > CoreCompareFunction_Always ||
	    !validOperation(stencil->pass) || !validOperation(stencil->fail) || !validOperation(stencil->depthFail)) {

		SetLastError("ステンシルの値（0〜255）・比較・書き換えの指定が不正です。");
		return CoreResult_InvalidArgument;

	}
	// C APIの番号はD3D12の比較・書き換えの番号と同じ並び。
	StencilSettings settings;
	settings.enabled = stencil->enabled != 0;
	settings.reference = static_cast<std::uint8_t>(stencil->reference);
	settings.readMask = static_cast<std::uint8_t>(stencil->readMask);
	settings.writeMask = static_cast<std::uint8_t>(stencil->writeMask);
	settings.compare = static_cast<D3D12_COMPARISON_FUNC>(stencil->compare);
	settings.pass = static_cast<D3D12_STENCIL_OP>(stencil->pass);
	settings.fail = static_cast<D3D12_STENCIL_OP>(stencil->fail);
	settings.depthFail = static_cast<D3D12_STENCIL_OP>(stencil->depthFail);
	return InvokeMaterial(materialHandle, [settings](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetMaterialStencil(id, settings);

	});

}

/// <summary>
/// Materialの頂点シェーダーを、頂点の種類ごとに差し替える。
/// </summary>
/// <param name="materialHandle">対象Material</param>
/// <param name="kind">頂点の種類</param>
/// <param name="shaderAssetPathUtf8">Pack内の頂点シェーダーのPath。空文字で標準へ戻す</param>
/// <returns>成功または検証Error</returns>
CoreResult CORE_CALL Material_SetVertexShader(MaterialHandle materialHandle, CoreVertexKind kind,
                                              const char *shaderAssetPathUtf8) {

	if (shaderAssetPathUtf8 == nullptr || kind < CoreVertexKind_Static || kind > CoreVertexKind_SkinnedInstanced) {

		SetLastError("頂点の種類と頂点シェーダーのパス（空文字で標準）を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeMaterial(materialHandle, [kind, shaderAssetPathUtf8](CoreRuntime &core, std::uint64_t id) {

		core.Rendering().SetMaterialVertexShader(id, static_cast<UINT>(kind), shaderAssetPathUtf8);

	});

}

/// <summary>
/// DrawRenderersで場面以外のCameraから描くためのCameraの一覧を設定する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="cameras">Cameraの一覧</param>
/// <param name="count">Cameraの数</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_SetRenderCameras(CoreHandle coreHandle, const CoreCameraData *cameras, uint32_t count) {

	if (count > MaxRenderCameras || (count > 0 && cameras == nullptr)) {

		SetLastError("Cameraは0〜8個まで、一覧と一緒に指定してください。");
		return CoreResult_InvalidArgument;

	}
	std::vector<CoreCameraData> list(cameras, cameras + count);
	return InvokeCore(coreHandle, [&list](CoreRuntime &core) { core.Rendering().SetRenderCameras(list); });

}
