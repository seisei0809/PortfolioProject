#include "pch.h"

#include "ModelLoader.h"
#include "AssetPack.h"
#include "CoreUtilities.h"
#include "JsonHelpers.h"

// Jsonを保持する。
using Json = nlohmann::json;

namespace {

// Normalized Model Max Extentを保持する。
constexpr float NormalizedModelMaxExtent = 1.5f;
// Default Animation Ticks Per Secondを保持する。
constexpr double DefaultAnimationTicksPerSecond = 25.0;

/// <summary>
/// Lower String形式へ値を変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>ASCII英字を小文字化した文字列を返す。</returns>
std::string ToLowerString(std::string text) {

	return CoreUtilities::ToLowerAscii(std::move(text));

}

/// <summary>
/// UTF-8文字列をWindowsで扱うfilesystem::pathへ変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>UTF-8文字列から生成したfilesystem::pathを返す。</returns>
std::filesystem::path PathFromUtf8(const std::string &text) {

	return CoreUtilities::PathFromUtf8(text);

}

/// <summary>
/// filesystem::pathをAsset / Error表示用UTF-8文字列へ変換する。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <returns>文字列変換結果を返す。</returns>
std::string PathToUtf8String(const std::filesystem::path &path) {

	return CoreUtilities::PathToUtf8(path);

}

/// <summary>
/// 外部FBX内の元画像名を、実行用素材のlower_snake_caseへ変換する。
/// </summary>
/// <param name="fileName">元画像のFile名</param>
/// <returns>BoneやMaterial名を変更せず、File名だけを正規化したPath</returns>
std::filesystem::path CanonicalTextureFileName(const std::filesystem::path &fileName) {

	const std::string stem = PathToUtf8String(fileName.stem());
	std::string result;
	for (size_t index = 0; index < stem.size(); ++index) {

		const unsigned char letter = static_cast<unsigned char>(stem[index]);
		const bool upper = letter >= 'A' && letter <= 'Z';
		if (letter == '_' || letter == '-' || letter == ' ') {

			if (!result.empty() && result.back() != '_') {

				result.push_back('_');

			}
			continue;

		}
		const bool previousLowerOrDigit = index > 0 && ((stem[index - 1] >= 'a' && stem[index - 1] <= 'z') ||
		                                                (stem[index - 1] >= '0' && stem[index - 1] <= '9'));
		const bool acronymBoundary = index > 0 && stem[index - 1] >= 'A' && stem[index - 1] <= 'Z' &&
		                             index + 1 < stem.size() && stem[index + 1] >= 'a' && stem[index + 1] <= 'z';
		if (upper && (previousLowerOrDigit || acronymBoundary) && !result.empty() && result.back() != '_') {

			result.push_back('_');

		}
		result.push_back(upper ? static_cast<char>(letter + ('a' - 'A')) : static_cast<char>(letter));

	}
	return PathFromUtf8(result + ToLowerString(PathToUtf8String(fileName.extension())));

}

/// <summary>
/// Texture Fileを検索する。
/// </summary>
/// <param name="modelDirectory">Model Assetの基準Directory</param>
/// <param name="texturePath">Texture AssetのPath</param>
/// <returns>検索したTexture Fileを返す。</returns>
std::filesystem::path FindTextureFile(const std::filesystem::path &modelDirectory,
                                      const std::filesystem::path &texturePath) {

	if (texturePath.empty()) {

		return {};

	}

	const std::filesystem::path directPath = texturePath.is_absolute() ? texturePath : modelDirectory / texturePath;
	if (AssetStore::Contains(directPath)) {

		return directPath;

	}

	const std::optional<std::filesystem::path> foundPath = AssetStore::FindFile(modelDirectory, texturePath.filename());
	if (foundPath.has_value()) {

		return *foundPath;

	}
	// FBX内の元File名は保持し、JSONの明示指定がない画像だけ正式名で探索し直す。
	return AssetStore::FindFile(modelDirectory, CanonicalTextureFileName(texturePath.filename()))
	    .value_or(std::filesystem::path{});

}

/// <summary>
/// Assimp ColorをEngine Vertex Color配列へ格納する。
/// </summary>
/// <param name="destination">読込結果を書き込む領域</param>
/// <param name="color">RGBA Color 4成分</param>
void StoreColor(float destination[4], const aiColor4D &color) {

	destination[0] = color.r;
	destination[1] = color.g;
	destination[2] = color.b;
	destination[3] = color.a;

}

/// <summary>
/// Assimp Material Nameを取得する。
/// </summary>
/// <param name="material">割り当てまたは更新するMaterial Resource</param>
/// <returns>取得したAssimp Material Nameを返す。</returns>
std::string GetAssimpMaterialName(const aiMaterial *material) {

	aiString name;
	if (AI_SUCCESS == material->Get(AI_MATKEY_NAME, name)) {

		return name.C_Str();

	}

	return {};

}

/// <summary>
/// Morph Target Nameを取得する。
/// </summary>
/// <param name="mesh">変換対象のAssimp Mesh</param>
/// <param name="animMesh">Morph差分を持つAssimp Animation Mesh</param>
/// <param name="morphIndex">morphの0始まりIndex</param>
/// <returns>取得したMorph Target Nameを返す。</returns>
std::string GetMorphTargetName(const aiMesh *mesh, const aiAnimMesh *animMesh, unsigned int morphIndex) {

	std::string name = animMesh->mName.C_Str();
	if (name.empty()) {

		name = std::string(mesh->mName.C_Str()) + "_Morph_" + std::to_string(morphIndex);

	}

	const size_t separatorPosition = name.find('.');
	if (separatorPosition != std::string::npos &&
	    name.substr(0, separatorPosition) == name.substr(separatorPosition + 1)) {

		name.erase(separatorPosition);

	}

	return name;

}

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

