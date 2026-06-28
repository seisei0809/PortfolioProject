#include "pch.h"

#include "ModelLoader.h"

using Json = nlohmann::json;

namespace{

std::string ToLowerString(std::string text){

	for (char& character : text){

		character = static_cast<char>(std::tolower(static_cast<unsigned char>(character)));

	}

	return text;

}

std::filesystem::path PathFromUtf8(const std::string& text){

	std::u8string utf8Text;
	utf8Text.reserve(text.size());
	for (const unsigned char character : text){

		utf8Text.push_back(static_cast<char8_t>(character));

	}

	return std::filesystem::path(utf8Text);

}

std::string PathToUtf8String(const std::filesystem::path& path){

	const std::u8string utf8Path = path.u8string();
	return std::string(utf8Path.begin(), utf8Path.end());

}

std::filesystem::path FindTextureFile(
	const std::filesystem::path& modelDirectory,
	const std::filesystem::path& texturePath){

	if (texturePath.empty()){

		return {};

	}

	const std::filesystem::path directPath = texturePath.is_absolute()
		? texturePath
		: modelDirectory / texturePath;
	if (std::filesystem::exists(directPath)){

		return directPath;

	}

	const std::string targetName = ToLowerString(texturePath.filename().string());
	for (const std::filesystem::directory_entry& entry : std::filesystem::recursive_directory_iterator(modelDirectory)){

		if (!entry.is_regular_file()){

			continue;

		}

		const std::string entryName = ToLowerString(entry.path().filename().string());
		if (entryName == targetName){

			return entry.path();

		}

	}

	return {};

}

void StoreColor(float destination[4], const aiColor4D& color){

	destination[0] = color.r;
	destination[1] = color.g;
	destination[2] = color.b;
	destination[3] = color.a;

}

std::string GetAssimpMaterialName(const aiMaterial* material){

	aiString name;
	if (AI_SUCCESS == material->Get(AI_MATKEY_NAME, name)){

		return name.C_Str();

	}

	return {};

}

bool TryReadFloatArray(const Json& json, const char* key, float destination[4]){

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_array()){

		return false;

	}

	const size_t count = std::min<size_t>(iterator->size(), 4);
	for (size_t i = 0; i < count; ++i){

		destination[i] = iterator->at(i).get<float>();

	}

	if (count == 3){

		destination[3] = 1.0f;

	}

	return count == 3 || count == 4;

}

bool TryReadFloat(const Json& json, const char* key, float& destination){

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_number()){

		return false;

	}

	destination = iterator->get<float>();
	return true;

}

bool TryReadBool(const Json& json, const char* key, bool& destination){

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_boolean()){

		return false;

	}

	destination = iterator->get<bool>();
	return true;

}

bool TryReadBlendMode(const Json& json, const char* key, BlendMode& destination){

	const auto iterator = json.find(key);
	if (iterator == json.end() || !iterator->is_string()){

		return false;

	}

	const std::string blendMode = ToLowerString(iterator->get<std::string>());
	if (blendMode == "opaque"){

		destination = BlendMode::Opaque;
		return true;

	}

	if (blendMode == "transparent"){

		destination = BlendMode::Transparent;
		return true;

	}

	throw std::runtime_error("Unknown blendMode: " + iterator->get<std::string>());

}

DefaultModelType ParseDefaultModelType(const std::string& value){

	const std::string defaultModel = ToLowerString(value);
	if (defaultModel == "cube"){

		return DefaultModelType::Cube;

	}

	throw std::runtime_error("Unknown defaultModel: " + value);

}

Vertex CreateCubeVertex(
	float x,
	float y,
	float z,
	float normalX,
	float normalY,
	float normalZ,
	float tangentX,
	float tangentY,
	float tangentZ,
	float u,
	float v){

	Vertex vertex{};
	vertex.position[0] = x;
	vertex.position[1] = y;
	vertex.position[2] = z;
	vertex.color[0] = 1.0f;
	vertex.color[1] = 1.0f;
	vertex.color[2] = 1.0f;
	vertex.color[3] = 1.0f;
	vertex.normal[0] = normalX;
	vertex.normal[1] = normalY;
	vertex.normal[2] = normalZ;
	vertex.tangent[0] = tangentX;
	vertex.tangent[1] = tangentY;
	vertex.tangent[2] = tangentZ;
	vertex.texcoord[0] = u;
	vertex.texcoord[1] = v;

	return vertex;

}

