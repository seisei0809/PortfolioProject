#pragma once

namespace CoreUtilities {

/// <summary>
/// HRESULTの失敗を検出し、DirectX処理の例外へ変換する。
/// </summary>
/// <param name="result">API呼出しの成功・失敗結果</param>
/// <param name="operation">失敗時Messageへ表示する操作名</param>
void CheckHResult(HRESULT result, std::string_view operation);
/// <summary>
/// Win32 APIの失敗値を検出し、操作名を含むRuntime Errorへ変換する。
/// </summary>
/// <param name="succeeded">API呼出し成功ならtrueを書き込む出力先</param>
/// <param name="operation">失敗時Messageへ表示する操作名</param>
void CheckWin32Result(BOOL succeeded, std::string_view operation);
/// <summary>
/// Lower Ascii形式へ値を変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>ASCII英字を小文字化した文字列を返す。</returns>
std::string ToLowerAscii(std::string text);
/// <summary>
/// UTF-8文字列をWin32 APIで使うUTF-16 Wide Stringへ変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>UTF-16 Wide Stringへ変換した文字列を返す。</returns>
std::wstring Utf8ToWideString(std::string_view text);
/// <summary>
/// UTF-16 Wide StringをUTF-8文字列へ変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>文字列変換結果を返す。</returns>
std::string WideStringToUtf8(std::wstring_view text);
/// <summary>
/// UTF-8 TextをSDF Glyph処理で使うUnicodeのコードポイント列へDecodeする。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>文字列変換結果を返す。</returns>
std::u32string Utf8ToUtf32(std::string_view text);
/// <summary>
/// UTF-8文字列をWindowsで扱うfilesystem::pathへ変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>UTF-8文字列から生成したfilesystem::pathを返す。</returns>
std::filesystem::path PathFromUtf8(std::string_view text);
/// <summary>
/// filesystem::pathをC ABIやCache Keyで使うUTF-8文字列へ変換する。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <returns>文字列変換結果を返す。</returns>
std::string PathToUtf8(const std::filesystem::path &path);

} // namespace CoreUtilities
