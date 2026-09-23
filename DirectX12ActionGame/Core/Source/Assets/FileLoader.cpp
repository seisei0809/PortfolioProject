#include "pch.h"

#include "FileLoader.h"
#include "AssetPack.h"

/// <summary>
/// Binary Fileを読み込む。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <returns>読み込んだBinary Fileを返す。</returns>
std::vector<std::uint8_t> FileLoader::LoadBinaryFile(const std::filesystem::path& path) {

	return AssetStore::ReadBinary(path);

}
