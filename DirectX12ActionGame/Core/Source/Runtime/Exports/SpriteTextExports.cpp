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
		sprite->id = core->Rendering().CreateSprite(CoreUtilities::Utf8ToWideString(textureAssetPathUtf8), *spriteData);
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

		sprite->core->Rendering().SetSpriteData(sprite->id, *spriteData);
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Spriteを描くピクセルシェーダーを差し替える。空文字なら標準のシェーダーへ戻す。
/// </summary>
/// <param name="spriteHandle">操作対象SpriteのOpaque Handle</param>
/// <param name="shaderAssetPathUtf8">UTF-8で渡すPixel Shader（.cso）のLogical Path</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Sprite_SetShader(SpriteHandle spriteHandle, const char *shaderAssetPathUtf8) {

	SpriteHandleState *sprite = FindSpriteHandle(spriteHandle);
	if (sprite == nullptr || FindCore(sprite->core) == nullptr) {

		SetLastError("Spriteのハンドルが不正です。");
		return CoreResult_InvalidHandle;

	}
	if (shaderAssetPathUtf8 == nullptr) {

		SetLastError("SpriteのシェーダーのPathを指定してください。標準へ戻す時は空文字を渡します。");
		return CoreResult_InvalidArgument;

	}
	try {

		sprite->core->Rendering().SetSpriteShader(sprite->id, CoreUtilities::Utf8ToWideString(shaderAssetPathUtf8));
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Spriteの差し替えたピクセルシェーダーへ渡す値を設定する。
/// </summary>
/// <param name="spriteHandle">操作対象SpriteのOpaque Handle</param>
/// <param name="values">float4を並べた値（vectorCount × 4個）</param>
/// <param name="vectorCount">float4の数。1から8まで</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Sprite_SetShaderParameters(SpriteHandle spriteHandle, const float *values, uint32_t vectorCount) {

	SpriteHandleState *sprite = FindSpriteHandle(spriteHandle);
	if (sprite == nullptr || FindCore(sprite->core) == nullptr) {

		SetLastError("Spriteのハンドルが不正です。");
		return CoreResult_InvalidHandle;

	}
	if (values == nullptr || vectorCount == 0 || vectorCount > SpriteShaderVectorCount ||
	    !std::all_of(values, values + static_cast<size_t>(vectorCount) * 4, [](float value) { return std::isfinite(value); })) {

		SetLastError("Spriteのシェーダーへ渡す値には、有限なfloat4を1個から8個まで指定してください。");
		return CoreResult_InvalidArgument;

	}
	try {

		sprite->core->Rendering().SetSpriteShaderParameters(sprite->id, values, vectorCount);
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

			sprite->core->Rendering().DestroySprite(sprite->id);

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
		font->id = core->Rendering().CreateFontResource(*fontData);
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

			font->core->Rendering().DestroyFont(font->id);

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
		text->id = core->Rendering().CreateText(font->id, textUtf8, *textData);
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

		text->core->Rendering().SetTextContent(text->id, textUtf8);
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

		text->core->Rendering().SetTextData(text->id, *textData);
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

			text->core->Rendering().DestroyText(text->id);

		} catch (...) {

		}

	}
	delete text;

}
