#include "pch.h"

#include "SdfFont.h"
#include "CoreUtilities.h"
#include "FileLoader.h"

namespace {

// 登録していない文字の代わりに描く文字。
constexpr std::uint32_t ReplacementCodePoint = '?';
// SDFで字形の輪郭にあたる値。
constexpr std::uint8_t SdfOnEdgeValue = 128;
// Atlasの外周と字形の間に空ける幅（pixel）。
constexpr UINT AtlasBorder = 1;

/// <summary>
/// 左右Unicodeのコードポイントを1つのKerning Map KeyへPackする。
/// </summary>
/// <param name="leftCodePoint">Kerning Pair左側のUnicodeのコードポイント</param>
/// <param name="rightCodePoint">Kerning Pair右側のUnicodeのコードポイント</param>
/// <returns>生成したKerning Keyを返す。</returns>
std::uint64_t MakeKerningKey(std::uint32_t leftCodePoint, std::uint32_t rightCodePoint) {

	return (static_cast<std::uint64_t>(leftCodePoint) << 32) | static_cast<std::uint64_t>(rightCodePoint);

}

/// <summary>
/// 登録する文字の一覧を、重複なく文字コードへ変換する。
/// </summary>
/// <param name="registeredCharacters">SDF Atlasへ登録する文字集合</param>
/// <returns>収集したCode Pointsを返す。</returns>
std::vector<int> CollectCodePoints(const std::string &registeredCharacters) {

	std::vector<int> codePoints;
	codePoints.reserve(registeredCharacters.size());

	for (const char32_t codePoint : DecodeUtf8String(registeredCharacters)) {

		if (codePoint != U'\r' && codePoint != U'\n') {

			codePoints.push_back(static_cast<int>(codePoint));

		}

	}

	std::sort(codePoints.begin(), codePoints.end());
	codePoints.erase(std::unique(codePoints.begin(), codePoints.end()), codePoints.end());
	return codePoints;

}

/// <summary>
/// 字形を左上から行ごとに詰めて置く、SDFの濃さだけのAtlas。字形の間と外周にはAtlasBorderだけ空ける。
/// </summary>
struct SdfAtlasPacker {

	// Atlasの幅（pixel）を保持する。
	UINT width = 0;
	// Atlasの高さ（pixel）を保持する。
	UINT height = 0;
	// 次の字形を置く左端を保持する。
	UINT x = AtlasBorder;
	// 今の行の上端を保持する。
	UINT y = AtlasBorder;
	// 今の行で一番高い字形の高さを保持する。
	UINT rowHeight = 0;
	// 画素ごとのSDFの濃さを保持する。
	std::vector<std::uint8_t> alpha;

};

/// <summary>
/// stbttが確保したSDFの画像を解放するDeleter。
/// </summary>
struct SdfBitmapReleaser {

