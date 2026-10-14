#include "pch.h"

#include "SdfFont.h"
#include "CoreUtilities.h"
#include "FileLoader.h"

namespace {

// Replacement Code Pointを保持する。
constexpr std::uint32_t ReplacementCodePoint = '?';
// Sdf On Edge Valueを保持する。
constexpr std::uint8_t SdfOnEdgeValue = 128;
// Atlas Borderを保持する。
constexpr UINT AtlasBorder = 1;

/// <summary>
/// 左右Unicode Code Pointを1つのKerning Map KeyへPackする。
/// </summary>
/// <param name="leftCodePoint">Kerning Pair左側のUnicode Code Point</param>
/// <param name="rightCodePoint">Kerning Pair右側のUnicode Code Point</param>
/// <returns>生成したKerning Keyを返す。</returns>
std::uint64_t MakeKerningKey(
	std::uint32_t leftCodePoint,
	std::uint32_t rightCodePoint) {

	return
		(static_cast<std::uint64_t>(leftCodePoint) << 32) |
		static_cast<std::uint64_t>(rightCodePoint);

}

/// <summary>
/// Code Pointsを収集する。
/// </summary>
/// <param name="registeredCharacters">SDF Atlasへ登録する文字集合</param>
/// <returns>収集したCode Pointsを返す。</returns>
std::vector<int> CollectCodePoints(const std::string& registeredCharacters) {

	std::vector<int> codePoints;
	codePoints.reserve(registeredCharacters.size());

	for (const char32_t codePoint : DecodeUtf8String(registeredCharacters)) {

		if (codePoint != U'\r' && codePoint != U'\n') {

			codePoints.push_back(static_cast<int>(codePoint));

		}

	}

	std::sort(codePoints.begin(), codePoints.end());
	codePoints.erase(
		std::unique(codePoints.begin(), codePoints.end()),
		codePoints.end());
	return codePoints;

}

}

/// <summary>
/// Glyphを検索する。
/// </summary>
/// <param name="codePoint">Unicode Code Point</param>
/// <returns>検索したGlyphを返す。</returns>
const SdfGlyph* SdfFont::FindGlyph(std::uint32_t codePoint) const{

	const auto glyphIterator = glyphs.find(codePoint);
	if (glyphIterator != glyphs.end()) {

		return &glyphIterator->second;

	}

	const auto replacementIterator = glyphs.find(ReplacementCodePoint);
	return replacementIterator != glyphs.end()
		? &replacementIterator->second
		: nullptr;

}

/// <summary>
/// Kerningを取得する。
/// </summary>
/// <param name="leftCodePoint">Kerning Pair左側のUnicode Code Point</param>
/// <param name="rightCodePoint">Kerning Pair右側のUnicode Code Point</param>
/// <returns>Kerningの現在値を返す。</returns>
float SdfFont::GetKerning(
	std::uint32_t leftCodePoint,
	std::uint32_t rightCodePoint) const{

	const auto kerningIterator = kerningPairs.find(
		MakeKerningKey(leftCodePoint, rightCodePoint));
	return kerningIterator != kerningPairs.end()
		? kerningIterator->second
		: 0.0f;

}

/// <summary>
/// Byte列からUTF-8文字列を読み取り、読取Cursorを次の位置へ進める。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>DecodeしたUtf8 Stringを返す。</returns>
std::u32string DecodeUtf8String(const std::string& text) {

	return CoreUtilities::Utf8ToUtf32(text);

}

