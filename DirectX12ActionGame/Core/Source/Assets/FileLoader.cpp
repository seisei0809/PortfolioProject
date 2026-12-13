#include "pch.h"

#include "FileLoader.h"
#include "AssetPack.h"

/// <summary>
/// Fileの中身をすべてバイト列として読む。
/// </summary>
/// <param name="path">読むFileのPath</param>
/// <returns>Fileの中身</returns>
std::vector<std::uint8_t> FileLoader::LoadBinaryFile(const std::filesystem::path &path) {

	return AssetStore::ReadBinary(path);

}