	/// <summary>
	/// SDFの画像を解放する。
	/// </summary>
	/// <param name="bitmap">解放する画像</param>
	void operator()(unsigned char *bitmap) const noexcept {

		stbtt_FreeSDF(bitmap, nullptr);

	}

};

/// <summary>
/// 字形のSDFをAtlasの次の位置へ写し、AtlasでのUVをglyphへ書き込む。行に入らなければ次の行へ移る。
/// </summary>
/// <param name="packer">置く先のAtlas</param>
/// <param name="sdf">字形のSDF</param>
/// <param name="width">字形の幅（pixel）</param>
/// <param name="height">字形の高さ（pixel）</param>
/// <param name="glyph">UVを書き込む字形</param>
void PlaceGlyph(SdfAtlasPacker &packer, const unsigned char *sdf, UINT width, UINT height, SdfGlyph &glyph) {

	if (width + AtlasBorder * 2 > packer.width) {

		throw std::runtime_error("SDFの字形がフォントアトラスの幅を超えています。");

	}
	if (packer.x + width + AtlasBorder > packer.width) {

		packer.x = AtlasBorder;
		packer.y += packer.rowHeight + AtlasBorder;
		packer.rowHeight = 0;

	}
	if (packer.y + height + AtlasBorder > packer.height) {

		throw std::runtime_error("SDFフォントのアトラスが小さすぎます。");

	}
	for (UINT row = 0; row < height; ++row) {

		std::memcpy(packer.alpha.data() + static_cast<size_t>(packer.y + row) * packer.width + packer.x,
		            sdf + static_cast<size_t>(row) * width, width);

	}
	glyph.uvLeft = static_cast<float>(packer.x) / static_cast<float>(packer.width);
	glyph.uvTop = static_cast<float>(packer.y) / static_cast<float>(packer.height);
	glyph.uvRight = static_cast<float>(packer.x + width) / static_cast<float>(packer.width);
	glyph.uvBottom = static_cast<float>(packer.y + height) / static_cast<float>(packer.height);
	packer.x += width + AtlasBorder;
	packer.rowHeight = std::max(packer.rowHeight, height);

}

/// <summary>
/// 1文字の送り幅とSDFを作り、見える形があればAtlasへ置く。空白のように形の無い文字は送り幅だけを持つ。
/// </summary>
/// <param name="fontInfo">初期化したFont</param>
/// <param name="codePoint">文字</param>
/// <param name="fontScale">Fontの単位からpixelへの倍率</param>
/// <param name="glyphPadding">字形の周りに足す余白（pixel）</param>
/// <param name="packer">置く先のAtlas</param>
/// <returns>文字の字形</returns>
SdfGlyph CreateGlyph(const stbtt_fontinfo &fontInfo, int codePoint, float fontScale, UINT glyphPadding,
                     SdfAtlasPacker &packer) {

	int advanceWidth = 0;
	stbtt_GetCodepointHMetrics(&fontInfo, codePoint, &advanceWidth, nullptr);
	SdfGlyph glyph;
	glyph.codePoint = static_cast<std::uint32_t>(codePoint);
	glyph.advanceX = static_cast<float>(advanceWidth) * fontScale;

	int glyphWidth = 0;
	int glyphHeight = 0;
	int glyphOffsetX = 0;
	int glyphOffsetY = 0;
	const float pixelDistanceScale = static_cast<float>(SdfOnEdgeValue) / static_cast<float>(glyphPadding);
	const std::unique_ptr<unsigned char, SdfBitmapReleaser> sdf(
	    stbtt_GetCodepointSDF(&fontInfo, fontScale, codePoint, static_cast<int>(glyphPadding), SdfOnEdgeValue,
	                          pixelDistanceScale, &glyphWidth, &glyphHeight, &glyphOffsetX, &glyphOffsetY));
	if (sdf != nullptr && glyphWidth > 0 && glyphHeight > 0) {

		PlaceGlyph(packer, sdf.get(), static_cast<UINT>(glyphWidth), static_cast<UINT>(glyphHeight), glyph);
		glyph.offsetX = static_cast<float>(glyphOffsetX);
		glyph.offsetY = static_cast<float>(glyphOffsetY);
		glyph.width = static_cast<float>(glyphWidth);
		glyph.height = static_cast<float>(glyphHeight);

	}
	return glyph;

}

/// <summary>
/// SDFの濃さを、白のRGBと濃さのAlphaを持つ画像へ広げる。
/// </summary>
/// <param name="alpha">画素ごとの濃さ</param>
/// <param name="image">書き込む画像。幅と高さは設定済み</param>
void ExpandAlphaToRgba(const std::vector<std::uint8_t> &alpha, ImageData &image) {

	image.pixels.resize(alpha.size() * 4);
	for (size_t pixelIndex = 0; pixelIndex < alpha.size(); ++pixelIndex) {

		const size_t destinationIndex = pixelIndex * 4;
		image.pixels[destinationIndex + 0] = 255;
		image.pixels[destinationIndex + 1] = 255;
		image.pixels[destinationIndex + 2] = 255;
		image.pixels[destinationIndex + 3] = alpha[pixelIndex];

	}

}

/// <summary>
/// 登録した文字のすべての組で、詰めの量が0でない物を集める。
/// </summary>
/// <param name="fontInfo">初期化したFont</param>
/// <param name="codePoints">登録した文字</param>
/// <param name="fontScale">Fontの単位からpixelへの倍率</param>
/// <param name="font">詰めの量を書き込むFont</param>
void CollectKerningPairs(const stbtt_fontinfo &fontInfo, const std::vector<int> &codePoints, float fontScale,
                         SdfFont &font) {

	for (const int leftCodePoint : codePoints) {

		for (const int rightCodePoint : codePoints) {

			const int kerningUnits = stbtt_GetCodepointKernAdvance(&fontInfo, leftCodePoint, rightCodePoint);
			if (kerningUnits != 0) {

				font.kerningPairs.emplace(
				    MakeKerningKey(static_cast<std::uint32_t>(leftCodePoint), static_cast<std::uint32_t>(rightCodePoint)),
				    static_cast<float>(kerningUnits) * fontScale);

			}

		}

	}

}

} // namespace