MeshData CreateCubeMeshData(){

	MeshData meshData;
	meshData.vertices = {
		CreateCubeVertex(-0.5f, 0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
		CreateCubeVertex(0.5f, 0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f),
		CreateCubeVertex(0.5f, -0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 1.0f, 1.0f),
		CreateCubeVertex(-0.5f, -0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 0.0f, 1.0f),

		CreateCubeVertex(0.5f, 0.5f, 0.5f, 0.0f, 0.0f, 1.0f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
		CreateCubeVertex(-0.5f, 0.5f, 0.5f, 0.0f, 0.0f, 1.0f, -1.0f, 0.0f, 0.0f, 1.0f, 0.0f),
		CreateCubeVertex(-0.5f, -0.5f, 0.5f, 0.0f, 0.0f, 1.0f, -1.0f, 0.0f, 0.0f, 1.0f, 1.0f),
		CreateCubeVertex(0.5f, -0.5f, 0.5f, 0.0f, 0.0f, 1.0f, -1.0f, 0.0f, 0.0f, 0.0f, 1.0f),

		CreateCubeVertex(-0.5f, 0.5f, 0.5f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, -1.0f, 0.0f, 0.0f),
		CreateCubeVertex(-0.5f, 0.5f, -0.5f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f),
		CreateCubeVertex(-0.5f, -0.5f, -0.5f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, -1.0f, 1.0f, 1.0f),
		CreateCubeVertex(-0.5f, -0.5f, 0.5f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, -1.0f, 0.0f, 1.0f),

		CreateCubeVertex(0.5f, 0.5f, -0.5f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.0f),
		CreateCubeVertex(0.5f, 0.5f, 0.5f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 1.0f, 0.0f),
		CreateCubeVertex(0.5f, -0.5f, 0.5f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 1.0f, 1.0f),
		CreateCubeVertex(0.5f, -0.5f, -0.5f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 1.0f),

		CreateCubeVertex(-0.5f, 0.5f, 0.5f, 0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
		CreateCubeVertex(0.5f, 0.5f, 0.5f, 0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f),
		CreateCubeVertex(0.5f, 0.5f, -0.5f, 0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 1.0f, 1.0f),
		CreateCubeVertex(-0.5f, 0.5f, -0.5f, 0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 1.0f),

		CreateCubeVertex(-0.5f, -0.5f, -0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
		CreateCubeVertex(0.5f, -0.5f, -0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f),
		CreateCubeVertex(0.5f, -0.5f, 0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 1.0f, 1.0f),
		CreateCubeVertex(-0.5f, -0.5f, 0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 1.0f)
	};
	meshData.indices = {
		0, 1, 2,
		0, 2, 3,
		4, 5, 6,
		4, 6, 7,
		8, 9, 10,
		8, 10, 11,
		12, 13, 14,
		12, 14, 15,
		16, 17, 18,
		16, 18, 19,
		20, 21, 22,
		20, 22, 23
	};

	Material material;
	material.constants.diffuseColor[0] = 1.0f;
	material.constants.diffuseColor[1] = 1.0f;
	material.constants.diffuseColor[2] = 1.0f;
	material.constants.diffuseColor[3] = 1.0f;
	material.constants.ambientColor[0] = 0.25f;
	material.constants.ambientColor[1] = 0.25f;
	material.constants.ambientColor[2] = 0.25f;
	material.constants.ambientColor[3] = 1.0f;
	meshData.materials.push_back(material);

	SubMesh subMesh{};
	subMesh.startIndex = 0;
	subMesh.indexCount = static_cast<UINT>(meshData.indices.size());
	subMesh.materialIndex = 0;
	meshData.subMeshes.push_back(subMesh);
	meshData.boundsMinY = -0.5f;

	return meshData;

}

std::filesystem::path ResolveModelRelativePath(
	const std::filesystem::path& modelDirectory,
	const std::filesystem::path& configuredPath){

	if (configuredPath.empty()){

		return {};

	}

	if (configuredPath.is_absolute()){

		return configuredPath;

	}

	if (std::filesystem::exists(configuredPath)){

		return configuredPath;

	}

	return modelDirectory / configuredPath;

}

MaterialOverride ReadMaterialOverride(
	const std::filesystem::path& modelDirectory,
	const Json& json){

	MaterialOverride materialOverride;
	materialOverride.hasDiffuseColor = TryReadFloatArray(json, "diffuseColor", materialOverride.diffuseColor);
	materialOverride.hasAmbientColor = TryReadFloatArray(json, "ambientColor", materialOverride.ambientColor);
	materialOverride.hasSpecularColor = TryReadFloatArray(json, "specularColor", materialOverride.specularColor);
	materialOverride.hasEmissiveColor = TryReadFloatArray(json, "emissiveColor", materialOverride.emissiveColor);
	materialOverride.hasShadeColor = TryReadFloatArray(json, "shadeColor", materialOverride.shadeColor);
	materialOverride.hasShininess = TryReadFloat(json, "shininess", materialOverride.shininess);
	materialOverride.hasShadowThreshold = TryReadFloat(json, "shadowThreshold", materialOverride.shadowThreshold);
	materialOverride.hasShadowSmoothness = TryReadFloat(json, "shadowSmoothness", materialOverride.shadowSmoothness);
	materialOverride.hasSpecularStrength = TryReadFloat(json, "specularStrength", materialOverride.specularStrength);
	materialOverride.hasVisible = TryReadBool(json, "visible", materialOverride.visible);
	materialOverride.hasBlendMode = TryReadBlendMode(json, "blendMode", materialOverride.blendMode);

	const auto textures = json.find("textures");
	if (textures != json.end() && textures->is_object()){

		const auto readTexturePath = [&](const char* key){

			const auto iterator = textures->find(key);
			if (iterator == textures->end() || !iterator->is_string()){

				return std::filesystem::path{};

			}

			return ResolveModelRelativePath(modelDirectory, PathFromUtf8(iterator->get<std::string>()));

		};

		materialOverride.baseTexturePath = readTexturePath("base");
		materialOverride.shadowTexturePath = readTexturePath("shadow");
		materialOverride.specularTexturePath = readTexturePath("specular");
		materialOverride.emissionTexturePath = readTexturePath("emission");
		materialOverride.normalTexturePath = readTexturePath("normal");

	}

	return materialOverride;

}

void ApplyMaterialOverride(const MaterialOverride& materialOverride, Material& material){

	if (materialOverride.hasDiffuseColor){

		std::memcpy(material.constants.diffuseColor, materialOverride.diffuseColor, sizeof(material.constants.diffuseColor));

	}

	if (materialOverride.hasAmbientColor){

		std::memcpy(material.constants.ambientColor, materialOverride.ambientColor, sizeof(material.constants.ambientColor));

	}

	if (materialOverride.hasSpecularColor){

		std::memcpy(material.constants.specularColor, materialOverride.specularColor, sizeof(material.constants.specularColor));

	}

	if (materialOverride.hasEmissiveColor){

		std::memcpy(material.constants.emissiveColor, materialOverride.emissiveColor, sizeof(material.constants.emissiveColor));

	}

	if (materialOverride.hasShadeColor){

		std::memcpy(material.constants.shadeColor, materialOverride.shadeColor, sizeof(material.constants.shadeColor));

	}

	if (materialOverride.hasShininess){

		material.constants.options[0] = materialOverride.shininess;

	}

	if (materialOverride.hasShadowThreshold){

		material.constants.options[1] = materialOverride.shadowThreshold;

	}

	if (materialOverride.hasShadowSmoothness){

		material.constants.options[2] = materialOverride.shadowSmoothness;

	}

	if (materialOverride.hasSpecularStrength){

		material.constants.options[3] = materialOverride.specularStrength;

	}

	if (materialOverride.hasVisible){

		material.visible = materialOverride.visible;

	}

	if (materialOverride.hasBlendMode){

		material.blendMode = materialOverride.blendMode;

	}

	if (!materialOverride.baseTexturePath.empty()){

		material.baseTexturePath = materialOverride.baseTexturePath;

	}

	if (!materialOverride.shadowTexturePath.empty()){

		material.shadowTexturePath = materialOverride.shadowTexturePath;

	}

	if (!materialOverride.specularTexturePath.empty()){

		material.specularTexturePath = materialOverride.specularTexturePath;

	}

	if (!materialOverride.emissionTexturePath.empty()){

		material.emissionTexturePath = materialOverride.emissionTexturePath;

	}

	if (!materialOverride.normalTexturePath.empty()){

		material.normalTexturePath = materialOverride.normalTexturePath;

	}

}

void ApplyDefaultMaterialOverrides(
	Material& material,
	const std::unordered_map<std::string, MaterialOverride>& materialOverrides){

	const auto iterator = materialOverrides.find("default");
	if (iterator != materialOverrides.end()){

		ApplyMaterialOverride(iterator->second, material);

	}

}

Transform ReadTransform(const Json& json){

	Transform transform;
	const auto readFloat3 = [&](const char* key, DirectX::XMFLOAT3& destination){

		const auto iterator = json.find(key);
		if (iterator == json.end() || !iterator->is_array() || iterator->size() < 3){

			return;

		}

		destination.x = iterator->at(0).get<float>();
		destination.y = iterator->at(1).get<float>();
		destination.z = iterator->at(2).get<float>();

	};

	readFloat3("position", transform.position);
	readFloat3("rotation", transform.rotation);
	readFloat3("scale", transform.scale);

	return transform;

}

ModelLoadSettings ReadModelLoadSettings(
	const Json& modelJson,
	const std::filesystem::path& configDirectory){

	const auto config = modelJson.find("config");
	if (config != modelJson.end() && config->is_string()){

		const std::filesystem::path configPath = ResolveModelRelativePath(
			configDirectory,
			PathFromUtf8(config->get<std::string>()));
		std::ifstream file(configPath);
		if (!file){

			throw std::runtime_error("Failed to open model config: " + configPath.string());

		}

		const Json root = Json::parse(file);
		ModelLoadSettings setting = ReadModelLoadSettings(root, configPath.parent_path());
		setting.transform = ReadTransform(modelJson);
		setting.modelKey = PathToUtf8String(configPath);
		TryReadBool(modelJson, "instancing", setting.useInstancing);
		return setting;

	}

	ModelLoadSettings setting;
	setting.transform = ReadTransform(modelJson);
	TryReadBool(modelJson, "instancing", setting.useInstancing);

	const auto pathIterator = modelJson.find("path");
	const auto defaultModelIterator = modelJson.find("defaultModel");
	if (pathIterator != modelJson.end() && pathIterator->is_string()){

		setting.modelPath = PathFromUtf8(pathIterator->get<std::string>());
		setting.modelKey = PathToUtf8String(ResolveModelRelativePath(configDirectory, setting.modelPath));

	}
	else if (defaultModelIterator != modelJson.end() && defaultModelIterator->is_string()){

		setting.defaultModel = ParseDefaultModelType(defaultModelIterator->get<std::string>());
		setting.modelKey = "default:" + ToLowerString(defaultModelIterator->get<std::string>());

	}
	else{

		throw std::runtime_error("Model config needs path or defaultModel.");

	}

	const std::filesystem::path modelDirectory = setting.modelPath.empty()
		? configDirectory
		: setting.modelPath.parent_path();
	const auto materials = modelJson.find("materials");
	if (materials != modelJson.end() && materials->is_object()){

		for (const auto& materialItem : materials->items()){

			setting.materialOverrides.emplace(
				ToLowerString(materialItem.key()),
				ReadMaterialOverride(modelDirectory, materialItem.value()));

		}

	}

	return setting;

}

void AppendModelLoadSettings(
	std::vector<ModelLoadSettings>& settings,
	const Json& modelJson,
	const std::filesystem::path& configDirectory){

	const auto instances = modelJson.find("instances");
	if (instances == modelJson.end()){

		settings.push_back(ReadModelLoadSettings(modelJson, configDirectory));
		return;

	}

	if (!instances->is_array()){

		throw std::runtime_error("Model instances must be an array.");

	}

	ModelLoadSettings baseSetting = ReadModelLoadSettings(modelJson, configDirectory);
	for (const Json& instanceJson : *instances){

		ModelLoadSettings instanceSetting = baseSetting;
		instanceSetting.transform = ReadTransform(instanceJson);
		TryReadBool(instanceJson, "instancing", instanceSetting.useInstancing);
		settings.push_back(instanceSetting);

	}

}

}

std::vector<ModelLoadSettings> ModelLoader::LoadSceneConfig(const std::filesystem::path& path){

	std::ifstream file(path);
	if (!file){

		throw std::runtime_error("Failed to open scene config: " + path.string());

	}

	const Json root = Json::parse(file);
	const auto models = root.find("models");
	if (models == root.end() || !models->is_array()){

		throw std::runtime_error("Scene config needs models array: " + path.string());

	}

	const std::filesystem::path configDirectory = path.parent_path();
	std::vector<ModelLoadSettings> settings;
	for (const Json& modelJson : *models){

		AppendModelLoadSettings(settings, modelJson, configDirectory);

	}

	return settings;

}

MeshData ModelLoader::LoadModel(const ModelLoadSettings& settings){

	if (settings.defaultModel != DefaultModelType::None){

		return LoadDefaultModel(settings.defaultModel, settings.materialOverrides);

	}

	if (settings.modelPath.empty()){

		throw std::runtime_error("Model config has no path or defaultModel.");

	}

	return LoadModelFile(settings.modelPath, settings.materialOverrides);

}

MeshData ModelLoader::LoadDefaultModel(
	DefaultModelType defaultModel,
	const std::unordered_map<std::string, MaterialOverride>& materialOverrides){

	if (defaultModel == DefaultModelType::Cube){

		MeshData meshData = CreateCubeMeshData();
		ApplyDefaultMaterialOverrides(meshData.materials.front(), materialOverrides);

		return meshData;

	}

	throw std::runtime_error("Unknown default model type.");

}

MeshData ModelLoader::LoadModelFile(
	const std::filesystem::path& path,
	const std::unordered_map<std::string, MaterialOverride>& materialOverrides){

	Assimp::Importer importer;
	const unsigned int importFlags =
		aiProcess_Triangulate |
		aiProcess_JoinIdenticalVertices |
		aiProcess_GenSmoothNormals |
		aiProcess_CalcTangentSpace |
		aiProcess_PreTransformVertices |
		aiProcess_ConvertToLeftHanded;

	const std::u8string utf8Path = path.u8string();
	const std::string pathString(utf8Path.begin(), utf8Path.end());

	const aiScene* scene = importer.ReadFile(pathString, importFlags);
	if (scene == nullptr || scene->mNumMeshes == 0){

		std::stringstream stream;
		stream << "Assimp LoadModelFile failed: " << pathString
			<< " : " << importer.GetErrorString();

		throw std::runtime_error(stream.str());

	}

	MeshData meshData;
	size_t totalVertexCount = 0;
	size_t totalFaceCount = 0;
	const std::filesystem::path modelDirectory = path.parent_path();

	meshData.materials.resize(scene->mNumMaterials);
	for (unsigned int materialIndex = 0; materialIndex < scene->mNumMaterials; ++materialIndex){

		const aiMaterial* assimpMaterial = scene->mMaterials[materialIndex];
		Material material;
		const std::string materialName = GetAssimpMaterialName(assimpMaterial);

		aiColor4D diffuseColor(1.0f, 1.0f, 1.0f, 1.0f);
		if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_DIFFUSE, &diffuseColor)){

			StoreColor(material.constants.diffuseColor, diffuseColor);

		}

		aiColor4D ambientColor(0.25f, 0.25f, 0.25f, 1.0f);
		if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_AMBIENT, &ambientColor)){

			StoreColor(material.constants.ambientColor, ambientColor);

		}

		aiColor4D specularColor(0.0f, 0.0f, 0.0f, 1.0f);
		if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_SPECULAR, &specularColor)){

			StoreColor(material.constants.specularColor, specularColor);

		}

		aiColor4D emissiveColor(0.0f, 0.0f, 0.0f, 1.0f);
		if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_EMISSIVE, &emissiveColor)){

			StoreColor(material.constants.emissiveColor, emissiveColor);

		}

		float shininess = DefaultShininess;
		if (AI_SUCCESS == aiGetMaterialFloat(assimpMaterial, AI_MATKEY_SHININESS, &shininess) &&
			shininess > 0.0f){

			material.constants.options[0] = shininess;

		}

		aiString texturePath;
		assimpMaterial->GetTexture(aiTextureType_DIFFUSE, 0, &texturePath);

		if (texturePath.length > 0){

			const std::filesystem::path materialTexturePath = texturePath.C_Str();

			material.baseTexturePath = FindTextureFile(modelDirectory, materialTexturePath);

		}

		aiString normalTexturePath;
		assimpMaterial->GetTexture(aiTextureType_NORMALS, 0, &normalTexturePath);
		if (normalTexturePath.length == 0){

			assimpMaterial->GetTexture(aiTextureType_HEIGHT, 0, &normalTexturePath);

		}

		if (normalTexturePath.length > 0){

			const std::filesystem::path materialNormalTexturePath = normalTexturePath.C_Str();
			material.normalTexturePath = FindTextureFile(modelDirectory, materialNormalTexturePath);

		}

		const auto materialOverride = materialOverrides.find(ToLowerString(materialName));
		if (materialOverride != materialOverrides.end()){

			ApplyMaterialOverride(materialOverride->second, material);

		}

		meshData.materials[materialIndex] = material;

	}

	if (meshData.materials.empty()){

		meshData.materials.push_back(Material{});

	}

	for (unsigned int meshIndex = 0; meshIndex < scene->mNumMeshes; ++meshIndex){

		const aiMesh* mesh = scene->mMeshes[meshIndex];
		totalVertexCount += mesh->mNumVertices;
		totalFaceCount += mesh->mNumFaces;

	}

	meshData.vertices.reserve(totalVertexCount);
	meshData.indices.reserve(totalFaceCount * 3);

	for (unsigned int meshIndex = 0; meshIndex < scene->mNumMeshes; ++meshIndex){

		const aiMesh* mesh = scene->mMeshes[meshIndex];
		const std::uint32_t baseVertex = static_cast<std::uint32_t>(meshData.vertices.size());
		const UINT materialIndex = mesh->mMaterialIndex < meshData.materials.size()
			? mesh->mMaterialIndex
			: 0;
		for (unsigned int i = 0; i < mesh->mNumVertices; ++i){

			const aiVector3D& position = mesh->mVertices[i];
			Vertex vertex{};
			vertex.position[0] = position.x;
			vertex.position[1] = position.y;
			vertex.position[2] = position.z;
			vertex.normal[0] = 0.0f;
			vertex.normal[1] = 1.0f;
			vertex.normal[2] = 0.0f;
			vertex.tangent[0] = 1.0f;
			vertex.tangent[1] = 0.0f;
			vertex.tangent[2] = 0.0f;
			vertex.color[0] = 1.0f;
			vertex.color[1] = 1.0f;
			vertex.color[2] = 1.0f;
			vertex.color[3] = 1.0f;

			if (mesh->HasNormals()){

				const aiVector3D& normal = mesh->mNormals[i];
				vertex.normal[0] = normal.x;
				vertex.normal[1] = normal.y;
				vertex.normal[2] = normal.z;

			}

			if (mesh->HasTangentsAndBitangents()){

				const aiVector3D& tangent = mesh->mTangents[i];
				vertex.tangent[0] = tangent.x;
				vertex.tangent[1] = tangent.y;
				vertex.tangent[2] = tangent.z;

			}

			if (mesh->HasVertexColors(0)){

				const aiColor4D& vertexColor = mesh->mColors[0][i];
				vertex.color[0] = vertexColor.r;
				vertex.color[1] = vertexColor.g;
				vertex.color[2] = vertexColor.b;
				vertex.color[3] = vertexColor.a;

			}

			if (mesh->HasTextureCoords(0)){

				const aiVector3D& texcoord = mesh->mTextureCoords[0][i];
				vertex.texcoord[0] = texcoord.x;
				vertex.texcoord[1] = texcoord.y;

			}

			meshData.vertices.push_back(vertex);

		}

		SubMesh subMesh;
		subMesh.startIndex = static_cast<UINT>(meshData.indices.size());
		subMesh.materialIndex = materialIndex;

		for (unsigned int faceIndex = 0; faceIndex < mesh->mNumFaces; ++faceIndex){

			const aiFace& face = mesh->mFaces[faceIndex];
			if (face.mNumIndices != 3){

				throw std::runtime_error("Assimp imported a non-triangle face.");

			}

			for (unsigned int index = 0; index < face.mNumIndices; ++index){

				meshData.indices.push_back(baseVertex + static_cast<std::uint32_t>(face.mIndices[index]));

			}

		}

		subMesh.indexCount = static_cast<UINT>(meshData.indices.size()) - subMesh.startIndex;
		if (subMesh.indexCount > 0){

			meshData.subMeshes.push_back(subMesh);

		}

	}

	if (meshData.vertices.empty() || meshData.indices.empty()){

		throw std::runtime_error("Assimp loaded an empty mesh.");

	}

	DirectX::XMFLOAT3 minPosition = {
		std::numeric_limits<float>::max(),
		std::numeric_limits<float>::max(),
		std::numeric_limits<float>::max()
	};
	DirectX::XMFLOAT3 maxPosition = {
		std::numeric_limits<float>::lowest(),
		std::numeric_limits<float>::lowest(),
		std::numeric_limits<float>::lowest()
	};

	for (const Vertex& vertex : meshData.vertices){

		minPosition.x = std::min(minPosition.x, vertex.position[0]);
		minPosition.y = std::min(minPosition.y, vertex.position[1]);
		minPosition.z = std::min(minPosition.z, vertex.position[2]);
		maxPosition.x = std::max(maxPosition.x, vertex.position[0]);
		maxPosition.y = std::max(maxPosition.y, vertex.position[1]);
		maxPosition.z = std::max(maxPosition.z, vertex.position[2]);

	}

	const DirectX::XMFLOAT3 center = {
		(minPosition.x + maxPosition.x) * 0.5f,
		(minPosition.y + maxPosition.y) * 0.5f,
		(minPosition.z + maxPosition.z) * 0.5f
	};
	const float extentX = maxPosition.x - minPosition.x;
	const float extentY = maxPosition.y - minPosition.y;
	const float extentZ = maxPosition.z - minPosition.z;
	const float maxExtent = std::max({ extentX, extentY, extentZ });
	const float scale = maxExtent > 0.0f ? 1.5f / maxExtent : 1.0f;
	const float boundsMinY = (minPosition.y - center.y) * scale;

	for (Vertex& vertex : meshData.vertices){

		vertex.position[0] = (vertex.position[0] - center.x) * scale;
		vertex.position[1] = (vertex.position[1] - center.y) * scale;
		vertex.position[2] = (vertex.position[2] - center.z) * scale;

	}

	meshData.boundsMinY = boundsMinY;

	return meshData;

}

