#define NOMINMAX

#include <Windows.h>

#include <DirectXMath.h>
#include <DirectXTex.h>
#include <assimp/Importer.hpp>
#include <assimp/material.h>
#include <assimp/postprocess.h>
#include <assimp/scene.h>
#include <d3d12.h>
#include <dxgi1_6.h>
#include <nlohmann/json.hpp>
#include <wrl/client.h>

#include "FpsCounter.h"
#include "InputManager.h"
#include "TimeManager.h"

#include <algorithm>
#include <array>
#include <cctype>
#include <chrono>
#include <cstddef>
#include <cstdint>
#include <cstring>
#include <filesystem>
#include <fstream>
#include <initializer_list>
#include <limits>
#include <sstream>
#include <stdexcept>
#include <string>
#include <unordered_map>
#include <vector>

using Microsoft::WRL::ComPtr;
using Json = nlohmann::json;

constexpr wchar_t WindowClassName[] = L"DirectX12ActionGameWindowClass";
constexpr wchar_t WindowTitle[] = L"DirectX12 Test";
constexpr wchar_t SceneConfigPath[] = L"asset/models.json";
constexpr int ClientWidth = 1280;
constexpr int ClientHeight = 720;
constexpr UINT FrameBufferCount = 2;
constexpr UINT MaxTextureCount = 256;
constexpr UINT InvalidTextureIndex = UINT_MAX;
constexpr DXGI_FORMAT ColorBufferFormat = DXGI_FORMAT_R8G8B8A8_UNORM;
constexpr float DefaultShininess = 32.0f;
constexpr float DefaultShadowThreshold = 0.45f;
constexpr float DefaultShadowSmoothness = 0.08f;
constexpr float DefaultSpecularStrength = 0.35f;
constexpr std::array<D3D_FEATURE_LEVEL, 5> FeatureLevels = {

	D3D_FEATURE_LEVEL_12_2,
	D3D_FEATURE_LEVEL_12_1,
	D3D_FEATURE_LEVEL_12_0,
	D3D_FEATURE_LEVEL_11_1,
	D3D_FEATURE_LEVEL_11_0

};

struct Vertex{

	float position[3];
	float color[4];
	float normal[3];
	float texcoord[2];

};

struct TextureResource{

	ComPtr<ID3D12Resource> resource;
	D3D12_GPU_DESCRIPTOR_HANDLE srvGpuHandle{};

};

struct MaterialConstants{

	float diffuseColor[4] = { 1.0f, 1.0f, 1.0f, 1.0f };
	float ambientColor[4] = { 0.25f, 0.25f, 0.25f, 1.0f };
	float specularColor[4] = { 0.0f, 0.0f, 0.0f, 1.0f };
	float emissiveColor[4] = { 0.0f, 0.0f, 0.0f, 1.0f };
	float shadeColor[4] = { 1.0f, 1.0f, 1.0f, 1.0f };
	float options[4] = { DefaultShininess, DefaultShadowThreshold, DefaultShadowSmoothness, DefaultSpecularStrength };

};

struct Material{

	MaterialConstants constants;
	std::filesystem::path baseTexturePath;
	std::filesystem::path shadowTexturePath;
	std::filesystem::path specularTexturePath;
	std::filesystem::path emissionTexturePath;
	UINT baseTextureIndex = InvalidTextureIndex;
	UINT shadowTextureIndex = InvalidTextureIndex;
	UINT specularTextureIndex = InvalidTextureIndex;
	UINT emissionTextureIndex = InvalidTextureIndex;
	bool visible = true;

};

struct SubMesh{

	UINT startIndex = 0;
	UINT indexCount = 0;
	UINT materialIndex = 0;

};

struct MeshData{

	std::vector<Vertex> vertices;
	std::vector<uint32_t> indices;
	std::vector<SubMesh> subMeshes;
	std::vector<Material> materials;

};

struct ImageData{

	UINT width = 0;
	UINT height = 0;
	std::vector<uint8_t> pixels;

};

struct SceneConstantBuffer{

	DirectX::XMFLOAT4X4 worldViewProjection;
	DirectX::XMFLOAT4X4 world;
	DirectX::XMFLOAT4 lightDirection;
	DirectX::XMFLOAT4 cameraPosition;
	DirectX::XMFLOAT4 lightColor;
	DirectX::XMFLOAT4 ambientLight;

};

struct Transform{

	DirectX::XMFLOAT3 position = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 rotation = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 scale = { 1.0f, 1.0f, 1.0f };

};

struct Camera{

	DirectX::XMFLOAT3 eye = { 0.0f, 1.0f, -2.3f };
	DirectX::XMFLOAT3 target = { 0.0f, 0.2f, 0.0f };
	DirectX::XMFLOAT3 up = { 0.0f, 1.0f, 0.0f };
	float fovY = 60.0f;
	float nearZ = 0.1f;
	float farZ = 100.0f;

};

struct MaterialOverride{

	bool hasDiffuseColor = false;
	bool hasAmbientColor = false;
	bool hasSpecularColor = false;
	bool hasEmissiveColor = false;
	bool hasShadeColor = false;
	bool hasShininess = false;
	bool hasShadowThreshold = false;
	bool hasShadowSmoothness = false;
	bool hasSpecularStrength = false;
	bool hasVisible = false;
	float diffuseColor[4]{};
	float ambientColor[4]{};
	float specularColor[4]{};
	float emissiveColor[4]{};
	float shadeColor[4]{};
	float shininess = DefaultShininess;
	float shadowThreshold = DefaultShadowThreshold;
	float shadowSmoothness = DefaultShadowSmoothness;
	float specularStrength = DefaultSpecularStrength;
	bool visible = true;
	std::filesystem::path baseTexturePath;
	std::filesystem::path shadowTexturePath;
	std::filesystem::path specularTexturePath;
	std::filesystem::path emissionTexturePath;

};

struct ModelLoadSettings{

	std::filesystem::path modelPath;
	Transform transform;
	std::unordered_map<std::string, MaterialOverride> materialOverrides;

};

struct ModelInstance{

	Transform transform;
	UINT subMeshStart = 0;
	UINT subMeshCount = 0;
	ComPtr<ID3D12Resource> constantBuffer;

};

struct FrameContext{

	ComPtr<ID3D12CommandAllocator> commandAllocator;
	uint64_t fenceValue = 0;

};

void CheckHResult(HRESULT result, const char* message){

	if (FAILED(result)){

		std::stringstream stream;
		stream << message << ": HRESULT = 0x"
			<< std::hex << std::uppercase << static_cast<unsigned long>(result);

		throw std::runtime_error(stream.str());

	}

}

std::vector<uint8_t> LoadBinaryFile(const std::filesystem::path& path){

	// CSOファイルは文字列ではなくバイナリなので、binary指定で開く。
	// ateを付けると、開いた直後に末尾へ移動するため、ファイルサイズを取りやすい。
	std::ifstream file(path, std::ios::binary | std::ios::ate);
	if (!file){

		throw std::runtime_error("Failed to open file: " + path.string());

	}

	// tellgで現在位置を取得する。
	// ateで末尾にいるため、この値がそのままファイルサイズになる。
	const std::streamsize fileSize = file.tellg();
	if (fileSize <= 0){

		throw std::runtime_error("File is empty: " + path.string());

	}

	// CSOを丸ごと保持するためのバッファを用意する。
	// PipelineState作成時に、このバッファの先頭アドレスとサイズを渡す。
	std::vector<uint8_t> buffer(static_cast<size_t>(fileSize));

	// 読み込み位置を先頭へ戻してから、ファイル全体を読む。
	file.seekg(0, std::ios::beg);

	if (!file.read(reinterpret_cast<char*>(buffer.data()), fileSize)){

		throw std::runtime_error("Failed to read file: " + path.string());

	}

	return buffer;

}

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
		return ReadModelLoadSettings(root, configPath.parent_path());

	}

	ModelLoadSettings setting;
	setting.modelPath = PathFromUtf8(modelJson.at("path").get<std::string>());
	setting.transform = ReadTransform(modelJson);

	const std::filesystem::path modelDirectory = setting.modelPath.parent_path();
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

