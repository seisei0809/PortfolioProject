#include "pch.h"

#include "AssetPack.h"
#include "CoreUtilities.h"

namespace {

// 今の形式のPackの先頭に置く印。
constexpr std::array<char, 8> AssetPackMagic = {'S', '3', 'D', 'P', 'A', 'C', 'K', '\0'};
// 読めるPackの形式の版。
constexpr std::uint32_t AssetPackVersion = 1;
// 旧形式のPackでFolderの区切りの代わりに使った文字列。
constexpr std::wstring_view LegacyPathSeparator = L"__S3DSEP__";

/// <summary>
/// Valueを読み取る。
/// </summary>
/// <param name="bytes">読み取るPackのByte列</param>
/// <param name="cursor">AssetPack Byte列内の現在読取Offset</param>
/// <param name="fieldName">対象を識別するfield名</param>
/// <returns>読み取ったValueを返す。</returns>
template <typename ValueType>
ValueType ReadValue(std::span<const std::uint8_t> bytes, std::size_t &cursor, const char *fieldName) {

	if (cursor > bytes.size() || bytes.size() - cursor < sizeof(ValueType)) {

		throw std::runtime_error(std::string("アセットパックが読み込み途中で途切れています。読み込み対象: ") + fieldName + ".");

	}

	ValueType value{};
	std::memcpy(&value, bytes.data() + cursor, sizeof(ValueType));
	cursor += sizeof(ValueType);
	return value;

}

/// <summary>
/// Legacy AssetPackのUTF-16 File名を現在の正規化Logical Pathへ変換する。
/// </summary>
/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
/// <returns>DecodeしたLegacy Logical Pathを返す。</returns>
std::string DecodeLegacyLogicalPath(std::wstring logicalPath) {

	std::size_t position = 0;
	while ((position = logicalPath.find(LegacyPathSeparator, position)) != std::wstring::npos) {

		logicalPath.replace(position, LegacyPathSeparator.size(), L"/");
		++position;

	}
	return CoreUtilities::WideStringToUtf8(logicalPath);

}

} // namespace

// 読み込み済みのPackを借りて保持する。CoreRuntimeが所有し、終了時に外す。
const AssetPack *AssetStore::s_assetPack = nullptr;

/// <summary>
/// Packの全体をメモリへ読み、論理パスごとの位置の表を作る。先頭に形式の印があれば今の形式、無ければ旧形式として読む。
/// </summary>
/// <param name="path">PackのFileのPath</param>
void AssetPack::Load(const std::filesystem::path &path) {

	ReadPackFile(path);
	m_entries.clear();
	const bool currentFormat =
	    m_data.size() >= AssetPackMagic.size() &&
	    std::equal(AssetPackMagic.begin(), AssetPackMagic.end(), reinterpret_cast<const char *>(m_data.data()));
	if (currentFormat) {

		ReadEntries();

	} else {

		ReadLegacyEntries();

	}

}

/// <summary>
/// PackのFileを読み取り専用でメモリへ割り当てる。全体を読み込まず、触れた所だけOSが読み、不要になれば捨てられる。
/// 開けない・空・割り当てられない場合は例外にする。
/// </summary>
/// <param name="path">PackのFileのPath</param>
void AssetPack::ReadPackFile(const std::filesystem::path &path) {

	const HANDLE file = CreateFileW(path.c_str(), GENERIC_READ, FILE_SHARE_READ, nullptr, OPEN_EXISTING, FILE_ATTRIBUTE_NORMAL, nullptr);
	if (file == INVALID_HANDLE_VALUE) {

		throw std::runtime_error("アセットパックを開けませんでした: " + CoreUtilities::PathToUtf8(path));

	}

	// 割り当てを作ればFileとMappingのHandleは閉じてよい。割り当てた範囲が残っている間は中身を参照できる。
	LARGE_INTEGER fileSize{};
	const BOOL sized = GetFileSizeEx(file, &fileSize);
	const HANDLE mapping = sized && fileSize.QuadPart > 0 ? CreateFileMappingW(file, nullptr, PAGE_READONLY, 0, 0, nullptr) : nullptr;
	CloseHandle(file);
	if (!sized || fileSize.QuadPart <= 0) {

		throw std::runtime_error("アセットパックが空です: " + CoreUtilities::PathToUtf8(path));

	}
	if (mapping == nullptr) {

		throw std::runtime_error("アセットパックをメモリへ割り当てられませんでした: " + CoreUtilities::PathToUtf8(path));

	}

	const void *view = MapViewOfFile(mapping, FILE_MAP_READ, 0, 0, 0);
	CloseHandle(mapping);
	if (view == nullptr) {

		throw std::runtime_error("アセットパックをメモリへ割り当てられませんでした: " + CoreUtilities::PathToUtf8(path));

	}

	m_view = std::shared_ptr<const std::uint8_t>(static_cast<const std::uint8_t *>(view), [](const std::uint8_t *pointer) {

		UnmapViewOfFile(pointer);

	});
	m_data = std::span<const std::uint8_t>(m_view.get(), static_cast<std::size_t>(fileSize.QuadPart));

}

