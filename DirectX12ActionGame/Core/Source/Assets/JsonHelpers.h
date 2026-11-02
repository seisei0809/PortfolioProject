#pragma once

namespace JsonHelpers {

/// <summary>
/// Lower String形式へ値を変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>ASCII英字を小文字化した文字列を返す。</returns>
std::string ToLowerString(std::string text);
/// <summary>
/// JSONからStringを読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadString(const nlohmann::json &json, const char *key, std::string &destination);
/// <summary>
/// JSONからFloatを読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadFloat(const nlohmann::json &json, const char *key, float &destination);
/// <summary>
/// JSONからUnsigned Intを読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadUnsignedInt(const nlohmann::json &json, const char *key, UINT &destination);
/// <summary>
/// JSONからBoolを読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadBool(const nlohmann::json &json, const char *key, bool &destination);
/// <summary>
/// JSONからFloat Arrayを読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <param name="destinationCount">destinationの要素数</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadFloatArray(const nlohmann::json &json, const char *key, float *destination, size_t destinationCount);
/// <summary>
/// JSONからFloat3を読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadFloat3(const nlohmann::json &json, const char *key, DirectX::XMFLOAT3 &destination);
/// <summary>
/// JSONからFloat4を読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadFloat4(const nlohmann::json &json, const char *key, DirectX::XMFLOAT4 &destination);

} // namespace JsonHelpers