/// <summary>
/// Glyphを検索する。
/// </summary>
/// <param name="codePoint">Unicodeのコードポイント</param>
/// <returns>検索したGlyphを返す。</returns>
const SdfGlyph *SdfFont::FindGlyph(std::uint32_t codePoint) const {

	const auto glyphIterator = glyphs.find(codePoint);
	if (glyphIterator != glyphs.end()) {

		return &glyphIterator->second;

	}

	const auto replacementIterator = glyphs.find(ReplacementCodePoint);
	return replacementIterator != glyphs.end() ? &replacementIterator->second : nullptr;

}

/// <summary>
/// 2文字の間の詰め幅を返す。
/// </summary>
/// <param name="leftCodePoint">Kerning Pair左側のUnicodeのコードポイント</param>
/// <param name="rightCodePoint">Kerning Pair右側のUnicodeのコードポイント</param>
/// <returns>Kerningの現在値を返す。</returns>
float SdfFont::GetKerning(std::uint32_t leftCodePoint, std::uint32_t rightCodePoint) const {

	const auto kerningIterator = kerningPairs.find(MakeKerningKey(leftCodePoint, rightCodePoint));
	return kerningIterator != kerningPairs.end() ? kerningIterator->second : 0.0f;

}

/// <summary>
/// Byte列からUTF-8文字列を読み取り、読取Cursorを次の位置へ進める。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>DecodeしたUtf8 Stringを返す。</returns>
std::u32string DecodeUtf8String(const std::string &text) {

	return CoreUtilities::Utf8ToUtf32(text);

}

/// <summary>
/// TrueTypeのFontから、登録した文字のSDFを1枚のAtlasへ詰め、字形・送り幅・詰めの量を持つFontを作る。
/// </summary>
/// <param name="fontPath">FontのLogical Asset Path</param>
/// <param name="sourcePixelHeight">SDF生成元Glyphの高さ（pixel）</param>
/// <param name="registeredCharacters">SDF Atlasへ登録する文字集合</param>
/// <param name="atlasWidth">SDF Font Atlasの幅（pixel）</param>
/// <param name="atlasHeight">SDF Font Atlasの高さ（pixel）</param>
/// <param name="glyphPadding">SDF Glyph間のPadding（pixel）</param>
/// <returns>生成したSdf Fontを返す。</returns>
SdfFont CreateSdfFont(const std::filesystem::path &fontPath, float sourcePixelHeight,
                      const std::string &registeredCharacters, UINT atlasWidth, UINT atlasHeight, UINT glyphPadding) {

	if (sourcePixelHeight <= 0.0f || atlasWidth <= AtlasBorder * 2 || atlasHeight <= AtlasBorder * 2 ||
	    glyphPadding == 0 || glyphPadding > static_cast<UINT>(std::numeric_limits<int>::max())) {

		throw std::runtime_error("SDFフォントの設定が不正です。");

	}

	const std::vector<std::uint8_t> fontFile = FileLoader::LoadBinaryFile(fontPath);
	const int fontOffset = stbtt_GetFontOffsetForIndex(fontFile.data(), 0);
	if (fontOffset < 0) {

		throw std::runtime_error("TrueTypeフォントの番号が見つかりません: " + CoreUtilities::PathToUtf8(fontPath));

	}

	stbtt_fontinfo fontInfo{};
	if (stbtt_InitFont(&fontInfo, fontFile.data(), fontOffset) == 0) {

		throw std::runtime_error("TrueTypeフォントの初期化に失敗しました: " + CoreUtilities::PathToUtf8(fontPath));

	}

	std::vector<int> codePoints = CollectCodePoints(registeredCharacters);
	if (codePoints.empty()) {

		throw std::runtime_error("SDFフォントに文字が登録されていません。");

	}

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

	SdfAtlasPacker packer;
	packer.width = atlasWidth;
	packer.height = atlasHeight;
	packer.alpha.assign(static_cast<size_t>(atlasWidth) * static_cast<size_t>(atlasHeight), 0);
	font.glyphs.reserve(codePoints.size());
	for (const int codePoint : codePoints) {

		const SdfGlyph glyph = CreateGlyph(fontInfo, codePoint, fontScale, glyphPadding, packer);
		font.glyphs.emplace(glyph.codePoint, glyph);

	}
	ExpandAlphaToRgba(packer.alpha, font.atlasImage);
	CollectKerningPairs(fontInfo, codePoints, fontScale, font);
	return font;

}
