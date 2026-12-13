#include "pch.h"

#include "ExportSupport.h"

/// <summary>
/// ゲーム側の描画先（RenderTexture）を作る。大きさが0なら画面の大きさに倍率を掛け、画面の大きさが変わると作り直す。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="desc">大きさと形式</param>
/// <param name="outRenderTextureHandle">作った描画先のHandleの出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL RenderTexture_Create(CoreHandle coreHandle, const CoreRenderTextureDesc *desc,
                                          CoreRenderTextureHandle *outRenderTextureHandle) {

	if (outRenderTextureHandle == nullptr) {

		SetLastError("outRenderTextureHandleにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	*outRenderTextureHandle = nullptr;
	if (desc == nullptr || (desc->width == 0) != (desc->height == 0) || desc->width > 16384 || desc->height > 16384 ||
	    (desc->width == 0 && !(std::isfinite(desc->screenScale) && desc->screenScale > 0.0f && desc->screenScale <= 4.0f)) ||
	    desc->colorFormat < CoreRenderTextureFormat_RGBA8 || desc->colorFormat > CoreRenderTextureFormat_R8 ||
	    desc->depthFormat < CoreDepthFormat_None || desc->depthFormat > CoreDepthFormat_Depth32Stencil8) {

		SetLastError("RenderTextureの大きさ（幅と高さは両方0か両方1〜16384、0なら倍率は0より大きく4以下）と形式を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		auto renderTexture = std::make_unique<RenderTextureHandleState>();
		renderTexture->core = core;
		renderTexture->id = core->Rendering().CreateRenderTexture(*desc);
		RenderTextureHandleState *pointer = renderTexture.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_renderTextureHandles.insert(pointer);

		}
		*outRenderTextureHandle = renderTexture.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// ゲーム側の描画先を破棄する。
/// </summary>
/// <param name="renderTextureHandle">破棄する描画先</param>
void CORE_CALL RenderTexture_Destroy(CoreRenderTextureHandle renderTextureHandle) {

	RenderTextureHandleState *renderTexture = static_cast<RenderTextureHandleState *>(renderTextureHandle);
	if (renderTexture == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_renderTextureHandles.erase(renderTexture) == 0) {

			return;

		}

	}
	if (FindCore(renderTexture->core) != nullptr) {

		try {

			renderTexture->core->Rendering().DestroyRenderTexture(renderTexture->id);

		} catch (...) {

		}

	}
	delete renderTexture;

}