/// <summary>
/// 今の形式の表を読む。版の番号・項目数の後に、項目ごとの論理パスの長さ・位置・大きさ・論理パスが並ぶ。範囲外や重複は例外にする。
/// </summary>
void AssetPack::ReadEntries() {

	std::size_t cursor = AssetPackMagic.size();

	const std::uint32_t version = ReadValue<std::uint32_t>(m_data, cursor, "version");
	if (version != AssetPackVersion) {

		throw std::runtime_error("アセットパックのバージョンに対応していません。");

	}

	const std::uint32_t entryCount = ReadValue<std::uint32_t>(m_data, cursor, "entry count");
	m_entries.reserve(entryCount);
	for (std::uint32_t entryIndex = 0; entryIndex < entryCount; ++entryIndex) {

		const std::uint32_t pathLength = ReadValue<std::uint32_t>(m_data, cursor, "path length");
		const std::uint64_t offset = ReadValue<std::uint64_t>(m_data, cursor, "asset offset");
		const std::uint64_t size = ReadValue<std::uint64_t>(m_data, cursor, "asset size");
		if (pathLength == 0 || cursor > m_data.size() || m_data.size() - cursor < pathLength) {

			throw std::runtime_error("アセットパックに不正な論理パスがあります。");

		}

		const std::string logicalPath(reinterpret_cast<const char *>(m_data.data() + cursor), pathLength);
		cursor += pathLength;
		if (offset > m_data.size() || size > m_data.size() - offset) {

			throw std::runtime_error("アセットパックに範囲外のデータを参照する項目があります。");

		}

		const std::string normalizedPath = NormalizeLogicalPath(logicalPath);
		if (!m_entries.emplace(normalizedPath, Entry{offset, size}).second) {

			throw std::runtime_error("アセットパックの論理パスが重複しています: " + logicalPath);

		}

	}

}

/// <summary>
/// 旧形式の表を読む。項目ごとに、ワイド文字のFile名の長さ・File名・データの大きさ・データが並ぶ。
/// </summary>
void AssetPack::ReadLegacyEntries() {

	std::size_t cursor = 0;
	while (cursor < m_data.size()) {

		const std::uint32_t nameLength = ReadValue<std::uint32_t>(m_data, cursor, "legacy file name length");
		if (nameLength == 0) {

			throw std::runtime_error("旧形式のアセットパックに空のファイル名があります。");

		}

		const std::size_t nameByteSize = static_cast<std::size_t>(nameLength) * sizeof(wchar_t);
		if (cursor > m_data.size() || m_data.size() - cursor < nameByteSize) {

			throw std::runtime_error("旧形式のアセットパックがファイル名の読み込み途中で途切れています。");

		}

		std::wstring encodedName(nameLength, L'\0');
		std::memcpy(encodedName.data(), m_data.data() + cursor, nameByteSize);
		cursor += nameByteSize;

		const std::uint32_t dataSize = ReadValue<std::uint32_t>(m_data, cursor, "legacy data size");
		if (cursor > m_data.size() || m_data.size() - cursor < dataSize) {

			throw std::runtime_error("旧形式のアセットパックがアセットの読み込み途中で途切れています。");

		}

		const std::string logicalPath = NormalizeLogicalPath(DecodeLegacyLogicalPath(std::move(encodedName)));
		if (!m_entries.emplace(logicalPath, Entry{cursor, dataSize}).second) {

			throw std::runtime_error("旧形式のアセットパックの論理パスが重複しています: " + logicalPath);

		}
		cursor += dataSize;

	}

}

/// <summary>
/// 正規化したLogical Pathが読み込み済みAssetPackに存在するか判定する。
/// </summary>
/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool AssetPack::Contains(std::string_view logicalPath) const {

	return m_entries.contains(NormalizeLogicalPath(logicalPath));

}

/// <summary>
/// 対象を読み取る。
/// </summary>
/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
/// <returns>AssetPack内部Dataを参照するAssetViewを返す。</returns>
AssetView AssetPack::Read(std::string_view logicalPath) const {

	const std::string normalizedPath = NormalizeLogicalPath(logicalPath);
	const auto iterator = m_entries.find(normalizedPath);
	if (iterator == m_entries.end()) {

		throw AssetNotFoundError("アセットパックにアセットが見つかりません: " + normalizedPath);

	}

	return {m_data.data() + iterator->second.offset, static_cast<std::size_t>(iterator->second.size)};

}

/// <summary>
/// Fileを検索する。
/// </summary>
/// <param name="logicalDirectory">AssetPack内の基準Logical Directory</param>
/// <param name="fileName">読込対象File名</param>
/// <returns>検索したFileを返す。</returns>
std::optional<std::string> AssetPack::FindFile(std::string_view logicalDirectory, std::string_view fileName) const {

	std::string directory = NormalizeLogicalPath(logicalDirectory);
	if (!directory.ends_with('/')) {

		directory.push_back('/');

	}
	const std::string normalizedFileName = NormalizeLogicalPath(fileName);
	for (const auto &entry : m_entries) {

		if (entry.first.starts_with(directory) &&
		    std::filesystem::path(entry.first).filename().generic_string() == normalizedFileName) {

			return entry.first;

		}

	}
	return std::nullopt;

}

