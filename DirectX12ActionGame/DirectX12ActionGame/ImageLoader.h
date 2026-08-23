#pragma once

#include "GameTypes.h"

#include <filesystem>

struct ImageFileInfo{

	UINT width = 0;
	UINT height = 0;

};

class ImageLoader{

public:
	static ImageFileInfo ReadImageFileInfo(const std::filesystem::path& path);
	static void DecodeImageFile(
		const std::filesystem::path& path,
		const ImageFileInfo& imageInfo,
		UINT destinationRowPitch,
		size_t destinationSize,
		std::uint8_t* destination);

};
