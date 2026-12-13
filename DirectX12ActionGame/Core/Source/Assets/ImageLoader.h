#pragma once

#include "MaterialTypes.h"

/// <summary>
/// 画像を復号せずにヘッダーから読んだ幅と高さ。
/// </summary>
struct ImageFileInfo {

	// 画像の幅（pixel）。
	UINT width = 0;
	// 画像の高さ（pixel）。
	UINT height = 0;

};

/// <summary>
/// Pack内の画像（PNGなど）をWICで復号し、RGBA8の画素にする。
/// </summary>
class ImageLoader {
public:
	/// <summary>
	/// 画像を復号し、RGBA 8bitの画素へ変換して返す。GPUへは触らないのでWorker Threadから呼べる。
	/// </summary>
	/// <param name="path">画像のPath</param>
	/// <returns>読み込んだ画素と大きさ</returns>
	static ImageData LoadImage(const std::filesystem::path &path);
	/// <summary>
	/// 画像を復号せずに、ヘッダーから幅と高さを読む。
	/// </summary>
	/// <param name="path">画像のPath</param>
	/// <returns>読み取ったImage File Infoを返す。</returns>
	static ImageFileInfo ReadImageFileInfo(const std::filesystem::path &path);
	/// <summary>
	/// WICで画像をDecodeし、RGBA8のCPU Pixel Dataへ変換する。
	/// </summary>
	/// <param name="path">画像のPath</param>
	/// <param name="imageInfo">Decode済みImageの幅・高さ・Pixel Format情報</param>
	/// <param name="destinationRowPitch">出力先Textureの1行あたりByte数</param>
	/// <param name="destinationSize">書込先領域のByte Size</param>
	/// <param name="destination">読込結果を書き込む領域</param>
	static void DecodeImageFile(const std::filesystem::path &path, const ImageFileInfo &imageInfo,
	                            UINT destinationRowPitch, size_t destinationSize, std::uint8_t *destination);

};
