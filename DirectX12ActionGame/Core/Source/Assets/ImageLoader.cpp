#include "pch.h"

#include "ImageLoader.h"
#include "AssetPack.h"
#include "CoreUtilities.h"

namespace {

/// <summary>
/// HRESULTの失敗を検出し、DirectX処理の例外へ変換する。
/// </summary>
/// <param name="result">API呼出しの成功・失敗結果</param>
/// <param name="message">失敗時に例外へ含める処理名</param>
void CheckHResult(HRESULT result, const char *message) {

	if (FAILED(result)) {

		std::stringstream stream;
		stream << message << "が失敗しました。HRESULT: 0x" << std::hex << std::uppercase << static_cast<unsigned long>(result);

		throw std::runtime_error(stream.str());

	}

}

/// <summary>
/// 現在ThreadのCOM初期化と解除をRAIIで対にする。
/// </summary>
class ScopedComInitialization {
public:
	/// <summary>
	/// Scoped Com Initializationを初期化する。
	/// </summary>
	ScopedComInitialization() {

		m_result = CoInitializeEx(nullptr, COINIT_MULTITHREADED);
		if (FAILED(m_result) && m_result != RPC_E_CHANGED_MODE) {

			CheckHResult(m_result, "CoInitializeEx ImageLoader");

		}

	}
	/// <summary>
	/// Scoped Com Initializationを破棄する。
	/// </summary>
	~ScopedComInitialization() {

		if (SUCCEEDED(m_result)) {

			CoUninitialize();

		}

	}

private:
	// resultを保持する。
	HRESULT m_result = E_FAIL;

};

/// <summary>
/// WIC Decoderから取得したFrameと変換済みPixel Sourceの生存期間を管理する。
/// </summary>
class WicImageSource {
public:
	/// <summary>
	/// Wic Image Sourceを初期化する。
	/// </summary>
	/// <param name="path">対象ResourceのPath</param>
	WicImageSource(const std::filesystem::path &path) {

		CheckHResult(
		    CoCreateInstance(CLSID_WICImagingFactory, nullptr, CLSCTX_INPROC_SERVER, IID_PPV_ARGS(&m_imagingFactory)),
		    "CoCreateInstance WICImagingFactory");

		const AssetView asset = AssetStore::Read(path);
		if (asset.size > std::numeric_limits<DWORD>::max()) {

			throw std::runtime_error("テクスチャアセットが大きすぎます: " + CoreUtilities::PathToUtf8(path));

		}

		CheckHResult(m_imagingFactory->CreateStream(&m_stream), "IWICImagingFactory CreateStream");
		CheckHResult(m_stream->InitializeFromMemory(const_cast<BYTE *>(asset.data), static_cast<DWORD>(asset.size)),
		             "IWICStream InitializeFromMemory");
		CheckHResult(m_imagingFactory->CreateDecoderFromStream(m_stream.Get(), nullptr, WICDecodeMetadataCacheOnDemand,
		                                                       &m_decoder),
		             "CreateDecoderFromStream");

		CheckHResult(m_decoder->GetFrame(0, &m_frame), "IWICBitmapDecoder GetFrame");

	}
	/// <summary>
	/// Factoryを取得する。
	/// </summary>
	/// <returns>取得したFactoryを返す。</returns>
	IWICImagingFactory *GetFactory() const {

		return m_imagingFactory.Get();

	}
	/// <summary>
	/// Frameを取得する。
	/// </summary>
	/// <returns>取得したFrameを返す。</returns>
	IWICBitmapFrameDecode *GetFrame() const {

		return m_frame.Get();

	}

private:
	// imaging Factoryを保持する。
	ComPtr<IWICImagingFactory> m_imagingFactory;
	// streamを保持する。
	ComPtr<IWICStream> m_stream;
	// decoderを保持する。
	ComPtr<IWICBitmapDecoder> m_decoder;
	// frameを保持する。
	ComPtr<IWICBitmapFrameDecode> m_frame;

};

} // namespace

