#pragma once

#include "MaterialTypes.h"

/// <summary>
/// Atlasの中の1文字の位置と、描く時の大きさ・送り幅。
/// </summary>
struct SdfGlyph {

	// 文字のUnicodeの番号。
	std::uint32_t codePoint = 0;
	// Atlasでの左端のU。
	float uvLeft = 0.0f;
	// Atlasでの上端のV。
	float uvTop = 0.0f;
	// Atlasでの右端のU。
	float uvRight = 0.0f;
	// Atlasでの下端のV。
	float uvBottom = 0.0f;
	// 文字の基準点から字形の左端までの距離（pixel）。
	float offsetX = 0.0f;
	// 基準線から字形の上端までの距離（pixel、下向きが正）。
	float offsetY = 0.0f;
	// 字形の幅（pixel）。
	float width = 0.0f;
	// 字形の高さ（pixel）。
	float height = 0.0f;
	// 次の文字までの送り幅（pixel）。
	float advanceX = 0.0f;

};

/// <summary>
/// 文字の形をSDFで詰めたAtlasと、文字ごとの字形・詰めの量。
/// </summary>
struct SdfFont {

	// 全字形のSDFを詰めたAtlas（RGBA8、白とAlpha）。
	ImageData atlasImage;
	// 文字の番号ごとの字形。
	std::unordered_map<std::uint32_t, SdfGlyph> glyphs;
	// 左右の文字の組ごとの詰めの量（pixel）。
	std::unordered_map<std::uint64_t, float> kerningPairs;
	// SDFを作った時の文字の高さ（pixel）。描く大きさとの比で拡大縮小する。
	float sourcePixelHeight = 0.0f;
	// 基準線から上端までの高さ（pixel）。
	float ascent = 0.0f;
	// 行の間隔（pixel）。
	float lineHeight = 0.0f;
	/// <summary>
	/// Glyphを検索する。
	/// </summary>
	/// <param name="codePoint">Unicodeのコードポイント</param>
	/// <returns>検索したGlyphを返す。</returns>
	const SdfGlyph *FindGlyph(std::uint32_t codePoint) const;
	/// <summary>
	/// 2文字の間の詰め幅を返す。
	/// </summary>
	/// <param name="leftCodePoint">Kerning Pair左側のUnicodeのコードポイント</param>
	/// <param name="rightCodePoint">Kerning Pair右側のUnicodeのコードポイント</param>
	/// <returns>Kerningの現在値を返す。</returns>
	float GetKerning(std::uint32_t leftCodePoint, std::uint32_t rightCodePoint) const;

};

/// <summary>
/// Byte列からUTF-8文字列を読み取り、読取Cursorを次の位置へ進める。
/// </summary>
/// <param name="text">変換するUTF-8の文字列</param>
/// <returns>DecodeしたUtf8 Stringを返す。</returns>
std::u32string DecodeUtf8String(const std::string &text);
/// <summary>
/// TTFから、指定の文字をSigned Distance FieldのAtlasへ描いたFontを作る。
/// </summary>
/// <param name="fontPath">FontのLogical Asset Path</param>
/// <param name="sourcePixelHeight">SDF生成元Glyphの高さ（pixel）</param>
/// <param name="registeredCharacters">SDF Atlasへ登録する文字集合</param>
/// <param name="atlasWidth">SDF Font Atlasの幅（pixel）</param>
/// <param name="atlasHeight">SDF Font Atlasの高さ（pixel）</param>
/// <param name="glyphPadding">SDF Glyph間のPadding（pixel）</param>
/// <returns>読み込んだFont</returns>
SdfFont CreateSdfFont(const std::filesystem::path &fontPath, float sourcePixelHeight,
                      const std::string &registeredCharacters, UINT atlasWidth, UINT atlasHeight, UINT glyphPadding);
