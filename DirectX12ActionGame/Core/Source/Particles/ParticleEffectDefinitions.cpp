#include "pch.h"

#include "ParticleEffectSystem.h"

#include "AssetPack.h"
#include "JsonHelpers.h"

namespace {

/// <summary>
/// 合成方法を読み取り、省略された項目には呼び出し元の既定値を使う。
/// </summary>
/// <param name="render">描画設定</param>
/// <param name="key">合成方法の設定キー</param>
/// <param name="fallback">省略時の合成方法</param>
/// <param name="effectName">エラーへ表示するエフェクト名</param>
/// <returns>読み取った合成方法を返す。</returns>
ParticleBlendMode ReadBlendMode(const nlohmann::json &render, const char *key, ParticleBlendMode fallback,
                                const std::string &effectName) {

	std::string text;
	if (!JsonHelpers::TryReadString(render, key, text)) {

		return fallback;

	}
	const std::string name = JsonHelpers::ToLowerString(text);
	if (name == "additive") {

		return ParticleBlendMode::Additive;

	}
	if (name == "alpha") {

		return ParticleBlendMode::Alpha;

	}
	throw std::runtime_error("パーティクルのrender." + std::string(key) + "の値'" + text +
	                         "'は使えません。additiveまたはalphaを指定してください。エフェクト: " + effectName);

}

/// <summary>
/// 粒の数・出し方・寿命を読む。粒の数は1からInstanceの上限までに収める。
/// </summary>
/// <param name="json">emitterの設定</param>
/// <param name="emitter">書き込む先。省略された項目は既定値のまま残す</param>
/// <param name="maximumCount">1つの効果が持てる粒の数</param>
void ReadEmitterSettings(const nlohmann::json &json, ParticleEmitterSettings &emitter, UINT maximumCount) {

	JsonHelpers::TryReadUnsignedInt(json, "count", emitter.count);
	JsonHelpers::TryReadBool(json, "phaseSpread", emitter.phaseSpread);
	JsonHelpers::TryReadFloat(json, "phaseStep", emitter.phaseStep);
	emitter.count = std::clamp<UINT>(emitter.count, 1, maximumCount);

	std::string spawnModeText;
	if (JsonHelpers::TryReadString(json, "spawnMode", spawnModeText) &&
	    JsonHelpers::ToLowerString(spawnModeText) == "rate") {

		emitter.spawnMode = ParticleSpawnMode::Rate;

	}
	JsonHelpers::TryReadFloat(json, "rate", emitter.rate);
	JsonHelpers::TryReadFloat(json, "lifetime", emitter.lifetime);

}

/// <summary>
/// 色・Texture・合成と、本体と尾の大きさ・明るさを読む。尾の合成を省略した場合は本体と同じにする。
/// </summary>
/// <param name="json">renderの設定</param>
/// <param name="render">書き込む先。省略された項目は既定値のまま残す</param>
/// <param name="effectName">エラーへ表示するエフェクト名</param>
void ReadRenderSettings(const nlohmann::json &json, ParticleRenderSettings &render, const std::string &effectName) {

	JsonHelpers::TryReadFloat4(json, "color", render.color);
	JsonHelpers::TryReadString(json, "texture", render.texture);
	render.blend = ReadBlendMode(json, "blend", render.blend, effectName);
	render.trailBlend = ReadBlendMode(json, "trailBlend", render.blend, effectName);
	JsonHelpers::TryReadFloat(json, "headSize", render.headSize);
	JsonHelpers::TryReadFloat(json, "headBrightness", render.headBrightness);
	JsonHelpers::TryReadBool(json, "trailEnabled", render.trailEnabled);
	JsonHelpers::TryReadBool(json, "trailRibbon", render.trailRibbon);
	JsonHelpers::TryReadUnsignedInt(json, "trailSampleCount", render.trailSampleCount);
	render.trailSampleCount = std::min(render.trailSampleCount, ParticleEffectTrailSampleCount);
	JsonHelpers::TryReadFloat(json, "trailSize", render.trailSize);
	JsonHelpers::TryReadFloat(json, "trailBrightness", render.trailBrightness);

}

/// <summary>
/// Stateの動きの値（位置・方向・半径・高さ・回転・揺らぎ）を読む。
/// </summary>
/// <param name="json">1つのStateの設定</param>
/// <param name="params">書き込む先。省略された項目は既定値のまま残す</param>
void ReadMotionParams(const nlohmann::json &json, ParticleMotionParams &params) {

	JsonHelpers::TryReadFloat3(json, "localPosition", params.localPosition);
	JsonHelpers::TryReadFloat3(json, "controlOffset", params.controlOffset);
	JsonHelpers::TryReadFloat3(json, "direction", params.direction);
	JsonHelpers::TryReadFloat(json, "radius", params.radius);
	JsonHelpers::TryReadFloat(json, "radiusTo", params.radiusTo);
	JsonHelpers::TryReadFloat(json, "heightFrom", params.heightFrom);
	JsonHelpers::TryReadFloat(json, "heightTo", params.heightTo);
	JsonHelpers::TryReadFloat(json, "angularSpeed", params.angularSpeed);
	JsonHelpers::TryReadFloat(json, "noiseStrength", params.noiseStrength);
	JsonHelpers::TryReadFloat(json, "noiseSpeed", params.noiseSpeed);
	JsonHelpers::TryReadFloat(json, "spread", params.spread);
	JsonHelpers::TryReadFloat(json, "stagger", params.stagger);

}

/// <summary>
/// Flagで次のStateへ移る遷移を読む。Objectでない要素は無視する。
/// </summary>
/// <param name="json">1つのStateの設定</param>
/// <param name="transitions">追加する先</param>
void ReadStateTransitions(const nlohmann::json &json, std::vector<ParticleStateTransition> &transitions) {

	const auto transitionsIterator = json.find("transitions");
	if (transitionsIterator == json.end() || !transitionsIterator->is_array()) {

		return;

	}
	for (const nlohmann::json &transitionJson : *transitionsIterator) {

		if (!transitionJson.is_object()) {

			continue;

		}
		ParticleStateTransition transition;
		JsonHelpers::TryReadString(transitionJson, "flag", transition.flagName);
		JsonHelpers::TryReadString(transitionJson, "next", transition.nextStateName);
		transitions.push_back(transition);

	}

}


} // namespace

