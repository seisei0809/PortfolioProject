#include "pch.h"

#include "CoreUtilities.h"

namespace CoreUtilities {

/// <summary>
/// HRESULTの失敗を検出し、DirectX処理の例外へ変換する。
/// </summary>
/// <param name="result">API呼出しの成功・失敗結果</param>
/// <param name="operation">失敗時Messageへ表示する操作名</param>
void CheckHResult(HRESULT result, std::string_view operation) {

	if (SUCCEEDED(result)) {

		return;

	}

	std::ostringstream message;
	message
		<< operation
		<< " failed with HRESULT 0x"
		<< std::hex
		<< static_cast<unsigned long>(result);
	throw std::runtime_error(message.str());

}

/// <summary>
/// Win32 APIの失敗値を検出し、操作名を含むRuntime Errorへ変換する。
/// </summary>
/// <param name="succeeded">API呼出し成功ならtrueを書き込む出力先</param>
/// <param name="operation">失敗時Messageへ表示する操作名</param>
void CheckWin32Result(BOOL succeeded, std::string_view operation) {

	if (succeeded) {

		return;

	}

	std::ostringstream message;
	message
		<< operation
		<< " failed with Win32 error "
		<< GetLastError();
	throw std::runtime_error(message.str());

}

/// <summary>
/// Lower Ascii形式へ値を変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>ASCII英字を小文字化した文字列を返す。</returns>
std::string ToLowerAscii(std::string text) {

	for (char& character : text) {

		character = static_cast<char>(
			std::tolower(static_cast<unsigned char>(character)));

	}

	return text;

}

/// <summary>
/// UTF-8文字列をWin32 APIで使うUTF-16 Wide Stringへ変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>UTF-16 Wide Stringへ変換した文字列を返す。</returns>
std::wstring Utf8ToWideString(std::string_view text) {

	if (text.empty()) {

		return L"";

	}
	if (text.size() > static_cast<std::size_t>(std::numeric_limits<int>::max())) {

		throw std::runtime_error("UTF-8 text is too long.");

	}

	const int sourceLength = static_cast<int>(text.size());
	const int destinationLength = MultiByteToWideChar(
		CP_UTF8,
		MB_ERR_INVALID_CHARS,
		text.data(),
		sourceLength,
		nullptr,
		0);
	if (destinationLength <= 0) {

		throw std::runtime_error("UTF-8 to UTF-16 conversion failed.");

	}

	std::wstring destination(
		static_cast<std::size_t>(destinationLength),
		L'\0');
	const int convertedLength = MultiByteToWideChar(
		CP_UTF8,
		MB_ERR_INVALID_CHARS,
		text.data(),
		sourceLength,
		destination.data(),
		destinationLength);
	if (convertedLength != destinationLength) {

		throw std::runtime_error("UTF-8 to UTF-16 conversion failed.");

	}

	return destination;

}

/// <summary>
/// UTF-16 Wide StringをUTF-8文字列へ変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>文字列変換結果を返す。</returns>
std::string WideStringToUtf8(std::wstring_view text) {

	if (text.empty()) {

		return "";

	}
	if (text.size() > static_cast<std::size_t>(std::numeric_limits<int>::max())) {

		throw std::runtime_error("UTF-16 text is too long.");

	}

	const int sourceLength = static_cast<int>(text.size());
	const int destinationLength = WideCharToMultiByte(
		CP_UTF8,
		WC_ERR_INVALID_CHARS,
		text.data(),
		sourceLength,
		nullptr,
		0,
		nullptr,
		nullptr);
	if (destinationLength <= 0) {

		throw std::runtime_error("UTF-16 to UTF-8 conversion failed.");

	}

	std::string destination(
		static_cast<std::size_t>(destinationLength),
		'\0');
	const int convertedLength = WideCharToMultiByte(
		CP_UTF8,
		WC_ERR_INVALID_CHARS,
		text.data(),
		sourceLength,
		destination.data(),
		destinationLength,
		nullptr,
		nullptr);
	if (convertedLength != destinationLength) {

		throw std::runtime_error("UTF-16 to UTF-8 conversion failed.");

	}

	return destination;

}

/// <summary>
/// UTF-8 TextをSDF Glyph処理で使うUnicode Code Point列へDecodeする。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>文字列変換結果を返す。</returns>
std::u32string Utf8ToUtf32(std::string_view text) {

	const std::wstring wideText = Utf8ToWideString(text);
	std::u32string codePoints;
	codePoints.reserve(wideText.size());

	for (std::size_t characterIndex = 0;
		characterIndex < wideText.size();
		++characterIndex) {

		const std::uint32_t firstCodeUnit = static_cast<std::uint16_t>(
			wideText[characterIndex]);
		if (firstCodeUnit >= 0xD800 && firstCodeUnit <= 0xDBFF) {

			if (characterIndex + 1 >= wideText.size()) {

				throw std::runtime_error("UTF-16 surrogate pair is incomplete.");

			}

			const std::uint32_t secondCodeUnit = static_cast<std::uint16_t>(
				wideText[++characterIndex]);
			if (secondCodeUnit < 0xDC00 || secondCodeUnit > 0xDFFF) {

				throw std::runtime_error("UTF-16 surrogate pair is invalid.");

			}

			const std::uint32_t codePoint =
				0x10000 +
				((firstCodeUnit - 0xD800) << 10) +
				(secondCodeUnit - 0xDC00);
			codePoints.push_back(static_cast<char32_t>(codePoint));
			continue;

		}
		if (firstCodeUnit >= 0xDC00 && firstCodeUnit <= 0xDFFF) {

			throw std::runtime_error("UTF-16 surrogate pair is invalid.");

		}

		codePoints.push_back(static_cast<char32_t>(firstCodeUnit));

	}

	return codePoints;

}

/// <summary>
/// UTF-8文字列をWindowsで扱うfilesystem::pathへ変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>UTF-8文字列から生成したfilesystem::pathを返す。</returns>
std::filesystem::path PathFromUtf8(std::string_view text) {

	return std::filesystem::path(Utf8ToWideString(text));

}

/// <summary>
/// filesystem::pathをC ABIやCache Keyで使うUTF-8文字列へ変換する。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <returns>文字列変換結果を返す。</returns>
std::string PathToUtf8(const std::filesystem::path& path) {

	return WideStringToUtf8(path.native());

}

}