/// <summary>
/// Imageを読み込む。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <returns>読み込んだImageを返す。</returns>
ImageData ImageLoader::LoadImage(const std::filesystem::path &path) {

	const ImageFileInfo imageInfo = ReadImageFileInfo(path);
	constexpr size_t BytesPerPixel = 4;
	if (imageInfo.width > std::numeric_limits<size_t>::max() / BytesPerPixel ||
	    static_cast<size_t>(imageInfo.width) * BytesPerPixel > std::numeric_limits<size_t>::max() / imageInfo.height) {

		throw std::runtime_error("テクスチャのピクセルバッファが大きすぎます: " + CoreUtilities::PathToUtf8(path));

	}

	ImageData image;
	image.width = imageInfo.width;
	image.height = imageInfo.height;
	const size_t rowPitch = static_cast<size_t>(image.width) * BytesPerPixel;
	image.pixels.resize(rowPitch * image.height);
	DecodeImageFile(path, imageInfo, static_cast<UINT>(rowPitch), image.pixels.size(), image.pixels.data());
	return image;

}

/// <summary>
/// Image File Infoを読み取る。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <returns>読み取ったImage File Infoを返す。</returns>
ImageFileInfo ImageLoader::ReadImageFileInfo(const std::filesystem::path &path) {

	ScopedComInitialization comInitialization;
	WicImageSource imageSource(path);

	ImageFileInfo imageInfo;
	CheckHResult(imageSource.GetFrame()->GetSize(&imageInfo.width, &imageInfo.height), "IWICBitmapFrameDecode GetSize");
	if (imageInfo.width == 0 || imageInfo.height == 0) {

		throw std::runtime_error("テクスチャの大きさが0です: " + CoreUtilities::PathToUtf8(path));

	}
	return imageInfo;

}

/// <summary>
/// WICで画像をDecodeし、RGBA8のCPU Pixel Dataへ変換する。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <param name="imageInfo">Decode済みImageの幅・高さ・Pixel Format情報</param>
/// <param name="destinationRowPitch">出力先Textureの1行あたりByte数</param>
/// <param name="destinationSize">書込先領域のByte Size</param>
/// <param name="destination">読込結果を書き込む領域</param>
void ImageLoader::DecodeImageFile(const std::filesystem::path &path, const ImageFileInfo &imageInfo,
                                  UINT destinationRowPitch, size_t destinationSize, std::uint8_t *destination) {

	if (destination == nullptr) {

		throw std::runtime_error("テクスチャの復号先がnullです: " + CoreUtilities::PathToUtf8(path));

	}
	if (imageInfo.width == 0 || imageInfo.height == 0) {

		throw std::runtime_error("テクスチャの大きさが0です: " + CoreUtilities::PathToUtf8(path));

	}

	constexpr size_t BytesPerPixel = 4;
	const size_t sourceRowPitch = static_cast<size_t>(imageInfo.width) * BytesPerPixel;
	const size_t requiredSize =
	    static_cast<size_t>(destinationRowPitch) * static_cast<size_t>(imageInfo.height - 1) + sourceRowPitch;
	if (destinationRowPitch < sourceRowPitch || destinationSize < requiredSize ||
	    destinationSize > std::numeric_limits<UINT>::max()) {

		throw std::runtime_error("テクスチャの復号先の大きさが不正です: " + CoreUtilities::PathToUtf8(path));

	}

	ScopedComInitialization comInitialization;
	WicImageSource imageSource(path);

	UINT width = 0;
	UINT height = 0;
	CheckHResult(imageSource.GetFrame()->GetSize(&width, &height), "IWICBitmapFrameDecode GetSize");
	if (width != imageInfo.width || height != imageInfo.height) {

		throw std::runtime_error("復号中にテクスチャの大きさが変わりました: " + CoreUtilities::PathToUtf8(path));

	}

	ComPtr<IWICFormatConverter> formatConverter;
	CheckHResult(imageSource.GetFactory()->CreateFormatConverter(&formatConverter),
	             "IWICImagingFactory CreateFormatConverter");
	CheckHResult(formatConverter->Initialize(imageSource.GetFrame(), GUID_WICPixelFormat32bppRGBA,
	                                         WICBitmapDitherTypeNone, nullptr, 0.0, WICBitmapPaletteTypeCustom),
	             "IWICFormatConverter Initialize");

	CheckHResult(
	    formatConverter->CopyPixels(nullptr, destinationRowPitch, static_cast<UINT>(destinationSize), destination),
	    "IWICFormatConverter CopyPixels");

}