/// <summary>
/// 粒の定義のJSONを読み、状態ごとの設定へ変換する。
/// </summary>
/// <param name="effectAssetPath">Particle Effect AssetのPath</param>
/// <returns>登録したエフェクトの名前</returns>
std::string ParticleEffectManager::LoadDefinitionAsset(const std::filesystem::path &effectAssetPath) {

	const std::string assetKey = effectAssetPath.lexically_normal().generic_string();
	const auto loadedIterator = m_definitionAssetNames.find(assetKey);
	if (loadedIterator != m_definitionAssetNames.end()) {

		return loadedIterator->second;

	}

	ParticleEffectDefinition definition = LoadDefinitionFile(effectAssetPath);
	ResolveStateLinks(definition);
	if (definition.name.empty()) {

		throw std::runtime_error("パーティクルエフェクトの名前は空にできません。");

	}
	if (m_definitionIndices.contains(definition.name)) {

		throw std::runtime_error("パーティクルエフェクトの名前が重複しています: " + definition.name);

	}

	const std::string definitionName = definition.name;
	const size_t definitionIndex = m_definitions.size();
	m_definitionIndices.emplace(definitionName, definitionIndex);
	m_definitionAssetNames.emplace(assetKey, definitionName);
	m_definitions.push_back(std::move(definition));
	return definitionName;

}

/// <summary>
/// Effectの定義FileをPackから読む。名前を省略した場合はFile名を使う。statesが無ければStateの無い定義を返す。
/// </summary>
/// <param name="filePath">Pack内の定義FileのPath</param>
/// <returns>読み込んだ定義。State間の参照はまだ解決していない</returns>
ParticleEffectDefinition ParticleEffectManager::LoadDefinitionFile(const std::filesystem::path &filePath) const {

	const nlohmann::json json = nlohmann::json::parse(AssetStore::ReadText(filePath));

	ParticleEffectDefinition definition;
	definition.name = filePath.stem().string();
	JsonHelpers::TryReadString(json, "name", definition.name);
	JsonHelpers::TryReadBool(json, "loop", definition.loop);

	const auto emitterIterator = json.find("emitter");
	if (emitterIterator != json.end() && emitterIterator->is_object()) {

		ReadEmitterSettings(*emitterIterator, definition.emitter, m_maximumParticlesPerInstance);

	}
	const auto renderIterator = json.find("render");
	if (renderIterator != json.end() && renderIterator->is_object()) {

		ReadRenderSettings(*renderIterator, definition.render, definition.name);

	}
	const auto statesIterator = json.find("states");
	if (statesIterator == json.end() || !statesIterator->is_array()) {

		return definition;

	}
	for (const nlohmann::json &stateJson : *statesIterator) {

		if (stateJson.is_object()) {

			definition.states.push_back(ReadState(stateJson));

		}

	}
	return definition;

}

