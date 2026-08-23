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

class ScopedComInitialization{

public:
	ScopedComInitialization(){

		m_result = CoInitializeEx(nullptr, COINIT_MULTITHREADED);
		if (FAILED(m_result) && m_result != RPC_E_CHANGED_MODE){

			CheckHResult(m_result, "CoInitializeEx ImageLoader");

		}

	}

	~ScopedComInitialization(){

		if (SUCCEEDED(m_result)){

			CoUninitialize();

		}

	}

private:
	HRESULT m_result = E_FAIL;

};

class WicImageSource{

public:
	WicImageSource(const std::filesystem::path& path){

		CheckHResult(CoCreateInstance(
			CLSID_WICImagingFactory,
			nullptr,
			CLSCTX_INPROC_SERVER,
			IID_PPV_ARGS(&m_imagingFactory)), "CoCreateInstance WICImagingFactory");

		CheckHResult(m_imagingFactory->CreateDecoderFromFilename(
			path.c_str(),
			nullptr,
			GENERIC_READ,
			WICDecodeMetadataCacheOnDemand,
			&m_decoder), "CreateDecoderFromFilename");

		CheckHResult(m_decoder->GetFrame(0, &m_frame), "IWICBitmapDecoder GetFrame");

	}

	IWICImagingFactory* GetFactory() const{

		return m_imagingFactory.Get();

	}

	IWICBitmapFrameDecode* GetFrame() const{

		return m_frame.Get();

	}

private:
	ComPtr<IWICImagingFactory> m_imagingFactory;
	ComPtr<IWICBitmapDecoder> m_decoder;
	ComPtr<IWICBitmapFrameDecode> m_frame;

};

}

ImageFileInfo ImageLoader::ReadImageFileInfo(const std::filesystem::path& path){

	ScopedComInitialization comInitialization;
	WicImageSource imageSource(path);

	ImageFileInfo imageInfo;
	CheckHResult(
		imageSource.GetFrame()->GetSize(&imageInfo.width, &imageInfo.height),
		"IWICBitmapFrameDecode GetSize");
	if (imageInfo.width == 0 || imageInfo.height == 0){

		throw std::runtime_error("Texture size is zero: " + path.string());

	}
	return imageInfo;

}

void ImageLoader::DecodeImageFile(
	const std::filesystem::path& path,
	const ImageFileInfo& imageInfo,
	UINT destinationRowPitch,
	size_t destinationSize,
	std::uint8_t* destination){

	if (destination == nullptr){

		throw std::runtime_error("Texture decode destination is null: " + path.string());

	}
	if (imageInfo.width == 0 || imageInfo.height == 0){

		throw std::runtime_error("Texture size is zero: " + path.string());

	}

	constexpr size_t BytesPerPixel = 4;
	const size_t sourceRowPitch = static_cast<size_t>(imageInfo.width) * BytesPerPixel;
	const size_t requiredSize =
		static_cast<size_t>(destinationRowPitch) *
		static_cast<size_t>(imageInfo.height - 1) + sourceRowPitch;
	if (destinationRowPitch < sourceRowPitch ||
		destinationSize < requiredSize ||
		destinationSize > std::numeric_limits<UINT>::max()){

		throw std::runtime_error("Texture decode destination size is invalid: " + path.string());

	}

	ScopedComInitialization comInitialization;
	WicImageSource imageSource(path);

	UINT width = 0;
	UINT height = 0;
	CheckHResult(
		imageSource.GetFrame()->GetSize(&width, &height),
		"IWICBitmapFrameDecode GetSize");
	if (width != imageInfo.width || height != imageInfo.height){

		throw std::runtime_error("Texture size changed while decoding: " + path.string());

	}

	ComPtr<IWICFormatConverter> formatConverter;
	CheckHResult(
		imageSource.GetFactory()->CreateFormatConverter(&formatConverter),
		"IWICImagingFactory CreateFormatConverter");
	CheckHResult(formatConverter->Initialize(
		imageSource.GetFrame(),
		GUID_WICPixelFormat32bppRGBA,
		WICBitmapDitherTypeNone,
		nullptr,
		0.0,
		WICBitmapPaletteTypeCustom), "IWICFormatConverter Initialize");

	CheckHResult(formatConverter->CopyPixels(
		nullptr,
		destinationRowPitch,
		static_cast<UINT>(destinationSize),
		destination), "IWICFormatConverter CopyPixels");

}