/// <summary>
/// 指定フォルダ以下のPack内Pathを、名前順で取得する。
/// </summary>
/// <param name="directory">基準フォルダ。空ならPack全体</param>
/// <returns>下位フォルダを含む正規化Path一覧</returns>
std::vector<std::string> AssetPack::ListFiles(std::string_view directory) const {

	std::string prefix = directory.empty() || directory == "." ? std::string{} : NormalizeLogicalPath(directory);
	if (prefix == ".." || prefix.find(':') != std::string::npos || prefix.find('\0') != std::string::npos) {

		throw std::invalid_argument("アセットのディレクトリが不正です。");

	}
	if (!prefix.empty() && prefix.back() != '/') {

		prefix.push_back('/');

	}
	std::vector<std::string> paths;
	for (const auto &[path, entry] : m_entries) {

		if (path.starts_with(prefix)) {

			paths.push_back(path);

		}

	}
	std::sort(paths.begin(), paths.end());
	return paths;

}

/// <summary>
/// Logical Pathの区切りを/へそろえて小文字にし、Pack内の検索に使うキーにする。
/// </summary>
/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
/// <returns>正規化したLogical Pathを返す。</returns>
std::string AssetPack::NormalizeLogicalPath(std::string_view logicalPath) {

	std::string normalized;
	normalized.reserve(logicalPath.size());
	for (const char character : logicalPath) {

		const char separatorNormalized = character == '\\' ? '/' : character;
		normalized.push_back(static_cast<char>(std::tolower(static_cast<unsigned char>(separatorNormalized))));

	}
	while (normalized.starts_with("./")) {

		normalized.erase(0, 2);

	}
	if (normalized.empty() || normalized.front() == '/' || normalized.find("../") != std::string::npos) {

		throw std::invalid_argument("アセットの論理パスが不正です。");

	}

	return normalized;

}

/// <summary>
/// 読み込み済みAssetPackをAssetStoreの現在Sourceとして接続する。
/// </summary>
/// <param name="assetPack">読込済みAssetPack</param>
void AssetStore::Attach(const AssetPack &assetPack) {

	if (s_assetPack != nullptr) {

		throw std::runtime_error("同時に接続できるアセットパックは一つだけです。");

	}
	s_assetPack = &assetPack;

}

/// <summary>
/// AssetStoreから指定AssetPackの参照を外し、無効なGlobal参照を残さない。
/// </summary>
/// <param name="assetPack">読込済みAssetPack</param>
void AssetStore::Detach(const AssetPack &assetPack) {

	if (s_assetPack == &assetPack) {

		s_assetPack = nullptr;

	}

}

/// <summary>
/// 正規化したLogical Pathが読み込み済みAssetPackに存在するか判定する。
/// </summary>
/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool AssetStore::Contains(const std::filesystem::path &logicalPath) {

	return s_assetPack != nullptr && s_assetPack->Contains(logicalPath.generic_string());

}

/// <summary>
/// 対象を読み取る。
/// </summary>
/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
/// <returns>AssetPack内部Dataを参照するAssetViewを返す。</returns>
AssetView AssetStore::Read(const std::filesystem::path &logicalPath) {

	if (s_assetPack == nullptr) {

		throw std::runtime_error("アセットパックが接続されていません。");

	}
	return s_assetPack->Read(logicalPath.generic_string());

}

/// <summary>
/// Fileを検索する。
/// </summary>
/// <param name="logicalDirectory">AssetPack内の基準Logical Directory</param>
/// <param name="fileName">読込対象File名</param>
/// <returns>検索したFileを返す。</returns>
std::optional<std::filesystem::path> AssetStore::FindFile(const std::filesystem::path &logicalDirectory,
                                                          const std::filesystem::path &fileName) {

	if (s_assetPack == nullptr) {

		throw std::runtime_error("アセットパックが接続されていません。");

	}
	const std::optional<std::string> path =
	    s_assetPack->FindFile(logicalDirectory.generic_string(), fileName.filename().generic_string());
	return path.has_value() ? std::optional<std::filesystem::path>(*path) : std::nullopt;

}

/// <summary>
/// Binaryを読み取る。
/// </summary>
/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
/// <returns>読み取ったBinaryを返す。</returns>
std::vector<std::uint8_t> AssetStore::ReadBinary(const std::filesystem::path &logicalPath) {

	const AssetView asset = Read(logicalPath);
	return std::vector<std::uint8_t>(asset.data, asset.data + asset.size);

}

/// <summary>
/// Textを読み取る。
/// </summary>
/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
/// <returns>読み取ったTextを返す。</returns>
std::string AssetStore::ReadText(const std::filesystem::path &logicalPath) {

	const AssetView asset = Read(logicalPath);
	return std::string(reinterpret_cast<const char *>(asset.data), asset.size);

}
