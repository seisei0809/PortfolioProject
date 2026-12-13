#include "pch.h"

#include "ModelMaterialOverrides.h"
#include "AssetPack.h"
#include "CoreUtilities.h"
#include "JsonHelpers.h"

// Model設定を読むJSONの型。
using Json = nlohmann::json;

namespace ModelMaterialOverrides {

namespace {

/// <summary>
/// JSONからBlend Modeを読み取り、存在しない場合は失敗として返す。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <param name="key">検索するJSON Key</param>
/// <param name="destination">読込結果を書き込む領域</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool TryReadBlendMode(const Json &json, const char *key, BlendMode &destination) {

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_string()) {

		return false;

	}

	const std::string blendMode = CoreUtilities::ToLowerAscii(iterator->get<std::string>());
	if (blendMode == "opaque") {

		destination = BlendMode::Opaque;
		return true;

	}

	if (blendMode == "transparent") {

		destination = BlendMode::Transparent;
		return true;

	}
	if (blendMode == "additive") {

		destination = BlendMode::Additive;
		return true;

	}

	throw std::runtime_error("未定義のblendModeです: " + iterator->get<std::string>());

}

/// <summary>
/// 指定がある項目だけ、値を書き込む。
/// </summary>
/// <param name="hasValue">指定がある場合はtrue</param>
/// <param name="value">書き込む値</param>
/// <param name="destination">書き込む先</param>
template <typename T> void AssignIfSet(bool hasValue, const T &value, T &destination) {

	if (hasValue) {

		destination = value;

	}

}

/// <summary>
/// 指定がある色だけ、要素をすべて書き込む。
/// </summary>
/// <param name="hasValue">指定がある場合はtrue</param>
/// <param name="value">書き込む色</param>
/// <param name="destination">書き込む先</param>
template <size_t Count>
void AssignColorIfSet(bool hasValue, const float (&value)[Count], float (&destination)[Count]) {

	if (hasValue) {

		std::copy(std::begin(value), std::end(value), std::begin(destination));

	}

}

/// <summary>
/// 指定されたPathだけ書き込む。空のPathは指定なしとして扱う。
/// </summary>
/// <param name="value">書き込むPath</param>
/// <param name="destination">書き込む先</param>
void AssignPathIfSet(const std::filesystem::path &value, std::filesystem::path &destination) {

	if (!value.empty()) {

		destination = value;

	}

}

} // namespace

/// <summary>
/// Model設定に書かれたPathを、Model設定のフォルダーからの位置へ直す。
/// </summary>
/// <param name="modelDirectory">Model Assetの基準Directory</param>
/// <param name="configuredPath">設定に書かれたPath</param>
/// <returns>解決したModel Relative Pathを返す。</returns>
std::filesystem::path ResolveModelRelativePath(const std::filesystem::path &modelDirectory,
                                               const std::filesystem::path &configuredPath) {

	if (configuredPath.empty()) {

		return {};

	}

	if (configuredPath.is_absolute()) {

		return configuredPath;

	}

	if (AssetStore::Contains(configuredPath)) {

		return configuredPath;

	}

	return modelDirectory / configuredPath;

}

