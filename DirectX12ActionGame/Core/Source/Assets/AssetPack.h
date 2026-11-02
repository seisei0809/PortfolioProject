#pragma once

/// <summary>
/// Pack自体は正常だが、要求されたLogical Pathが登録されていないことを表す。
/// C ABIでは一般的なNative Errorと分けてCoreResult_FileNotFoundへ変換する。
/// </summary>
class AssetNotFoundError final : public std::runtime_error {
public:
	/// <summary>
	/// Asset Not Found Errorを初期化する。
	/// </summary>
	/// <param name="message">Asset欠損理由を表すError Message</param>
	explicit AssetNotFoundError(const std::string &message) : std::runtime_error(message) {

	}

};

/// <summary>
/// AssetViewで受け渡すDataをまとめる構造体。
/// </summary>
struct AssetView {

	// Dataを保持する。
	const std::uint8_t *data = nullptr;
	// Sizeを保持する。
	std::size_t size = 0;

};

/// <summary>
/// GameAssets.packのHeader、Index、Dataを読み込み、Logical PathからAsset Viewを返す。
/// </summary>
class AssetPack final {
public:
	/// <summary>
	/// 対象を読み込む。
	/// </summary>
	/// <param name="path">対象ResourceのPath</param>
	void Load(const std::filesystem::path &path);
	/// <summary>
	/// 正規化したLogical Pathが読み込み済みAssetPackに存在するか判定する。
	/// </summary>
	/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool Contains(std::string_view logicalPath) const;
	/// <summary>
	/// 対象を読み取る。
	/// </summary>
	/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
	/// <returns>AssetPack内部Dataを参照するAssetViewを返す。</returns>
	AssetView Read(std::string_view logicalPath) const;
	/// <summary>
	/// Fileを検索する。
	/// </summary>
	/// <param name="logicalDirectory">AssetPack内の基準Logical Directory</param>
	/// <param name="fileName">読込対象File名</param>
	/// <returns>検索したFileを返す。</returns>
	std::optional<std::string> FindFile(std::string_view logicalDirectory, std::string_view fileName) const;
	/// <summary>
	/// 指定フォルダ以下のPack内Pathを、名前順で取得する。
	/// </summary>
	/// <param name="directory">基準フォルダ。空ならPack全体</param>
	/// <returns>下位フォルダを含む正規化Path一覧</returns>
	std::vector<std::string> ListFiles(std::string_view directory) const;
	/// <summary>
	/// Logical Pathを比較・検索に使える表記へ正規化する。
	/// </summary>
	/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
	/// <returns>正規化したLogical Pathを返す。</returns>
	static std::string NormalizeLogicalPath(std::string_view logicalPath);

private:
	/// <summary>
	/// Entryで受け渡すDataをまとめる構造体。
	/// </summary>
	struct Entry {

		// Offsetを保持する。
		std::uint64_t offset = 0;
		// Sizeを保持する。
		std::uint64_t size = 0;

	};

	// Dataを保持する。
	std::vector<std::uint8_t> m_data;
	// Entriesを保持する。
	std::unordered_map<std::string, Entry> m_entries;

};

/// <summary>
/// 読み込み済みAssetPackをCore内で保持し、RuntimeのAsset参照を1か所へ集約する。
/// </summary>
class AssetStore final {
public:
	/// <summary>
	/// 読み込み済みAssetPackをAssetStoreの現在Sourceとして接続する。
	/// </summary>
	/// <param name="assetPack">読込済みAssetPack</param>
	static void Attach(const AssetPack &assetPack);
	/// <summary>
	/// AssetStoreから指定AssetPackの参照を外し、無効なGlobal参照を残さない。
	/// </summary>
	/// <param name="assetPack">読込済みAssetPack</param>
	static void Detach(const AssetPack &assetPack);
	/// <summary>
	/// 正規化したLogical Pathが読み込み済みAssetPackに存在するか判定する。
	/// </summary>
	/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	static bool Contains(const std::filesystem::path &logicalPath);
	/// <summary>
	/// 対象を読み取る。
	/// </summary>
	/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
	/// <returns>AssetPack内部Dataを参照するAssetViewを返す。</returns>
	static AssetView Read(const std::filesystem::path &logicalPath);
	/// <summary>
	/// Fileを検索する。
	/// </summary>
	/// <param name="logicalDirectory">AssetPack内の基準Logical Directory</param>
	/// <param name="fileName">読込対象File名</param>
	/// <returns>検索したFileを返す。</returns>
	static std::optional<std::filesystem::path> FindFile(const std::filesystem::path &logicalDirectory,
	                                                     const std::filesystem::path &fileName);
	/// <summary>
	/// Binaryを読み取る。
	/// </summary>
	/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
	/// <returns>読み取ったBinaryを返す。</returns>
	static std::vector<std::uint8_t> ReadBinary(const std::filesystem::path &logicalPath);
	/// <summary>
	/// Textを読み取る。
	/// </summary>
	/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
	/// <returns>読み取ったTextを返す。</returns>
	static std::string ReadText(const std::filesystem::path &logicalPath);

private:
	// Asset Packを保持する。
	static const AssetPack *s_assetPack;

};
