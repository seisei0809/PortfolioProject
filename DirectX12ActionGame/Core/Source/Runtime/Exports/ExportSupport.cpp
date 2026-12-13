#include "pch.h"

#include "ExportSupport.h"
#include "AssetPack.h"

// 呼出したThreadの最後のエラー文を保持する。
thread_local std::string g_lastError;
// Handleの表を守る排他を保持する。
std::mutex g_handleMutex;
// 生きているBuilderのHandleを保持する。
std::unordered_set<CoreBuilderState *> g_builderHandles;
// 生きているCoreのHandleを保持する。
std::unordered_set<CoreRuntime *> g_coreHandles;
// 生きているModelのHandleを保持する。
std::unordered_set<ModelHandleState *> g_modelHandles;
// 生きているMaterialのHandleを保持する。
std::unordered_set<MaterialHandleState *> g_materialHandles;
// 生きているゲーム側の描画先のHandleを保持する。
std::unordered_set<RenderTextureHandleState *> g_renderTextureHandles;
// 生きているSpriteのHandleを保持する。
std::unordered_set<SpriteHandleState *> g_spriteHandles;
// 生きているFontのHandleを保持する。
std::unordered_set<FontHandleState *> g_fontHandles;
// 生きているTextのHandleを保持する。
std::unordered_set<TextHandleState *> g_textHandles;
// 生きている音源のHandleを保持する。
std::unordered_set<AudioSourceHandleState *> g_audioSourceHandles;
// 生きているLightのHandleを保持する。
std::unordered_set<LightHandleState *> g_lightHandles;
// 生きているPhysics BodyのHandleを保持する。
std::unordered_set<PhysicsBodyHandleState *> g_physicsBodyHandles;
// 生きている自前ParticleのHandleを保持する。
std::unordered_set<ParticleEffectHandleState *> g_particleEffectHandles;
// 生きているEffekseerの素材のHandleを保持する。
std::unordered_set<EffekseerEffectHandleState *> g_effekseerEffectHandles;
// 生きているEffekseerの再生のHandleを保持する。
std::unordered_set<EffekseerInstanceHandleState *> g_effekseerInstanceHandles;
// Coreを組み立てている途中かを保持する。同時に2つ組み立てない。
bool g_coreBuildInProgress = false;

/// <summary>
/// C APIの直近の失敗の説明を覚える。Core_GetLastErrorで返す。
/// </summary>
/// <param name="message">C ABIから取得できるUTF-8 Error Message</param>
void SetLastError(std::string message) {

	g_lastError = std::move(message);

}

/// <summary>
/// Last Errorをクリアする。
/// </summary>
void ClearLastError() {

	g_lastError.clear();

}

/// <summary>
/// 現在捕捉中のC++例外をCoreResultとUTF-8 LastErrorへ変換する。
/// </summary>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult TranslateCurrentException() {

	try {

		throw;

	} catch (const std::invalid_argument &exception) {

		SetLastError(exception.what());
		return CoreResult_InvalidArgument;

	} catch (const AssetNotFoundError &exception) {

		SetLastError(exception.what());
		return CoreResult_FileNotFound;

	} catch (const nlohmann::json::exception &exception) {

		SetLastError(std::string("JSONの読み込みまたは変換に失敗しました。詳細: ") + exception.what());
		return CoreResult_NativeError;

	} catch (const std::exception &exception) {

		SetLastError(exception.what());
		return CoreResult_NativeError;

	} catch (...) {

		SetLastError("Coreで原因を特定できない例外が発生しました。");
		return CoreResult_NativeError;

	}

}

/// <summary>
/// Native Transform形式へ値を変換する。
/// </summary>
/// <param name="transform">Coreの形へ変えるTransform</param>
/// <returns>Coreの形のTransform</returns>
Transform ToNativeTransform(const CoreTransformData &transform) {

	Transform nativeTransform;
	nativeTransform.position = {transform.position[0], transform.position[1], transform.position[2]};
	nativeTransform.rotation = {DirectX::XMConvertToRadians(transform.rotation[0]),
	                            DirectX::XMConvertToRadians(transform.rotation[1]),
	                            DirectX::XMConvertToRadians(transform.rotation[2])};
	nativeTransform.scale = {transform.scale[0], transform.scale[1], transform.scale[2]};
	return nativeTransform;

}

/// <summary>
/// Core Transform形式へ値を変換する。
/// </summary>
/// <param name="transform">C APIの形へ変えるTransform</param>
/// <returns>C APIの形のTransform</returns>
CoreTransformData ToCoreTransform(const Transform &transform) {

	CoreTransformData result{};
	result.position[0] = transform.position.x;
	result.position[1] = transform.position.y;
	result.position[2] = transform.position.z;
	result.scale[0] = transform.scale.x;
	result.scale[1] = transform.scale.y;
	result.scale[2] = transform.scale.z;

	DirectX::XMFLOAT3 rotation = transform.rotation;
	if (transform.useQuaternion) {

		const float x = transform.rotationQuaternion.x;
		const float y = transform.rotationQuaternion.y;
		const float z = transform.rotationQuaternion.z;
		const float w = transform.rotationQuaternion.w;
		const float pitchSin = std::clamp(2.0f * (w * x - y * z), -1.0f, 1.0f);
		rotation.x = std::asin(pitchSin);
		rotation.y = std::atan2(2.0f * (w * y + x * z), 1.0f - 2.0f * (x * x + y * y));
		rotation.z = std::atan2(2.0f * (w * z + x * y), 1.0f - 2.0f * (x * x + z * z));

	}
	result.rotation[0] = DirectX::XMConvertToDegrees(rotation.x);
	result.rotation[1] = DirectX::XMConvertToDegrees(rotation.y);
	result.rotation[2] = DirectX::XMConvertToDegrees(rotation.z);
	return result;

}

/// <summary>
/// UTF-8 JSON配列から、NULを含まない元Slot名を検証して読む。
/// </summary>
/// <param name="namesJsonUtf8">UTF-8の文字列配列</param>
/// <returns>検証済みのSlot名</returns>
std::vector<std::string> ReadSourceSlotNames(const char *namesJsonUtf8) {

	const auto names = nlohmann::json::parse(namesJsonUtf8, nullptr, false);
	if (!names.is_array()) {

		throw std::invalid_argument("元スロットにはJSONの文字列配列を指定してください。");

	}
	std::vector<std::string> slots;
	for (const auto &name : names) {

		if (!name.is_string() || name.get_ref<const std::string &>().empty() ||
		    name.get_ref<const std::string &>().find('\0') != std::string::npos) {

			throw std::invalid_argument("元スロットの名前は空にせず、NUL文字を含めないでください。");

		}
		slots.push_back(name.get<std::string>());

	}
	return slots;

}