/// <summary>
/// Material Overrideを読み取る。
/// </summary>
/// <param name="modelDirectory">Model Assetの基準Directory</param>
/// <param name="json">解析対象JSON</param>
/// <returns>読み取ったMaterial Overrideを返す。</returns>
MaterialOverride ReadMaterialOverride(const std::filesystem::path &modelDirectory, const Json &json) {

	MaterialOverride materialOverride;
	materialOverride.hasDiffuseColor =
	    JsonHelpers::TryReadFloatArray(json, "diffuseColor", materialOverride.diffuseColor, 4);
	materialOverride.hasAmbientColor =
	    JsonHelpers::TryReadFloatArray(json, "ambientColor", materialOverride.ambientColor, 4);
	materialOverride.hasSpecularColor =
	    JsonHelpers::TryReadFloatArray(json, "specularColor", materialOverride.specularColor, 4);
	materialOverride.hasEmissiveColor =
	    JsonHelpers::TryReadFloatArray(json, "emissiveColor", materialOverride.emissiveColor, 4);
	materialOverride.hasShadeColor = JsonHelpers::TryReadFloatArray(json, "shadeColor", materialOverride.shadeColor, 4);
	materialOverride.hasShininess = JsonHelpers::TryReadFloat(json, "shininess", materialOverride.shininess);
	materialOverride.hasShadowThreshold =
	    JsonHelpers::TryReadFloat(json, "shadowThreshold", materialOverride.shadowThreshold);
	materialOverride.hasShadowSmoothness =
	    JsonHelpers::TryReadFloat(json, "shadowSmoothness", materialOverride.shadowSmoothness);
	materialOverride.hasSpecularStrength =
	    JsonHelpers::TryReadFloat(json, "specularStrength", materialOverride.specularStrength);
	materialOverride.hasNormalStrength =
	    JsonHelpers::TryReadFloat(json, "normalStrength", materialOverride.normalStrength);
	materialOverride.hasVisible = JsonHelpers::TryReadBool(json, "visible", materialOverride.visible);
	materialOverride.hasBlendMode = TryReadBlendMode(json, "blendMode", materialOverride.blendMode);

	const auto textures = json.find("textures");
	if (textures != json.end() && textures->is_object()) {

		const auto readTexturePath = [&](const char *key) {

			const auto iterator = textures->find(key);
			if (iterator == textures->end() || !iterator->is_string()) {

				return std::filesystem::path{};

			}

			return ResolveModelRelativePath(modelDirectory, CoreUtilities::PathFromUtf8(iterator->get<std::string>()));

		};

		materialOverride.baseTexturePath = readTexturePath("base");
		materialOverride.shadowTexturePath = readTexturePath("shadow");
		materialOverride.specularTexturePath = readTexturePath("specular");
		materialOverride.emissionTexturePath = readTexturePath("emission");
		materialOverride.normalTexturePath = readTexturePath("normal");

	}

	return materialOverride;

}

/// <summary>
/// Model File由来のMaterialへ、設定Fileで指定された色・光沢・影・表示・合成・Textureだけを上書きする。
/// </summary>
/// <param name="materialOverride">設定Fileから読んだ上書き</param>
/// <param name="material">上書きする先</param>
void ApplyMaterialOverride(const MaterialOverride &materialOverride, Material &material) {

	MaterialConstants &constants = material.constants;
	AssignColorIfSet(materialOverride.hasDiffuseColor, materialOverride.diffuseColor, constants.diffuseColor);
	AssignColorIfSet(materialOverride.hasAmbientColor, materialOverride.ambientColor, constants.ambientColor);
	AssignColorIfSet(materialOverride.hasSpecularColor, materialOverride.specularColor, constants.specularColor);
	AssignColorIfSet(materialOverride.hasEmissiveColor, materialOverride.emissiveColor, constants.emissiveColor);
	AssignColorIfSet(materialOverride.hasShadeColor, materialOverride.shadeColor, constants.shadeColor);
	// optionsは光沢・影の閾値・影のぼかし・反射の強さの順に並ぶ。
	AssignIfSet(materialOverride.hasShininess, materialOverride.shininess, constants.options[0]);
	AssignIfSet(materialOverride.hasShadowThreshold, materialOverride.shadowThreshold, constants.options[1]);
	AssignIfSet(materialOverride.hasShadowSmoothness, materialOverride.shadowSmoothness, constants.options[2]);
	AssignIfSet(materialOverride.hasSpecularStrength, materialOverride.specularStrength, constants.options[3]);
	AssignIfSet(materialOverride.hasNormalStrength, materialOverride.normalStrength, constants.normalStrength);
	AssignIfSet(materialOverride.hasVisible, materialOverride.visible, material.visible);
	AssignIfSet(materialOverride.hasBlendMode, materialOverride.blendMode, material.blendMode);
	AssignPathIfSet(materialOverride.baseTexturePath, material.baseTexturePath);
	AssignPathIfSet(materialOverride.shadowTexturePath, material.shadowTexturePath);
	AssignPathIfSet(materialOverride.specularTexturePath, material.specularTexturePath);
	AssignPathIfSet(materialOverride.emissionTexturePath, material.emissionTexturePath);
	AssignPathIfSet(materialOverride.normalTexturePath, material.normalTexturePath);

}

/// <summary>
/// Model設定にある既定のMaterialの上書きを、全Slotへ当てる。
/// </summary>
/// <param name="material">上書きを適用するMaterial</param>
/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
void ApplyDefaultMaterialOverrides(Material &material,
                                   const std::unordered_map<std::string, MaterialOverride> &materialOverrides) {

	const auto iterator = materialOverrides.find("default");
	if (iterator != materialOverrides.end()) {

		ApplyMaterialOverride(iterator->second, material);

	}

}


} // namespace ModelMaterialOverrides
