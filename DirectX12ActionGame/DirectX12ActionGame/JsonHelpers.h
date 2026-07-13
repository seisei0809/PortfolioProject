#pragma once

namespace JsonHelpers{

std::string ToLowerString(std::string text);

bool TryReadString(const nlohmann::json& json, const char* key, std::string& destination);

bool TryReadFloat(const nlohmann::json& json, const char* key, float& destination);

bool TryReadUnsignedInt(const nlohmann::json& json, const char* key, UINT& destination);

bool TryReadBool(const nlohmann::json& json, const char* key, bool& destination);

bool TryReadFloatArray(
	const nlohmann::json& json,
	const char* key,
	float* destination,
	size_t destinationCount);

bool TryReadFloat3(const nlohmann::json& json, const char* key, DirectX::XMFLOAT3& destination);

bool TryReadFloat4(const nlohmann::json& json, const char* key, DirectX::XMFLOAT4& destination);

}
