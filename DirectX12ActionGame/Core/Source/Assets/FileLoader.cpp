#include "pch.h"

#include "FileLoader.h"
#include "AssetPack.h"

/// <summary>
/// Fileの中身をすべてバイト列として読む。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <returns>読み込んだBinary Fileを返す。</returns>
std::vector<std::uint8_t> FileLoader::LoadBinaryFile(const std::filesystem::path &path) {

	return AssetStore::ReadBinary(path);

}
