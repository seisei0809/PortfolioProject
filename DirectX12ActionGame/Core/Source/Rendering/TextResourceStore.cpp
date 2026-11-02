#include "pch.h"
#include "TextResourceStore.h"

#include "SpriteRenderer.h"

/// <summary>
/// Textを生成する。
/// </summary>
/// <param name="textId">生成するTextのRuntime ID</param>
/// <param name="fontId">対象FontのRuntime ID</param>
/// <param name="text">設定または変換する文字列</param>
/// <param name="textData">Textへ適用する描画Data</param>
/// <returns>生成したTextを返す。</returns>
std::uint64_t TextResourceStore::CreateText(std::uint64_t textId, std::uint64_t fontId, std::string_view text,
                                            const CoreTextData &textData) {

	ValidateTextData(textData);
	const RuntimeFont &font = FindRuntimeFont(fontId);
	RuntimeText runtimeText;
	runtimeText.id = textId;
	runtimeText.font = font.font;
	runtimeText.fontTextureIndex = font.textureIndex;
	runtimeText.text = text;
	runtimeText.data = textData;

	m_runtimeTexts.push_back(std::move(runtimeText));
	return textId;

}

/// <summary>
/// Text Contentを設定する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
/// <param name="text">設定または変換する文字列</param>
void TextResourceStore::SetTextContent(std::uint64_t textId, std::string_view text) {

	FindRuntimeText(textId).text = text;

}

/// <summary>
/// Text Dataを設定する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
/// <param name="textData">Textへ適用する描画Data</param>
void TextResourceStore::SetTextData(std::uint64_t textId, const CoreTextData &textData) {

	ValidateTextData(textData);
	FindRuntimeText(textId).data = textData;

}

/// <summary>
/// Textを破棄する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
void TextResourceStore::DestroyText(std::uint64_t textId) {

	const auto iterator = std::find_if(m_runtimeTexts.begin(), m_runtimeTexts.end(), [textId](const RuntimeText &text) {

		return text.id == textId;

	});
	if (iterator == m_runtimeTexts.end()) {

		throw std::runtime_error("テキストのリソースが見つかりません。");

	}
	m_runtimeTexts.erase(iterator);

}

/// <summary>
/// Runtime Fontを検索する。
/// </summary>
/// <param name="fontId">対象FontのRuntime ID</param>
/// <returns>検索したRuntime Fontを返す。</returns>
const TextResourceStore::RuntimeFont &TextResourceStore::FindRuntimeFont(std::uint64_t fontId) const {

	const auto iterator = std::find_if(m_runtimeFonts.begin(), m_runtimeFonts.end(),
	                                   [fontId](const RuntimeFont &font) { return font.id == fontId; });
	if (iterator == m_runtimeFonts.end()) {

		throw std::runtime_error("フォントのリソースが見つかりません。");

	}
	return *iterator;

}

/// <summary>
/// Runtime Textを検索する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
/// <returns>検索したRuntime Textを返す。</returns>
TextResourceStore::RuntimeText &TextResourceStore::FindRuntimeText(std::uint64_t textId) {

	const auto iterator = std::find_if(m_runtimeTexts.begin(), m_runtimeTexts.end(),
	                                   [textId](const RuntimeText &text) { return text.id == textId; });
	if (iterator == m_runtimeTexts.end()) {

		throw std::runtime_error("テキストのリソースが見つかりません。");

	}
	return *iterator;

}

/// <summary>
/// Text Dataを検証する。
/// </summary>
/// <param name="textData">Textへ適用する描画Data</param>
void TextResourceStore::ValidateTextData(const CoreTextData &textData) {

	const std::array<float, 8> values = {textData.position[0], textData.position[1], textData.color[0],
	                                     textData.color[1],    textData.color[2],    textData.color[3],
	                                     textData.fontSize,    textData.layer};
	if (std::any_of(values.begin(), values.end(),
	                [](float value) {

		                return !std::isfinite(value);

	                }) ||
	    textData.fontSize <= 0.0f || textData.alignment < CoreTextHorizontalAlignment_Left ||
	    textData.alignment > CoreTextHorizontalAlignment_Right) {

		throw std::invalid_argument("テキストの設定が不正です。");

	}

}

/// <summary>
/// 子Textの参照が無いことを検証して、破棄対象のAtlasを取得する。
/// </summary>
/// <param name="fontId">破棄するFontのID</param>
/// <returns>GPU側で解放するTexture Index</returns>
UINT TextResourceStore::FontTextureForRemoval(std::uint64_t fontId) const {

	// TextはFontのAtlas Descriptorを直接参照するため、先に子Textが破棄されていることを要求する。
	const auto iterator = std::find_if(m_runtimeFonts.begin(), m_runtimeFonts.end(), [fontId](const RuntimeFont &font) {

		return font.id == fontId;

	});
	if (iterator == m_runtimeFonts.end()) {

		throw std::runtime_error("フォントのリソースが見つかりません。");

	}
	const UINT textureIndex = iterator->textureIndex;
	const bool referencedByText =
	    std::any_of(m_runtimeTexts.begin(), m_runtimeTexts.end(), [textureIndex](const RuntimeText &text) {

		    return text.fontTextureIndex == textureIndex;

	    });
	if (referencedByText) {

		throw std::runtime_error("フォントのリソースはまだTextから参照されています。");

	}

	return textureIndex;

}

/// <summary>
/// 準備済みFontとAtlasの対応を登録する。
/// </summary>
/// <param name="id">Rendererが割り当てたID</param>
/// <param name="font">文字配置とAtlasのCPU Data</param>
/// <param name="textureIndex">GPU AtlasのIndex</param>
void TextResourceStore::AddFont(std::uint64_t id, std::shared_ptr<const SdfFont> font, UINT textureIndex) {

	m_runtimeFonts.push_back({id, std::move(font), textureIndex});

}
/// <summary>
/// GPU待ちが終わったFontのCPU参照を解除する。
/// </summary>
/// <param name="fontId">破棄するFontのID</param>
void TextResourceStore::RemoveFont(std::uint64_t fontId) {

	std::erase_if(m_runtimeFonts, [fontId](const RuntimeFont &font) { return font.id == fontId; });

}

/// <summary>
/// 有効なTextを文字描画の共通Batchへ追加する。
/// </summary>
/// <param name="renderer">今Frameの文字Batchを受け付ける描画先</param>
void TextResourceStore::AppendDraws(SpriteRenderer &renderer) const {

	for (const RuntimeText &runtimeText : m_runtimeTexts) {

		if (runtimeText.data.visible == 0 || runtimeText.font == nullptr ||
		    runtimeText.fontTextureIndex == InvalidTextureIndex) {

			continue;

		}
		TextDrawData text;
		text.text = runtimeText.text;
		text.position = {runtimeText.data.position[0], runtimeText.data.position[1]};
		text.color = {runtimeText.data.color[0], runtimeText.data.color[1], runtimeText.data.color[2],
		              runtimeText.data.color[3]};
		text.fontSize = runtimeText.data.fontSize;
		text.layer = runtimeText.data.layer;
		text.alignment = static_cast<TextHorizontalAlignment>(runtimeText.data.alignment);
		renderer.DrawText(*runtimeText.font, runtimeText.fontTextureIndex, text);

	}

}
