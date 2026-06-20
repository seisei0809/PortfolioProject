#pragma once

#include <cstdint>
#include <filesystem>
#include <vector>

class FileLoader{

public:
	static std::vector<std::uint8_t> LoadBinaryFile(const std::filesystem::path& path);

};
