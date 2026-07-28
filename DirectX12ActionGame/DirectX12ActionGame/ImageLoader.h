#pragma once

#include "GameTypes.h"

#include <filesystem>

class ImageLoader{

public:
	static ImageData LoadImageFile(const std::filesystem::path& path);

};