/// <summary>
/// 1つのStateの名前・動き・Ease・時間・次のState・動きの値・遷移を読む。
/// </summary>
/// <param name="json">1つのStateの設定</param>
/// <returns>読み込んだState</returns>
ParticleEffectState ParticleEffectManager::ReadState(const nlohmann::json &json) const {

	ParticleEffectState state;
	JsonHelpers::TryReadString(json, "name", state.name);
	std::string motionTypeText;
	if (JsonHelpers::TryReadString(json, "motion", motionTypeText)) {

		state.motionType = ParseMotionType(motionTypeText);

	}
	std::string easeTypeText;
	if (JsonHelpers::TryReadString(json, "ease", easeTypeText)) {

		state.easeType = ParseEaseType(easeTypeText);

	}
	JsonHelpers::TryReadFloat(json, "duration", state.duration);
	JsonHelpers::TryReadBool(json, "loop", state.loop);
	JsonHelpers::TryReadString(json, "next", state.nextStateName);
	ReadMotionParams(json, state.params);
	ReadStateTransitions(json, state.transitions);
	return state;

}

/// <summary>
/// Motion Typeを文字列またはJSON値から解析する。
/// </summary>
/// <param name="text">JSONに書かれた名前</param>
/// <returns>解析したMotion Typeを返す。</returns>
ParticleMotionType ParticleEffectManager::ParseMotionType(const std::string &text) const {

	const std::string motionType = JsonHelpers::ToLowerString(text);
	if (motionType == "relative") {

		return ParticleMotionType::Relative;

	}

	if (motionType == "orbit") {

		return ParticleMotionType::Orbit;

	}

	if (motionType == "sphere") {

		return ParticleMotionType::Sphere;

	}

	if (motionType == "bezier") {

		return ParticleMotionType::Bezier;

	}

	return ParticleMotionType::Stationary;

}

/// <summary>
/// Ease Typeを文字列またはJSON値から解析する。
/// </summary>
/// <param name="text">JSONに書かれた名前</param>
/// <returns>解析したEase Typeを返す。</returns>
ParticleEaseType ParticleEffectManager::ParseEaseType(const std::string &text) const {

	const std::string easeType = JsonHelpers::ToLowerString(text);
	if (easeType == "easeinoutsine") {

		return ParticleEaseType::EaseInOutSine;

	}

	if (easeType == "easeoutcubic") {

		return ParticleEaseType::EaseOutCubic;

	}

	if (easeType == "easeoutback") {

		return ParticleEaseType::EaseOutBack;

	}

	if (easeType == "easeoutexpo") {

		return ParticleEaseType::EaseOutExpo;

	}

	return ParticleEaseType::Linear;

}

/// <summary>
/// 各Stateの遷移先とnextを、名前からStateの番号へ置き換える。
/// </summary>
/// <param name="definition">再生Instanceが参照するParticle Effect定義</param>
void ParticleEffectManager::ResolveStateLinks(ParticleEffectDefinition &definition) const {

	std::unordered_map<std::string, int> stateIndices;
	for (int stateIndex = 0; stateIndex < static_cast<int>(definition.states.size()); ++stateIndex) {

		stateIndices[definition.states[stateIndex].name] = stateIndex;

	}

	for (ParticleEffectState &state : definition.states) {

		const auto nextIterator = stateIndices.find(state.nextStateName);
		if (nextIterator != stateIndices.end()) {

			state.nextStateIndex = nextIterator->second;

		}

		for (ParticleStateTransition &transition : state.transitions) {

			const auto transitionNextIterator = stateIndices.find(transition.nextStateName);
			if (transitionNextIterator != stateIndices.end()) {

				transition.nextStateIndex = transitionNextIterator->second;

			}

		}

	}

}
