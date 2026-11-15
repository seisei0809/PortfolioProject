#pragma once

#include "MaterialTypes.h"

/// <summary>
/// ImageFileInfoで受け渡すDataをまとめる構造体。
/// </summary>
struct ImageFileInfo {

	// 画像の幅（pixel）。
	UINT width = 0;
	// 画像の高さ（pixel）。
	UINT height = 0;

};

/// <summary>
/// ImageLoaderが担当する入力を読み込み、Runtimeで使うDataへ変換する。
/// </summary>
class ImageLoader {
public:
	// AssetPack上の画像をCPU側RGBA8へデコードする。
	// 非同期Preloadではこの結果だけをWorker Threadで作り、DirectX12 Resource作成はMain Threadに残す。
	/// <summary>
	/// 画像を復号し、RGBA 8bitの画素へ変換して返す。
	/// </summary>
	/// <param name="path">対象ResourceのPath</param>
	/// <returns>読み込んだImageを返す。</returns>
	static ImageData LoadImage(const std::filesystem::path &path);
	/// <summary>
	/// Image File Infoを読み取る。
	/// </summary>
	/// <param name="path">対象ResourceのPath</param>
	/// <returns>読み取ったImage File Infoを返す。</returns>
	static ImageFileInfo ReadImageFileInfo(const std::filesystem::path &path);
	/// <summary>
	/// WICで画像をDecodeし、RGBA8のCPU Pixel Dataへ変換する。
	/// </summary>
	/// <param name="path">対象ResourceのPath</param>
	/// <param name="imageInfo">Decode済みImageの幅・高さ・Pixel Format情報</param>
	/// <param name="destinationRowPitch">出力先Textureの1行あたりByte数</param>
	/// <param name="destinationSize">書込先領域のByte Size</param>
	/// <param name="destination">読込結果を書き込む領域</param>
	static void DecodeImageFile(const std::filesystem::path &path, const ImageFileInfo &imageInfo,
	                            UINT destinationRowPitch, size_t destinationSize, std::uint8_t *destination);

};
