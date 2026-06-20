#include "pch.h"

#include "ImageLoader.h"

namespace{

void CheckHResult(HRESULT result, const char* message){

	if (FAILED(result)){

		std::stringstream stream;
		stream << message << ": HRESULT = 0x"
			<< std::hex << std::uppercase << static_cast<unsigned long>(result);

		throw std::runtime_error(stream.str());

	}

}

}

ImageData ImageLoader::LoadImageFile(const std::filesystem::path& path){

	DirectX::TexMetadata metadata{};
	DirectX::ScratchImage loadedImage;
	CheckHResult(DirectX::LoadFromWICFile(
		path.c_str(),
		DirectX::WIC_FLAGS_NONE,
		&metadata,
		loadedImage), "DirectXTex LoadFromWICFile");

	const DirectX::Image* sourceImage = loadedImage.GetImage(0, 0, 0);
	if (sourceImage == nullptr){

		throw std::runtime_error("Failed to get texture image: " + path.string());

	}

	DirectX::ScratchImage convertedImage;
	if (sourceImage->format != DXGI_FORMAT_R8G8B8A8_UNORM){

		CheckHResult(DirectX::Convert(
			*sourceImage,
			DXGI_FORMAT_R8G8B8A8_UNORM,
			DirectX::TEX_FILTER_DEFAULT,
			DirectX::TEX_THRESHOLD_DEFAULT,
			convertedImage), "DirectXTex Convert");

		sourceImage = convertedImage.GetImage(0, 0, 0);
		if (sourceImage == nullptr){

			throw std::runtime_error("Failed to convert texture image: " + path.string());

		}

	}

	const size_t bytesPerPixel = 4;
	const size_t sourceRowPitch = sourceImage->width * bytesPerPixel;
	const size_t imageSize = sourceRowPitch * sourceImage->height;
	if (sourceImage->rowPitch < sourceRowPitch){

		throw std::runtime_error("Texture row pitch is too small: " + path.string());

	}

	ImageData image;
	image.width = static_cast<UINT>(sourceImage->width);
	image.height = static_cast<UINT>(sourceImage->height);
	image.pixels.resize(imageSize);

	for (size_t y = 0; y < sourceImage->height; ++y){

		const std::uint8_t* source = sourceImage->pixels + sourceImage->rowPitch * y;
		std::uint8_t* destination = image.pixels.data() + sourceRowPitch * y;
		std::memcpy(destination, source, sourceRowPitch);

	}

	return image;

}
