#pragma once

class FileLoader{

public:
	static std::vector<std::uint8_t> LoadBinaryFile(const std::filesystem::path& path);

};
