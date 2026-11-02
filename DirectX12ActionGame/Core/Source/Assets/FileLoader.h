#pragma once

/// <summary>
/// FileLoaderが担当する入力を読み込み、Runtimeで使うDataへ変換する。
/// </summary>
class FileLoader {
public:
	/// <summary>
	/// Binary Fileを読み込む。
	/// </summary>
	/// <param name="path">対象ResourceのPath</param>
	/// <returns>読み込んだBinary Fileを返す。</returns>
	static std::vector<std::uint8_t> LoadBinaryFile(const std::filesystem::path &path);

};
