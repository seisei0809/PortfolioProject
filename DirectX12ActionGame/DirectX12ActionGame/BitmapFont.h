#pragma once

#include "GameTypes.h"

#include <cstdint>
#include <filesystem>
#include <string>
#include <unordered_map>

struct BitmapGlyph{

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

struct BitmapFont{

	ImageData atlasImage;
	std::unordered_map<std::uint32_t, BitmapGlyph> glyphs;
	std::unordered_map<std::uint64_t, float> kerningPairs;
	float pixelHeight = 0.0f;
	float ascent = 0.0f;
	float lineHeight = 0.0f;

	const BitmapGlyph* FindGlyph(std::uint32_t codePoint) const;

	float GetKerning(std::uint32_t leftCodePoint, std::uint32_t rightCodePoint) const;

};

std::u32string DecodeUtf8String(const std::string& text);

BitmapFont CreateBitmapFont(
	const std::filesystem::path& fontPath,
	float pixelHeight,
	const std::string& registeredCharacters,
	UINT atlasWidth,
	UINT atlasHeight);
