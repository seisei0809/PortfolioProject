#include "pch.h"

#include "BitmapFont.h"
#include "FileLoader.h"

#define STBTT_STATIC
#define STB_TRUETYPE_IMPLEMENTATION
#include "ThirdParty/Stb/stb_truetype.h"

namespace{

constexpr std::uint32_t ReplacementCodePoint = '?';
constexpr std::uint32_t FirstAsciiCodePoint = 32;
constexpr std::uint32_t LastAsciiCodePoint = 126;

std::uint64_t MakeKerningKey(
	std::uint32_t leftCodePoint,
	std::uint32_t rightCodePoint){

	return
		(static_cast<std::uint64_t>(leftCodePoint) << 32) |
		static_cast<std::uint64_t>(rightCodePoint);

}

std::vector<int> CollectCodePoints(const std::string& registeredCharacters){

	std::vector<int> codePoints;
	codePoints.reserve(
		static_cast<size_t>(LastAsciiCodePoint - FirstAsciiCodePoint + 1) +
		registeredCharacters.size());

	for (std::uint32_t codePoint = FirstAsciiCodePoint;
		codePoint <= LastAsciiCodePoint;
		++codePoint){

		codePoints.push_back(static_cast<int>(codePoint));

	}

	for (const char32_t codePoint : DecodeUtf8String(registeredCharacters)){

		if (codePoint != U'\r' && codePoint != U'\n'){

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

const BitmapGlyph* BitmapFont::FindGlyph(std::uint32_t codePoint) const{

	const auto glyphIterator = glyphs.find(codePoint);
	if (glyphIterator != glyphs.end()){

		return &glyphIterator->second;

	}

	const auto replacementIterator = glyphs.find(ReplacementCodePoint);
	return replacementIterator != glyphs.end()
		? &replacementIterator->second
		: nullptr;

}

float BitmapFont::GetKerning(
	std::uint32_t leftCodePoint,
	std::uint32_t rightCodePoint) const{

	const auto kerningIterator = kerningPairs.find(
		MakeKerningKey(leftCodePoint, rightCodePoint));
	return kerningIterator != kerningPairs.end()
		? kerningIterator->second
		: 0.0f;

}

std::u32string DecodeUtf8String(const std::string& text){

	if (text.empty()){

		return {};

	}
	if (text.size() > static_cast<size_t>(std::numeric_limits<int>::max())){

		throw std::runtime_error("UTF-8 text is too long.");

	}

	const int sourceLength = static_cast<int>(text.size());
	const int wideLength = MultiByteToWideChar(
		CP_UTF8,
		MB_ERR_INVALID_CHARS,
		text.data(),
		sourceLength,
		nullptr,
		0);
	if (wideLength == 0){

		throw std::runtime_error("UTF-8 text conversion failed.");

	}

	std::wstring wideText;
	wideText.resize(static_cast<size_t>(wideLength));
	if (MultiByteToWideChar(
		CP_UTF8,
		MB_ERR_INVALID_CHARS,
		text.data(),
		sourceLength,
		wideText.data(),
		wideLength) == 0){

		throw std::runtime_error("UTF-8 text conversion failed.");

	}

	std::u32string codePoints;
	codePoints.reserve(wideText.size());
	for (size_t characterIndex = 0;
		characterIndex < wideText.size();
		++characterIndex){

		const std::uint32_t firstUnit =
			static_cast<std::uint16_t>(wideText[characterIndex]);
		if (firstUnit >= 0xD800 && firstUnit <= 0xDBFF){

			if (characterIndex + 1 >= wideText.size()){

				throw std::runtime_error("UTF-8 surrogate pair is incomplete.");

			}

			const std::uint32_t secondUnit =
				static_cast<std::uint16_t>(wideText[++characterIndex]);
			if (secondUnit < 0xDC00 || secondUnit > 0xDFFF){

				throw std::runtime_error("UTF-8 surrogate pair is invalid.");

			}

			const std::uint32_t codePoint =
				0x10000 +
				((firstUnit - 0xD800) << 10) +
				(secondUnit - 0xDC00);
			codePoints.push_back(static_cast<char32_t>(codePoint));

		}
		else if (firstUnit >= 0xDC00 && firstUnit <= 0xDFFF){

			throw std::runtime_error("UTF-8 surrogate pair is invalid.");

		}
		else{

			codePoints.push_back(static_cast<char32_t>(firstUnit));

		}

	}

	return codePoints;

}

BitmapFont CreateBitmapFont(
	const std::filesystem::path& fontPath,
	float pixelHeight,
	const std::string& registeredCharacters,
	UINT atlasWidth,
	UINT atlasHeight){

	if (pixelHeight <= 0.0f || atlasWidth == 0 || atlasHeight == 0){

		throw std::runtime_error("Bitmap font settings are invalid.");

	}

	const std::vector<std::uint8_t> fontFile = FileLoader::LoadBinaryFile(fontPath);
	const int fontOffset = stbtt_GetFontOffsetForIndex(fontFile.data(), 0);
	if (fontOffset < 0){

		throw std::runtime_error("TrueType font index was not found: " + fontPath.string());

	}

	stbtt_fontinfo fontInfo{};
	if (stbtt_InitFont(&fontInfo, fontFile.data(), fontOffset) == 0){

		throw std::runtime_error("TrueType font initialization failed: " + fontPath.string());

	}

	std::vector<int> codePoints = CollectCodePoints(registeredCharacters);
	std::vector<stbtt_packedchar> packedCharacters(codePoints.size());
	std::vector<std::uint8_t> atlasAlpha(
		static_cast<size_t>(atlasWidth) * static_cast<size_t>(atlasHeight),
		0);

	stbtt_pack_context packContext{};
	if (stbtt_PackBegin(
		&packContext,
		atlasAlpha.data(),
		static_cast<int>(atlasWidth),
		static_cast<int>(atlasHeight),
		0,
		1,
		nullptr) == 0){

		throw std::runtime_error("Bitmap font atlas initialization failed.");

	}

	stbtt_PackSetOversampling(&packContext, 2, 2);
	stbtt_pack_range packRange{};
	packRange.font_size = pixelHeight;
	packRange.first_unicode_codepoint_in_range = 0;
	packRange.array_of_unicode_codepoints = codePoints.data();
	packRange.num_chars = static_cast<int>(codePoints.size());
	packRange.chardata_for_range = packedCharacters.data();

	const int packResult = stbtt_PackFontRanges(
		&packContext,
		fontFile.data(),
		0,
		&packRange,
		1);
	stbtt_PackEnd(&packContext);
	if (packResult == 0){

		throw std::runtime_error("Bitmap font atlas is too small.");

	}

	BitmapFont font;
	font.pixelHeight = pixelHeight;
	font.atlasImage.width = atlasWidth;
	font.atlasImage.height = atlasHeight;
	font.atlasImage.pixels.resize(
		static_cast<size_t>(atlasWidth) * static_cast<size_t>(atlasHeight) * 4);

	for (size_t pixelIndex = 0; pixelIndex < atlasAlpha.size(); ++pixelIndex){

		const size_t destinationIndex = pixelIndex * 4;
		font.atlasImage.pixels[destinationIndex + 0] = 255;
		font.atlasImage.pixels[destinationIndex + 1] = 255;
		font.atlasImage.pixels[destinationIndex + 2] = 255;
		font.atlasImage.pixels[destinationIndex + 3] = atlasAlpha[pixelIndex];

	}

	int ascent = 0;
	int descent = 0;
	int lineGap = 0;
	stbtt_GetFontVMetrics(&fontInfo, &ascent, &descent, &lineGap);
	const float fontScale = stbtt_ScaleForPixelHeight(&fontInfo, pixelHeight);
	font.ascent = static_cast<float>(ascent) * fontScale;
	font.lineHeight = static_cast<float>(ascent - descent + lineGap) * fontScale;

	font.glyphs.reserve(codePoints.size());
	for (size_t glyphIndex = 0; glyphIndex < codePoints.size(); ++glyphIndex){

		const stbtt_packedchar& packedCharacter = packedCharacters[glyphIndex];
		BitmapGlyph glyph;
		glyph.codePoint = static_cast<std::uint32_t>(codePoints[glyphIndex]);
		glyph.uvLeft = static_cast<float>(packedCharacter.x0) / static_cast<float>(atlasWidth);
		glyph.uvTop = static_cast<float>(packedCharacter.y0) / static_cast<float>(atlasHeight);
		glyph.uvRight = static_cast<float>(packedCharacter.x1) / static_cast<float>(atlasWidth);
		glyph.uvBottom = static_cast<float>(packedCharacter.y1) / static_cast<float>(atlasHeight);
		glyph.offsetX = packedCharacter.xoff;
		glyph.offsetY = packedCharacter.yoff;
		glyph.width = packedCharacter.xoff2 - packedCharacter.xoff;
		glyph.height = packedCharacter.yoff2 - packedCharacter.yoff;
		glyph.advanceX = packedCharacter.xadvance;
		font.glyphs.emplace(glyph.codePoint, glyph);

	}

	for (const int leftCodePoint : codePoints){

		for (const int rightCodePoint : codePoints){

			const int kerningUnits = stbtt_GetCodepointKernAdvance(
				&fontInfo,
				leftCodePoint,
				rightCodePoint);
			if (kerningUnits != 0){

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
