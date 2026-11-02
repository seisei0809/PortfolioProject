#pragma once

#include "GameTypes.h"

/// <summary>
/// SdfGlyphで受け渡すDataをまとめる構造体。
/// </summary>
struct SdfGlyph {

	// code Pointを保持する。
	std::uint32_t codePoint = 0;
	// uv Leftを保持する。
	float uvLeft = 0.0f;
	// uv Topを保持する。
	float uvTop = 0.0f;
	// uv Rightを保持する。
	float uvRight = 0.0f;
	// uv Bottomを保持する。
	float uvBottom = 0.0f;
	// offset Xを保持する。
	float offsetX = 0.0f;
	// offset Yを保持する。
	float offsetY = 0.0f;
	// widthを保持する。
	float width = 0.0f;
	// heightを保持する。
	float height = 0.0f;
	// advance Xを保持する。
	float advanceX = 0.0f;

};

/// <summary>
/// SdfFontで受け渡すDataをまとめる構造体。
/// </summary>
struct SdfFont {

	// atlas Imageを保持する。
	ImageData atlasImage;
	// glyphsを保持する。
	std::unordered_map<std::uint32_t, SdfGlyph> glyphs;
	// kerning Pairsを保持する。
	std::unordered_map<std::uint64_t, float> kerningPairs;
	// source Pixel Heightを保持する。
	float sourcePixelHeight = 0.0f;
	// ascentを保持する。
	float ascent = 0.0f;
	// line Heightを保持する。
	float lineHeight = 0.0f;
	/// <summary>
	/// Glyphを検索する。
	/// </summary>
	/// <param name="codePoint">Unicodeのコードポイント</param>
	/// <returns>検索したGlyphを返す。</returns>
	const SdfGlyph *FindGlyph(std::uint32_t codePoint) const;
	/// <summary>
	/// Kerningを取得する。
	/// </summary>
	/// <param name="leftCodePoint">Kerning Pair左側のUnicodeのコードポイント</param>
	/// <param name="rightCodePoint">Kerning Pair右側のUnicodeのコードポイント</param>
	/// <returns>Kerningの現在値を返す。</returns>
	float GetKerning(std::uint32_t leftCodePoint, std::uint32_t rightCodePoint) const;

};

/// <summary>
/// Byte列からUTF-8文字列を読み取り、読取Cursorを次の位置へ進める。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>DecodeしたUtf8 Stringを返す。</returns>
std::u32string DecodeUtf8String(const std::string &text);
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
SdfFont CreateSdfFont(const std::filesystem::path &fontPath, float sourcePixelHeight,
                      const std::string &registeredCharacters, UINT atlasWidth, UINT atlasHeight, UINT glyphPadding);