std::vector<ModelLoadSettings> LoadSceneConfig(const std::filesystem::path& path){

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

		settings.push_back(ReadModelLoadSettings(modelJson, configDirectory));

	}

	return settings;

}

MeshData LoadModelFile(
	const std::filesystem::path& path,
	const std::unordered_map<std::string, MaterialOverride>& materialOverrides){

	Assimp::Importer importer;
	const unsigned int importFlags =
		aiProcess_Triangulate |
		aiProcess_JoinIdenticalVertices |
		aiProcess_GenSmoothNormals |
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
		const uint32_t baseVertex = static_cast<uint32_t>(meshData.vertices.size());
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

				meshData.indices.push_back(baseVertex + static_cast<uint32_t>(face.mIndices[index]));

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

	for (Vertex& vertex : meshData.vertices){

		vertex.position[0] = (vertex.position[0] - center.x) * scale;
		vertex.position[1] = (vertex.position[1] - center.y) * scale;
		vertex.position[2] = (vertex.position[2] - center.z) * scale;

	}

	return meshData;

}

ImageData LoadImageFile(const std::filesystem::path& path){

	DirectX::TexMetadata metadata{};
	DirectX::ScratchImage loadedImage;
	CheckHResult(DirectX::LoadFromWICFile(
		path.c_str(),
		DirectX::WIC_FLAGS_NONE,
		&metadata,
		loadedImage), "DirectXTex LoadFromWICFile");

	const DirectX::Image* sourceImage = loadedImage.GetImage(0, 0, 0);
	if (sourceImage == nullptr){

		throw std::runtime_error("Failed to get texture image: " + path.string());

	}

	DirectX::ScratchImage convertedImage;
	if (sourceImage->format != DXGI_FORMAT_R8G8B8A8_UNORM){

		CheckHResult(DirectX::Convert(
			*sourceImage,
			DXGI_FORMAT_R8G8B8A8_UNORM,
			DirectX::TEX_FILTER_DEFAULT,
			DirectX::TEX_THRESHOLD_DEFAULT,
			convertedImage), "DirectXTex Convert");

		sourceImage = convertedImage.GetImage(0, 0, 0);
		if (sourceImage == nullptr){

			throw std::runtime_error("Failed to convert texture image: " + path.string());

		}

	}

	const size_t bytesPerPixel = 4;
	const size_t sourceRowPitch = sourceImage->width * bytesPerPixel;
	const size_t imageSize = sourceRowPitch * sourceImage->height;
	if (sourceImage->rowPitch < sourceRowPitch){

		throw std::runtime_error("Texture row pitch is too small: " + path.string());

	}

	ImageData image;
	image.width = static_cast<UINT>(sourceImage->width);
	image.height = static_cast<UINT>(sourceImage->height);
	image.pixels.resize(imageSize);

	for (size_t y = 0; y < sourceImage->height; ++y){

		const uint8_t* source = sourceImage->pixels + sourceImage->rowPitch * y;
		uint8_t* destination = image.pixels.data() + sourceRowPitch * y;
		std::memcpy(destination, source, sourceRowPitch);

	}

	return image;

}

#ifdef _DEBUG
#define ThrowIfFailed(result, message) CheckHResult((result), (message))
#else
#define ThrowIfFailed(result, message) (result)
#endif

LRESULT CALLBACK WindowProc(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam){

	switch (message){

	case WM_DESTROY:
		PostQuitMessage(0);
		return 0;
	default:
		return DefWindowProc(hwnd, message, wparam, lparam);

	}

}

HWND CreateMainWindow(){

	HINSTANCE instance = GetModuleHandle(nullptr);

	WNDCLASSEX windowClass{};
	windowClass.cbSize = sizeof(WNDCLASSEX);
	windowClass.style = CS_HREDRAW | CS_VREDRAW;
	windowClass.lpfnWndProc = WindowProc;
	windowClass.hInstance = instance;
	windowClass.hCursor = LoadCursor(nullptr, IDC_ARROW);
	windowClass.lpszClassName = WindowClassName;

	RegisterClassEx(&windowClass);

	RECT windowRect{ 0, 0, ClientWidth, ClientHeight };
	AdjustWindowRect(&windowRect, WS_OVERLAPPEDWINDOW, FALSE);

	const int windowWidth = windowRect.right - windowRect.left;
	const int windowHeight = windowRect.bottom - windowRect.top;

	return CreateWindowEx(
		0,
		WindowClassName,
		WindowTitle,
		WS_OVERLAPPEDWINDOW,
		CW_USEDEFAULT,
		CW_USEDEFAULT,
		windowWidth,
		windowHeight,
		nullptr,
		nullptr,
		instance,
		nullptr);

}

void UpdateWindowTitle(
	HWND hwnd,
	double fps,
	bool vsyncEnabled,
	bool tearingEnabled){

	std::wstringstream titleStream;
	titleStream
		<< WindowTitle
		<< L" FPS: "
		<< static_cast<int>(fps)
		<< L" VSync: "
		<< (vsyncEnabled ? L"ON" : L"OFF")
		<< L" Tearing: "
		<< (tearingEnabled ? L"ON" : L"OFF");

	SetWindowTextW(hwnd, titleStream.str().c_str());

}

class D3D12Renderer{

public:
	void Initialize(HWND hwnd){

		EnableDebugLayer();
		CreateFactory();
		CheckTearingSupport();
		CreateDevice();
		CreateCommandQueue();
		CreateSwapChain(hwnd);
		CreateRenderTargetViews();
		CreateDepthBuffer();
		CreateCommandObjects();
		CreateFence();
		CreateTextureDescriptorHeap();
		CreateMeshPipeline();
		CreateMeshBuffers();
		CreateConstantBuffer();

	}

	void Update(double deltaSeconds){

		UpdateCamera(deltaSeconds);
		UpdateConstantBuffer();

	}

	void Render(){

		// 現在のバックバッファに対応するフレーム情報を使う。
		// GPUがまだこのFrameContextのCommandAllocatorを使っているなら、Reset前に待つ。
		FrameContext& frameContext = m_frameContexts[m_frameIndex];
		WaitForFrame(frameContext);

		ThrowIfFailed(frameContext.commandAllocator->Reset(), "CommandAllocator Reset");
		ThrowIfFailed(m_commandList->Reset(frameContext.commandAllocator.Get(), m_pipelineState.Get()), "CommandList Reset");

		D3D12_RESOURCE_BARRIER barrierToRenderTarget{};
		barrierToRenderTarget.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
		barrierToRenderTarget.Transition.pResource = m_renderTargets[m_frameIndex].Get();
		barrierToRenderTarget.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
		barrierToRenderTarget.Transition.StateBefore = D3D12_RESOURCE_STATE_PRESENT;
		barrierToRenderTarget.Transition.StateAfter = D3D12_RESOURCE_STATE_RENDER_TARGET;
		m_commandList->ResourceBarrier(1, &barrierToRenderTarget);

		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();
		rtvHandle.ptr += static_cast<SIZE_T>(m_frameIndex) * m_rtvDescriptorSize;

		const float clearColor[] = { 0.05f, 0.08f, 0.14f, 1.0f };
		D3D12_CPU_DESCRIPTOR_HANDLE dsvHandle = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();

		m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, &dsvHandle);
		m_commandList->ClearRenderTargetView(rtvHandle, clearColor, 0, nullptr);

		// DepthBufferは前フレームの深度値が残るので、毎フレーム1.0でクリアする。
		// DirectX12では、1.0が一番奥、0.0が一番手前として扱われる。
		m_commandList->ClearDepthStencilView(
			dsvHandle,
			D3D12_CLEAR_FLAG_DEPTH,
			1.0f,
			0,
			0,
			nullptr);

		// ここからメッシュ描画の設定。
		// PipelineStateはReset時に指定済みなので、ここではシェーダーが参照するRootSignatureを設定する。
		ID3D12DescriptorHeap* descriptorHeaps[] = { m_srvHeap.Get() };
		m_commandList->SetDescriptorHeaps(1, descriptorHeaps);
		m_commandList->SetGraphicsRootSignature(m_rootSignature.Get());

		// 描画結果を画面のどの範囲へ出すかを指定する。
		m_commandList->RSSetViewports(1, &m_viewport);

