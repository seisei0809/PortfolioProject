#pragma once

/// <summary>
/// Pack内のFileをバイト列として読む。
/// </summary>
class FileLoader {
public:
	/// <summary>
	/// Fileの中身をすべてバイト列として読む。
	/// </summary>
	/// <param name="path">読むFileのPath</param>
	/// <returns>Fileの中身</returns>
	static std::vector<std::uint8_t> LoadBinaryFile(const std::filesystem::path &path);

};