	const std::string blendMode = ToLowerString(iterator->get<std::string>());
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
/// Default Model Typeを文字列またはJSON値から解析する。
/// </summary>
/// <param name="value">ParseDefaultModelTypeへ適用する値</param>
/// <returns>解析したDefault Model Typeを返す。</returns>
DefaultModelType ParseDefaultModelType(const std::string &value) {

	const std::string defaultModel = ToLowerString(value);
	if (defaultModel == "cube") {

		return DefaultModelType::Cube;

	}

	if (defaultModel == "capsule") {

		return DefaultModelType::Capsule;

	}

	throw std::runtime_error("未定義のdefaultModelです: " + value);

}

/// <summary>
/// Physics Body Typeを文字列またはJSON値から解析する。
/// </summary>
/// <param name="value">ParsePhysicsBodyTypeへ適用する値</param>
/// <returns>解析したPhysics Body Typeを返す。</returns>
PhysicsBodyType ParsePhysicsBodyType(const std::string &value) {

	const std::string bodyType = ToLowerString(value);
	if (bodyType == "none") {

		return PhysicsBodyType::None;

	}

	if (bodyType == "static") {

		return PhysicsBodyType::Static;

	}

	if (bodyType == "dynamic") {

		return PhysicsBodyType::Dynamic;

	}

	if (bodyType == "kinematic") {

		return PhysicsBodyType::Kinematic;

	}

	throw std::runtime_error("未定義のphysicsのbodyTypeです: " + value);

}

/// <summary>
/// Physics Shape Typeを文字列またはJSON値から解析する。
/// </summary>
/// <param name="value">ParsePhysicsShapeTypeへ適用する値</param>
/// <returns>解析したPhysics Shape Typeを返す。</returns>
PhysicsShapeType ParsePhysicsShapeType(const std::string &value) {

	const std::string shapeType = ToLowerString(value);
	if (shapeType == "box") {

		return PhysicsShapeType::Box;

	}

	if (shapeType == "capsule") {

		return PhysicsShapeType::Capsule;

	}

	throw std::runtime_error("未定義の物理形状です: " + value);

}

/// <summary>
/// Sway Collider Groupを文字列またはJSON値から解析する。
/// </summary>
/// <param name="value">ParseSwayColliderGroupへ適用する値</param>
/// <returns>解析したSway Collider Groupを返す。</returns>
SwayColliderGroup ParseSwayColliderGroup(const std::string &value) {

	const std::string group = ToLowerString(value);
	if (group == "head") {

		return SwayColliderGroup::Head;

	}

	if (group == "body") {

		return SwayColliderGroup::Body;

	}

	throw std::runtime_error("未定義の揺れ物コライダーのグループです: " + value);

}

/// <summary>
/// Physics Settingsを読み取る。
/// </summary>
/// <param name="modelJson">解析済みModel設定JSON</param>
/// <param name="settings">ReadPhysicsSettingsへ適用する設定Data</param>
void ReadPhysicsSettings(const Json &modelJson, PhysicsSettings &settings) {

	const auto physics = modelJson.find("physics");
	if (physics == modelJson.end()) {

		return;

	}

	if (!physics->is_object()) {

		throw std::runtime_error("モデルのphysicsにはオブジェクトを指定してください。");

	}

	std::string bodyType;
	if (JsonHelpers::TryReadString(*physics, "bodyType", bodyType)) {

		settings.bodyType = ParsePhysicsBodyType(bodyType);

	}

	JsonHelpers::TryReadFloat(*physics, "density", settings.density);
	JsonHelpers::TryReadFloat3(*physics, "size", settings.size);
	std::string shapeType;
	if (JsonHelpers::TryReadString(*physics, "shape", shapeType)) {

		settings.shapeType = ParsePhysicsShapeType(shapeType);

	}

	JsonHelpers::TryReadBool(*physics, "trigger", settings.isTrigger);
	JsonHelpers::TryReadBool(*physics, "debugDraw", settings.debugDraw);
	JsonHelpers::TryReadBool(*physics, "disableGravity", settings.disableGravity);
	JsonHelpers::TryReadBool(*physics, "disableCollision", settings.disableCollision);

}

/// <summary>
/// Sway Chainsを読み取る。
/// </summary>
/// <param name="modelJson">解析済みModel設定JSON</param>
/// <param name="swayChains">Model JSONから読み込んだBone Sway Chain設定一覧</param>
void ReadSwayChains(const Json &modelJson, std::vector<SwayChainSettings> &swayChains) {

	const auto swayChainsJson = modelJson.find("swayChains");
	if (swayChainsJson == modelJson.end()) {

		return;

	}

	if (!swayChainsJson->is_array()) {

		throw std::runtime_error("モデルのswayChainsには配列を指定してください。");

	}
	swayChains.clear();

	for (const Json &chainJson : *swayChainsJson) {

		if (!chainJson.is_object()) {

			throw std::runtime_error("swayChainsの各要素にはオブジェクトを指定してください。");

		}

		SwayChainSettings settings;
		if (!JsonHelpers::TryReadString(chainJson, "attachBone", settings.attachBoneName) ||
		    settings.attachBoneName.empty()) {

			throw std::runtime_error("swayChainsの各要素にはattachBoneが必要です。");

		}

		const auto bonesJson = chainJson.find("bones");
		if (bonesJson == chainJson.end() || !bonesJson->is_array() || bonesJson->empty()) {

			throw std::runtime_error("swayChainsの各要素には空でないbones配列が必要です。");

		}

		for (const Json &boneJson : *bonesJson) {

			SwayBoneSettings boneSettings;
			if (boneJson.is_string()) {

				boneSettings.boneName = boneJson.get<std::string>();

			} else if (boneJson.is_object()) {

				if (!JsonHelpers::TryReadString(boneJson, "name", boneSettings.boneName) ||
				    boneSettings.boneName.empty()) {

					throw std::runtime_error("swayChainsのボーンのオブジェクトにはnameが必要です。");

				}

				const auto ignoreCollidersJson = boneJson.find("ignoreColliders");
				if (ignoreCollidersJson != boneJson.end()) {

					if (!ignoreCollidersJson->is_array()) {

						throw std::runtime_error("swayChainsのボーンのignoreCollidersには配列を指定してください。");

					}

					for (const Json &colliderJson : *ignoreCollidersJson) {

						if (!colliderJson.is_string()) {

							throw std::runtime_error("swayChainsのボーンのignoreCollidersの各要素には文字列を指定してください。");

						}

						boneSettings.ignoredColliderNames.push_back(colliderJson.get<std::string>());

					}

				}

			} else {

				throw std::runtime_error("swayChainsのbonesの各要素には文字列またはオブジェクトを指定してください。");

			}

			if (boneSettings.boneName.empty()) {

				throw std::runtime_error("swayChainsのボーン名は空にできません。");

			}

			settings.bones.push_back(std::move(boneSettings));

		}

		std::string shapeType;
		if (JsonHelpers::TryReadString(chainJson, "shape", shapeType)) {

			settings.shapeType = ParsePhysicsShapeType(shapeType);

		}

		JsonHelpers::TryReadFloat3(chainJson, "size", settings.size);
		JsonHelpers::TryReadFloat(chainJson, "density", settings.density);
		JsonHelpers::TryReadFloat(chainJson, "driveStiffness", settings.driveStiffness);
		JsonHelpers::TryReadFloat(chainJson, "driveDamping", settings.driveDamping);
		JsonHelpers::TryReadFloat(chainJson, "linearDamping", settings.linearDamping);
		JsonHelpers::TryReadFloat(chainJson, "angularDamping", settings.angularDamping);
		JsonHelpers::TryReadFloat(chainJson, "gravityScale", settings.gravityScale);
		JsonHelpers::TryReadFloat(chainJson, "rootTranslationInertia", settings.rootTranslationInertia);
		JsonHelpers::TryReadFloat(chainJson, "rootRotationInertia", settings.rootRotationInertia);
		JsonHelpers::TryReadFloat(chainJson, "attachInertia", settings.attachInertia);
		JsonHelpers::TryReadFloat(chainJson, "maxLinearSpeed", settings.maxLinearSpeed);
		JsonHelpers::TryReadFloat(chainJson, "displaySmoothingSeconds", settings.displaySmoothingSeconds);
		JsonHelpers::TryReadFloat(chainJson, "animationFollow", settings.animationFollow);
		float maxAngleFromAnimationDegrees = 180.0f;
		JsonHelpers::TryReadFloat(chainJson, "maxAngleFromAnimation", maxAngleFromAnimationDegrees);
		JsonHelpers::TryReadFloat(chainJson, "twistLimit", settings.twistLimit);
		JsonHelpers::TryReadFloat(chainJson, "swingLimit", settings.swingLimit);
		JsonHelpers::TryReadBool(chainJson, "collideWithHeadCollider", settings.collideWithHeadCollider);
		JsonHelpers::TryReadBool(chainJson, "collideWithBodyCollider", settings.collideWithBodyCollider);
		JsonHelpers::TryReadBool(chainJson, "debugDraw", settings.debugDraw);
		if (settings.size.x <= 0.0f || settings.size.y <= 0.0f || settings.size.z <= 0.0f || settings.density <= 0.0f ||
		    settings.driveStiffness < 0.0f || settings.driveDamping < 0.0f || settings.linearDamping < 0.0f ||
		    settings.angularDamping < 0.0f || settings.gravityScale < 0.0f ||
		    !std::isfinite(settings.rootTranslationInertia) || settings.rootTranslationInertia < 0.0f ||
		    settings.rootTranslationInertia > 1.0f || !std::isfinite(settings.rootRotationInertia) ||
		    settings.rootRotationInertia < 0.0f || settings.rootRotationInertia > 1.0f ||
		    !std::isfinite(settings.attachInertia) || settings.attachInertia < 0.0f || settings.attachInertia > 1.0f ||
		    !std::isfinite(settings.maxLinearSpeed) || settings.maxLinearSpeed < 0.0f ||
		    !std::isfinite(settings.displaySmoothingSeconds) || settings.displaySmoothingSeconds < 0.0f ||
		    settings.displaySmoothingSeconds > 1.0f || !std::isfinite(settings.animationFollow) ||
		    settings.animationFollow < 0.0f || settings.animationFollow > 1.0f ||
		    !std::isfinite(maxAngleFromAnimationDegrees) || maxAngleFromAnimationDegrees < 0.0f ||
		    maxAngleFromAnimationDegrees > 180.0f || settings.twistLimit <= 0.0f ||
		    settings.twistLimit >= DirectX::XM_PI || settings.swingLimit <= 0.0f ||
		    settings.swingLimit >= DirectX::XM_PI) {

			throw std::runtime_error("swayChainsに不正な物理パラメーターがあります。");

		}
		settings.maxAngleFromAnimation = DirectX::XMConvertToRadians(maxAngleFromAnimationDegrees);
		swayChains.push_back(std::move(settings));

	}

}

/// <summary>
/// Sway Collidersを読み取る。
/// </summary>
/// <param name="modelJson">解析済みModel設定JSON</param>
/// <param name="swayColliders">Model JSONから読み込んだSway Collider設定一覧</param>
void ReadSwayColliders(const Json &modelJson, std::vector<SwayColliderSettings> &swayColliders) {

	const auto swayCollidersJson = modelJson.find("swayColliders");
	if (swayCollidersJson == modelJson.end()) {

		return;

	}

	if (!swayCollidersJson->is_array()) {

		throw std::runtime_error("モデルのswayCollidersには配列を指定してください。");

	}
	swayColliders.clear();

	for (const Json &colliderJson : *swayCollidersJson) {

		if (!colliderJson.is_object()) {

			throw std::runtime_error("swayCollidersの各要素にはオブジェクトを指定してください。");

		}

		SwayColliderSettings settings;
		if (!JsonHelpers::TryReadString(colliderJson, "bone", settings.boneName) || settings.boneName.empty()) {

			throw std::runtime_error("swayCollidersの各要素にはboneが必要です。");

		}
		if (!JsonHelpers::TryReadString(colliderJson, "name", settings.name)) {

			settings.name = settings.boneName;

		}
		if (settings.name.empty()) {

			throw std::runtime_error("swayCollidersに空の名前があります。");

		}

		std::string group;
		if (JsonHelpers::TryReadString(colliderJson, "group", group)) {

			settings.group = ParseSwayColliderGroup(group);

		}

		std::string shapeType;
		if (JsonHelpers::TryReadString(colliderJson, "shape", shapeType)) {

			settings.shapeType = ParsePhysicsShapeType(shapeType);

		}

		JsonHelpers::TryReadFloat3(colliderJson, "localPosition", settings.localPosition);
		JsonHelpers::TryReadFloat3(colliderJson, "size", settings.size);
		JsonHelpers::TryReadBool(colliderJson, "debugDraw", settings.debugDraw);
		if (settings.size.x <= 0.0f || settings.size.y <= 0.0f || settings.size.z <= 0.0f) {

			throw std::runtime_error("swayCollidersに不正な大きさがあります。");

		}
		swayColliders.push_back(std::move(settings));

	}

}

/// <summary>
/// 入る時と抜ける時にSwayを新しいAnimation Poseへ再同期するAnimation名一覧を読み取る。
/// Idle / Walkのように連続して切り替わるAnimationは指定せず、Poseが大きく飛ぶ攻撃などだけを指定する。
/// </summary>
/// <param name="modelJson">解析済みModel設定JSON</param>
/// <param name="swayResetAnimations">Model JSONから読み込んだAnimation名一覧</param>
void ReadSwayResetAnimations(const Json &modelJson, std::vector<std::string> &swayResetAnimations) {

	const auto resetAnimationsJson = modelJson.find("swayResetAnimations");
	if (resetAnimationsJson == modelJson.end()) {

		return;

	}

	if (!resetAnimationsJson->is_array()) {

		throw std::runtime_error("モデルのswayResetAnimationsには配列を指定してください。");

	}
	swayResetAnimations.clear();

	for (const Json &animationJson : *resetAnimationsJson) {

		if (!animationJson.is_string() || animationJson.get<std::string>().empty()) {

			throw std::runtime_error("swayResetAnimationsの各要素には空でない文字列を指定してください。");

		}
		swayResetAnimations.push_back(animationJson.get<std::string>());

	}

}

/// <summary>
/// Cube Vertexを生成する。
/// </summary>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <param name="normalX">頂点NormalのX成分</param>
/// <param name="normalY">頂点NormalのY成分</param>
/// <param name="normalZ">頂点NormalのZ成分</param>
/// <param name="tangentX">頂点TangentのX成分</param>
/// <param name="tangentY">頂点TangentのY成分</param>
/// <param name="tangentZ">頂点TangentのZ成分</param>
/// <param name="u">Texture UVのU成分</param>
/// <param name="v">Texture UVのV成分</param>
/// <returns>生成したCube Vertexを返す。</returns>
Vertex CreateCubeVertex(float x, float y, float z, float normalX, float normalY, float normalZ, float tangentX,
                        float tangentY, float tangentZ, float u, float v) {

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
	vertex.tangent[3] = 1.0f;
	vertex.texcoord[0] = u;
	vertex.texcoord[1] = v;
	vertex.boneIndices[0] = 0;
	vertex.boneWeights[0] = 1.0f;

	return vertex;

}

/// <summary>
/// Capsule Vertexを生成する。
/// </summary>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <param name="normalX">頂点NormalのX成分</param>
/// <param name="normalY">頂点NormalのY成分</param>
/// <param name="normalZ">頂点NormalのZ成分</param>
/// <param name="tangentX">頂点TangentのX成分</param>
/// <param name="tangentZ">頂点TangentのZ成分</param>
/// <param name="u">Texture UVのU成分</param>
/// <param name="v">Texture UVのV成分</param>
/// <returns>生成したCapsule Vertexを返す。</returns>
Vertex CreateCapsuleVertex(float x, float y, float z, float normalX, float normalY, float normalZ, float tangentX,
                           float tangentZ, float u, float v) {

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
	vertex.tangent[1] = 0.0f;
	vertex.tangent[2] = tangentZ;
	vertex.tangent[3] = 1.0f;
	vertex.texcoord[0] = u;
	vertex.texcoord[1] = v;
	vertex.boneIndices[0] = 0;
	vertex.boneWeights[0] = 1.0f;

	return vertex;

}

/// <summary>
/// Assimp Matrixを変換する。
/// </summary>
/// <param name="matrix">変換またはGPUへ転送する4x4 Matrix</param>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT4X4 ConvertAssimpMatrix(const aiMatrix4x4 &matrix) {

