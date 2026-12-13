#pragma once

#include <Core/CoreAPI.h>

#include "ModelTypes.h"
#include "SdfFont.h"

/// <summary>
/// Worker Threadで先に復号したModel・画像・音・Fontを保持する。GPU・OpenAL・PhysXのResourceは持たない。
/// </summary>
class PreparedAssetCache final {
public:
	/// <summary>
	/// Modelを事前準備する。
	/// </summary>
	/// <param name="configPath">Model設定AssetのPath</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
	void PrepareModel(const std::filesystem::path &configPath, bool useSkinning, bool useMorphTargets);
	/// <summary>
	/// Textureを事前準備する。
	/// </summary>
	/// <param name="texturePath">Texture AssetのPath</param>
	void PrepareTexture(const std::filesystem::path &texturePath);
	/// <summary>
	/// Fontを事前準備する。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	void PrepareFont(const CoreFontCreateData &fontData);
	/// <summary>
	/// Modelを検索する。
	/// </summary>
	/// <param name="modelKey">Prepared / GPU Model Cacheを識別するKey</param>
	/// <returns>検索したModelを返す。</returns>
	std::shared_ptr<const MeshData> FindModel(const std::string &modelKey) const;
	/// <summary>
	/// Imageを検索する。
	/// </summary>
	/// <param name="texturePath">Texture AssetのPath</param>
	/// <returns>検索したImageを返す。</returns>
	std::shared_ptr<const ImageData> FindImage(const std::filesystem::path &texturePath) const;
	/// <summary>
	/// GPUへ送り終えたImageのCPU側の画素を捨て、以後の準備依頼でも作り直さない。
	/// </summary>
	/// <param name="texturePath">Texture AssetのPath</param>
	void ReleaseImage(const std::filesystem::path &texturePath);
	/// <summary>
	/// 準備済みのFontを返す。無ければnullptr。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	/// <returns>取得したFontを返す。</returns>
	std::shared_ptr<const SdfFont> GetFont(const CoreFontCreateData &fontData);
	/// <summary>
	/// Fontを作る指定の大きさ・文字の範囲を確かめる。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	static void ValidateFontCreateData(const CoreFontCreateData &fontData);

private:
	/// <summary>
	/// Fontの指定から、同じFontを見分ける文字列を作る。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	/// <returns>構築したFont Cache Keyを返す。</returns>
	static std::string BuildFontCacheKey(const CoreFontCreateData &fontData);

	// Worker Threadと描画Threadが同時に読み書きしないための排他。
	mutable std::mutex m_mutex;
	// Modelの識別名ごとの、読み込み済みのModel。
	std::unordered_map<std::string, std::shared_ptr<const MeshData>> m_models;
	// TextureのPathごとの、復号済みの画像。
	std::unordered_map<std::wstring, std::shared_ptr<const ImageData>> m_images;
	// GPUへ送り終えて画素を捨てたImageのPathを保持する。同じ画像を準備し直してメモリへ残さないため。
	std::unordered_set<std::wstring> m_releasedImages;
	// Fontの識別名ごとの、作成済みのSDFのFont。
	std::unordered_map<std::string, std::shared_ptr<const SdfFont>> m_fonts;

};