/// <summary>
/// Sdf Fontを生成する。
/// </summary>
/// <param name="fontPath">FontのLogical Asset Path</param>
/// <param name="sourcePixelHeight">SDF生成元Glyphの高さ（pixel）</param>
/// <param name="registeredCharacters">SDF Atlasへ登録する文字集合</param>
/// <param name="atlasWidth">SDF Font Atlasの幅（pixel）</param>
/// <param name="atlasHeight">SDF Font Atlasの高さ（pixel）</param>
/// <param name="glyphPadding">SDF Glyph間のPadding（pixel）</param>
/// <returns>生成したSdf Fontを返す。</returns>
SdfFont CreateSdfFont(
	const std::filesystem::path& fontPath,
	float sourcePixelHeight,
	const std::string& registeredCharacters,
	UINT atlasWidth,
	UINT atlasHeight,
	UINT glyphPadding) {

	if (sourcePixelHeight <= 0.0f ||
		atlasWidth <= AtlasBorder * 2 ||
		atlasHeight <= AtlasBorder * 2 ||
		glyphPadding == 0 ||
		glyphPadding > static_cast<UINT>(std::numeric_limits<int>::max())) {

		throw std::runtime_error("SDF font settings are invalid.");

	}

	const std::vector<std::uint8_t> fontFile = FileLoader::LoadBinaryFile(fontPath);
	const int fontOffset = stbtt_GetFontOffsetForIndex(fontFile.data(), 0);
	if (fontOffset < 0) {

		throw std::runtime_error("TrueType font index was not found: " + CoreUtilities::PathToUtf8(fontPath));

	}

	stbtt_fontinfo fontInfo{};
	if (stbtt_InitFont(&fontInfo, fontFile.data(), fontOffset) == 0) {

		throw std::runtime_error("TrueType font initialization failed: " + CoreUtilities::PathToUtf8(fontPath));

	}

	std::vector<int> codePoints = CollectCodePoints(registeredCharacters);
	if (codePoints.empty()) {

		throw std::runtime_error("SDF font has no registered characters.");

	}

	std::vector<std::uint8_t> atlasAlpha(
		static_cast<size_t>(atlasWidth) * static_cast<size_t>(atlasHeight),
		0);

	SdfFont font;
	font.sourcePixelHeight = sourcePixelHeight;
	font.atlasImage.width = atlasWidth;
	font.atlasImage.height = atlasHeight;

	int ascent = 0;
	int descent = 0;
	int lineGap = 0;
	stbtt_GetFontVMetrics(&fontInfo, &ascent, &descent, &lineGap);
	const float fontScale = stbtt_ScaleForPixelHeight(&fontInfo, sourcePixelHeight);
	font.ascent = static_cast<float>(ascent) * fontScale;
	font.lineHeight = static_cast<float>(ascent - descent + lineGap) * fontScale;

	UINT atlasX = AtlasBorder;
	UINT atlasY = AtlasBorder;
	UINT rowHeight = 0;
	const float pixelDistanceScale =
		static_cast<float>(SdfOnEdgeValue) / static_cast<float>(glyphPadding);
	font.glyphs.reserve(codePoints.size());
	for (const int codePoint : codePoints) {

		int advanceWidth = 0;
		stbtt_GetCodepointHMetrics(
			&fontInfo,
			codePoint,
			&advanceWidth,
			nullptr);

		SdfGlyph glyph;
		glyph.codePoint = static_cast<std::uint32_t>(codePoint);
		glyph.advanceX = static_cast<float>(advanceWidth) * fontScale;

		int glyphWidth = 0;
		int glyphHeight = 0;
		int glyphOffsetX = 0;
		int glyphOffsetY = 0;
		unsigned char* glyphSdf = stbtt_GetCodepointSDF(
			&fontInfo,
			fontScale,
			codePoint,
			static_cast<int>(glyphPadding),
			SdfOnEdgeValue,
			pixelDistanceScale,
			&glyphWidth,
			&glyphHeight,
			&glyphOffsetX,
			&glyphOffsetY);

		if (glyphSdf != nullptr && glyphWidth > 0 && glyphHeight > 0) {

			const UINT unsignedGlyphWidth = static_cast<UINT>(glyphWidth);
			const UINT unsignedGlyphHeight = static_cast<UINT>(glyphHeight);
			if (unsignedGlyphWidth + AtlasBorder * 2 > atlasWidth) {

				stbtt_FreeSDF(glyphSdf, nullptr);
				throw std::runtime_error("SDF glyph is wider than the font atlas.");

			}
			if (atlasX + unsignedGlyphWidth + AtlasBorder > atlasWidth) {

				atlasX = AtlasBorder;
				atlasY += rowHeight + AtlasBorder;
				rowHeight = 0;

			}
			if (atlasY + unsignedGlyphHeight + AtlasBorder > atlasHeight) {

				stbtt_FreeSDF(glyphSdf, nullptr);
				throw std::runtime_error("SDF font atlas is too small.");

			}

			for (UINT row = 0; row < unsignedGlyphHeight; ++row) {

				const size_t destinationIndex =
					static_cast<size_t>(atlasY + row) * atlasWidth + atlasX;
				const size_t sourceIndex = static_cast<size_t>(row) * unsignedGlyphWidth;
				std::memcpy(
					atlasAlpha.data() + destinationIndex,
					glyphSdf + sourceIndex,
					unsignedGlyphWidth);

			}

			glyph.uvLeft = static_cast<float>(atlasX) / static_cast<float>(atlasWidth);
			glyph.uvTop = static_cast<float>(atlasY) / static_cast<float>(atlasHeight);
			glyph.uvRight =
				static_cast<float>(atlasX + unsignedGlyphWidth) /
				static_cast<float>(atlasWidth);
			glyph.uvBottom =
				static_cast<float>(atlasY + unsignedGlyphHeight) /
				static_cast<float>(atlasHeight);
			glyph.offsetX = static_cast<float>(glyphOffsetX);
			glyph.offsetY = static_cast<float>(glyphOffsetY);
			glyph.width = static_cast<float>(glyphWidth);
			glyph.height = static_cast<float>(glyphHeight);

			atlasX += unsignedGlyphWidth + AtlasBorder;
			rowHeight = std::max(rowHeight, unsignedGlyphHeight);

		}

		if (glyphSdf != nullptr) {

			stbtt_FreeSDF(glyphSdf, nullptr);

		}
		font.glyphs.emplace(glyph.codePoint, glyph);

	}

	font.atlasImage.pixels.resize(
		static_cast<size_t>(atlasWidth) * static_cast<size_t>(atlasHeight) * 4);
	for (size_t pixelIndex = 0; pixelIndex < atlasAlpha.size(); ++pixelIndex) {

		const size_t destinationIndex = pixelIndex * 4;
		font.atlasImage.pixels[destinationIndex + 0] = 255;
		font.atlasImage.pixels[destinationIndex + 1] = 255;
		font.atlasImage.pixels[destinationIndex + 2] = 255;
		font.atlasImage.pixels[destinationIndex + 3] = atlasAlpha[pixelIndex];

	}

	for (const int leftCodePoint : codePoints) {

		for (const int rightCodePoint : codePoints) {

			const int kerningUnits = stbtt_GetCodepointKernAdvance(
				&fontInfo,
				leftCodePoint,
				rightCodePoint);
			if (kerningUnits != 0) {

				font.kerningPairs.emplace(
					MakeKerningKey(
						static_cast<std::uint32_t>(leftCodePoint),
						static_cast<std::uint32_t>(rightCodePoint)),
					static_cast<float>(kerningUnits) * fontScale);

			}

		}

	}

	return font;

}
