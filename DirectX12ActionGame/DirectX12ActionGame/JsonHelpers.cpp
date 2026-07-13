#include "pch.h"

#include "JsonHelpers.h"

namespace JsonHelpers{

std::string ToLowerString(std::string text){

	for (char& character : text){

		character = static_cast<char>(std::tolower(static_cast<unsigned char>(character)));

	}

	return text;

}

bool TryReadString(const nlohmann::json& json, const char* key, std::string& destination){

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_string()){

		return false;

	}

	destination = iterator->get<std::string>();
	return true;

}

bool TryReadFloat(const nlohmann::json& json, const char* key, float& destination){

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_number()){

		return false;

	}

	destination = iterator->get<float>();
	return true;

}

bool TryReadUnsignedInt(const nlohmann::json& json, const char* key, UINT& destination){

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_number_integer()){

		return false;

	}

	const int value = iterator->get<int>();
	if (value < 0){

		return false;

	}

	destination = static_cast<UINT>(value);
	return true;

}

bool TryReadBool(const nlohmann::json& json, const char* key, bool& destination){

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_boolean()){

		return false;

	}

	destination = iterator->get<bool>();
	return true;

}

bool TryReadFloatArray(
	const nlohmann::json& json,
	const char* key,
	float* destination,
	size_t destinationCount){

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_array()){

		return false;

	}

	const size_t count = std::min<size_t>(iterator->size(), destinationCount);
	if (count != destinationCount &&
		!(destinationCount == 4 && count == 3)){

		return false;

	}

	for (size_t i = 0; i < count; ++i){

		if (!iterator->at(i).is_number()){

			return false;

		}

		destination[i] = iterator->at(i).get<float>();

	}

	if (destinationCount == 4 && count == 3){

		destination[3] = 1.0f;

	}

	return true;

}

bool TryReadFloat3(const nlohmann::json& json, const char* key, DirectX::XMFLOAT3& destination){

	float values[3] = {};
	if (!TryReadFloatArray(json, key, values, 3)){

		return false;

	}

	destination = { values[0], values[1], values[2] };
	return true;

}

bool TryReadFloat4(const nlohmann::json& json, const char* key, DirectX::XMFLOAT4& destination){

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_array()){

		return false;

	}

	const size_t count = std::min<size_t>(iterator->size(), 4);
	if (count != 3 && count != 4){

		return false;

	}

	float values[4] = { destination.x, destination.y, destination.z, destination.w };
	for (size_t i = 0; i < count; ++i){

		if (!iterator->at(i).is_number()){

			return false;

		}

		values[i] = iterator->at(i).get<float>();

	}

	if (count == 3){

		values[3] = 1.0f;

	}

	destination = { values[0], values[1], values[2], values[3] };
	return true;

}

}
