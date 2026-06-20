#include "pch.h"

#include "FileLoader.h"

std::vector<std::uint8_t> FileLoader::LoadBinaryFile(const std::filesystem::path& path){

	// CSOファイルは文字列ではなくバイナリなので、binary指定で開く。
	// ateを付けると、開いた直後に末尾へ移動するため、ファイルサイズを取りやすい。
	std::ifstream file(path, std::ios::binary | std::ios::ate);
	if (!file){

		throw std::runtime_error("Failed to open file: " + path.string());

	}

	// tellgで現在位置を取得する。
	// ateで末尾にいるため、この値がそのままファイルサイズになる。
	const std::streamsize fileSize = file.tellg();
	if (fileSize <= 0){

		throw std::runtime_error("File is empty: " + path.string());

	}

	// CSOを丸ごと保持するためのバッファを用意する。
	// PipelineState作成時に、このバッファの先頭アドレスとサイズを渡す。
	std::vector<std::uint8_t> buffer(static_cast<size_t>(fileSize));

	// 読み込み位置を先頭へ戻してから、ファイル全体を読む。
	file.seekg(0, std::ios::beg);

	if (!file.read(reinterpret_cast<char*>(buffer.data()), fileSize)){

		throw std::runtime_error("Failed to read file: " + path.string());

	}

	return buffer;

}
