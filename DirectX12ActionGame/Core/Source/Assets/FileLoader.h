#pragma once

/// <summary>
/// FileLoaderが担当する入力を読み込み、Runtimeで使うDataへ変換する。
/// </summary>
class FileLoader {
public:
	/// <summary>
	/// Fileの中身をすべてバイト列として読む。
	/// </summary>
	/// <param name="path">対象ResourceのPath</param>
	/// <returns>読み込んだBinary Fileを返す。</returns>
	static std::vector<std::uint8_t> LoadBinaryFile(const std::filesystem::path &path);

};