	return {matrix.a1, matrix.b1, matrix.c1, matrix.d1, matrix.a2, matrix.b2, matrix.c2, matrix.d2,
	        matrix.a3, matrix.b3, matrix.c3, matrix.d3, matrix.a4, matrix.b4, matrix.c4, matrix.d4};

}

/// <summary>
/// Skeleton Nodesを収集する。
/// </summary>
/// <param name="node">変換対象のAssimp / Skeleton Node</param>
/// <param name="parentIndex">parentの0始まりIndex</param>
/// <param name="skeletonNodes">Skeleton階層を構成するNode一覧</param>
/// <param name="nodeIndices">対象Node Index一覧</param>
/// <param name="nodePointerIndices">Assimp Node PointerからSkeleton Indexへの対応表</param>
/// <param name="meshNodeIndices">Mesh IndexごとのSkeleton Node Index一覧</param>
void CollectSkeletonNodes(const aiNode *node, int parentIndex, std::vector<SkeletonNode> &skeletonNodes,
                          std::unordered_map<std::string, int> &nodeIndices,
                          std::unordered_map<const aiNode *, int> &nodePointerIndices,
                          std::vector<int> &meshNodeIndices) {

	if (node == nullptr) {

		return;

	}

	SkeletonNode skeletonNode;
	skeletonNode.name = node->mName.C_Str();
	skeletonNode.parentIndex = parentIndex;
	skeletonNode.localTransform = ConvertAssimpMatrix(node->mTransformation);

	const int nodeIndex = static_cast<int>(skeletonNodes.size());
	skeletonNodes.push_back(skeletonNode);
	nodeIndices.emplace(skeletonNode.name, nodeIndex);
	nodePointerIndices.emplace(node, nodeIndex);

	for (unsigned int meshIndex = 0; meshIndex < node->mNumMeshes; ++meshIndex) {

		const unsigned int targetMeshIndex = node->mMeshes[meshIndex];
		if (targetMeshIndex < meshNodeIndices.size()) {

			meshNodeIndices[targetMeshIndex] = nodeIndex;

		}

	}

	for (unsigned int childIndex = 0; childIndex < node->mNumChildren; ++childIndex) {

		CollectSkeletonNodes(node->mChildren[childIndex], nodeIndex, skeletonNodes, nodeIndices, nodePointerIndices,
		                     meshNodeIndices);

	}

}

/// <summary>
/// Animation Vector Keyを変換する。
/// </summary>
/// <param name="key">検索するJSON Key</param>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
AnimationVectorKey ConvertAnimationVectorKey(const aiVectorKey &key) {

	AnimationVectorKey convertedKey;
	convertedKey.time = key.mTime;
	convertedKey.value = {key.mValue.x, key.mValue.y, key.mValue.z};
	return convertedKey;

}

/// <summary>
/// Animation Quaternion Keyを変換する。
/// </summary>
/// <param name="key">検索するJSON Key</param>
/// <returns>変換したAnimation Quaternion Keyを返す。</returns>
AnimationQuaternionKey ConvertAnimationQuaternionKey(const aiQuatKey &key) {

	AnimationQuaternionKey convertedKey;
	convertedKey.time = key.mTime;
	convertedKey.value = {key.mValue.x, key.mValue.y, key.mValue.z, key.mValue.w};
	return convertedKey;

}

/// <summary>
/// Animation Clipsを読み込む。
/// </summary>
/// <param name="scene">操作対象Scene</param>
/// <param name="nodeIndices">対象Node Index一覧</param>
/// <param name="meshData">meshへ適用するData</param>
void LoadAnimationClips(const aiScene *scene, const std::unordered_map<std::string, int> &nodeIndices,
                        MeshData &meshData) {

	for (unsigned int animationIndex = 0; animationIndex < scene->mNumAnimations; ++animationIndex) {

		const aiAnimation *animation = scene->mAnimations[animationIndex];
		if (animation == nullptr || animation->mDuration <= 0.0) {

			continue;

		}

		AnimationClip clip;
		clip.name = animation->mName.C_Str();
		clip.durationTicks = animation->mDuration;
		clip.ticksPerSecond =
		    animation->mTicksPerSecond > 0.0 ? animation->mTicksPerSecond : DefaultAnimationTicksPerSecond;

		for (unsigned int channelIndex = 0; channelIndex < animation->mNumChannels; ++channelIndex) {

			const aiNodeAnim *sourceChannel = animation->mChannels[channelIndex];
			if (sourceChannel == nullptr) {

				continue;

			}

			const auto nodeIterator = nodeIndices.find(sourceChannel->mNodeName.C_Str());
			if (nodeIterator == nodeIndices.end()) {

				continue;

			}

			AnimationNodeChannel channel;
			channel.nodeIndex = nodeIterator->second;
			channel.positionKeys.reserve(sourceChannel->mNumPositionKeys);
			channel.rotationKeys.reserve(sourceChannel->mNumRotationKeys);
			channel.scalingKeys.reserve(sourceChannel->mNumScalingKeys);

			for (unsigned int keyIndex = 0; keyIndex < sourceChannel->mNumPositionKeys; ++keyIndex) {

				channel.positionKeys.push_back(ConvertAnimationVectorKey(sourceChannel->mPositionKeys[keyIndex]));

			}

			for (unsigned int keyIndex = 0; keyIndex < sourceChannel->mNumRotationKeys; ++keyIndex) {

				channel.rotationKeys.push_back(ConvertAnimationQuaternionKey(sourceChannel->mRotationKeys[keyIndex]));

			}

			for (unsigned int keyIndex = 0; keyIndex < sourceChannel->mNumScalingKeys; ++keyIndex) {

				channel.scalingKeys.push_back(ConvertAnimationVectorKey(sourceChannel->mScalingKeys[keyIndex]));

			}

			clip.channels.push_back(std::move(channel));

		}

		if (!clip.channels.empty()) {

			meshData.animationClips.push_back(std::move(clip));

		}

	}

}

