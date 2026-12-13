#include "pch.h"

#include "PreparedAssetCache.h"

#include "CoreUtilities.h"
#include "ImageLoader.h"
#include "ModelLoader.h"

/// <summary>
/// Modelを事前準備する。
/// </summary>
/// <param name="configPath">Model設定AssetのPath</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
void PreparedAssetCache::PrepareModel(const std::filesystem::path &configPath, bool useSkinning, bool useMorphTargets) {

	ModelLoadSettings settings = ModelLoader::LoadModelConfig(configPath);
	ModelLoader::ApplyRuntimeImportOptions(settings, useSkinning, useMorphTargets);
	{

		std::scoped_lock lock(m_mutex);
		if (m_models.contains(settings.modelKey)) {

			return;

		}

	}

	auto meshData = std::make_shared<MeshData>(ModelLoader::LoadModel(settings));
	for (const Material &material : meshData->materials) {

		PrepareTexture(material.baseTexturePath);
		PrepareTexture(material.shadowTexturePath);
		PrepareTexture(material.specularTexturePath);
		PrepareTexture(material.emissionTexturePath);
		PrepareTexture(material.normalTexturePath);

	}

	std::scoped_lock lock(m_mutex);
	m_models.emplace(settings.modelKey, std::move(meshData));

}

/// <summary>
/// Textureを事前準備する。
/// </summary>
/// <param name="texturePath">Texture AssetのPath</param>
void PreparedAssetCache::PrepareTexture(const std::filesystem::path &texturePath) {

	if (texturePath.empty()) {

		return;

	}

	const std::wstring cacheKey = texturePath.lexically_normal().wstring();
	{

		std::scoped_lock lock(m_mutex);
		if (m_images.contains(cacheKey) || m_releasedImages.contains(cacheKey)) {

			return;

		}

	}

	auto image = std::make_shared<ImageData>(ImageLoader::LoadImage(texturePath));
	std::scoped_lock lock(m_mutex);
	m_images.emplace(cacheKey, std::move(image));

}

/// <summary>
/// Fontを事前準備する。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
void PreparedAssetCache::PrepareFont(const CoreFontCreateData &fontData) {

	ValidateFontCreateData(fontData);
	const std::string cacheKey = BuildFontCacheKey(fontData);
	{

		std::scoped_lock lock(m_mutex);
		if (m_fonts.contains(cacheKey)) {

			return;

		}

	}

	const std::filesystem::path fontPath = CoreUtilities::Utf8ToWideString(fontData.fontAssetPathUtf8);
	auto font =
	    std::make_shared<SdfFont>(CreateSdfFont(fontPath, fontData.sourcePixelHeight, fontData.registeredCharactersUtf8,
	                                            fontData.atlasWidth, fontData.atlasHeight, fontData.glyphPadding));

	std::scoped_lock lock(m_mutex);
	m_fonts.emplace(cacheKey, std::move(font));

}

/// <summary>
/// Modelを検索する。
/// </summary>
/// <param name="modelKey">Prepared / GPU Model Cacheを識別するKey</param>
/// <returns>検索したModelを返す。</returns>
std::shared_ptr<const MeshData> PreparedAssetCache::FindModel(const std::string &modelKey) const {

	std::scoped_lock lock(m_mutex);
	const auto iterator = m_models.find(modelKey);
	return iterator == m_models.end() ? nullptr : iterator->second;

}

/// <summary>
/// Imageを検索する。
/// </summary>
/// <param name="texturePath">Texture AssetのPath</param>
/// <returns>検索したImageを返す。</returns>
std::shared_ptr<const ImageData> PreparedAssetCache::FindImage(const std::filesystem::path &texturePath) const {

	const std::wstring cacheKey = texturePath.lexically_normal().wstring();
	std::scoped_lock lock(m_mutex);
	const auto iterator = m_images.find(cacheKey);
	return iterator == m_images.end() ? nullptr : iterator->second;

}

/// <summary>
/// GPUへ送り終えたImageのCPU側の画素を捨てる。TextureはPathごとにRendererが保持するので、以後は使わない。
/// </summary>
/// <param name="texturePath">Texture AssetのPath</param>
void PreparedAssetCache::ReleaseImage(const std::filesystem::path &texturePath) {

	const std::wstring cacheKey = texturePath.lexically_normal().wstring();
	std::scoped_lock lock(m_mutex);
	m_images.erase(cacheKey);
	m_releasedImages.insert(cacheKey);

}
/// <summary>
/// 準備済みのFontを返す。無ければnullptr。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
/// <returns>取得したFontを返す。</returns>
std::shared_ptr<const SdfFont> PreparedAssetCache::GetFont(const CoreFontCreateData &fontData) {

	ValidateFontCreateData(fontData);
	const std::string cacheKey = BuildFontCacheKey(fontData);
	{

		std::scoped_lock lock(m_mutex);
		const auto iterator = m_fonts.find(cacheKey);
		if (iterator != m_fonts.end()) {

			return iterator->second;

		}

	}

	PrepareFont(fontData);
	std::scoped_lock lock(m_mutex);
	return m_fonts.at(cacheKey);

}

/// <summary>
/// Fontを作る指定の大きさ・文字の範囲を確かめる。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
void PreparedAssetCache::ValidateFontCreateData(const CoreFontCreateData &fontData) {

	if (fontData.fontAssetPathUtf8 == nullptr || fontData.fontAssetPathUtf8[0] == '\0' ||
	    fontData.registeredCharactersUtf8 == nullptr || fontData.registeredCharactersUtf8[0] == '\0' ||
	    !std::isfinite(fontData.sourcePixelHeight) || fontData.sourcePixelHeight <= 0.0f || fontData.atlasWidth < 64 ||
	    fontData.atlasHeight < 64 || fontData.atlasWidth > 4096 || fontData.atlasHeight > 4096 ||
	    fontData.glyphPadding == 0 || fontData.glyphPadding > 64) {

		throw std::invalid_argument("フォントの作成設定が不正です。");

	}

}

/// <summary>
/// Fontの指定から、同じFontを見分ける文字列を作る。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
/// <returns>構築したFont Cache Keyを返す。</returns>
std::string PreparedAssetCache::BuildFontCacheKey(const CoreFontCreateData &fontData) {

	return std::string(fontData.fontAssetPathUtf8) + "|" + std::to_string(fontData.sourcePixelHeight) + "|" +
	       std::to_string(fontData.atlasWidth) + "|" + std::to_string(fontData.atlasHeight) + "|" +
	       std::to_string(fontData.glyphPadding) + "|" + fontData.registeredCharactersUtf8;

}
