#pragma once

#include "GameTypes.h"

struct SdfGlyph{

	std::uint32_t codePoint = 0;
	float uvLeft = 0.0f;
	float uvTop = 0.0f;
	float uvRight = 0.0f;
	float uvBottom = 0.0f;
	float offsetX = 0.0f;
	float offsetY = 0.0f;
	float width = 0.0f;
	float height = 0.0f;
	float advanceX = 0.0f;

};

struct SdfFont{

	ImageData atlasImage;
	std::unordered_map<std::uint32_t, SdfGlyph> glyphs;
	std::unordered_map<std::uint64_t, float> kerningPairs;
	float sourcePixelHeight = 0.0f;
	float ascent = 0.0f;
	float lineHeight = 0.0f;

	const SdfGlyph* FindGlyph(std::uint32_t codePoint) const;

	float GetKerning(std::uint32_t leftCodePoint, std::uint32_t rightCodePoint) const;

};

std::u32string DecodeUtf8String(const std::string& text);

SdfFont CreateSdfFont(
	const std::filesystem::path& fontPath,
	float sourcePixelHeight,
	const std::string& registeredCharacters,
	UINT atlasWidth,
	UINT atlasHeight,
	UINT glyphPadding);
