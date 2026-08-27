#pragma once

#include "GameTypes.h"

class ModelLoader{

public:
	static std::vector<ModelLoadSettings> LoadSceneConfig(const std::filesystem::path& path);

	static MeshData LoadModel(const ModelLoadSettings& settings);

	static MeshData LoadModelFile(
		const std::filesystem::path& path,
		const std::unordered_map<std::string, MaterialOverride>& materialOverrides,
		bool useSkinning,
		bool useMorphTargets);

	static MeshData LoadDefaultModel(
		DefaultModelType defaultModel,
		const std::unordered_map<std::string, MaterialOverride>& materialOverrides);

};