/// <summary>
/// Rigid Boneを生成する。
/// </summary>
/// <param name="meshData">meshへ適用するData</param>
/// <returns>生成したRigid Boneを返す。</returns>
UINT CreateRigidBone(MeshData &meshData) {

	if (meshData.bones.size() >= MaxSkinBoneCount) {

		throw std::runtime_error("スキニングモデルのボーン数が多すぎます。");

	}

	BoneInfo boneInfo;
	boneInfo.name = "RigidMesh";
	boneInfo.nodeIndex = -1;
	DirectX::XMStoreFloat4x4(&boneInfo.offsetMatrix, DirectX::XMMatrixIdentity());

	const UINT boneIndex = static_cast<UINT>(meshData.bones.size());
	meshData.bones.push_back(boneInfo);
	return boneIndex;

}

/// <summary>
/// Or Create Bone Indexを取得する。
/// </summary>
/// <param name="meshData">meshへ適用するData</param>
/// <param name="boneIndices">頂点へ影響するBone Index一覧</param>
/// <param name="bone">変換対象のAssimp Bone</param>
/// <param name="boneNodeIndex">boneNodeの0始まりIndex</param>
/// <param name="meshModelTransform">Mesh NodeからModel Spaceへ変換するTransform</param>
/// <returns>取得または生成したBone Indexを返す。</returns>
UINT GetOrCreateBoneIndex(MeshData &meshData, std::unordered_map<std::string, std::vector<UINT>> &boneIndices,
                          const aiBone *bone, int boneNodeIndex, const DirectX::XMMATRIX &meshModelTransform) {

	const std::string boneName = bone->mName.C_Str();
	const DirectX::XMFLOAT4X4 convertedOffsetMatrix = ConvertAssimpMatrix(bone->mOffsetMatrix);
	const DirectX::XMMATRIX offsetMatrix =
	    DirectX::XMMatrixInverse(nullptr, meshModelTransform) * DirectX::XMLoadFloat4x4(&convertedOffsetMatrix);
	DirectX::XMFLOAT4X4 storedOffsetMatrix;
	DirectX::XMStoreFloat4x4(&storedOffsetMatrix, offsetMatrix);

	constexpr float MatrixComparisonEpsilon = 0.0001f;
	const auto iterator = boneIndices.find(boneName);
	if (iterator != boneIndices.end()) {

		const float *candidateValues = &storedOffsetMatrix._11;
		for (UINT existingBoneIndex : iterator->second) {

			if (meshData.bones[existingBoneIndex].nodeIndex != boneNodeIndex) {

				continue;

			}
			const float *existingValues = &meshData.bones[existingBoneIndex].offsetMatrix._11;
			bool matricesMatch = true;
			for (UINT valueIndex = 0; valueIndex < 16; ++valueIndex) {

				if (std::abs(candidateValues[valueIndex] - existingValues[valueIndex]) > MatrixComparisonEpsilon) {

					matricesMatch = false;
					break;

				}

			}

			if (matricesMatch) {

				return existingBoneIndex;

			}

		}

	}

	if (meshData.bones.size() >= MaxSkinBoneCount) {

		throw std::runtime_error("スキニングモデルのボーン数が多すぎます。");

	}

	BoneInfo boneInfo;
	boneInfo.name = boneName;
	boneInfo.nodeIndex = boneNodeIndex;
	boneInfo.offsetMatrix = storedOffsetMatrix;

	const UINT boneIndex = static_cast<UINT>(meshData.bones.size());
	meshData.bones.push_back(boneInfo);
	boneIndices[boneName].push_back(boneIndex);

	return boneIndex;

}

/// <summary>
/// Vertex Weightを追加する。
/// </summary>
/// <param name="vertex">変換またはMorph差分を適用するVertex</param>
/// <param name="boneIndex">boneの0始まりIndex</param>
/// <param name="weight">Morph Targetへ適用するWeight</param>
void AddVertexWeight(Vertex &vertex, UINT boneIndex, float weight) {

	if (weight <= 0.0f) {

		return;

	}

	for (UINT influenceIndex = 0; influenceIndex < MaxSkinInfluenceCount; ++influenceIndex) {

		if (vertex.boneWeights[influenceIndex] == 0.0f) {

			vertex.boneIndices[influenceIndex] = boneIndex;
			vertex.boneWeights[influenceIndex] = weight;
			return;

		}

	}

	UINT lightestIndex = 0;
	for (UINT influenceIndex = 1; influenceIndex < MaxSkinInfluenceCount; ++influenceIndex) {

		if (vertex.boneWeights[influenceIndex] < vertex.boneWeights[lightestIndex]) {

			lightestIndex = influenceIndex;

		}

	}

	if (weight > vertex.boneWeights[lightestIndex]) {

		vertex.boneIndices[lightestIndex] = boneIndex;
		vertex.boneWeights[lightestIndex] = weight;

	}

}

/// <summary>
/// Vertex Weightsを比較・検索に使える表記へ正規化する。
/// </summary>
/// <param name="vertex">変換またはMorph差分を適用するVertex</param>
void NormalizeVertexWeights(Vertex &vertex) {

	float totalWeight = 0.0f;
	for (float weight : vertex.boneWeights) {

		totalWeight += weight;

	}

	if (totalWeight <= 0.0f) {

		vertex.boneIndices[0] = 0;
		vertex.boneWeights[0] = 1.0f;
		return;

	}

	for (float &weight : vertex.boneWeights) {

		weight /= totalWeight;

	}

}

/// <summary>
/// Bone Parentsを設定値や登録情報から解決する。
/// </summary>
/// <param name="node">変換対象のAssimp / Skeleton Node</param>
/// <param name="parentBoneIndex">parentBoneの0始まりIndex</param>
/// <param name="boneIndices">頂点へ影響するBone Index一覧</param>
/// <param name="meshData">meshへ適用するData</param>
void ResolveBoneParents(const aiNode *node, int parentBoneIndex,
                        const std::unordered_map<std::string, UINT> &boneIndices, MeshData &meshData) {

	if (node == nullptr) {

		return;

	}

	int currentBoneIndex = parentBoneIndex;
	const auto boneIterator = boneIndices.find(node->mName.C_Str());
	if (boneIterator != boneIndices.end()) {

		currentBoneIndex = static_cast<int>(boneIterator->second);
		meshData.bones[currentBoneIndex].parentIndex = parentBoneIndex;

	}

	for (unsigned int childIndex = 0; childIndex < node->mNumChildren; ++childIndex) {

		ResolveBoneParents(node->mChildren[childIndex], currentBoneIndex, boneIndices, meshData);

	}

}