		// 描画してよい範囲を指定する。
		// 今回は画面全体を許可している。
		m_commandList->RSSetScissorRects(1, &m_scissorRect);

		// 頂点3つを1つの三角形として扱う。
		m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);

		// InputAssemblerにVertexBufferを渡す。
		// ここで渡したデータがInputLayoutに従って頂点シェーダーへ入る。
		m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

		// IndexBufferを渡す。
		// DrawIndexedInstancedは、ここで指定したIndexBufferの順番で頂点を読む。
		m_commandList->IASetIndexBuffer(&m_indexBufferView);

		for (const ModelInstance& model : m_modelInstances){

			// 頂点シェーダーで使う行列用ConstantBufferをモデルごとに切り替える。
			m_commandList->SetGraphicsRootConstantBufferView(0, model.constantBuffer->GetGPUVirtualAddress());

			for (UINT subMeshOffset = 0; subMeshOffset < model.subMeshCount; ++subMeshOffset){

				const SubMesh& subMesh = m_subMeshes[model.subMeshStart + subMeshOffset];
				const Material& material = m_materials[subMesh.materialIndex];
				if (!material.visible){

					continue;

				}

				m_commandList->SetGraphicsRootDescriptorTable(
					1,
					m_textures[material.baseTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					2,
					m_textures[material.shadowTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					3,
					m_textures[material.specularTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRootDescriptorTable(
					4,
					m_textures[material.emissionTextureIndex].srvGpuHandle);
				m_commandList->SetGraphicsRoot32BitConstants(
					5,
					static_cast<UINT>(sizeof(MaterialConstants) / sizeof(float)),
					&material.constants,
					0);

				m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

			}

		}

		D3D12_RESOURCE_BARRIER barrierToPresent{};
		barrierToPresent.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
		barrierToPresent.Transition.pResource = m_renderTargets[m_frameIndex].Get();
		barrierToPresent.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
		barrierToPresent.Transition.StateBefore = D3D12_RESOURCE_STATE_RENDER_TARGET;
		barrierToPresent.Transition.StateAfter = D3D12_RESOURCE_STATE_PRESENT;
		m_commandList->ResourceBarrier(1, &barrierToPresent);

		ThrowIfFailed(m_commandList->Close(), "CommandList Close");

		ID3D12CommandList* commandLists[] = { m_commandList.Get() };
		m_commandQueue->ExecuteCommandLists(1, commandLists);

		// VSync OFFかつTearing対応環境なら、DXGI_PRESENT_ALLOW_TEARINGを付ける。
		// これを付けないと、環境によってはPresent(0, 0)でもリフレッシュレート付近に制限される。
		const UINT syncInterval = m_vsyncEnabled ? 1 : 0;
		const UINT presentFlags = IsTearingEnabled() ? DXGI_PRESENT_ALLOW_TEARING : 0;

		ThrowIfFailed(m_swapChain->Present(syncInterval, presentFlags), "SwapChain Present");

		// このFrameContextのCommandAllocatorが、どのFence値までGPUに使われるかを記録する。
		frameContext.fenceValue = Signal();

		m_frameIndex = m_swapChain->GetCurrentBackBufferIndex();

	}

	void ToggleVSync(){

		m_vsyncEnabled = !m_vsyncEnabled;

	}

	bool IsVSyncEnabled() const{

		return m_vsyncEnabled;

	}

	bool IsTearingEnabled() const{

		return !m_vsyncEnabled && m_tearingSupported;

	}

	void Shutdown(){

		if (m_commandQueue != nullptr && m_fence != nullptr && m_fenceEvent != nullptr){

			WaitForGpu();

		}

		if (m_fenceEvent != nullptr){

			CloseHandle(m_fenceEvent);
			m_fenceEvent = nullptr;

		}

	}

private:
	void EnableDebugLayer(){

#ifdef _DEBUG
		ComPtr<ID3D12Debug> debugController;
		if (SUCCEEDED(D3D12GetDebugInterface(IID_PPV_ARGS(&debugController)))){

			debugController->EnableDebugLayer();

		}
#endif

	}

	void CreateFactory(){

		UINT factoryFlags = 0;

#ifdef _DEBUG
		factoryFlags = DXGI_CREATE_FACTORY_DEBUG;
#endif

		ThrowIfFailed(CreateDXGIFactory2(factoryFlags, IID_PPV_ARGS(&m_factory)), "CreateDXGIFactory2");

	}

	void CheckTearingSupport(){

		BOOL allowTearing = FALSE;

		if (SUCCEEDED(m_factory->CheckFeatureSupport(
			DXGI_FEATURE_PRESENT_ALLOW_TEARING,
			&allowTearing,
			sizeof(allowTearing)))){

			m_tearingSupported = allowTearing == TRUE;

		}

	}

	void CreateDevice(){

		for (UINT adapterIndex = 0; ; ++adapterIndex){

			ComPtr<IDXGIAdapter4> adapter;
			if (FAILED(m_factory->EnumAdapterByGpuPreference(
				adapterIndex,
				DXGI_GPU_PREFERENCE_HIGH_PERFORMANCE,
				IID_PPV_ARGS(&adapter)))){

				break;

			}

			DXGI_ADAPTER_DESC3 adapterDesc{};
			adapter->GetDesc3(&adapterDesc);

			if ((adapterDesc.Flags & DXGI_ADAPTER_FLAG3_SOFTWARE) != 0){

				continue;

			}

			for (D3D_FEATURE_LEVEL featureLevel : FeatureLevels){

				if (SUCCEEDED(D3D12CreateDevice(adapter.Get(), featureLevel, IID_PPV_ARGS(&m_device)))){

					m_featureLevel = featureLevel;
					break;

				}

			}

			if (m_device != nullptr){

				break;

			}

		}

		if (m_device == nullptr){

			ComPtr<IDXGIAdapter> warpAdapter;
			ThrowIfFailed(m_factory->EnumWarpAdapter(IID_PPV_ARGS(&warpAdapter)), "EnumWarpAdapter");

			for (D3D_FEATURE_LEVEL featureLevel : FeatureLevels){

				if (SUCCEEDED(D3D12CreateDevice(warpAdapter.Get(), featureLevel, IID_PPV_ARGS(&m_device)))){

					m_featureLevel = featureLevel;
					break;

				}

			}

		}

		if (m_device == nullptr){

			throw std::runtime_error("D3D12CreateDevice failed.");

		}

	}

	void CreateCommandQueue(){

		D3D12_COMMAND_QUEUE_DESC commandQueueDesc{};
		commandQueueDesc.Type = D3D12_COMMAND_LIST_TYPE_DIRECT;

		ThrowIfFailed(m_device->CreateCommandQueue(&commandQueueDesc, IID_PPV_ARGS(&m_commandQueue)), "CreateCommandQueue");

	}

	void CreateSwapChain(HWND hwnd){

		DXGI_SWAP_CHAIN_DESC1 swapChainDesc{};
		swapChainDesc.Width = ClientWidth;
		swapChainDesc.Height = ClientHeight;
		swapChainDesc.Format = ColorBufferFormat;
		swapChainDesc.SampleDesc.Count = 1;
		swapChainDesc.BufferUsage = DXGI_USAGE_RENDER_TARGET_OUTPUT;
		swapChainDesc.BufferCount = FrameBufferCount;
		swapChainDesc.SwapEffect = DXGI_SWAP_EFFECT_FLIP_DISCARD;
		swapChainDesc.Flags = m_tearingSupported ? DXGI_SWAP_CHAIN_FLAG_ALLOW_TEARING : 0;

		ComPtr<IDXGISwapChain1> swapChain;
		ThrowIfFailed(m_factory->CreateSwapChainForHwnd(
			m_commandQueue.Get(),
			hwnd,
			&swapChainDesc,
			nullptr,
			nullptr,
			&swapChain), "CreateSwapChainForHwnd");

		ThrowIfFailed(m_factory->MakeWindowAssociation(hwnd, DXGI_MWA_NO_ALT_ENTER), "MakeWindowAssociation");
		ThrowIfFailed(swapChain.As(&m_swapChain), "SwapChain As IDXGISwapChain3");

		m_frameIndex = m_swapChain->GetCurrentBackBufferIndex();

	}

	void CreateRenderTargetViews(){

		D3D12_DESCRIPTOR_HEAP_DESC rtvHeapDesc{};
		rtvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_RTV;
		rtvHeapDesc.NumDescriptors = FrameBufferCount;

		ThrowIfFailed(m_device->CreateDescriptorHeap(&rtvHeapDesc, IID_PPV_ARGS(&m_rtvHeap)), "CreateDescriptorHeap RTV");

		m_rtvDescriptorSize = m_device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_RTV);

		D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();

		for (UINT i = 0; i < FrameBufferCount; ++i){

			ThrowIfFailed(m_swapChain->GetBuffer(i, IID_PPV_ARGS(&m_renderTargets[i])), "SwapChain GetBuffer");

			m_device->CreateRenderTargetView(m_renderTargets[i].Get(), nullptr, rtvHandle);
			rtvHandle.ptr += m_rtvDescriptorSize;

		}

	}

	void CreateDepthBuffer(){

		// DSVはDepthStencilViewのこと。
		// DepthBufferを描画時に使うためのViewを置くDescriptorHeapを作る。
		D3D12_DESCRIPTOR_HEAP_DESC dsvHeapDesc{};
		dsvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_DSV;
		dsvHeapDesc.NumDescriptors = 1;

		ThrowIfFailed(m_device->CreateDescriptorHeap(&dsvHeapDesc, IID_PPV_ARGS(&m_dsvHeap)), "CreateDescriptorHeap DSV");

		// DepthBufferはGPUが深度を書き込むので、Default Heapに作る。
		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		// DepthBufferは画面サイズと同じ2Dテクスチャとして作る。
		// RenderTargetではなくDepthStencilとして使うので、ALLOW_DEPTH_STENCILを指定する。
		D3D12_RESOURCE_DESC resourceDesc{};
		resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
		resourceDesc.Alignment = 0;
		resourceDesc.Width = ClientWidth;
		resourceDesc.Height = ClientHeight;
		resourceDesc.DepthOrArraySize = 1;
		resourceDesc.MipLevels = 1;
		resourceDesc.Format = DXGI_FORMAT_D32_FLOAT;
		resourceDesc.SampleDesc.Count = 1;
		resourceDesc.SampleDesc.Quality = 0;
		resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
		resourceDesc.Flags = D3D12_RESOURCE_FLAG_ALLOW_DEPTH_STENCIL;

		// DepthBufferをクリアするときの値。
		// 深度は1.0でクリアして、これから描くものが手前なら通るようにする。
		D3D12_CLEAR_VALUE clearValue{};
		clearValue.Format = DXGI_FORMAT_D32_FLOAT;
		clearValue.DepthStencil.Depth = 1.0f;
		clearValue.DepthStencil.Stencil = 0;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&heapProperties,
			D3D12_HEAP_FLAG_NONE,
			&resourceDesc,
			D3D12_RESOURCE_STATE_DEPTH_WRITE,
			&clearValue,
			IID_PPV_ARGS(&m_depthBuffer)), "CreateCommittedResource DepthBuffer");

		// 作成したDepthBufferをDepthStencilとして見るためのViewを作る。
		D3D12_DEPTH_STENCIL_VIEW_DESC dsvDesc{};
		dsvDesc.Format = DXGI_FORMAT_D32_FLOAT;
		dsvDesc.ViewDimension = D3D12_DSV_DIMENSION_TEXTURE2D;

		m_device->CreateDepthStencilView(
			m_depthBuffer.Get(),
			&dsvDesc,
			m_dsvHeap->GetCPUDescriptorHandleForHeapStart());

	}

	void CreateCommandObjects(){

		for (FrameContext& frameContext : m_frameContexts){

			ThrowIfFailed(m_device->CreateCommandAllocator(
				D3D12_COMMAND_LIST_TYPE_DIRECT,
				IID_PPV_ARGS(&frameContext.commandAllocator)), "CreateCommandAllocator");

		}

		ThrowIfFailed(m_device->CreateCommandList(
			0,
			D3D12_COMMAND_LIST_TYPE_DIRECT,
			m_frameContexts[m_frameIndex].commandAllocator.Get(),
			nullptr,
			IID_PPV_ARGS(&m_commandList)), "CreateCommandList");

		ThrowIfFailed(m_commandList->Close(), "CommandList Close");

	}

	void CreateFence(){

		ThrowIfFailed(m_device->CreateFence(0, D3D12_FENCE_FLAG_NONE, IID_PPV_ARGS(&m_fence)), "CreateFence");

		m_nextFenceValue = 1;
		m_fenceEvent = CreateEvent(nullptr, FALSE, FALSE, nullptr);

		if (m_fenceEvent == nullptr){

			throw std::runtime_error("CreateEvent failed.");

		}

	}

	void CreateTextureDescriptorHeap(){

		D3D12_DESCRIPTOR_HEAP_DESC srvHeapDesc{};
		srvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV;
		srvHeapDesc.NumDescriptors = MaxTextureCount;
		srvHeapDesc.Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE;

		ThrowIfFailed(m_device->CreateDescriptorHeap(&srvHeapDesc, IID_PPV_ARGS(&m_srvHeap)), "CreateDescriptorHeap SRV");

		m_srvDescriptorSize = m_device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV);

	}

	UINT CreateTextureFromFile(const std::filesystem::path& path){

		const ImageData image = LoadImageFile(path);
		return CreateTextureFromImage(image);

	}

	UINT CreateWhiteTexture(){

		ImageData image;
		image.width = 1;
		image.height = 1;
		image.pixels = { 255, 255, 255, 255 };

		return CreateTextureFromImage(image);

	}

	UINT CreateBlackTexture(){

		ImageData image;
		image.width = 1;
		image.height = 1;
		image.pixels = { 0, 0, 0, 255 };

		return CreateTextureFromImage(image);

	}

	UINT CreateTextureFromImage(const ImageData& image){

		if (m_textures.size() >= MaxTextureCount){

			throw std::runtime_error("Texture count exceeded MaxTextureCount.");

		}

		const UINT textureIndex = static_cast<UINT>(m_textures.size());
		const UINT bytesPerPixel = 4;
		const UINT sourceRowPitch = image.width * bytesPerPixel;

		TextureResource texture;
		ComPtr<ID3D12Resource> uploadResource;

		D3D12_HEAP_PROPERTIES defaultHeapProperties{};
		defaultHeapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
		defaultHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		defaultHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		defaultHeapProperties.CreationNodeMask = 1;
		defaultHeapProperties.VisibleNodeMask = 1;

		D3D12_RESOURCE_DESC textureDesc{};
		textureDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
		textureDesc.Alignment = 0;
		textureDesc.Width = image.width;
		textureDesc.Height = image.height;
		textureDesc.DepthOrArraySize = 1;
		textureDesc.MipLevels = 1;
		textureDesc.Format = ColorBufferFormat;
		textureDesc.SampleDesc.Count = 1;
		textureDesc.SampleDesc.Quality = 0;
		textureDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
		textureDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&defaultHeapProperties,
			D3D12_HEAP_FLAG_NONE,
			&textureDesc,
			D3D12_RESOURCE_STATE_COPY_DEST,
			nullptr,
			IID_PPV_ARGS(&texture.resource)), "CreateCommittedResource Texture");

		D3D12_PLACED_SUBRESOURCE_FOOTPRINT textureLayout{};
		UINT numRows = 0;
		UINT64 rowSizeInBytes = 0;
		UINT64 uploadBufferSize = 0;
		m_device->GetCopyableFootprints(
			&textureDesc,
			0,
			1,
			0,
			&textureLayout,
			&numRows,
			&rowSizeInBytes,
			&uploadBufferSize);

		D3D12_HEAP_PROPERTIES uploadHeapProperties{};
		uploadHeapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
		uploadHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		uploadHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		uploadHeapProperties.CreationNodeMask = 1;
		uploadHeapProperties.VisibleNodeMask = 1;

		D3D12_RESOURCE_DESC uploadDesc{};
		uploadDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		uploadDesc.Alignment = 0;
		uploadDesc.Width = uploadBufferSize;
		uploadDesc.Height = 1;
		uploadDesc.DepthOrArraySize = 1;
		uploadDesc.MipLevels = 1;
		uploadDesc.Format = DXGI_FORMAT_UNKNOWN;
		uploadDesc.SampleDesc.Count = 1;
		uploadDesc.SampleDesc.Quality = 0;
		uploadDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		uploadDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&uploadHeapProperties,
			D3D12_HEAP_FLAG_NONE,
			&uploadDesc,
			D3D12_RESOURCE_STATE_GENERIC_READ,
			nullptr,
			IID_PPV_ARGS(&uploadResource)), "CreateCommittedResource TextureUpload");

		void* mappedData = nullptr;
		ThrowIfFailed(uploadResource->Map(0, nullptr, &mappedData), "TextureUpload Map");

		uint8_t* destination = static_cast<uint8_t*>(mappedData);
		for (UINT y = 0; y < numRows; ++y){

			const uint8_t* source = image.pixels.data() + static_cast<size_t>(sourceRowPitch) * y;
			std::memcpy(
				destination + textureLayout.Footprint.RowPitch * y,
				source,
				sourceRowPitch);

		}

		uploadResource->Unmap(0, nullptr);

		FrameContext& frameContext = m_frameContexts[m_frameIndex];
		ThrowIfFailed(frameContext.commandAllocator->Reset(), "TextureUpload CommandAllocator Reset");
		ThrowIfFailed(m_commandList->Reset(frameContext.commandAllocator.Get(), nullptr), "TextureUpload CommandList Reset");

		D3D12_TEXTURE_COPY_LOCATION sourceLocation{};
		sourceLocation.pResource = uploadResource.Get();
		sourceLocation.Type = D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT;
		sourceLocation.PlacedFootprint = textureLayout;

		D3D12_TEXTURE_COPY_LOCATION destinationLocation{};
		destinationLocation.pResource = texture.resource.Get();
		destinationLocation.Type = D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX;
		destinationLocation.SubresourceIndex = 0;

		m_commandList->CopyTextureRegion(&destinationLocation, 0, 0, 0, &sourceLocation, nullptr);

		D3D12_RESOURCE_BARRIER barrier{};
		barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
		barrier.Transition.pResource = texture.resource.Get();
		barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
		barrier.Transition.StateBefore = D3D12_RESOURCE_STATE_COPY_DEST;
		barrier.Transition.StateAfter = D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE;
		m_commandList->ResourceBarrier(1, &barrier);

		ThrowIfFailed(m_commandList->Close(), "TextureUpload CommandList Close");

		ID3D12CommandList* commandLists[] = { m_commandList.Get() };
		m_commandQueue->ExecuteCommandLists(1, commandLists);
		WaitForGpu();

		D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
		srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
		srvDesc.Format = ColorBufferFormat;
		srvDesc.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
		srvDesc.Texture2D.MipLevels = 1;

		D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		srvCpuHandle.ptr += static_cast<SIZE_T>(textureIndex) * m_srvDescriptorSize;

		texture.srvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		texture.srvGpuHandle.ptr += static_cast<UINT64>(textureIndex) * m_srvDescriptorSize;

		m_device->CreateShaderResourceView(texture.resource.Get(), &srvDesc, srvCpuHandle);
		m_textures.push_back(texture);

		return textureIndex;

	}

	void CreateMeshPipeline(){

		// ビルド時に作ったCSOを、相対パスでShadersフォルダから読む。
		// Visual Studio実行時はプロジェクト側、exe直接実行時は出力先側のShadersを見る想定。
		m_vertexShader = LoadBinaryFile(L"Shaders/VertexShader.cso");
		m_pixelShader = LoadBinaryFile(L"Shaders/PixelShader.cso");

		D3D12_DESCRIPTOR_RANGE srvRanges[4]{};
		for (UINT rangeIndex = 0; rangeIndex < _countof(srvRanges); ++rangeIndex){

			srvRanges[rangeIndex].RangeType = D3D12_DESCRIPTOR_RANGE_TYPE_SRV;
			srvRanges[rangeIndex].NumDescriptors = 1;
			srvRanges[rangeIndex].BaseShaderRegister = rangeIndex;
			srvRanges[rangeIndex].RegisterSpace = 0;
			srvRanges[rangeIndex].OffsetInDescriptorsFromTableStart = D3D12_DESCRIPTOR_RANGE_OFFSET_APPEND;

		}

		D3D12_ROOT_PARAMETER rootParameters[6]{};
		rootParameters[0].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
		rootParameters[0].Descriptor.ShaderRegister = 0;
		rootParameters[0].Descriptor.RegisterSpace = 0;
		rootParameters[0].ShaderVisibility = D3D12_SHADER_VISIBILITY_ALL;

		// PixelShaderへBase Texture用のSRVを渡す。
		rootParameters[1].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
		rootParameters[1].DescriptorTable.NumDescriptorRanges = 1;
		rootParameters[1].DescriptorTable.pDescriptorRanges = &srvRanges[0];
		rootParameters[1].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		// PixelShaderへShadow Texture用のSRVを渡す。
		rootParameters[2].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
		rootParameters[2].DescriptorTable.NumDescriptorRanges = 1;
		rootParameters[2].DescriptorTable.pDescriptorRanges = &srvRanges[1];
		rootParameters[2].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		// PixelShaderへSpecular Texture用のSRVを渡す。
		rootParameters[3].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
		rootParameters[3].DescriptorTable.NumDescriptorRanges = 1;
		rootParameters[3].DescriptorTable.pDescriptorRanges = &srvRanges[2];
		rootParameters[3].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		// PixelShaderへEmission Texture用のSRVを渡す。
		rootParameters[4].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
		rootParameters[4].DescriptorTable.NumDescriptorRanges = 1;
		rootParameters[4].DescriptorTable.pDescriptorRanges = &srvRanges[3];
		rootParameters[4].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		// PixelShaderへMaterialの色や光沢パラメータを渡す。
		rootParameters[5].ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS;
		rootParameters[5].Constants.ShaderRegister = 1;
		rootParameters[5].Constants.RegisterSpace = 0;
		rootParameters[5].Constants.Num32BitValues = static_cast<UINT>(sizeof(MaterialConstants) / sizeof(float));
		rootParameters[5].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		D3D12_STATIC_SAMPLER_DESC samplerDesc{};
		samplerDesc.Filter = D3D12_FILTER_MIN_MAG_MIP_POINT;
		samplerDesc.AddressU = D3D12_TEXTURE_ADDRESS_MODE_WRAP;
		samplerDesc.AddressV = D3D12_TEXTURE_ADDRESS_MODE_WRAP;
		samplerDesc.AddressW = D3D12_TEXTURE_ADDRESS_MODE_WRAP;
		samplerDesc.MipLODBias = 0.0f;
		samplerDesc.MaxAnisotropy = 1;
		samplerDesc.ComparisonFunc = D3D12_COMPARISON_FUNC_ALWAYS;
		samplerDesc.BorderColor = D3D12_STATIC_BORDER_COLOR_OPAQUE_WHITE;
		samplerDesc.MinLOD = 0.0f;
		samplerDesc.MaxLOD = D3D12_FLOAT32_MAX;
		samplerDesc.ShaderRegister = 0;
		samplerDesc.RegisterSpace = 0;
		samplerDesc.ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

		// RootSignatureには、シェーダーへ渡すリソースの受け口を登録する。
		// 今回はb0のシーン用ConstantBuffer、b1のMaterial、t0からt3のTexture、s0のSamplerを設定する。
		D3D12_ROOT_SIGNATURE_DESC rootSignatureDesc{};
		rootSignatureDesc.NumParameters = _countof(rootParameters);
		rootSignatureDesc.pParameters = rootParameters;
		rootSignatureDesc.NumStaticSamplers = 1;
		rootSignatureDesc.pStaticSamplers = &samplerDesc;
		rootSignatureDesc.Flags = D3D12_ROOT_SIGNATURE_FLAG_ALLOW_INPUT_ASSEMBLER_INPUT_LAYOUT;

		// RootSignatureはDescから直接作れない。
		// まずバイナリ形式へシリアライズしてからCreateRootSignatureへ渡す。
		ComPtr<ID3DBlob> rootSignatureBlob;
		ComPtr<ID3DBlob> errorBlob;
		HRESULT serializeResult = D3D12SerializeRootSignature(
			&rootSignatureDesc,
			D3D_ROOT_SIGNATURE_VERSION_1,
			&rootSignatureBlob,
			&errorBlob);

		if (FAILED(serializeResult)){

			// シリアライズ失敗時は、DirectX側が出した説明文を優先して表示する。
			if (errorBlob != nullptr){

				throw std::runtime_error(static_cast<const char*>(errorBlob->GetBufferPointer()));

			}

			CheckHResult(serializeResult, "D3D12SerializeRootSignature");

		}

		// シリアライズ済みRootSignatureから、実際にGPUで使うRootSignatureを作る。
		ThrowIfFailed(m_device->CreateRootSignature(
			0,
			rootSignatureBlob->GetBufferPointer(),
			rootSignatureBlob->GetBufferSize(),
			IID_PPV_ARGS(&m_rootSignature)), "CreateRootSignature");

		// Vertex構造体の中身を、頂点シェーダーの入力セマンティクスへ対応させる。
		D3D12_INPUT_ELEMENT_DESC inputElements[] = {

			{ "POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, position)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, color)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "NORMAL", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, normal)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 },
			{ "TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, texcoord)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0 }

		};

		// Rasterizerは、三角形をどう画面上のピクセルへ変換するかの設定。
		// 今回はまず見えることを優先して、裏面カリングは無効にしている。
		D3D12_RASTERIZER_DESC rasterizerDesc{};
		rasterizerDesc.FillMode = D3D12_FILL_MODE_SOLID;
		rasterizerDesc.CullMode = D3D12_CULL_MODE_NONE;
		rasterizerDesc.DepthClipEnable = TRUE;

		// Blendは、描画先にすでにある色と今回描く色をどう混ぜるかの設定。
		// 今回は透明表現を使わないので、ブレンドは無効にしてそのまま書き込む。
		D3D12_BLEND_DESC blendDesc{};
		blendDesc.AlphaToCoverageEnable = FALSE;
		blendDesc.IndependentBlendEnable = FALSE;
		blendDesc.RenderTarget[0].BlendEnable = FALSE;
		blendDesc.RenderTarget[0].LogicOpEnable = FALSE;
		blendDesc.RenderTarget[0].SrcBlend = D3D12_BLEND_ONE;
		blendDesc.RenderTarget[0].DestBlend = D3D12_BLEND_ZERO;
		blendDesc.RenderTarget[0].BlendOp = D3D12_BLEND_OP_ADD;
		blendDesc.RenderTarget[0].SrcBlendAlpha = D3D12_BLEND_ONE;
		blendDesc.RenderTarget[0].DestBlendAlpha = D3D12_BLEND_ZERO;
		blendDesc.RenderTarget[0].BlendOpAlpha = D3D12_BLEND_OP_ADD;
		blendDesc.RenderTarget[0].LogicOp = D3D12_LOGIC_OP_NOOP;
		blendDesc.RenderTarget[0].RenderTargetWriteMask = D3D12_COLOR_WRITE_ENABLE_ALL;

		// PipelineStateに、シェーダー、入力形式、描画状態、出力先形式をまとめる。
		// DirectX12では描画中に細かく状態を組み替えるのではなく、この単位で状態を作る。
		D3D12_GRAPHICS_PIPELINE_STATE_DESC pipelineStateDesc{};
		pipelineStateDesc.pRootSignature = m_rootSignature.Get();

		// 事前ビルド済みのCSOバイナリをシェーダーとして指定する。
		pipelineStateDesc.VS = { m_vertexShader.data(), m_vertexShader.size() };
		pipelineStateDesc.PS = { m_pixelShader.data(), m_pixelShader.size() };
		pipelineStateDesc.BlendState = blendDesc;
		pipelineStateDesc.SampleMask = UINT_MAX;
		pipelineStateDesc.RasterizerState = rasterizerDesc;

		// DepthBufferを使うので、深度テストと深度書き込みを有効にする。
		pipelineStateDesc.DepthStencilState.DepthEnable = TRUE;
		pipelineStateDesc.DepthStencilState.DepthWriteMask = D3D12_DEPTH_WRITE_MASK_ALL;
		pipelineStateDesc.DepthStencilState.DepthFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
		pipelineStateDesc.DepthStencilState.StencilEnable = FALSE;
		pipelineStateDesc.InputLayout = { inputElements, _countof(inputElements) };
		pipelineStateDesc.PrimitiveTopologyType = D3D12_PRIMITIVE_TOPOLOGY_TYPE_TRIANGLE;
		pipelineStateDesc.NumRenderTargets = 1;
		pipelineStateDesc.RTVFormats[0] = ColorBufferFormat;
		pipelineStateDesc.DSVFormat = DXGI_FORMAT_D32_FLOAT;
		pipelineStateDesc.SampleDesc.Count = 1;

		// ここでRootSignatureとシェーダーの組み合わせが合っているかもチェックされる。
		ThrowIfFailed(m_device->CreateGraphicsPipelineState(&pipelineStateDesc, IID_PPV_ARGS(&m_pipelineState)), "CreateGraphicsPipelineState");

		// Viewportは、クリップ空間から変換された結果を画面のどこへ出すかを決める。
		m_viewport.TopLeftX = 0.0f;
		m_viewport.TopLeftY = 0.0f;
		m_viewport.Width = static_cast<float>(ClientWidth);
		m_viewport.Height = static_cast<float>(ClientHeight);
		m_viewport.MinDepth = 0.0f;
		m_viewport.MaxDepth = 1.0f;

		// ScissorRectは、実際に描画してよい範囲を決める。
		// Viewportが変換先、ScissorRectが切り抜き範囲というイメージ。
		m_scissorRect.left = 0;
		m_scissorRect.top = 0;
		m_scissorRect.right = ClientWidth;
		m_scissorRect.bottom = ClientHeight;

	}

	void CreateMeshBuffers(){

		const std::vector<ModelLoadSettings> modelSettings = LoadSceneConfig(SceneConfigPath);
		if (modelSettings.empty()){

			throw std::runtime_error("Scene config has no models.");

		}

		const UINT whiteTextureIndex = CreateWhiteTexture();
		const UINT blackTextureIndex = CreateBlackTexture();
		std::unordered_map<std::wstring, UINT> textureCache;
		std::vector<Vertex> vertices;
		std::vector<uint32_t> indices;
		m_subMeshes.clear();
		m_materials.clear();
		m_modelInstances.clear();

		const auto loadTexture = [&](const std::filesystem::path& texturePath, UINT fallbackTextureIndex){

			if (texturePath.empty()){

				return fallbackTextureIndex;

			}

			const std::wstring cacheKey = texturePath.lexically_normal().wstring();
			const auto iterator = textureCache.find(cacheKey);
			if (iterator != textureCache.end()){

				return iterator->second;

			}

			const UINT textureIndex = CreateTextureFromFile(texturePath);
			textureCache.emplace(cacheKey, textureIndex);

			return textureIndex;

		};

		for (const ModelLoadSettings& setting : modelSettings){

			MeshData meshData = LoadModelFile(setting.modelPath, setting.materialOverrides);

			const uint32_t baseVertex = static_cast<uint32_t>(vertices.size());
			const UINT baseIndex = static_cast<UINT>(indices.size());
			const UINT materialBase = static_cast<UINT>(m_materials.size());
			const UINT subMeshStart = static_cast<UINT>(m_subMeshes.size());

			vertices.insert(vertices.end(), meshData.vertices.begin(), meshData.vertices.end());
			for (const uint32_t index : meshData.indices){

				indices.push_back(baseVertex + index);

			}

			for (Material& material : meshData.materials){

				material.baseTextureIndex = loadTexture(material.baseTexturePath, whiteTextureIndex);
				material.shadowTextureIndex = loadTexture(material.shadowTexturePath, material.baseTextureIndex);
				material.specularTextureIndex = loadTexture(material.specularTexturePath, blackTextureIndex);
				material.emissionTextureIndex = loadTexture(material.emissionTexturePath, blackTextureIndex);
				m_materials.push_back(material);

			}

			for (SubMesh subMesh : meshData.subMeshes){

				subMesh.startIndex += baseIndex;
				subMesh.materialIndex += materialBase;
				m_subMeshes.push_back(subMesh);

			}

			ModelInstance model;
			model.transform = setting.transform;
			model.subMeshStart = subMeshStart;
			model.subMeshCount = static_cast<UINT>(m_subMeshes.size()) - subMeshStart;
			m_modelInstances.push_back(model);

		}

		m_indexCount = static_cast<UINT>(indices.size());
		const UINT vertexBufferSize = static_cast<UINT>(vertices.size() * sizeof(Vertex));
		const UINT indexBufferSize = static_cast<UINT>(indices.size() * sizeof(uint32_t));

		// Upload HeapはCPUから書き込みやすいメモリ。
		// 最初の実装では簡単さを優先して、VertexBufferとIndexBufferをここに直接作る。
		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		// VertexBufferは通常のバッファリソースとして作る。
		// テクスチャではないので、DimensionはBUFFER、FormatはUNKNOWNにする。
		D3D12_RESOURCE_DESC vertexResourceDesc{};
		vertexResourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		vertexResourceDesc.Alignment = 0;
		vertexResourceDesc.Width = vertexBufferSize;
		vertexResourceDesc.Height = 1;
		vertexResourceDesc.DepthOrArraySize = 1;
		vertexResourceDesc.MipLevels = 1;
		vertexResourceDesc.Format = DXGI_FORMAT_UNKNOWN;
		vertexResourceDesc.SampleDesc.Count = 1;
		vertexResourceDesc.SampleDesc.Quality = 0;
		vertexResourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		vertexResourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		// Heapの設定とResourceの設定をまとめて渡し、VertexBuffer用のリソースを作る。
		// Upload Heapなので、初期状態はCPUから読めるGENERIC_READにしている。
		ThrowIfFailed(m_device->CreateCommittedResource(
			&heapProperties,
			D3D12_HEAP_FLAG_NONE,
			&vertexResourceDesc,
			D3D12_RESOURCE_STATE_GENERIC_READ,
			nullptr,
			IID_PPV_ARGS(&m_vertexBuffer)), "CreateCommittedResource VertexBuffer");

		// Mapすると、CPU側からGPUリソースの中身へ書き込める。
		// 今回は頂点データを一度コピーしたら終わりなので、コピー後にUnmapする。
		void* mappedData = nullptr;
		ThrowIfFailed(m_vertexBuffer->Map(0, nullptr, &mappedData), "VertexBuffer Map");
		std::memcpy(mappedData, vertices.data(), vertexBufferSize);
		m_vertexBuffer->Unmap(0, nullptr);

		// 描画時にVertexBufferをCommandListへ渡すためのViewを作る。
		// BufferLocationはGPUから見たバッファの先頭アドレス。
		m_vertexBufferView.BufferLocation = m_vertexBuffer->GetGPUVirtualAddress();
		m_vertexBufferView.SizeInBytes = vertexBufferSize;
		m_vertexBufferView.StrideInBytes = sizeof(Vertex);

		// IndexBufferも通常のバッファリソースとして作る。
		// Assimpから読み込むIndexに合わせて、uint32_tのIndexBufferにする。
		D3D12_RESOURCE_DESC indexResourceDesc{};
		indexResourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		indexResourceDesc.Alignment = 0;
		indexResourceDesc.Width = indexBufferSize;
		indexResourceDesc.Height = 1;
		indexResourceDesc.DepthOrArraySize = 1;
		indexResourceDesc.MipLevels = 1;
		indexResourceDesc.Format = DXGI_FORMAT_UNKNOWN;
		indexResourceDesc.SampleDesc.Count = 1;
		indexResourceDesc.SampleDesc.Quality = 0;
		indexResourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		indexResourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		ThrowIfFailed(m_device->CreateCommittedResource(
			&heapProperties,
			D3D12_HEAP_FLAG_NONE,
			&indexResourceDesc,
			D3D12_RESOURCE_STATE_GENERIC_READ,
			nullptr,
			IID_PPV_ARGS(&m_indexBuffer)), "CreateCommittedResource IndexBuffer");

		mappedData = nullptr;
		ThrowIfFailed(m_indexBuffer->Map(0, nullptr, &mappedData), "IndexBuffer Map");
		std::memcpy(mappedData, indices.data(), indexBufferSize);
		m_indexBuffer->Unmap(0, nullptr);

		// 描画時にIndexBufferをCommandListへ渡すためのViewを作る。
		m_indexBufferView.BufferLocation = m_indexBuffer->GetGPUVirtualAddress();
		m_indexBufferView.SizeInBytes = indexBufferSize;
		m_indexBufferView.Format = DXGI_FORMAT_R32_UINT;

	}

	void CreateConstantBuffer(){

		// ConstantBufferは256バイト境界に合わせる必要がある。
		const UINT constantBufferSize = (sizeof(SceneConstantBuffer) + 255) & ~255;

		// CPUから毎フレーム行列を書き込むので、Upload Heapに作る。
		D3D12_HEAP_PROPERTIES heapProperties{};
		heapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
		heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
		heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
		heapProperties.CreationNodeMask = 1;
		heapProperties.VisibleNodeMask = 1;

		// ConstantBufferもBufferリソースとして作る。
		D3D12_RESOURCE_DESC resourceDesc{};
		resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
		resourceDesc.Alignment = 0;
		resourceDesc.Width = constantBufferSize;
		resourceDesc.Height = 1;
		resourceDesc.DepthOrArraySize = 1;
		resourceDesc.MipLevels = 1;
		resourceDesc.Format = DXGI_FORMAT_UNKNOWN;
		resourceDesc.SampleDesc.Count = 1;
		resourceDesc.SampleDesc.Quality = 0;
		resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
		resourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

		for (ModelInstance& model : m_modelInstances){

			ThrowIfFailed(m_device->CreateCommittedResource(
				&heapProperties,
				D3D12_HEAP_FLAG_NONE,
				&resourceDesc,
				D3D12_RESOURCE_STATE_GENERIC_READ,
				nullptr,
				IID_PPV_ARGS(&model.constantBuffer)), "CreateCommittedResource ConstantBuffer");

		}

	}

	DirectX::XMMATRIX CreateWorldMatrix(const Transform& transform) const{

		// Transformのscale、rotation、positionをWorld行列にまとめる。
		const DirectX::XMMATRIX scale = DirectX::XMMatrixScaling(
			transform.scale.x,
			transform.scale.y,
			transform.scale.z);

		const DirectX::XMMATRIX rotation = DirectX::XMMatrixRotationRollPitchYaw(
			transform.rotation.x,
			transform.rotation.y,
			transform.rotation.z);

		const DirectX::XMMATRIX translation = DirectX::XMMatrixTranslation(
			transform.position.x,
			transform.position.y,
			transform.position.z);

		return scale * rotation * translation;

	}

	DirectX::XMMATRIX CreateViewMatrix() const{

		// Cameraの位置、注視点、上方向からView行列を作る。
		// LookAtなので、eyeを動かしてもtargetを見続ける。
		const DirectX::XMVECTOR eye = DirectX::XMLoadFloat3(&m_camera.eye);
		const DirectX::XMVECTOR target = DirectX::XMLoadFloat3(&m_camera.target);
		const DirectX::XMVECTOR up = DirectX::XMLoadFloat3(&m_camera.up);

		return DirectX::XMMatrixLookAtLH(eye, target, up);

	}

	DirectX::XMMATRIX CreateProjectionMatrix() const{

		// 画面の縦横比に合わせて透視投影行列を作る。
		const float aspectRatio = static_cast<float>(ClientWidth) / static_cast<float>(ClientHeight);

		return DirectX::XMMatrixPerspectiveFovLH(
			DirectX::XMConvertToRadians(m_camera.fovY),
			aspectRatio,
			m_camera.nearZ,
			m_camera.farZ);

	}

	void UpdateCamera(double deltaSeconds){

		const float moveSpeed = static_cast<float>(2.0 * deltaSeconds);
		DirectX::XMFLOAT3 move{};

		if (InputManager::IsKeyDown('W')){

			move.z += moveSpeed;

		}

		if (InputManager::IsKeyDown('S')){

			move.z -= moveSpeed;

		}

		if (InputManager::IsKeyDown('A')){

			move.x -= moveSpeed;

		}

		if (InputManager::IsKeyDown('D')){

			move.x += moveSpeed;

		}

		if (InputManager::IsKeyDown('Q')){

			move.y += moveSpeed;

		}

		if (InputManager::IsKeyDown('E')){

			move.y -= moveSpeed;

		}

		m_camera.eye.x += move.x;
		m_camera.eye.y += move.y;
		m_camera.eye.z += move.z;
		m_camera.target.x += move.x;
		m_camera.target.y += move.y;
		m_camera.target.z += move.z;

	}

	void UpdateConstantBuffer(){

		const DirectX::XMMATRIX view = CreateViewMatrix();
		const DirectX::XMMATRIX projection = CreateProjectionMatrix();

		for (ModelInstance& model : m_modelInstances){

			const DirectX::XMMATRIX world = CreateWorldMatrix(model.transform);

			// HLSLへ渡す前に転置する。
			// DirectXMathの行列とHLSLの行列の並び方を合わせるため。
			SceneConstantBuffer constantBuffer{};
			DirectX::XMStoreFloat4x4(
				&constantBuffer.worldViewProjection,
				DirectX::XMMatrixTranspose(world * view * projection));
			DirectX::XMStoreFloat4x4(
				&constantBuffer.world,
				DirectX::XMMatrixTranspose(world));
			constantBuffer.lightDirection = { 0.35f, -0.3f, 0.9f, 0.0f };
			constantBuffer.cameraPosition = { m_camera.eye.x, m_camera.eye.y, m_camera.eye.z, 1.0f };
			constantBuffer.lightColor = { 1.0f, 0.96f, 0.9f, 1.0f };
			constantBuffer.ambientLight = { 0.55f, 0.55f, 0.58f, 1.0f };

			void* mappedData = nullptr;
			ThrowIfFailed(model.constantBuffer->Map(0, nullptr, &mappedData), "ConstantBuffer Map");
			std::memcpy(mappedData, &constantBuffer, sizeof(constantBuffer));

			model.constantBuffer->Unmap(0, nullptr);

		}

	}

	void WaitForGpu(){

		const uint64_t fenceValue = Signal();
		WaitForFenceValue(fenceValue);

	}

	uint64_t Signal(){

		const uint64_t fenceValue = m_nextFenceValue;
		ThrowIfFailed(m_commandQueue->Signal(m_fence.Get(), fenceValue), "CommandQueue Signal");

		++m_nextFenceValue;

		return fenceValue;

	}

	void WaitForFrame(const FrameContext& frameContext){

		if (frameContext.fenceValue == 0){

			return;

		}

		WaitForFenceValue(frameContext.fenceValue);

	}

	void WaitForFenceValue(uint64_t fenceValue){

		if (m_fence->GetCompletedValue() < fenceValue){

			ThrowIfFailed(m_fence->SetEventOnCompletion(fenceValue, m_fenceEvent), "Fence SetEventOnCompletion");
			WaitForSingleObject(m_fenceEvent, INFINITE);

		}

	}

	ComPtr<IDXGIFactory6> m_factory;
	ComPtr<ID3D12Device> m_device;
	ComPtr<ID3D12CommandQueue> m_commandQueue;
	ComPtr<IDXGISwapChain3> m_swapChain;
	ComPtr<ID3D12DescriptorHeap> m_rtvHeap;
	ComPtr<ID3D12DescriptorHeap> m_dsvHeap;
	ComPtr<ID3D12DescriptorHeap> m_srvHeap;
	std::array<ComPtr<ID3D12Resource>, FrameBufferCount> m_renderTargets;
	std::array<FrameContext, FrameBufferCount> m_frameContexts;
	ComPtr<ID3D12Resource> m_depthBuffer;
	ComPtr<ID3D12GraphicsCommandList> m_commandList;
	ComPtr<ID3D12Fence> m_fence;
	ComPtr<ID3D12RootSignature> m_rootSignature;
	ComPtr<ID3D12PipelineState> m_pipelineState;
	ComPtr<ID3D12Resource> m_vertexBuffer;
	ComPtr<ID3D12Resource> m_indexBuffer;
	std::vector<uint8_t> m_vertexShader;
	std::vector<uint8_t> m_pixelShader;
	D3D12_VERTEX_BUFFER_VIEW m_vertexBufferView{};
	D3D12_INDEX_BUFFER_VIEW m_indexBufferView{};
	UINT m_indexCount = 0;
	D3D12_VIEWPORT m_viewport{};
	D3D12_RECT m_scissorRect{};
	std::vector<TextureResource> m_textures;
	std::vector<Material> m_materials;
	std::vector<SubMesh> m_subMeshes;
	std::vector<ModelInstance> m_modelInstances;
	Camera m_camera;
	HANDLE m_fenceEvent = nullptr;
	D3D_FEATURE_LEVEL m_featureLevel = D3D_FEATURE_LEVEL_11_0;
	UINT m_rtvDescriptorSize = 0;
	UINT m_srvDescriptorSize = 0;
	UINT m_frameIndex = 0;
	uint64_t m_nextFenceValue = 0;
	bool m_vsyncEnabled = true;
	bool m_tearingSupported = false;

};

int Run(int commandShow){

	HWND hwnd = CreateMainWindow();
	if (hwnd == nullptr){

		return -1;

	}

	D3D12Renderer renderer;
	bool comInitialized = false;

#ifdef _DEBUG
	try{

#endif
		const HRESULT coInitializeResult = CoInitializeEx(nullptr, COINIT_MULTITHREADED);
		if (SUCCEEDED(coInitializeResult)){

			comInitialized = true;

		}
		else if (coInitializeResult != RPC_E_CHANGED_MODE){

			CheckHResult(coInitializeResult, "CoInitializeEx");

		}

		renderer.Initialize(hwnd);

		ShowWindow(hwnd, commandShow);

		using Clock = std::chrono::steady_clock;
		TimeManager::Reset();
		TimeManager::SetFixedDeltaTime(1.0 / 60.0);

		auto previousTime = Clock::now();
		FpsCounter fpsCounter;
		bool shouldUpdateTitle = true;

		MSG message{};
		while (message.message != WM_QUIT){

			if (PeekMessage(&message, nullptr, 0, 0, PM_REMOVE)){

				TranslateMessage(&message);
				DispatchMessage(&message);

			}
			else{

				const auto currentTime = Clock::now();
				const auto deltaTime = currentTime - previousTime;
				previousTime = currentTime;

				const auto deltaTimeNs = std::chrono::duration_cast<std::chrono::nanoseconds>(deltaTime);
				const double deltaSeconds = std::chrono::duration<double>(deltaTimeNs).count();

				TimeManager::Update(deltaSeconds);
				InputManager::Update();

				if (InputManager::IsKeyPressed(VK_ESCAPE)){

					PostQuitMessage(0);
					continue;

				}

				if (InputManager::IsKeyPressed('V')){

					renderer.ToggleVSync();
					shouldUpdateTitle = true;

				}

				renderer.Update(TimeManager::DeltaTime());
				renderer.Render();

				if (fpsCounter.Update(TimeManager::DeltaTime()) || shouldUpdateTitle){

					UpdateWindowTitle(
						hwnd,
						fpsCounter.Fps(),
						renderer.IsVSyncEnabled(),
						renderer.IsTearingEnabled());
					shouldUpdateTitle = false;

				}

			}

		}

		renderer.Shutdown();
		if (comInitialized){

			CoUninitialize();

		}

		return static_cast<int>(message.wParam);
#ifdef _DEBUG

	}
	catch (const std::exception& exception){

		renderer.Shutdown();
		if (comInitialized){

			CoUninitialize();

		}

		MessageBoxA(nullptr, exception.what(), "Application Error", MB_OK | MB_ICONERROR);
		return -1;

	}
#endif

}

#ifdef _DEBUG
int main(){

	return Run(SW_SHOWDEFAULT);

}
#else
int WINAPI wWinMain(HINSTANCE, HINSTANCE, PWSTR, int commandShow){

	return Run(commandShow);

}
#endif
