#pragma once

/// <summary>
/// Pack自体は正常だが、要求されたLogical Pathが登録されていないことを表す。
/// C ABIでは一般的なNative Errorと分けてCoreResult_FileNotFoundへ変換する。
/// </summary>
class AssetNotFoundError final : public std::runtime_error {
public:
	/// <summary>
	/// 見つからなかったAssetのPathを持つ例外を作る。
	/// </summary>
	/// <param name="message">Asset欠損理由を表すError Message</param>
	explicit AssetNotFoundError(const std::string &message) : std::runtime_error(message) {

	}

};

/// <summary>
/// Pack内の1つのAssetの中身を、コピーせずに先頭とバイト数で指す。
/// </summary>
struct AssetView {

	// Pack内のAssetの先頭を借りて保持する。Packが生きている間だけ使える。
	const std::uint8_t *data = nullptr;
	// Assetのバイト数。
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
	/// <param name="path">PackのFileの場所</param>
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
	/// Logical Pathの区切りを/へそろえて小文字にし、Pack内の検索に使うキーにする。
	/// </summary>
	/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
	/// <returns>正規化したLogical Pathを返す。</returns>
	static std::string NormalizeLogicalPath(std::string_view logicalPath);

private:
	/// <summary>
	/// Packの目次の1件。AssetがPack内のどこに何バイトあるかを持つ。
	/// </summary>
	struct Entry {

		// Pack内でのAssetの位置（バイト）。
		std::uint64_t offset = 0;
		// Assetのバイト数。
		std::uint64_t size = 0;

	};

	/// <summary>
	/// PackのFileを読み取り専用でメモリへ割り当て、m_dataから参照できるようにする。
	/// </summary>
	/// <param name="path">PackのFileのPath</param>
	void ReadPackFile(const std::filesystem::path &path);
	/// <summary>
	/// 今の形式の表を読む。
	/// </summary>
	void ReadEntries();
	/// <summary>
	/// 旧形式の表を読む。
	/// </summary>
	void ReadLegacyEntries();

	// Packの割り当てを保持する。最後の参照が消えた時に割り当てを外す。
	std::shared_ptr<const std::uint8_t> m_view;
	// Packの全体を参照する。各項目はこの中の位置と大きさで参照する。中身はファイルにあり、OSが必要な分だけ読み込む。
	std::span<const std::uint8_t> m_data;
	// 論理パスから、Pack内の位置と大きさを引く表。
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
	// 読み込み済みのPackを借りて保持する。CoreRuntimeが所有し、終了時に外す。
	static const AssetPack *s_assetPack;

};