/// <summary>
/// Cube Mesh Dataを生成する。
/// </summary>
/// <returns>生成したCube Mesh Dataを返す。</returns>
MeshData CreateCubeMeshData() {

	MeshData meshData;
	meshData.vertices = {CreateCubeVertex(-0.5f, 0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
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
	                     CreateCubeVertex(-0.5f, -0.5f, 0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 1.0f)};
	meshData.indices = {0,  1,  2,  0,  2,  3,  4,  5,  6,  4,  6,  7,  8,  9,  10, 8,  10, 11,
	                    12, 13, 14, 12, 14, 15, 16, 17, 18, 16, 18, 19, 20, 21, 22, 20, 22, 23};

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

/// <summary>
/// Capsule Mesh Dataを生成する。
/// </summary>
/// <returns>生成したCapsule Mesh Dataを返す。</returns>
MeshData CreateCapsuleMeshData() {

	constexpr UINT CapsuleSliceCount = 24;
	constexpr float CapsuleRadius = 0.5f;
	constexpr UINT CapsuleHemisphereStackCount = 8;
	constexpr float CapsuleHalfHeight = 0.5f;
	constexpr UINT CapsuleRingCount = (CapsuleHemisphereStackCount + 1) * 2;

	MeshData meshData;
	meshData.vertices.reserve(static_cast<size_t>(CapsuleRingCount) * static_cast<size_t>(CapsuleSliceCount + 1));

	const auto appendRing = [&](float angle, float centerY, UINT ringIndex) {

		const float ringRadius = std::sin(angle) * CapsuleRadius;
		const float normalY = std::cos(angle);
		const float y = centerY + normalY * CapsuleRadius;
		const float v = static_cast<float>(ringIndex) / static_cast<float>(CapsuleRingCount - 1);

		for (UINT sliceIndex = 0; sliceIndex <= CapsuleSliceCount; ++sliceIndex) {

			const float u = static_cast<float>(sliceIndex) / static_cast<float>(CapsuleSliceCount);
			const float azimuth = u * DirectX::XM_2PI;
			const float azimuthCos = std::cos(azimuth);
			const float azimuthSin = std::sin(azimuth);
			const float normalRadius = std::sin(angle);

			meshData.vertices.push_back(CreateCapsuleVertex(azimuthCos * ringRadius, y, azimuthSin * ringRadius,
			                                                azimuthCos * normalRadius, normalY,
			                                                azimuthSin * normalRadius, -azimuthSin, azimuthCos, u, v));

		}

	};

	UINT ringIndex = 0;
	for (UINT stackIndex = 0; stackIndex <= CapsuleHemisphereStackCount; ++stackIndex) {

		const float stackT = static_cast<float>(stackIndex) / static_cast<float>(CapsuleHemisphereStackCount);
		appendRing(DirectX::XM_PIDIV2 * stackT, CapsuleHalfHeight, ringIndex);
		++ringIndex;

	}

	for (UINT stackIndex = 0; stackIndex <= CapsuleHemisphereStackCount; ++stackIndex) {

		const float stackT = static_cast<float>(stackIndex) / static_cast<float>(CapsuleHemisphereStackCount);
		appendRing(DirectX::XM_PIDIV2 + DirectX::XM_PIDIV2 * stackT, -CapsuleHalfHeight, ringIndex);
		++ringIndex;

	}

	for (UINT currentRing = 0; currentRing + 1 < CapsuleRingCount; ++currentRing) {

		const UINT currentRingStart = currentRing * (CapsuleSliceCount + 1);
		const UINT nextRingStart = (currentRing + 1) * (CapsuleSliceCount + 1);
		for (UINT sliceIndex = 0; sliceIndex < CapsuleSliceCount; ++sliceIndex) {

			const uint32_t topLeft = currentRingStart + sliceIndex;
			const uint32_t topRight = topLeft + 1;
			const uint32_t bottomLeft = nextRingStart + sliceIndex;
			const uint32_t bottomRight = bottomLeft + 1;

			meshData.indices.insert(meshData.indices.end(),
			                        {topLeft, topRight, bottomRight, topLeft, bottomRight, bottomLeft});

		}

	}

	Material material;
	meshData.materials.push_back(material);

	SubMesh subMesh{};
	subMesh.startIndex = 0;
	subMesh.indexCount = static_cast<UINT>(meshData.indices.size());
	subMesh.materialIndex = 0;
	meshData.subMeshes.push_back(subMesh);
	meshData.boundsMinY = -1.0f;

	return meshData;

}

/// <summary>
/// Model Relative Pathを設定値や登録情報から解決する。
/// </summary>
/// <param name="modelDirectory">Model Assetの基準Directory</param>
/// <param name="configuredPath">configuredのLogical PathまたはFile Path</param>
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

/// <summary>
/// Material Overrideを適用する。
/// </summary>
/// <param name="materialOverride">SubMeshへ適用するMaterial Override設定</param>
/// <param name="material">割り当てまたは更新するMaterial Resource</param>
void ApplyMaterialOverride(const MaterialOverride &materialOverride, Material &material) {

	if (materialOverride.hasDiffuseColor) {

		std::memcpy(material.constants.diffuseColor, materialOverride.diffuseColor,
		            sizeof(material.constants.diffuseColor));

	}

	if (materialOverride.hasAmbientColor) {

		std::memcpy(material.constants.ambientColor, materialOverride.ambientColor,
		            sizeof(material.constants.ambientColor));

	}

	if (materialOverride.hasSpecularColor) {

		std::memcpy(material.constants.specularColor, materialOverride.specularColor,
		            sizeof(material.constants.specularColor));

	}

	if (materialOverride.hasEmissiveColor) {

		std::memcpy(material.constants.emissiveColor, materialOverride.emissiveColor,
		            sizeof(material.constants.emissiveColor));

	}

	if (materialOverride.hasShadeColor) {

		std::memcpy(material.constants.shadeColor, materialOverride.shadeColor, sizeof(material.constants.shadeColor));

	}

	if (materialOverride.hasShininess) {

		material.constants.options[0] = materialOverride.shininess;

	}

	if (materialOverride.hasShadowThreshold) {

		material.constants.options[1] = materialOverride.shadowThreshold;

	}

	if (materialOverride.hasShadowSmoothness) {

		material.constants.options[2] = materialOverride.shadowSmoothness;

	}

	if (materialOverride.hasSpecularStrength) {

		material.constants.options[3] = materialOverride.specularStrength;

	}

	if (materialOverride.hasNormalStrength) {

		material.constants.normalStrength = materialOverride.normalStrength;

	}

	if (materialOverride.hasVisible) {

		material.visible = materialOverride.visible;

	}

	if (materialOverride.hasBlendMode) {

		material.blendMode = materialOverride.blendMode;

	}

	if (!materialOverride.baseTexturePath.empty()) {

		material.baseTexturePath = materialOverride.baseTexturePath;

	}

	if (!materialOverride.shadowTexturePath.empty()) {

		material.shadowTexturePath = materialOverride.shadowTexturePath;

	}

	if (!materialOverride.specularTexturePath.empty()) {

		material.specularTexturePath = materialOverride.specularTexturePath;

	}

	if (!materialOverride.emissionTexturePath.empty()) {

		material.emissionTexturePath = materialOverride.emissionTexturePath;

	}

	if (!materialOverride.normalTexturePath.empty()) {

		material.normalTexturePath = materialOverride.normalTexturePath;

	}

}

/// <summary>
/// Default Material Overridesを適用する。
/// </summary>
/// <param name="material">割り当てまたは更新するMaterial Resource</param>
/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
void ApplyDefaultMaterialOverrides(Material &material,
                                   const std::unordered_map<std::string, MaterialOverride> &materialOverrides) {

	const auto iterator = materialOverrides.find("default");
	if (iterator != materialOverrides.end()) {

		ApplyMaterialOverride(iterator->second, material);

	}

}

/// <summary>
/// Transformを読み取る。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <returns>対象Resourceの現在Transformを返す。</returns>
Transform ReadTransform(const Json &json) {

	Transform transform;
	const auto readFloat3 = [&](const char *key, DirectX::XMFLOAT3 &destination) {

		const auto iterator = json.find(key);
		if (iterator == json.end() || !iterator->is_array() || iterator->size() < 3) {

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

/// <summary>
/// Model Load Settingsを読み取る。
/// </summary>
/// <param name="modelJson">解析済みModel設定JSON</param>
/// <param name="configDirectory">Model Config JSONを基準にAsset Pathを解決するDirectory</param>
/// <returns>読み取ったModel Load Settingsを返す。</returns>
ModelLoadSettings ReadModelLoadSettings(const Json &modelJson, const std::filesystem::path &configDirectory) {

	const auto config = modelJson.find("config");
	if (config != modelJson.end() && config->is_string()) {

		const std::filesystem::path configPath =
		    ResolveModelRelativePath(configDirectory, PathFromUtf8(config->get<std::string>()));
		const Json root = Json::parse(AssetStore::ReadText(configPath));
		ModelLoadSettings setting = ReadModelLoadSettings(root, configPath.parent_path());
		setting.transform = ReadTransform(modelJson);
		setting.modelKey = PathToUtf8String(configPath);
		JsonHelpers::TryReadString(modelJson, "name", setting.name);
		JsonHelpers::TryReadBool(modelJson, "instancing", setting.useInstancing);
		JsonHelpers::TryReadBool(modelJson, "skinning", setting.useSkinning);
		JsonHelpers::TryReadBool(modelJson, "morphTargets", setting.useMorphTargets);
		JsonHelpers::TryReadBool(modelJson, "sway", setting.useSway);
		JsonHelpers::TryReadString(modelJson, "animation", setting.initialAnimationName);
		ReadPhysicsSettings(modelJson, setting.physics);
		const auto materials = modelJson.find("materials");
		if (materials != modelJson.end() && materials->is_object()) {

			for (const auto &materialItem : materials->items()) {

				setting.materialOverrides[ToLowerString(materialItem.key())] =
				    ReadMaterialOverride(configDirectory, materialItem.value());

			}

		}
		if (setting.useSkinning) {

			setting.modelKey += ":skinning";

		}
		if (setting.useMorphTargets) {

			setting.modelKey += ":morphTargets";

		}
		return setting;

	}

	ModelLoadSettings setting;
	setting.transform = ReadTransform(modelJson);
	if (modelJson.contains("sourceUnitScale") && !modelJson["sourceUnitScale"].is_number()) {

		throw std::invalid_argument("sourceUnitScaleには数値を指定してください。");

	}
	JsonHelpers::TryReadFloat(modelJson, "sourceUnitScale", setting.sourceUnitScale);
	if (!std::isfinite(setting.sourceUnitScale) || setting.sourceUnitScale < 0) {

		throw std::invalid_argument("sourceUnitScaleには0以上の有限値を指定してください。");

	}
	JsonHelpers::TryReadString(modelJson, "name", setting.name);
	JsonHelpers::TryReadBool(modelJson, "instancing", setting.useInstancing);
	JsonHelpers::TryReadBool(modelJson, "skinning", setting.useSkinning);
	JsonHelpers::TryReadBool(modelJson, "morphTargets", setting.useMorphTargets);
	JsonHelpers::TryReadBool(modelJson, "sway", setting.useSway);
	JsonHelpers::TryReadString(modelJson, "animation", setting.initialAnimationName);
	ReadPhysicsSettings(modelJson, setting.physics);
	ReadSwayChains(modelJson, setting.swayChains);
	ReadSwayColliders(modelJson, setting.swayColliders);
	ReadSwayResetAnimations(modelJson, setting.swayResetAnimations);

	const auto pathIterator = modelJson.find("path");
	const auto defaultModelIterator = modelJson.find("defaultModel");
	if (pathIterator != modelJson.end() && pathIterator->is_string()) {

		setting.modelPath = PathFromUtf8(pathIterator->get<std::string>());
		setting.modelKey = PathToUtf8String(ResolveModelRelativePath(configDirectory, setting.modelPath));
		if (setting.useSkinning) {

			setting.modelKey += ":skinning";

		}
		if (setting.useMorphTargets) {

			setting.modelKey += ":morphTargets";

		}

	} else if (defaultModelIterator != modelJson.end() && defaultModelIterator->is_string()) {

		setting.defaultModel = ParseDefaultModelType(defaultModelIterator->get<std::string>());
		setting.modelKey = "default:" + ToLowerString(defaultModelIterator->get<std::string>());
		if (setting.useSkinning) {

			setting.modelKey += ":skinning";

		}
		if (setting.useMorphTargets) {

			setting.modelKey += ":morphTargets";

		}

	} else {

		throw std::runtime_error("モデルの設定にはpathかdefaultModelが必要です。");

	}

	const std::filesystem::path modelDirectory =
	    setting.modelPath.empty() ? configDirectory : setting.modelPath.parent_path();
	const auto materials = modelJson.find("materials");
	if (materials != modelJson.end() && materials->is_object()) {

		for (const auto &materialItem : materials->items()) {

			setting.materialOverrides.emplace(ToLowerString(materialItem.key()),
			                                  ReadMaterialOverride(modelDirectory, materialItem.value()));

		}

	}

	return setting;

}

/// <summary>
/// Model Load Settingsを追加する。
/// </summary>
/// <param name="settings">AppendModelLoadSettingsへ適用する設定Data</param>
/// <param name="modelJson">解析済みModel設定JSON</param>
/// <param name="configDirectory">Model Config JSONを基準にAsset Pathを解決するDirectory</param>
void AppendModelLoadSettings(std::vector<ModelLoadSettings> &settings, const Json &modelJson,
                             const std::filesystem::path &configDirectory) {

	const auto instances = modelJson.find("instances");
	if (instances == modelJson.end()) {

		settings.push_back(ReadModelLoadSettings(modelJson, configDirectory));
		return;

	}

	if (!instances->is_array()) {

		throw std::runtime_error("モデルのinstancesには配列を指定してください。");

	}

	ModelLoadSettings baseSetting = ReadModelLoadSettings(modelJson, configDirectory);
	for (const Json &instanceJson : *instances) {

		ModelLoadSettings instanceSetting = baseSetting;
		instanceSetting.transform = ReadTransform(instanceJson);
		JsonHelpers::TryReadString(instanceJson, "name", instanceSetting.name);
		JsonHelpers::TryReadBool(instanceJson, "instancing", instanceSetting.useInstancing);
		JsonHelpers::TryReadBool(instanceJson, "skinning", instanceSetting.useSkinning);
		JsonHelpers::TryReadBool(instanceJson, "morphTargets", instanceSetting.useMorphTargets);
		JsonHelpers::TryReadBool(instanceJson, "sway", instanceSetting.useSway);
		JsonHelpers::TryReadString(instanceJson, "animation", instanceSetting.initialAnimationName);
		ReadPhysicsSettings(instanceJson, instanceSetting.physics);
		settings.push_back(instanceSetting);

	}

}

} // namespace

/// <summary>
/// Model Configを読み込む。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <returns>読み込んだModel Configを返す。</returns>
ModelLoadSettings ModelLoader::LoadModelConfig(const std::filesystem::path &path) {

	const Json root = Json::parse(AssetStore::ReadText(path));
	return ReadModelLoadSettings(root, path.parent_path());

}

/// <summary>
/// Runtime Import Optionsを適用する。
/// </summary>
/// <param name="settings">ApplyRuntimeImportOptionsへ適用する設定Data</param>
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

}

/// <summary>
/// Scene Configを読み込む。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <returns>読み込んだScene Configを返す。</returns>
std::vector<ModelLoadSettings> ModelLoader::LoadSceneConfig(const std::filesystem::path &path) {

	const Json root = Json::parse(AssetStore::ReadText(path));
	const auto models = root.find("models");
	if (models == root.end() || !models->is_array()) {

		throw std::runtime_error("シーンの設定にmodels配列が必要です: " + CoreUtilities::PathToUtf8(path));

	}

	const std::filesystem::path configDirectory = path.parent_path();
	std::vector<ModelLoadSettings> settings;
	for (const Json &modelJson : *models) {

		AppendModelLoadSettings(settings, modelJson, configDirectory);

	}

	return settings;

}

/// <summary>
/// Modelを読み込む。
/// </summary>
/// <param name="settings">LoadModelへ適用する設定Data</param>
/// <returns>読み込んだModelを返す。</returns>
MeshData ModelLoader::LoadModel(const ModelLoadSettings &settings) {

	if (settings.defaultModel != DefaultModelType::None) {

		return LoadDefaultModel(settings.defaultModel, settings.materialOverrides);

	}

	if (settings.modelPath.empty()) {

		throw std::runtime_error("モデルの設定にpathもdefaultModelもありません。");

	}

	return LoadModelFile(settings.modelPath, settings.materialOverrides, settings.useSkinning, settings.useMorphTargets,
	                     settings.sourceUnitScale);

}

/// <summary>
/// Default Modelを読み込む。
/// </summary>
/// <param name="defaultModel">Fallbackまたは既定Model定義</param>
/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
/// <returns>読み込んだDefault Modelを返す。</returns>
MeshData ModelLoader::LoadDefaultModel(DefaultModelType defaultModel,
                                       const std::unordered_map<std::string, MaterialOverride> &materialOverrides) {

	if (defaultModel == DefaultModelType::Cube) {

		MeshData meshData = CreateCubeMeshData();
		ApplyDefaultMaterialOverrides(meshData.materials.front(), materialOverrides);

		return meshData;

	}

	if (defaultModel == DefaultModelType::Capsule) {

		MeshData meshData = CreateCapsuleMeshData();
		ApplyDefaultMaterialOverrides(meshData.materials.front(), materialOverrides);

		return meshData;

	}

	throw std::runtime_error("未定義の標準モデルの種類です。");

}

/// <summary>
/// Model Fileを読み込む。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <param name="materialOverrides">Model SlotごとのMaterial Override一覧</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
/// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
/// <param name="sourceUnitScale">0は従来の正規化、正値は原点保持の単位変換</param>
MeshData ModelLoader::LoadModelFile(const std::filesystem::path &path,
                                    const std::unordered_map<std::string, MaterialOverride> &materialOverrides,
                                    bool useSkinning, bool useMorphTargets, float sourceUnitScale) {

	if (useMorphTargets && !useSkinning) {

		throw std::runtime_error("現在のメッシュ描画経路ではモーフの対象を使うのにスキニングが必要です。");

	}

	Assimp::Importer importer;
	unsigned int importFlags = aiProcess_Triangulate | aiProcess_JoinIdenticalVertices | aiProcess_GenSmoothNormals |
	                           aiProcess_CalcTangentSpace | aiProcess_ConvertToLeftHanded;
	if (useSkinning) {

		importFlags |= aiProcess_PopulateArmatureData;

	} else {

		importFlags |= aiProcess_PreTransformVertices;

	}

	const std::u8string utf8Path = path.u8string();
	const std::string pathString(utf8Path.begin(), utf8Path.end());

	const AssetView modelAsset = AssetStore::Read(path);
	std::string extension = path.extension().string();
	if (!extension.empty() && extension.front() == '.') {

		extension.erase(extension.begin());

	}
	const aiScene *scene =
	    importer.ReadFileFromMemory(modelAsset.data, modelAsset.size, importFlags, extension.c_str());
	if (scene == nullptr || scene->mNumMeshes == 0) {

		std::stringstream stream;
		stream << "Assimpでモデルの読み込みに失敗しました: " << pathString << " : " << importer.GetErrorString();

		throw std::runtime_error(stream.str());

	}

	MeshData meshData;
	size_t totalVertexCount = 0;
	size_t totalFaceCount = 0;
	const std::filesystem::path modelDirectory = path.parent_path();

	meshData.materials.resize(scene->mNumMaterials);
	for (unsigned int materialIndex = 0; materialIndex < scene->mNumMaterials; ++materialIndex) {

		const aiMaterial *assimpMaterial = scene->mMaterials[materialIndex];
		Material material;
		const std::string materialName = GetAssimpMaterialName(assimpMaterial);
		material.sourceSlotName = ToLowerString(materialName);

		aiColor4D diffuseColor(1.0f, 1.0f, 1.0f, 1.0f);
		if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_DIFFUSE, &diffuseColor)) {

			StoreColor(material.constants.diffuseColor, diffuseColor);

		}

		aiColor4D ambientColor(0.25f, 0.25f, 0.25f, 1.0f);
		if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_AMBIENT, &ambientColor)) {

			StoreColor(material.constants.ambientColor, ambientColor);

		}

		aiColor4D specularColor(0.0f, 0.0f, 0.0f, 1.0f);
		if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_SPECULAR, &specularColor)) {

			StoreColor(material.constants.specularColor, specularColor);

		}

		aiColor4D emissiveColor(0.0f, 0.0f, 0.0f, 1.0f);
		if (AI_SUCCESS == aiGetMaterialColor(assimpMaterial, AI_MATKEY_COLOR_EMISSIVE, &emissiveColor)) {

			StoreColor(material.constants.emissiveColor, emissiveColor);

		}

		float shininess = DefaultShininess;
		if (AI_SUCCESS == aiGetMaterialFloat(assimpMaterial, AI_MATKEY_SHININESS, &shininess) && shininess > 0.0f) {

			material.constants.options[0] = shininess;

		}

		const auto materialOverride = materialOverrides.find(ToLowerString(materialName));
		if (materialOverride != materialOverrides.end()) {

			ApplyMaterialOverride(materialOverride->second, material);

		}

		if (material.baseTexturePath.empty()) {

			aiString texturePath;
			assimpMaterial->GetTexture(aiTextureType_DIFFUSE, 0, &texturePath);
			if (texturePath.length > 0) {

				const std::filesystem::path materialTexturePath = texturePath.C_Str();

				material.baseTexturePath = FindTextureFile(modelDirectory, materialTexturePath);

			}

		}

		if (material.normalTexturePath.empty()) {

			aiString normalTexturePath;
			assimpMaterial->GetTexture(aiTextureType_NORMALS, 0, &normalTexturePath);
			if (normalTexturePath.length == 0) {

				assimpMaterial->GetTexture(aiTextureType_HEIGHT, 0, &normalTexturePath);

			}

			if (normalTexturePath.length > 0) {

				const std::filesystem::path materialNormalTexturePath = normalTexturePath.C_Str();
				material.normalTexturePath = FindTextureFile(modelDirectory, materialNormalTexturePath);

			}

		}

		meshData.materials[materialIndex] = material;

	}

	if (meshData.materials.empty()) {

		meshData.materials.push_back(Material{});

	}

	for (unsigned int meshIndex = 0; meshIndex < scene->mNumMeshes; ++meshIndex) {

		const aiMesh *mesh = scene->mMeshes[meshIndex];
		totalVertexCount += mesh->mNumVertices;
		totalFaceCount += mesh->mNumFaces;

	}

	meshData.vertices.reserve(totalVertexCount);
	meshData.indices.reserve(totalFaceCount * 3);
	std::unordered_map<std::string, std::vector<UINT>> boneIndices;
	std::unordered_map<std::string, int> nodeIndices;
	std::unordered_map<const aiNode *, int> nodePointerIndices;
	std::vector<int> meshNodeIndices(scene->mNumMeshes, -1);
	std::vector<DirectX::XMMATRIX> bindGlobalTransforms;
	UINT rigidBoneIndex = InvalidTextureIndex;
	if (useSkinning) {

		CollectSkeletonNodes(scene->mRootNode, -1, meshData.skeletonNodes, nodeIndices, nodePointerIndices,
		                     meshNodeIndices);

		const DirectX::XMMATRIX rootTransform = DirectX::XMLoadFloat4x4(&meshData.skeletonNodes.front().localTransform);
		DirectX::XMStoreFloat4x4(&meshData.rootInverseTransform, DirectX::XMMatrixInverse(nullptr, rootTransform));

		bindGlobalTransforms.resize(meshData.skeletonNodes.size());
		for (size_t nodeIndex = 0; nodeIndex < meshData.skeletonNodes.size(); ++nodeIndex) {

			const SkeletonNode &node = meshData.skeletonNodes[nodeIndex];
			bindGlobalTransforms[nodeIndex] = DirectX::XMLoadFloat4x4(&node.localTransform);
			if (node.parentIndex >= 0) {

				bindGlobalTransforms[nodeIndex] *= bindGlobalTransforms[node.parentIndex];

			}

		}

	}

	for (unsigned int meshIndex = 0; meshIndex < scene->mNumMeshes; ++meshIndex) {

		const aiMesh *mesh = scene->mMeshes[meshIndex];
		DirectX::XMMATRIX meshModelTransform = DirectX::XMMatrixIdentity();
		if (useSkinning) {

			if (meshNodeIndices[meshIndex] < 0) {

				throw std::runtime_error("スキニングメッシュのノードが見つかりません。");

			}

			meshModelTransform = bindGlobalTransforms[meshNodeIndices[meshIndex]] *
			                     DirectX::XMLoadFloat4x4(&meshData.rootInverseTransform);

		}
		const std::uint32_t baseVertex = static_cast<std::uint32_t>(meshData.vertices.size());
		const UINT materialIndex = mesh->mMaterialIndex < meshData.materials.size() ? mesh->mMaterialIndex : 0;
		for (unsigned int i = 0; i < mesh->mNumVertices; ++i) {

			const aiVector3D &position = mesh->mVertices[i];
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
			vertex.tangent[3] = 1.0f;
			vertex.color[0] = 1.0f;
			vertex.color[1] = 1.0f;
			vertex.color[2] = 1.0f;
			vertex.color[3] = 1.0f;
			vertex.boneIndices[0] = 0;
			vertex.boneWeights[0] = useSkinning ? 0.0f : 1.0f;

			if (mesh->HasNormals()) {

				const aiVector3D &normal = mesh->mNormals[i];
				vertex.normal[0] = normal.x;
				vertex.normal[1] = normal.y;
				vertex.normal[2] = normal.z;

			}

			if (mesh->HasTangentsAndBitangents()) {

				const aiVector3D &tangent = mesh->mTangents[i];
				const aiVector3D &bitangent = mesh->mBitangents[i];
				vertex.tangent[0] = tangent.x;
				vertex.tangent[1] = tangent.y;
				vertex.tangent[2] = tangent.z;
				const aiVector3D sourceNormal = mesh->HasNormals() ? mesh->mNormals[i] : aiVector3D(0.0f, 1.0f, 0.0f);
				const float tangentHandedness = (sourceNormal ^ tangent) * bitangent;
				vertex.tangent[3] = tangentHandedness < 0.0f ? -1.0f : 1.0f;

			}

			if (mesh->HasVertexColors(0)) {

				const aiColor4D &vertexColor = mesh->mColors[0][i];
				vertex.color[0] = vertexColor.r;
				vertex.color[1] = vertexColor.g;
				vertex.color[2] = vertexColor.b;
				vertex.color[3] = vertexColor.a;

			}

			if (mesh->HasTextureCoords(0)) {

				const aiVector3D &texcoord = mesh->mTextureCoords[0][i];
				vertex.texcoord[0] = texcoord.x;
				vertex.texcoord[1] = texcoord.y;

			}

			if (useSkinning) {

				DirectX::XMFLOAT3 sourcePosition = {vertex.position[0], vertex.position[1], vertex.position[2]};
				DirectX::XMFLOAT3 sourceNormal = {vertex.normal[0], vertex.normal[1], vertex.normal[2]};
				DirectX::XMFLOAT3 sourceTangent = {vertex.tangent[0], vertex.tangent[1], vertex.tangent[2]};
				DirectX::XMFLOAT3 transformedVector{};

				DirectX::XMStoreFloat3(
				    &transformedVector,
				    DirectX::XMVector3TransformCoord(DirectX::XMLoadFloat3(&sourcePosition), meshModelTransform));
				vertex.position[0] = transformedVector.x;
				vertex.position[1] = transformedVector.y;
				vertex.position[2] = transformedVector.z;

				DirectX::XMStoreFloat3(&transformedVector,
				                       DirectX::XMVector3Normalize(DirectX::XMVector3TransformNormal(
				                           DirectX::XMLoadFloat3(&sourceNormal), meshModelTransform)));
				vertex.normal[0] = transformedVector.x;
				vertex.normal[1] = transformedVector.y;
				vertex.normal[2] = transformedVector.z;

				DirectX::XMStoreFloat3(&transformedVector,
				                       DirectX::XMVector3Normalize(DirectX::XMVector3TransformNormal(
				                           DirectX::XMLoadFloat3(&sourceTangent), meshModelTransform)));
				vertex.tangent[0] = transformedVector.x;
				vertex.tangent[1] = transformedVector.y;
				vertex.tangent[2] = transformedVector.z;

			}

			meshData.vertices.push_back(vertex);

		}

		int morphTargetSetIndex = -1;
		if (useMorphTargets && mesh->mNumAnimMeshes > 0) {

			MorphTargetSet morphTargetSet;
			morphTargetSet.vertexOffset = baseVertex;
			morphTargetSet.vertexCount = mesh->mNumVertices;
			morphTargetSet.targets.reserve(mesh->mNumAnimMeshes);

			for (unsigned int morphIndex = 0; morphIndex < mesh->mNumAnimMeshes; ++morphIndex) {

				const aiAnimMesh *animMesh = mesh->mAnimMeshes[morphIndex];
				if (animMesh == nullptr || animMesh->mNumVertices != mesh->mNumVertices) {

					throw std::runtime_error("モーフの対象の頂点数がメッシュと一致しません。");

				}

				MorphTarget morphTarget;
				morphTarget.name = GetMorphTargetName(mesh, animMesh, morphIndex);
				morphTarget.vertexDeltas.resize(mesh->mNumVertices);

				for (unsigned int vertexIndex = 0; vertexIndex < mesh->mNumVertices; ++vertexIndex) {

					const Vertex &baseVertexData = meshData.vertices[baseVertex + vertexIndex];
					DirectX::XMFLOAT3 targetPosition = {baseVertexData.position[0], baseVertexData.position[1],
					                                    baseVertexData.position[2]};
					DirectX::XMFLOAT3 targetNormal = {baseVertexData.normal[0], baseVertexData.normal[1],
					                                  baseVertexData.normal[2]};

					if (animMesh->mVertices != nullptr) {

						targetPosition = {animMesh->mVertices[vertexIndex].x, animMesh->mVertices[vertexIndex].y,
						                  animMesh->mVertices[vertexIndex].z};
						if (useSkinning) {

							DirectX::XMStoreFloat3(&targetPosition,
							                       DirectX::XMVector3TransformCoord(
							                           DirectX::XMLoadFloat3(&targetPosition), meshModelTransform));

						}

					}

					if (animMesh->mNormals != nullptr) {

						targetNormal = {animMesh->mNormals[vertexIndex].x, animMesh->mNormals[vertexIndex].y,
						                animMesh->mNormals[vertexIndex].z};
						if (useSkinning) {

							DirectX::XMStoreFloat3(&targetNormal,
							                       DirectX::XMVector3Normalize(DirectX::XMVector3TransformNormal(
							                           DirectX::XMLoadFloat3(&targetNormal), meshModelTransform)));

						}

					}

					MorphVertexDelta &vertexDelta = morphTarget.vertexDeltas[vertexIndex];
					vertexDelta.position = {targetPosition.x - baseVertexData.position[0],
					                        targetPosition.y - baseVertexData.position[1],
					                        targetPosition.z - baseVertexData.position[2]};
					vertexDelta.normal = {targetNormal.x - baseVertexData.normal[0],
					                      targetNormal.y - baseVertexData.normal[1],
					                      targetNormal.z - baseVertexData.normal[2]};

				}

				if (std::find(meshData.morphTargetNames.begin(), meshData.morphTargetNames.end(), morphTarget.name) ==
				    meshData.morphTargetNames.end()) {

					meshData.morphTargetNames.push_back(morphTarget.name);

				}
				morphTargetSet.targets.push_back(std::move(morphTarget));

			}

			morphTargetSetIndex = static_cast<int>(meshData.morphTargetSets.size());
			meshData.morphTargetSets.push_back(std::move(morphTargetSet));

		}

		if (useSkinning) {

			for (unsigned int boneIndex = 0; boneIndex < mesh->mNumBones; ++boneIndex) {

				const aiBone *bone = mesh->mBones[boneIndex];
				int boneNodeIndex = -1;
				if (bone->mNode != nullptr) {

					const auto nodePointerIterator = nodePointerIndices.find(bone->mNode);
					if (nodePointerIterator != nodePointerIndices.end()) {

						boneNodeIndex = nodePointerIterator->second;

					}

				}
				if (boneNodeIndex < 0) {

					const auto nodeIterator = nodeIndices.find(bone->mName.C_Str());
					if (nodeIterator == nodeIndices.end()) {

						throw std::runtime_error("ボーンのノードが見つかりません: " + std::string(bone->mName.C_Str()));

					}
					boneNodeIndex = nodeIterator->second;

				}
				const UINT targetBoneIndex =
				    GetOrCreateBoneIndex(meshData, boneIndices, bone, boneNodeIndex, meshModelTransform);

				for (unsigned int weightIndex = 0; weightIndex < bone->mNumWeights; ++weightIndex) {

					const aiVertexWeight &vertexWeight = bone->mWeights[weightIndex];
					const std::uint32_t targetVertexIndex =
					    baseVertex + static_cast<std::uint32_t>(vertexWeight.mVertexId);
					if (targetVertexIndex >= meshData.vertices.size()) {

						continue;

					}

					AddVertexWeight(meshData.vertices[targetVertexIndex], targetBoneIndex, vertexWeight.mWeight);

				}

			}

			bool needsRigidBone = false;
			for (std::uint32_t vertexIndex = baseVertex; vertexIndex < meshData.vertices.size(); ++vertexIndex) {

				Vertex &vertex = meshData.vertices[vertexIndex];
				float totalWeight = 0.0f;
				for (float weight : vertex.boneWeights) {

					totalWeight += weight;

				}

				if (totalWeight <= 0.0f) {

					needsRigidBone = true;
					break;

				}

			}

			if (needsRigidBone) {

				if (rigidBoneIndex == InvalidTextureIndex) {

					rigidBoneIndex = CreateRigidBone(meshData);

				}
				for (std::uint32_t vertexIndex = baseVertex; vertexIndex < meshData.vertices.size(); ++vertexIndex) {

					Vertex &vertex = meshData.vertices[vertexIndex];
					float totalWeight = 0.0f;
					for (float weight : vertex.boneWeights) {

						totalWeight += weight;

					}

					if (totalWeight <= 0.0f) {

						vertex.boneIndices[0] = rigidBoneIndex;
						vertex.boneWeights[0] = 1.0f;

					}

				}

			}

		}

		SubMesh subMesh;
		subMesh.startIndex = static_cast<UINT>(meshData.indices.size());
		subMesh.materialIndex = materialIndex;
		subMesh.morphTargetSetIndex = morphTargetSetIndex;

		for (unsigned int faceIndex = 0; faceIndex < mesh->mNumFaces; ++faceIndex) {

			const aiFace &face = mesh->mFaces[faceIndex];
			if (face.mNumIndices != 3) {

				throw std::runtime_error("Assimpが三角形以外の面を読み込みました。");

			}

			for (unsigned int index = 0; index < face.mNumIndices; ++index) {

				meshData.indices.push_back(baseVertex + static_cast<std::uint32_t>(face.mIndices[index]));

			}

		}

		subMesh.indexCount = static_cast<UINT>(meshData.indices.size()) - subMesh.startIndex;
		if (subMesh.indexCount > 0) {

			meshData.subMeshes.push_back(subMesh);

		}

	}

	if (meshData.vertices.empty() || meshData.indices.empty()) {

		throw std::runtime_error("Assimpが空のメッシュを読み込みました。");

	}

	if (useSkinning) {

		for (BoneInfo &bone : meshData.bones) {

			if (bone.name == "RigidMesh") {

				continue;

			}

			if (bone.nodeIndex >= 0) {

				continue;

			}

			const auto nodeIterator = nodeIndices.find(bone.name);
			if (nodeIterator == nodeIndices.end()) {

				throw std::runtime_error("ボーンのノードが見つかりません: " + bone.name);

			}

			bone.nodeIndex = nodeIterator->second;

		}

		for (Vertex &vertex : meshData.vertices) {

			NormalizeVertexWeights(vertex);

		}

		if (meshData.bones.empty()) {

			BoneInfo boneInfo;
			boneInfo.name = "Root";
			DirectX::XMStoreFloat4x4(&boneInfo.offsetMatrix, DirectX::XMMatrixIdentity());
			meshData.bones.push_back(boneInfo);

		}

		std::unordered_map<std::string, UINT> firstBoneIndices;
		for (UINT boneIndex = 0; boneIndex < meshData.bones.size(); ++boneIndex) {

			const BoneInfo &bone = meshData.bones[boneIndex];
			if (bone.nodeIndex >= 0) {

				firstBoneIndices.emplace(bone.name, boneIndex);

			}

		}
		ResolveBoneParents(scene->mRootNode, -1, firstBoneIndices, meshData);
		LoadAnimationClips(scene, nodeIndices, meshData);

	}

	DirectX::XMFLOAT3 minPosition = {std::numeric_limits<float>::max(), std::numeric_limits<float>::max(),
	                                 std::numeric_limits<float>::max()};
	DirectX::XMFLOAT3 maxPosition = {std::numeric_limits<float>::lowest(), std::numeric_limits<float>::lowest(),
	                                 std::numeric_limits<float>::lowest()};

	for (const Vertex &vertex : meshData.vertices) {

		minPosition.x = std::min(minPosition.x, vertex.position[0]);
		minPosition.y = std::min(minPosition.y, vertex.position[1]);
		minPosition.z = std::min(minPosition.z, vertex.position[2]);
		maxPosition.x = std::max(maxPosition.x, vertex.position[0]);
		maxPosition.y = std::max(maxPosition.y, vertex.position[1]);
		maxPosition.z = std::max(maxPosition.z, vertex.position[2]);

	}

	const DirectX::XMFLOAT3 center = sourceUnitScale > 0 ? DirectX::XMFLOAT3{}
	                                                     : DirectX::XMFLOAT3{(minPosition.x + maxPosition.x) * 0.5f,
	                                                                         (minPosition.y + maxPosition.y) * 0.5f,
	                                                                         (minPosition.z + maxPosition.z) * 0.5f};
	const float extentX = maxPosition.x - minPosition.x;
	const float extentY = maxPosition.y - minPosition.y;
	const float extentZ = maxPosition.z - minPosition.z;
	const float maxExtent = std::max({extentX, extentY, extentZ});
	const float scale =
	    sourceUnitScale > 0 ? sourceUnitScale : (maxExtent > 0.0f ? NormalizedModelMaxExtent / maxExtent : 1.0f);
	const float boundsMinY = (minPosition.y - center.y) * scale;
	const DirectX::XMMATRIX normalizationTransform =
	    DirectX::XMMatrixTranslation(-center.x, -center.y, -center.z) * DirectX::XMMatrixScaling(scale, scale, scale);
	DirectX::XMStoreFloat4x4(&meshData.normalizationTransform, normalizationTransform);

	if (useSkinning) {

		const DirectX::XMMATRIX inverseNormalizationTransform =
		    DirectX::XMMatrixInverse(nullptr, normalizationTransform);
		for (BoneInfo &bone : meshData.bones) {

			if (bone.nodeIndex < 0) {

				continue;

			}

			DirectX::XMStoreFloat4x4(&bone.offsetMatrix,
			                         inverseNormalizationTransform * DirectX::XMLoadFloat4x4(&bone.offsetMatrix));

		}

	}

	for (Vertex &vertex : meshData.vertices) {

		vertex.position[0] = (vertex.position[0] - center.x) * scale;
		vertex.position[1] = (vertex.position[1] - center.y) * scale;
		vertex.position[2] = (vertex.position[2] - center.z) * scale;

	}

	for (MorphTargetSet &morphTargetSet : meshData.morphTargetSets) {

		for (MorphTarget &morphTarget : morphTargetSet.targets) {

			for (MorphVertexDelta &vertexDelta : morphTarget.vertexDeltas) {

				vertexDelta.position.x *= scale;
				vertexDelta.position.y *= scale;
				vertexDelta.position.z *= scale;

			}

		}

	}

	meshData.boundsMinY = boundsMinY;

	return meshData;

}
