#pragma once

#include <Core/CoreAPI.h>

#include "GameTypes.h"
#include "SdfFont.h"

// Worker Threadで先行できるCPU Assetだけを保持する。
// D3D12/OpenAL/PhysX ResourceはこのCacheへ持ち込まない。
/// <summary>
/// PreparedAssetCacheとして再利用可能な準備済みResourceを保持する。
/// </summary>
class PreparedAssetCache final {
public:
	/// <summary>
	/// Modelを事前準備する。
	/// </summary>
	/// <param name="configPath">Model設定AssetのPath</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
	void PrepareModel(
		const std::filesystem::path& configPath,
		bool useSkinning,
		bool useMorphTargets);
	/// <summary>
	/// Textureを事前準備する。
	/// </summary>
	/// <param name="texturePath">Texture AssetのPath</param>
	void PrepareTexture(const std::filesystem::path& texturePath);
	/// <summary>
	/// Fontを事前準備する。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	void PrepareFont(const CoreFontCreateData& fontData);
	/// <summary>
	/// Modelを検索する。
	/// </summary>
	/// <param name="modelKey">Prepared / GPU Model Cacheを識別するKey</param>
	/// <returns>検索したModelを返す。</returns>
	std::shared_ptr<const MeshData> FindModel(const std::string& modelKey) const;
	/// <summary>
	/// Imageを検索する。
	/// </summary>
	/// <param name="texturePath">Texture AssetのPath</param>
	/// <returns>検索したImageを返す。</returns>
	std::shared_ptr<const ImageData> FindImage(const std::filesystem::path& texturePath) const;
	/// <summary>
	/// Fontを取得する。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	/// <returns>取得したFontを返す。</returns>
	std::shared_ptr<const SdfFont> GetFont(const CoreFontCreateData& fontData);
	/// <summary>
	/// Font Create Dataを検証する。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	static void ValidateFontCreateData(const CoreFontCreateData& fontData);

private:
	/// <summary>
	/// Font Cache Keyを構築する。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	/// <returns>構築したFont Cache Keyを返す。</returns>
	static std::string BuildFontCacheKey(const CoreFontCreateData& fontData);

	// Mutexを保持する。
	mutable std::mutex m_mutex;
	// Modelsを保持する。
	std::unordered_map<std::string, std::shared_ptr<const MeshData>> m_models;
	// Imagesを保持する。
	std::unordered_map<std::wstring, std::shared_ptr<const ImageData>> m_images;
	// Fontsを保持する。
	std::unordered_map<std::string, std::shared_ptr<const SdfFont>> m_fonts;

};
