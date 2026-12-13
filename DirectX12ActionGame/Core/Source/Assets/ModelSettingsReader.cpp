#include "pch.h"

#include "ModelSettingsReader.h"
#include "AssetPack.h"
#include "CoreUtilities.h"
#include "JsonHelpers.h"
#include "ModelMaterialOverrides.h"

// Model設定を読むJSONの型。
using Json = nlohmann::json;

namespace ModelSettingsReader {

namespace {

/// <summary>
/// JSONに書かれた組み込みの形の名前を、種類へ変える。
/// </summary>
/// <param name="value">JSONに書かれた名前</param>
/// <returns>解析したDefault Model Typeを返す。</returns>
DefaultModelType ParseDefaultModelType(const std::string &value) {

	const std::string defaultModel = CoreUtilities::ToLowerAscii(value);
	if (defaultModel == "cube") {

		return DefaultModelType::Cube;

	}

	if (defaultModel == "capsule") {

		return DefaultModelType::Capsule;

	}

	throw std::runtime_error("未定義のdefaultModelです: " + value);

}

/// <summary>
/// JSONに書かれた剛体の種類の名前を、種類へ変える。
/// </summary>
/// <param name="value">JSONに書かれた名前</param>
/// <returns>解析したPhysics Body Typeを返す。</returns>
PhysicsBodyType ParsePhysicsBodyType(const std::string &value) {

	const std::string bodyType = CoreUtilities::ToLowerAscii(value);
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
/// JSONに書かれた形の名前を、種類へ変える。
/// </summary>
/// <param name="value">JSONに書かれた名前</param>
/// <returns>解析したPhysics Shape Typeを返す。</returns>
PhysicsShapeType ParsePhysicsShapeType(const std::string &value) {

	const std::string shapeType = CoreUtilities::ToLowerAscii(value);
	if (shapeType == "box") {

		return PhysicsShapeType::Box;

	}

	if (shapeType == "capsule") {

		return PhysicsShapeType::Capsule;

	}

	throw std::runtime_error("未定義の物理形状です: " + value);

}

/// <summary>
/// JSONに書かれた当たり判定の部位（頭・体）の名前を、種類へ変える。
/// </summary>
/// <param name="value">JSONに書かれた名前</param>
/// <returns>解析したSway Collider Groupを返す。</returns>
SwayColliderGroup ParseSwayColliderGroup(const std::string &value) {

	const std::string group = CoreUtilities::ToLowerAscii(value);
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
/// <param name="settings">書き込む先の物理設定</param>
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
/// swayChainsのbonesの1要素を読む。文字列ならBone名、Objectなら名前と、衝突を無視するColliderの名前を読む。
/// </summary>
/// <param name="boneJson">bonesの1要素</param>
/// <returns>読み込んだBoneの設定</returns>
SwayBoneSettings ReadSwayBone(const Json &boneJson) {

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
	return boneSettings;

}

/// <summary>
/// 揺れ物の物理の値が、PhysXで作れる範囲かを返す。割合は0から1、角度の上限は0から180度、制限角は0より大きくπ未満。
/// </summary>
/// <param name="settings">読み込んだ揺れ物の設定</param>
/// <param name="maxAngleFromAnimationDegrees">Animationの姿勢から離れてよい角度（度）</param>
/// <returns>範囲内ならtrue</returns>
bool HasValidSwayPhysics(const SwayChainSettings &settings, float maxAngleFromAnimationDegrees) {

	const auto isRatio = [](float value) { return std::isfinite(value) && value >= 0.0f && value <= 1.0f; };
	const auto isLimitAngle = [](float radians) { return radians > 0.0f && radians < DirectX::XM_PI; };
	const bool hasShape =
	    settings.size.x > 0.0f && settings.size.y > 0.0f && settings.size.z > 0.0f && settings.density > 0.0f;
	const bool hasDrive = settings.driveStiffness >= 0.0f && settings.driveDamping >= 0.0f &&
	                      settings.linearDamping >= 0.0f && settings.angularDamping >= 0.0f &&
	                      settings.gravityScale >= 0.0f;
	const bool hasFollow = isRatio(settings.rootTranslationInertia) && isRatio(settings.rootRotationInertia) &&
	                       isRatio(settings.attachInertia) && isRatio(settings.displaySmoothingSeconds) &&
	                       isRatio(settings.animationFollow) && std::isfinite(settings.maxLinearSpeed) &&
	                       settings.maxLinearSpeed >= 0.0f;
	const bool hasAngle = std::isfinite(maxAngleFromAnimationDegrees) && maxAngleFromAnimationDegrees >= 0.0f &&
	                      maxAngleFromAnimationDegrees <= 180.0f && isLimitAngle(settings.twistLimit) &&
	                      isLimitAngle(settings.swingLimit);
	return hasShape && hasDrive && hasFollow && hasAngle;

}

/// <summary>
/// swayChainsの1要素（付け先のBone・揺れるBoneの並び・形状・物理の値）を読む。
/// </summary>
/// <param name="chainJson">swayChainsの1要素</param>
/// <returns>読み込んだ揺れ物の設定</returns>
SwayChainSettings ReadSwayChain(const Json &chainJson) {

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

		settings.bones.push_back(ReadSwayBone(boneJson));

	}

	float maxAngleFromAnimationDegrees = 180.0f;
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
	JsonHelpers::TryReadFloat(chainJson, "maxAngleFromAnimation", maxAngleFromAnimationDegrees);
	JsonHelpers::TryReadFloat(chainJson, "twistLimit", settings.twistLimit);
	JsonHelpers::TryReadFloat(chainJson, "swingLimit", settings.swingLimit);
	JsonHelpers::TryReadBool(chainJson, "collideWithHeadCollider", settings.collideWithHeadCollider);
	JsonHelpers::TryReadBool(chainJson, "collideWithBodyCollider", settings.collideWithBodyCollider);
	JsonHelpers::TryReadBool(chainJson, "debugDraw", settings.debugDraw);
	if (!HasValidSwayPhysics(settings, maxAngleFromAnimationDegrees)) {

		throw std::runtime_error("swayChainsに不正な物理パラメーターがあります。");

	}
	settings.maxAngleFromAnimation = DirectX::XMConvertToRadians(maxAngleFromAnimationDegrees);
	return settings;

}

/// <summary>
/// Model設定のswayChainsを読む。項目が無ければ既存の一覧を変えない。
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

		swayChains.push_back(ReadSwayChain(chainJson));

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
/// Transformを読み取る。
/// </summary>
/// <param name="json">解析対象JSON</param>
/// <returns>読み取った位置・向き・大きさ</returns>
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
/// Skinning / Morphを使う場合、同じFileでも別のGPU資源として扱うよう、Modelの識別名へ印を足す。
/// </summary>
/// <param name="setting">識別名を持つ設定</param>
void AppendImportOptionsToModelKey(ModelLoadSettings &setting) {

	if (setting.useSkinning) {

		setting.modelKey += ":skinning";

	}
	if (setting.useMorphTargets) {

		setting.modelKey += ":morphTargets";

	}

}

/// <summary>
/// materialsのSlotごとのOverrideを読む。Slot名は小文字で比べる。
/// </summary>
/// <param name="modelJson">Model設定JSON</param>
/// <param name="directory">Textureを探す基準のFolder</param>
/// <param name="overrides">追加する先</param>
/// <param name="replaceExisting">同じSlotが既にあれば置き換えるならtrue、残すならfalse</param>
void ReadMaterialOverrides(const Json &modelJson, const std::filesystem::path &directory,
                           std::unordered_map<std::string, MaterialOverride> &overrides, bool replaceExisting) {

	const auto materials = modelJson.find("materials");
	if (materials == modelJson.end() || !materials->is_object()) {

		return;

	}
	for (const auto &materialItem : materials->items()) {

		const std::string slotName = CoreUtilities::ToLowerAscii(materialItem.key());
		if (replaceExisting) {

			overrides[slotName] = ModelMaterialOverrides::ReadMaterialOverride(directory, materialItem.value());

		} else {

			overrides.emplace(slotName, ModelMaterialOverrides::ReadMaterialOverride(directory, materialItem.value()));

		}

	}

}

/// <summary>
/// configで別のModel設定Fileを参照する配置を読む。参照先の設定を土台にし、配置側の位置・名前・機能・物理・Materialで上書きする。
/// </summary>
/// <param name="modelJson">configを持つ配置のJSON</param>
/// <param name="configDirectory">configのPathの基準のFolder</param>
/// <returns>読み込んだ設定</returns>
ModelLoadSettings ReadReferencedModelSettings(const Json &modelJson, const std::filesystem::path &configDirectory) {

	const std::filesystem::path configPath =
	    ModelMaterialOverrides::ResolveModelRelativePath(configDirectory, CoreUtilities::PathFromUtf8(modelJson.at("config").get<std::string>()));
	const Json root = Json::parse(AssetStore::ReadText(configPath));
	ModelLoadSettings setting = ReadModelLoadSettings(root, configPath.parent_path());
	setting.transform = ReadTransform(modelJson);
	setting.modelKey = CoreUtilities::PathToUtf8(configPath);
	JsonHelpers::TryReadString(modelJson, "name", setting.name);
	JsonHelpers::TryReadBool(modelJson, "instancing", setting.useInstancing);
	JsonHelpers::TryReadBool(modelJson, "skinning", setting.useSkinning);
	JsonHelpers::TryReadBool(modelJson, "morphTargets", setting.useMorphTargets);
	JsonHelpers::TryReadBool(modelJson, "sway", setting.useSway);
	JsonHelpers::TryReadString(modelJson, "animation", setting.initialAnimationName);
	ReadPhysicsSettings(modelJson, setting.physics);
	ReadMaterialOverrides(modelJson, configDirectory, setting.materialOverrides, true);
	AppendImportOptionsToModelKey(setting);
	return setting;

}

/// <summary>
/// 元の単位の倍率と、原点を保つ指定を読む。原点を保つには正の倍率が必要。
/// </summary>
/// <param name="modelJson">Model設定JSON</param>
/// <param name="setting">書き込む先</param>
void ReadSourceUnitScale(const Json &modelJson, ModelLoadSettings &setting) {

	if (modelJson.contains("sourceUnitScale") && !modelJson["sourceUnitScale"].is_number()) {

		throw std::invalid_argument("sourceUnitScaleには数値を指定してください。");

	}
	JsonHelpers::TryReadFloat(modelJson, "sourceUnitScale", setting.sourceUnitScale);
	if (!std::isfinite(setting.sourceUnitScale) || setting.sourceUnitScale < 0) {

		throw std::invalid_argument("sourceUnitScaleには0以上の有限値を指定してください。");

	}
	if (modelJson.contains("preserveOrigin") && !modelJson["preserveOrigin"].is_boolean()) {

		throw std::invalid_argument("preserveOriginにはtrueかfalseを指定してください。");

	}
	JsonHelpers::TryReadBool(modelJson, "preserveOrigin", setting.preserveOrigin);
	if (setting.preserveOrigin && setting.sourceUnitScale <= 0) {

		throw std::invalid_argument("preserveOriginは原点を保つsourceUnitScaleと一緒に指定してください。");

	}

}

/// <summary>
/// 読み込むModelを、pathのFileかdefaultModelの標準形状から決め、識別名を作る。どちらも無ければ例外にする。
/// </summary>
/// <param name="modelJson">Model設定JSON</param>
/// <param name="configDirectory">pathの基準のFolder</param>
/// <param name="setting">書き込む先</param>
void ReadModelSource(const Json &modelJson, const std::filesystem::path &configDirectory, ModelLoadSettings &setting) {

	const auto pathIterator = modelJson.find("path");
	const auto defaultModelIterator = modelJson.find("defaultModel");
	if (pathIterator != modelJson.end() && pathIterator->is_string()) {

		setting.modelPath = CoreUtilities::PathFromUtf8(pathIterator->get<std::string>());
		setting.modelKey = CoreUtilities::PathToUtf8(ModelMaterialOverrides::ResolveModelRelativePath(configDirectory, setting.modelPath));

	} else if (defaultModelIterator != modelJson.end() && defaultModelIterator->is_string()) {

		setting.defaultModel = ParseDefaultModelType(defaultModelIterator->get<std::string>());
		setting.modelKey = "default:" + CoreUtilities::ToLowerAscii(defaultModelIterator->get<std::string>());

	} else {

		throw std::runtime_error("モデルの設定にはpathかdefaultModelが必要です。");

	}
	AppendImportOptionsToModelKey(setting);

}

} // namespace

/// <summary>
/// 1つのModel設定を読む。configで別Fileを参照する配置なら、その設定を土台にする。
/// </summary>
/// <param name="modelJson">Model設定JSON</param>
/// <param name="configDirectory">相対Pathの基準のFolder</param>
/// <returns>読み込んだ設定</returns>
ModelLoadSettings ReadModelLoadSettings(const Json &modelJson, const std::filesystem::path &configDirectory) {

	const auto config = modelJson.find("config");
	if (config != modelJson.end() && config->is_string()) {

		return ReadReferencedModelSettings(modelJson, configDirectory);

	}

	ModelLoadSettings setting;
	setting.transform = ReadTransform(modelJson);
	ReadSourceUnitScale(modelJson, setting);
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
	ReadModelSource(modelJson, configDirectory, setting);

	// FileのModelはそのFileの場所、標準形状は設定Fileの場所からTextureを探す。
	const std::filesystem::path modelDirectory =
	    setting.modelPath.empty() ? configDirectory : setting.modelPath.parent_path();
	ReadMaterialOverrides(modelJson, modelDirectory, setting.materialOverrides, false);
	return setting;

}

/// <summary>
/// JSONのModel設定を読んで、読み込み設定の一覧へ加える。
/// </summary>
/// <param name="settings">追加先のModel設定の一覧</param>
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


} // namespace ModelSettingsReader
