#include "pch.h"

#include "ImageLoader.h"
#include "AssetPack.h"
#include "CoreUtilities.h"

namespace {

/// <summary>
/// 現在ThreadのCOM初期化と解除をRAIIで対にする。
/// </summary>
class ScopedComInitialization {
public:
	/// <summary>
	/// このThreadでCOMを初期化し、破棄の時に対になる終了処理をする。
	/// </summary>
	ScopedComInitialization() {

		m_result = CoInitializeEx(nullptr, COINIT_MULTITHREADED);
		if (FAILED(m_result) && m_result != RPC_E_CHANGED_MODE) {

			CoreUtilities::CheckHResult(m_result, "CoInitializeEx ImageLoader");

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
	// CoInitializeExの結果。成功した時だけ終了時に解除する。
	HRESULT m_result = E_FAIL;

};

/// <summary>
/// WIC Decoderから取得したFrameと変換済みPixel Sourceの生存期間を管理する。
/// </summary>
class WicImageSource {
public:
	/// <summary>
	/// 画像のバイト列からWICの読み込み元を作る。
	/// </summary>
	/// <param name="path">対象ResourceのPath</param>
	WicImageSource(const std::filesystem::path &path) {

		CoreUtilities::CheckHResult(
		    CoCreateInstance(CLSID_WICImagingFactory, nullptr, CLSCTX_INPROC_SERVER, IID_PPV_ARGS(&m_imagingFactory)),
		    "CoCreateInstance WICImagingFactory");

		const AssetView asset = AssetStore::Read(path);
		if (asset.size > std::numeric_limits<DWORD>::max()) {

			throw std::runtime_error("テクスチャアセットが大きすぎます: " + CoreUtilities::PathToUtf8(path));

		}

		CoreUtilities::CheckHResult(m_imagingFactory->CreateStream(&m_stream), "IWICImagingFactory CreateStream");
		CoreUtilities::CheckHResult(m_stream->InitializeFromMemory(const_cast<BYTE *>(asset.data), static_cast<DWORD>(asset.size)),
		             "IWICStream InitializeFromMemory");
		CoreUtilities::CheckHResult(m_imagingFactory->CreateDecoderFromStream(m_stream.Get(), nullptr, WICDecodeMetadataCacheOnDemand,
		                                                       &m_decoder),
		             "CreateDecoderFromStream");

		CoreUtilities::CheckHResult(m_decoder->GetFrame(0, &m_frame), "IWICBitmapDecoder GetFrame");

	}
	/// <summary>
	/// WICの画像Factoryを返す。最初の呼出しで作る。
	/// </summary>
	/// <returns>取得したFactoryを返す。</returns>
	IWICImagingFactory *GetFactory() const {

		return m_imagingFactory.Get();

	}
	/// <summary>
	/// 画像の最初のFrameを取り出す。
	/// </summary>
	/// <returns>取得したFrameを返す。</returns>
	IWICBitmapFrameDecode *GetFrame() const {

		return m_frame.Get();

	}

private:
	// WICの画像の読み込みの入口。
	ComPtr<IWICImagingFactory> m_imagingFactory;
	// メモリ上の画像を読むStream。
	ComPtr<IWICStream> m_stream;
	// 画像の形式に合ったDecoder。
	ComPtr<IWICBitmapDecoder> m_decoder;
	// 画像の最初のFrame。
	ComPtr<IWICBitmapFrameDecode> m_frame;

};

} // namespace

/// <summary>
/// 画像を復号し、RGBA 8bitの画素へ変換して返す。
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
	CoreUtilities::CheckHResult(imageSource.GetFrame()->GetSize(&imageInfo.width, &imageInfo.height), "IWICBitmapFrameDecode GetSize");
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
	CoreUtilities::CheckHResult(imageSource.GetFrame()->GetSize(&width, &height), "IWICBitmapFrameDecode GetSize");
	if (width != imageInfo.width || height != imageInfo.height) {

		throw std::runtime_error("復号中にテクスチャの大きさが変わりました: " + CoreUtilities::PathToUtf8(path));

	}

	ComPtr<IWICFormatConverter> formatConverter;
	CoreUtilities::CheckHResult(imageSource.GetFactory()->CreateFormatConverter(&formatConverter),
	             "IWICImagingFactory CreateFormatConverter");
	CoreUtilities::CheckHResult(formatConverter->Initialize(imageSource.GetFrame(), GUID_WICPixelFormat32bppRGBA,
	                                         WICBitmapDitherTypeNone, nullptr, 0.0, WICBitmapPaletteTypeCustom),
	             "IWICFormatConverter Initialize");

	CoreUtilities::CheckHResult(
	    formatConverter->CopyPixels(nullptr, destinationRowPitch, static_cast<UINT>(destinationSize), destination),
	    "IWICFormatConverter CopyPixels");

}
