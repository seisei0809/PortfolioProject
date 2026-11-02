#include "pch.h"

#include "JsonHelpers.h"
#include "CoreUtilities.h"

namespace JsonHelpers {

/// <summary>
/// Lower String形式へ値を変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>ASCII英字を小文字化した文字列を返す。</returns>
std::string ToLowerString(std::string text) {

	return CoreUtilities::ToLowerAscii(std::move(text));

}

/// <summary>
/// JSONからStringを読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadString(const nlohmann::json &json, const char *key, std::string &destination) {

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_string()) {

		return false;

	}

	destination = iterator->get<std::string>();
	return true;

}

/// <summary>
/// JSONからFloatを読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadFloat(const nlohmann::json &json, const char *key, float &destination) {

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_number()) {

		return false;

	}

	destination = iterator->get<float>();
	return true;

}

/// <summary>
/// JSONからUnsigned Intを読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadUnsignedInt(const nlohmann::json &json, const char *key, UINT &destination) {

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_number_integer()) {

		return false;

	}

	const int value = iterator->get<int>();
	if (value < 0) {

		return false;

	}

	destination = static_cast<UINT>(value);
	return true;

}

/// <summary>
/// JSONからBoolを読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadBool(const nlohmann::json &json, const char *key, bool &destination) {

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_boolean()) {

		return false;

	}

	destination = iterator->get<bool>();
	return true;

}

/// <summary>
/// JSONからFloat Arrayを読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <param name="destinationCount">destinationの要素数</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadFloatArray(const nlohmann::json &json, const char *key, float *destination, size_t destinationCount) {

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_array()) {

		return false;

	}

	const size_t count = std::min<size_t>(iterator->size(), destinationCount);
	if (count != destinationCount && !(destinationCount == 4 && count == 3)) {

		return false;

	}

	for (size_t i = 0; i < count; ++i) {

		if (!iterator->at(i).is_number()) {

			return false;

		}

		destination[i] = iterator->at(i).get<float>();

	}

	if (destinationCount == 4 && count == 3) {

		destination[3] = 1.0f;

	}

	return true;

}

/// <summary>
/// JSONからFloat3を読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadFloat3(const nlohmann::json &json, const char *key, DirectX::XMFLOAT3 &destination) {

	float values[3] = {};
	if (!TryReadFloatArray(json, key, values, 3)) {

		return false;

	}

	destination = {values[0], values[1], values[2]};
	return true;

}

/// <summary>
/// JSONからFloat4を読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadFloat4(const nlohmann::json &json, const char *key, DirectX::XMFLOAT4 &destination) {

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_array()) {

		return false;

	}

	const size_t count = std::min<size_t>(iterator->size(), 4);
	if (count != 3 && count != 4) {

		return false;

	}

	float values[4] = {destination.x, destination.y, destination.z, destination.w};
	for (size_t i = 0; i < count; ++i) {

		if (!iterator->at(i).is_number()) {

			return false;

		}

		values[i] = iterator->at(i).get<float>();

	}

	if (count == 3) {

		values[3] = 1.0f;

	}

	destination = {values[0], values[1], values[2], values[3]};
	return true;

}

} // namespace JsonHelpers
