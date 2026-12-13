#include "pch.h"

#include "ModelLoader.h"
#include "AssetPack.h"
#include "CoreUtilities.h"
#include "ModelMaterialOverrides.h"
#include "ModelPrimitives.h"
#include "ModelSettingsReader.h"

// Model設定を読むJSONの型。
using Json = nlohmann::json;

/// <summary>
/// Model設定のJSONを読む。
/// </summary>
/// <param name="path">Model設定のJSONのPath</param>
/// <returns>読み込んだModelの設定</returns>
ModelLoadSettings ModelLoader::LoadModelConfig(const std::filesystem::path &path) {

	const Json root = Json::parse(AssetStore::ReadText(path));
	return ModelSettingsReader::ReadModelLoadSettings(root, path.parent_path());

}

/// <summary>
/// 実行時に作るModelの指定を、読み込み設定へ反映する。
/// </summary>
/// <param name="settings">反映先の読み込み設定</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
void ModelLoader::ApplyRuntimeImportOptions(ModelLoadSettings &settings, bool useSkinning, bool useMorphTargets) {

	if (useMorphTargets && !useSkinning) {

		throw std::invalid_argument("モーフの対象を使うにはスキニングが必要です。");

	}

	constexpr std::string_view SkinningSuffix = ":skinning";
	constexpr std::string_view MorphTargetsSuffix = ":morphTargets";
	const auto sourceSuffix = settings.modelKey.find(":sourceUnits=");
	if (sourceSuffix != std::string::npos) {

		settings.modelKey.erase(sourceSuffix);

	}
	if (settings.modelKey.ends_with(MorphTargetsSuffix)) {

		settings.modelKey.erase(settings.modelKey.size() - MorphTargetsSuffix.size());

	}
	if (settings.modelKey.ends_with(SkinningSuffix)) {

		settings.modelKey.erase(settings.modelKey.size() - SkinningSuffix.size());

	}

	settings.useSkinning = useSkinning;
	settings.useMorphTargets = useMorphTargets;
	if (settings.useSkinning) {

		settings.modelKey += SkinningSuffix;

	}
	if (settings.useMorphTargets) {

		settings.modelKey += MorphTargetsSuffix;

	}
	if (settings.sourceUnitScale > 0) {

		std::uint32_t sourceBits = 0;
		std::memcpy(&sourceBits, &settings.sourceUnitScale, sizeof(sourceBits));
		settings.modelKey += ":sourceUnits=" + std::to_string(sourceBits);

	}
	if (settings.preserveOrigin) {

		settings.modelKey += ":preserveOrigin";

	}

}

/// <summary>
/// Scene設定のJSONから、読み込むModelの一覧を作る。
/// </summary>
/// <param name="path">Scene設定のJSONのPath</param>
/// <returns>Sceneに置くModelの設定の一覧</returns>
std::vector<ModelLoadSettings> ModelLoader::LoadSceneConfig(const std::filesystem::path &path) {

	const Json root = Json::parse(AssetStore::ReadText(path));
	const auto models = root.find("models");
	if (models == root.end() || !models->is_array()) {

		throw std::runtime_error("シーンの設定にmodels配列が必要です: " + CoreUtilities::PathToUtf8(path));

	}

	const std::filesystem::path configDirectory = path.parent_path();
	std::vector<ModelLoadSettings> settings;
	for (const Json &modelJson : *models) {

		ModelSettingsReader::AppendModelLoadSettings(settings, modelJson, configDirectory);

	}

	return settings;

}

/// <summary>
/// Model設定に従ってModelのFileを読み、頂点・Material・骨・Animationを取り出す。
/// </summary>
/// <param name="settings">読み込むModelの設定</param>
/// <returns>読み込んだ頂点・Material・骨・Animation</returns>
MeshData ModelLoader::LoadModel(const ModelLoadSettings &settings) {

	if (settings.defaultModel != DefaultModelType::None) {

		return LoadDefaultModel(settings.defaultModel, settings.materialOverrides);

	}

	if (settings.modelPath.empty()) {

		throw std::runtime_error("モデルの設定にpathもdefaultModelもありません。");

	}

	MeshData meshData = LoadModelFile(settings.modelPath, settings.materialOverrides, settings.useSkinning,
	                                  settings.useMorphTargets, settings.sourceUnitScale);
	// 原点を保つ指定では、配置時に最下点を置き場所へ合わせる持ち上げ量を0にする。
	if (settings.preserveOrigin) {

		meshData.boundsMinY = 0.0f;

	}
	return meshData;

}

/// <summary>
/// Fileを使わない組み込みのMesh（箱・Capsule）を作る。
/// </summary>
/// <param name="defaultModel">作る組み込みの形（箱・Capsule）</param>
/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
/// <returns>組み込みの形のMesh Data</returns>
MeshData ModelLoader::LoadDefaultModel(DefaultModelType defaultModel,
                                       const std::unordered_map<std::string, MaterialOverride> &materialOverrides) {

	if (defaultModel == DefaultModelType::Cube) {

		MeshData meshData = ModelPrimitives::CreateCubeMeshData();
		ModelMaterialOverrides::ApplyDefaultMaterialOverrides(meshData.materials.front(), materialOverrides);

		return meshData;

	}

	if (defaultModel == DefaultModelType::Capsule) {

		MeshData meshData = ModelPrimitives::CreateCapsuleMeshData();
		ModelMaterialOverrides::ApplyDefaultMaterialOverrides(meshData.materials.front(), materialOverrides);

		return meshData;

	}

	throw std::runtime_error("未定義の標準モデルの種類です。");

}
