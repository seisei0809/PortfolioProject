#include "pch.h"

#include "ParticleEffectSystem.h"

#include "JsonHelpers.h"

namespace{

constexpr float ScatterYawMultiplier = 3.0f;
constexpr float ScatterPitchMultiplier = 2.0f;
constexpr float NoiseXTimeScale = 1.7f;
constexpr float NoiseYTimeScale = 2.3f;
constexpr float NoiseZTimeScale = 1.3f;
constexpr float NoiseXPhaseScale = 3.0f;
constexpr float NoiseYPhaseScale = 5.0f;
constexpr float NoiseZPhaseScale = 7.0f;
constexpr float StateTransitionBlendSeconds = 0.2f;
constexpr float SphereVerticalAngleScale = 0.7f;
constexpr float SphereVerticalRadiusScale = 0.5f;
constexpr float EaseOutBackOvershoot = 1.7f;
constexpr float DirectionLengthEpsilon = 0.0001f;
constexpr float DirectionParallelThreshold = 0.99f;
constexpr float PingPongPeriodScale = 2.0f;

struct OrbitBasis{

	DirectX::XMFLOAT3 axis = { 0.0f, 1.0f, 0.0f };
	DirectX::XMFLOAT3 right = { 1.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 forward = { 0.0f, 0.0f, 1.0f };

};

DirectX::XMFLOAT3 AddFloat3(const DirectX::XMFLOAT3& a, const DirectX::XMFLOAT3& b){

	return { a.x + b.x, a.y + b.y, a.z + b.z };

}

DirectX::XMFLOAT3 SubtractFloat3(const DirectX::XMFLOAT3& a, const DirectX::XMFLOAT3& b){

	return { a.x - b.x, a.y - b.y, a.z - b.z };

}

DirectX::XMFLOAT3 ScaleFloat3(const DirectX::XMFLOAT3& value, float scale){

	return { value.x * scale, value.y * scale, value.z * scale };

}

DirectX::XMFLOAT3 CrossFloat3(const DirectX::XMFLOAT3& a, const DirectX::XMFLOAT3& b){

	return {
		a.y * b.z - a.z * b.y,
		a.z * b.x - a.x * b.z,
		a.x * b.y - a.y * b.x
	};

}

float DotFloat3(const DirectX::XMFLOAT3& a, const DirectX::XMFLOAT3& b){

	return a.x * b.x + a.y * b.y + a.z * b.z;

}

DirectX::XMFLOAT3 NormalizeFloat3(const DirectX::XMFLOAT3& value){

	const float lengthSquared = DotFloat3(value, value);
	if (lengthSquared <= DirectionLengthEpsilon){

		return { 0.0f, 1.0f, 0.0f };

	}

	const float inverseLength = 1.0f / std::sqrt(lengthSquared);
	return ScaleFloat3(value, inverseLength);

}

OrbitBasis MakeOrbitBasis(const DirectX::XMFLOAT3& direction){

	OrbitBasis basis{};
	basis.axis = NormalizeFloat3(direction);

	const DirectX::XMFLOAT3 worldUp = { 0.0f, 1.0f, 0.0f };
	if (std::abs(DotFloat3(basis.axis, worldUp)) > DirectionParallelThreshold){

		basis.right = { 1.0f, 0.0f, 0.0f };
		basis.forward = basis.axis.y >= 0.0f
			? DirectX::XMFLOAT3{ 0.0f, 0.0f, 1.0f }
			: DirectX::XMFLOAT3{ 0.0f, 0.0f, -1.0f };
		return basis;

	}

	basis.right = NormalizeFloat3(CrossFloat3(worldUp, basis.axis));
	basis.forward = NormalizeFloat3(CrossFloat3(basis.axis, basis.right));
	return basis;

}

DirectX::XMFLOAT3 LerpFloat3(
	const DirectX::XMFLOAT3& a,
	const DirectX::XMFLOAT3& b,
	float t){

	return {
		a.x + (b.x - a.x) * t,
		a.y + (b.y - a.y) * t,
		a.z + (b.z - a.z) * t
	};

}

DirectX::XMFLOAT3 BezierFloat3(
	const DirectX::XMFLOAT3& start,
	const DirectX::XMFLOAT3& control,
	const DirectX::XMFLOAT3& end,
	float t){

	const float oneMinusT = 1.0f - t;
	const float startWeight = oneMinusT * oneMinusT;
	const float controlWeight = 2.0f * oneMinusT * t;
	const float endWeight = t * t;

	return {
		start.x * startWeight + control.x * controlWeight + end.x * endWeight,
		start.y * startWeight + control.y * controlWeight + end.y * endWeight,
		start.z * startWeight + control.z * controlWeight + end.z * endWeight
	};

}

float Clamp01(float value){

	return std::clamp(value, 0.0f, 1.0f);

}

float EvaluateLoopProgress(float time, float duration){

	if (duration <= 0.0f){

		return 1.0f;

	}

	const float loopTime = std::fmod(time, duration * PingPongPeriodScale);
	if (loopTime <= duration){

		return loopTime / duration;

	}

	return 1.0f - (loopTime - duration) / duration;

}

// phaseから粒ごとに違う向きの単位ベクトルを作る。
// spreadで粒を散らすときや、ノイズの向きを変えるときに使う
DirectX::XMFLOAT3 MakeScatterDirection(float phase){

	const float yaw = phase * ScatterYawMultiplier;
	const float pitch = phase * ScatterPitchMultiplier;

	return {
		std::cos(pitch) * std::sin(yaw),
		std::sin(pitch),
		std::cos(pitch) * std::cos(yaw)
	};

}

// 周波数の違うsin波を重ねて、揺らぎ用の擬似ノイズを作る。
// 乱数と違い、同じ時間と位相からは同じ値が出るので再現しやすい
DirectX::XMFLOAT3 EvaluateNoiseOffset(float time, float phase){

	return {
		std::sin(time * NoiseXTimeScale + phase * NoiseXPhaseScale),
		std::sin(time * NoiseYTimeScale + phase * NoiseYPhaseScale),
		std::sin(time * NoiseZTimeScale + phase * NoiseZPhaseScale)
	};

}

}

void ParticleEffectManager::LoadDefinitions(const std::filesystem::path& directoryPath){

	m_definitions.clear();
	m_definitionIndices.clear();
	m_autoPlayEffectNames.clear();

	if (!std::filesystem::exists(directoryPath)){

		return;

	}

	if (std::filesystem::is_regular_file(directoryPath)){

		std::ifstream file(directoryPath);
		if (!file){

			throw std::runtime_error("Failed to open particle effect list json.");

		}

		nlohmann::json json;
		file >> json;

		const std::filesystem::path baseDirectory = directoryPath.parent_path();

		const auto effectsIterator = json.find("effects");
		if (effectsIterator == json.end() || !effectsIterator->is_array()){

			return;

		}

		for (const nlohmann::json& effectJson : *effectsIterator){

			if (!effectJson.is_object()){

				continue;

			}

			std::string configPath;
			if (!JsonHelpers::TryReadString(effectJson, "config", configPath)){

				continue;

			}

			ParticleEffectDefinition definition = LoadDefinitionFile(baseDirectory / configPath);
			JsonHelpers::TryReadFloat3(effectJson, "position", definition.position);
			ResolveStateLinks(definition);

			bool autoPlay = false;
			JsonHelpers::TryReadBool(effectJson, "autoPlay", autoPlay);
			if (autoPlay){

				m_autoPlayEffectNames.push_back(definition.name);

			}

			const size_t definitionIndex = m_definitions.size();
			m_definitionIndices.emplace(definition.name, definitionIndex);
			m_definitions.push_back(std::move(definition));

		}

		return;

	}

	for (const std::filesystem::directory_entry& entry : std::filesystem::directory_iterator(directoryPath)){

		if (!entry.is_regular_file() || entry.path().extension() != L".json"){

			continue;

		}

		ParticleEffectDefinition definition = LoadDefinitionFile(entry.path());
		ResolveStateLinks(definition);

		const size_t definitionIndex = m_definitions.size();
		m_definitionIndices.emplace(definition.name, definitionIndex);
		m_definitions.push_back(std::move(definition));

	}

}

const std::vector<std::string>& ParticleEffectManager::GetAutoPlayEffectNames() const{

	return m_autoPlayEffectNames;

}

int ParticleEffectManager::Play(const std::string& effectName){

	const auto definitionIterator = m_definitionIndices.find(effectName);
	if (definitionIterator == m_definitionIndices.end()){

		return -1;

	}

	return Play(effectName, m_definitions[definitionIterator->second].position);

}

int ParticleEffectManager::Play(
	const std::string& effectName,
	const DirectX::XMFLOAT3& position){

	m_instances.erase(
		std::remove_if(
			m_instances.begin(),
			m_instances.end(),
			[](const ParticleEffectInstance& instance){

				return !instance.active;

			}),
		m_instances.end());

	const auto definitionIterator = m_definitionIndices.find(effectName);
	if (definitionIterator == m_definitionIndices.end()){

		return -1;

	}

	UINT activeInstanceCount = 0;
	for (const ParticleEffectInstance& instance : m_instances){

		if (instance.active){

			++activeInstanceCount;

		}

	}

	if (activeInstanceCount >= ParticleEffectMaxInstances){

		return -1;

	}

	const ParticleEffectDefinition& definition = m_definitions[definitionIterator->second];
	if (definition.states.empty()){

		return -1;

	}

	ParticleEffectInstance instance{};
	instance.handle = m_nextHandle++;
	instance.definition = &definition;
	instance.active = true;
	instance.position = position;
	instance.particles.resize(std::min(definition.emitter.count, ParticleEffectMaxParticlesPerInstance));

	const DirectX::XMFLOAT3 startPosition = AddFloat3(
		instance.position,
		definition.states[0].params.localPosition);
	for (UINT particleIndex = 0; particleIndex < static_cast<UINT>(instance.particles.size()); ++particleIndex){

		ParticleUnit& particle = instance.particles[particleIndex];
		particle.index = particleIndex;
		particle.phase = definition.emitter.phaseSpread
			? static_cast<float>(particleIndex) / static_cast<float>(instance.particles.size()) * DirectX::XM_2PI
			: 0.0f;
		particle.scatterDirection = MakeScatterDirection(particle.phase);
		particle.baseColor = definition.render.color;
		particle.position = startPosition;
		particle.stateStartPosition = startPosition;
		// Rateの場合、粒は最初から存在せず、毎秒rate個ずつ湧く
		particle.alive = definition.emitter.spawnMode == ParticleSpawnMode::Burst;
		for (DirectX::XMFLOAT3& trailPosition : particle.trailPositions){

			trailPosition = startPosition;

		}

	}

	EnterState(instance, 0);
	UpdateInstanceParticles(instance, 0.0f);
	UpdateTrail(instance);

	const int handle = instance.handle;
	m_instances.push_back(std::move(instance));
	return handle;

}

void ParticleEffectManager::Stop(int handle){

	for (ParticleEffectInstance& instance : m_instances){

		if (instance.handle == handle){

			instance.active = false;
			return;

		}

	}

}

void ParticleEffectManager::SetFlag(int handle, const std::string& flagName, bool value){

	for (ParticleEffectInstance& instance : m_instances){

		if (instance.handle == handle && instance.active){

			instance.flags[flagName] = value;
			return;

		}

	}

}

bool ParticleEffectManager::IsPlaying(int handle) const{

	for (const ParticleEffectInstance& instance : m_instances){

		if (instance.handle == handle && instance.active){

			return true;

		}

	}

	return false;

}

void ParticleEffectManager::Update(float deltaSeconds){

	m_drawParticles.clear();

	for (ParticleEffectInstance& instance : m_instances){

		if (!instance.active){

			continue;

		}

		UpdateInstance(instance, deltaSeconds);
		if (instance.active){

			AppendDrawParticles(instance);

		}

	}

}

const std::vector<ParticleDrawData>& ParticleEffectManager::GetDrawParticles() const{

	return m_drawParticles;

}

ParticleEffectDefinition ParticleEffectManager::LoadDefinitionFile(
	const std::filesystem::path& filePath) const{

	std::ifstream file(filePath);
	if (!file){

		throw std::runtime_error("Failed to open particle effect json.");

	}

	nlohmann::json json;
	file >> json;

	ParticleEffectDefinition definition;
	definition.name = filePath.stem().string();
	JsonHelpers::TryReadString(json, "name", definition.name);
	JsonHelpers::TryReadBool(json, "loop", definition.loop);

	const auto emitterIterator = json.find("emitter");
	if (emitterIterator != json.end() && emitterIterator->is_object()){

		JsonHelpers::TryReadUnsignedInt(*emitterIterator, "count", definition.emitter.count);
		JsonHelpers::TryReadBool(*emitterIterator, "phaseSpread", definition.emitter.phaseSpread);
		JsonHelpers::TryReadFloat(*emitterIterator, "phaseStep", definition.emitter.phaseStep);
		definition.emitter.count = std::clamp<UINT>(
			definition.emitter.count,
			1,
			ParticleEffectMaxParticlesPerInstance);

		std::string spawnModeText;
		if (JsonHelpers::TryReadString(*emitterIterator, "spawnMode", spawnModeText)){

			if (JsonHelpers::ToLowerString(spawnModeText) == "rate"){

				definition.emitter.spawnMode = ParticleSpawnMode::Rate;

			}

		}

		JsonHelpers::TryReadFloat(*emitterIterator, "rate", definition.emitter.rate);
		JsonHelpers::TryReadFloat(*emitterIterator, "lifetime", definition.emitter.lifetime);

	}

	const auto renderIterator = json.find("render");
	if (renderIterator != json.end() && renderIterator->is_object()){

		JsonHelpers::TryReadFloat4(*renderIterator, "color", definition.render.color);
		JsonHelpers::TryReadString(*renderIterator, "texture", definition.render.texture);
		JsonHelpers::TryReadFloat(*renderIterator, "headSize", definition.render.headSize);
		JsonHelpers::TryReadFloat(*renderIterator, "headBrightness", definition.render.headBrightness);
		JsonHelpers::TryReadBool(*renderIterator, "trailEnabled", definition.render.trailEnabled);
		JsonHelpers::TryReadUnsignedInt(*renderIterator, "trailSampleCount", definition.render.trailSampleCount);
		definition.render.trailSampleCount =
			std::min(definition.render.trailSampleCount, ParticleEffectTrailSampleCount);
		JsonHelpers::TryReadFloat(*renderIterator, "trailSize", definition.render.trailSize);
		JsonHelpers::TryReadFloat(*renderIterator, "trailBrightness", definition.render.trailBrightness);

	}

	const auto statesIterator = json.find("states");
	if (statesIterator == json.end() || !statesIterator->is_array()){

		return definition;

	}

	for (const nlohmann::json& stateJson : *statesIterator){

		if (!stateJson.is_object()){

			continue;

		}

		ParticleEffectState state;
		JsonHelpers::TryReadString(stateJson, "name", state.name);

		std::string motionTypeText;
		if (JsonHelpers::TryReadString(stateJson, "motion", motionTypeText)){

			state.motionType = ParseMotionType(motionTypeText);

		}

		std::string easeTypeText;
		if (JsonHelpers::TryReadString(stateJson, "ease", easeTypeText)){

			state.easeType = ParseEaseType(easeTypeText);

		}

		JsonHelpers::TryReadFloat(stateJson, "duration", state.duration);
		JsonHelpers::TryReadBool(stateJson, "loop", state.loop);
		JsonHelpers::TryReadString(stateJson, "next", state.nextStateName);

		JsonHelpers::TryReadFloat3(stateJson, "localPosition", state.params.localPosition);
		JsonHelpers::TryReadFloat3(stateJson, "controlOffset", state.params.controlOffset);
		JsonHelpers::TryReadFloat3(stateJson, "direction", state.params.direction);
		JsonHelpers::TryReadFloat(stateJson, "radius", state.params.radius);
		JsonHelpers::TryReadFloat(stateJson, "radiusTo", state.params.radiusTo);
		JsonHelpers::TryReadFloat(stateJson, "heightFrom", state.params.heightFrom);
		JsonHelpers::TryReadFloat(stateJson, "heightTo", state.params.heightTo);
		JsonHelpers::TryReadFloat(stateJson, "angularSpeed", state.params.angularSpeed);
		JsonHelpers::TryReadFloat(stateJson, "noiseStrength", state.params.noiseStrength);
		JsonHelpers::TryReadFloat(stateJson, "noiseSpeed", state.params.noiseSpeed);
		JsonHelpers::TryReadFloat(stateJson, "spread", state.params.spread);
		JsonHelpers::TryReadFloat(stateJson, "stagger", state.params.stagger);

		const auto transitionsIterator = stateJson.find("transitions");
		if (transitionsIterator != stateJson.end() && transitionsIterator->is_array()){

			for (const nlohmann::json& transitionJson : *transitionsIterator){

				if (!transitionJson.is_object()){

					continue;

				}

				ParticleStateTransition transition;
				JsonHelpers::TryReadString(transitionJson, "flag", transition.flagName);
				JsonHelpers::TryReadString(transitionJson, "next", transition.nextStateName);
				state.transitions.push_back(transition);

			}

		}

		definition.states.push_back(std::move(state));

	}

	return definition;

}

ParticleMotionType ParticleEffectManager::ParseMotionType(const std::string& text) const{

	const std::string motionType = JsonHelpers::ToLowerString(text);
	if (motionType == "relative"){

		return ParticleMotionType::Relative;

	}

	if (motionType == "orbit"){

		return ParticleMotionType::Orbit;

	}

	if (motionType == "sphere"){

		return ParticleMotionType::Sphere;

	}

	if (motionType == "bezier"){

		return ParticleMotionType::Bezier;

	}

	return ParticleMotionType::Stationary;

}

ParticleEaseType ParticleEffectManager::ParseEaseType(const std::string& text) const{

	const std::string easeType = JsonHelpers::ToLowerString(text);
	if (easeType == "easeinoutsine"){

		return ParticleEaseType::EaseInOutSine;

	}

	if (easeType == "easeoutcubic"){

		return ParticleEaseType::EaseOutCubic;

	}

	if (easeType == "easeoutback"){

		return ParticleEaseType::EaseOutBack;

	}

	if (easeType == "easeoutexpo"){

		return ParticleEaseType::EaseOutExpo;

	}

	return ParticleEaseType::Linear;

}

void ParticleEffectManager::ResolveStateLinks(ParticleEffectDefinition& definition) const{

	std::unordered_map<std::string, int> stateIndices;
	for (int stateIndex = 0; stateIndex < static_cast<int>(definition.states.size()); ++stateIndex){

		stateIndices[definition.states[stateIndex].name] = stateIndex;

	}

	for (ParticleEffectState& state : definition.states){

		const auto nextIterator = stateIndices.find(state.nextStateName);
		if (nextIterator != stateIndices.end()){

			state.nextStateIndex = nextIterator->second;

		}

		for (ParticleStateTransition& transition : state.transitions){

			const auto transitionNextIterator = stateIndices.find(transition.nextStateName);
			if (transitionNextIterator != stateIndices.end()){

				transition.nextStateIndex = transitionNextIterator->second;

			}

		}

	}

}

void ParticleEffectManager::EnterState(ParticleEffectInstance& instance, int stateIndex){

	if (instance.definition == nullptr ||
		stateIndex < 0 ||
		stateIndex >= static_cast<int>(instance.definition->states.size())){

		instance.active = false;
		return;

	}

	// 遷移元Stateのノイズ量を保存し、次のStateのノイズ量へなめらかにつなぐ
	instance.stateStartNoiseStrength =
		instance.definition->states[instance.currentStateIndex].params.noiseStrength;

	instance.currentStateIndex = stateIndex;
	instance.stateTime = 0.0f;

	for (ParticleUnit& particle : instance.particles){

		particle.stateStartPosition = particle.position;

	}

}

void ParticleEffectManager::SpawnParticle(
	ParticleEffectInstance& instance,
	ParticleUnit& particle) const{

	particle.alive = true;
	particle.age = 0.0f;

	// Rate生成では、JSONで指定したphaseStepぶん湧くたびに位相を進める。
	// 角度差をEffectごとに変えると、螺旋の腕数や散らばり方を調整できる
	particle.phase =
		static_cast<float>(instance.spawnCounter) * instance.definition->emitter.phaseStep;
	particle.scatterDirection = MakeScatterDirection(particle.phase);
	++instance.spawnCounter;

	// 湧いた瞬間の位置を軌道上の開始点（age = 0）にする
	const ParticleEffectState& state = instance.definition->states[instance.currentStateIndex];
	particle.position = EvaluateParticlePosition(instance, particle, state);
	particle.stateStartPosition = particle.position;

	// 前の粒のTrailが残らないように、履歴を湧いた位置で埋める
	for (DirectX::XMFLOAT3& trailPosition : particle.trailPositions){

		trailPosition = particle.position;

	}

}

void ParticleEffectManager::UpdateSpawn(
	ParticleEffectInstance& instance,
	float deltaSeconds) const{

	const ParticleEmitterSettings& emitter = instance.definition->emitter;
	if (emitter.spawnMode != ParticleSpawnMode::Rate || emitter.rate <= 0.0f){

		return;

	}

	instance.spawnTimer += deltaSeconds;
	const float spawnInterval = 1.0f / emitter.rate;
	while (instance.spawnTimer >= spawnInterval){

		instance.spawnTimer -= spawnInterval;

		// 死んでいる粒を1つ探して湧き直す。空きがなければ今回は湧かない
		for (ParticleUnit& particle : instance.particles){

			if (!particle.alive){

				SpawnParticle(instance, particle);
				break;

			}

		}

	}

}

void ParticleEffectManager::UpdateInstance(
	ParticleEffectInstance& instance,
	float deltaSeconds){

	if (instance.definition == nullptr || instance.definition->states.empty()){

		instance.active = false;
		return;

	}

	instance.stateTime += deltaSeconds;
	instance.effectTime += deltaSeconds;
	instance.trailTimer += deltaSeconds;

	const ParticleEffectState& state = instance.definition->states[instance.currentStateIndex];
	for (const ParticleStateTransition& transition : state.transitions){

		const auto flagIterator = instance.flags.find(transition.flagName);
		if (flagIterator != instance.flags.end() &&
			flagIterator->second &&
			transition.nextStateIndex >= 0){

			EnterState(instance, transition.nextStateIndex);
			instance.flags[transition.flagName] = false;
			UpdateInstanceParticles(instance, 0.0f);
			return;

		}

	}

	// staggerを使うStateは、最後の粒が動き終わるまでStateを終わらせない
	const float staggerTotal = instance.particles.empty()
		? 0.0f
		: state.params.stagger * static_cast<float>(instance.particles.size() - 1);
	if (!state.loop &&
		state.duration > 0.0f &&
		instance.stateTime >= state.duration + staggerTotal){

		if (state.nextStateIndex >= 0){

			EnterState(instance, state.nextStateIndex);

		}
		else if (instance.definition->loop){

			EnterState(instance, 0);

		}
		else{

			instance.active = false;
			return;

		}

	}

	UpdateSpawn(instance, deltaSeconds);
	UpdateInstanceParticles(instance, deltaSeconds);
	while (instance.trailTimer >= ParticleEffectTrailSampleInterval){

		UpdateTrail(instance);
		instance.trailTimer -= ParticleEffectTrailSampleInterval;

	}

}

void ParticleEffectManager::UpdateInstanceParticles(
	ParticleEffectInstance& instance,
	float deltaSeconds){

	if (instance.definition == nullptr){

		return;

	}

	const ParticleEmitterSettings& emitter = instance.definition->emitter;
	const ParticleEffectState& state = instance.definition->states[instance.currentStateIndex];
	for (ParticleUnit& particle : instance.particles){

		if (!particle.alive){

			continue;

		}

		// Rateの粒は自分の年齢を持ち、寿命が尽きたら消える
		if (emitter.spawnMode == ParticleSpawnMode::Rate){

			particle.age += deltaSeconds;
			if (particle.age >= emitter.lifetime){

				particle.alive = false;
				continue;

			}

		}

		particle.position = EvaluateParticlePosition(instance, particle, state);

	}

}

void ParticleEffectManager::UpdateTrail(ParticleEffectInstance& instance){

	for (ParticleUnit& particle : instance.particles){

		if (!particle.alive){

			continue;

		}

		for (UINT trailIndex = ParticleEffectTrailSampleCount - 1; trailIndex > 0; --trailIndex){

			particle.trailPositions[trailIndex] = particle.trailPositions[trailIndex - 1];

		}

		particle.trailPositions[0] = particle.position;

	}

}

void ParticleEffectManager::AppendDrawParticles(const ParticleEffectInstance& instance){

	if (instance.definition == nullptr){

		return;

	}

	const ParticleEmitterSettings& emitter = instance.definition->emitter;
	for (const ParticleUnit& particle : instance.particles){

		if (!particle.alive){

			continue;

		}

		// 寿命持ちの粒は、消える瞬間にパッと消えないよう、寿命に向かって明るさを線形に落とす
		float lifeFade = 1.0f;
		if (emitter.spawnMode == ParticleSpawnMode::Rate && emitter.lifetime > 0.0f){

			lifeFade = 1.0f - Clamp01(particle.age / emitter.lifetime);

		}

		ParticleDrawData drawData;
		drawData.position = particle.position;
		drawData.baseColor = particle.baseColor;
		drawData.texture = instance.definition->render.texture;
		drawData.trailPositions = particle.trailPositions;
		drawData.headSize = instance.definition->render.headSize;
		drawData.headBrightness = instance.definition->render.headBrightness * lifeFade;
		drawData.trailEnabled = instance.definition->render.trailEnabled;
		drawData.trailSampleCount = instance.definition->render.trailSampleCount;
		drawData.trailSize = instance.definition->render.trailSize;
		drawData.trailBrightness = instance.definition->render.trailBrightness * lifeFade;
		m_drawParticles.push_back(drawData);

	}

}

DirectX::XMFLOAT3 ParticleEffectManager::EvaluateParticlePosition(
	const ParticleEffectInstance& instance,
	const ParticleUnit& particle,
	const ParticleEffectState& state) const{

	const ParticleMotionParams& params = state.params;
	const ParticleEmitterSettings& emitter = instance.definition->emitter;
	const bool isRateMode = emitter.spawnMode == ParticleSpawnMode::Rate;

	// Rateの粒は、Stateの時間ではなく自分の年齢で動く。
	// Burstの粒は、staggerが指定されていると粒番号ぶんだけ動き出しが遅れる
	const float particleTime = isRateMode
		? particle.age
		: std::max(
			instance.stateTime - params.stagger * static_cast<float>(particle.index),
			0.0f);
	const float motionDuration = isRateMode ? emitter.lifetime : state.duration;
	const float durationT = state.loop && !isRateMode
		? EvaluateLoopProgress(particleTime, motionDuration)
		: (motionDuration > 0.0f
			? Clamp01(particleTime / motionDuration)
			: 1.0f);
	const float easedT = EvaluateEase(state.easeType, durationT);
	const DirectX::XMFLOAT3 basePosition = AddFloat3(
		instance.position,
		params.localPosition);
	const float angleTime = state.loop && !isRateMode
		? instance.effectTime
		: particleTime;
	const float angle = angleTime * params.angularSpeed + particle.phase;

	// spreadは、全粒が同じ点へ集まらないように、粒ごとの向きへ散らす距離
	const DirectX::XMFLOAT3 scatterOffset = ScaleFloat3(particle.scatterDirection, params.spread);

	// Rateの粒は湧いた瞬間から自分の軌道上にいるため、開始位置からの補間は使わない（blendT = 1）。
	// Burstの粒は、State切り替え時の開始位置から目標位置へ補間する
	const float blendT = isRateMode
		? 1.0f
		: (state.duration > 0.0f
			? easedT
			: Clamp01(particleTime / StateTransitionBlendSeconds));

	DirectX::XMFLOAT3 position;
	if (state.motionType == ParticleMotionType::Bezier){

		const DirectX::XMFLOAT3 start = particle.stateStartPosition;
		const DirectX::XMFLOAT3 end = AddFloat3(
			basePosition,
			scatterOffset);
		const DirectX::XMFLOAT3 midpoint = ScaleFloat3(AddFloat3(start, end), 0.5f);
		const DirectX::XMFLOAT3 control = AddFloat3(midpoint, params.controlOffset);
		position = BezierFloat3(start, control, end, easedT);

	}
	else{

		DirectX::XMFLOAT3 targetPosition = basePosition;
		if (state.motionType == ParticleMotionType::Orbit){

			const float radius = params.radius + (params.radiusTo - params.radius) * easedT;
			const float height = params.heightFrom + (params.heightTo - params.heightFrom) * easedT;
			const OrbitBasis basis = MakeOrbitBasis(params.direction);
			const DirectX::XMFLOAT3 radialOffset = AddFloat3(
				ScaleFloat3(basis.right, std::sin(angle) * radius),
				ScaleFloat3(basis.forward, std::cos(angle) * radius));
			const DirectX::XMFLOAT3 axisOffset = ScaleFloat3(basis.axis, height);
			targetPosition = AddFloat3(basePosition, AddFloat3(radialOffset, axisOffset));

		}
		else if (state.motionType == ParticleMotionType::Sphere){

			targetPosition = AddFloat3(basePosition, {
				std::sin(angle) * params.radius,
				std::sin(angle * SphereVerticalAngleScale + particle.phase) * params.radius * SphereVerticalRadiusScale,
				std::cos(angle) * params.radius
				});

		}

		targetPosition = AddFloat3(targetPosition, scatterOffset);
		position = LerpFloat3(particle.stateStartPosition, targetPosition, blendT);

	}

	// ノイズは前Stateの強さから現在Stateの強さへ補間し、State切り替えで揺らぎが急変しないようにする。
	// 揺らぎ自体はeffectTime基準なので、Stateをまたいでも波が途切れない
	const float noiseStrength =
		instance.stateStartNoiseStrength
		+ (params.noiseStrength - instance.stateStartNoiseStrength) * blendT;
	if (noiseStrength > 0.0f){

		const DirectX::XMFLOAT3 noiseOffset = EvaluateNoiseOffset(
			instance.effectTime * params.noiseSpeed,
			particle.phase);
		position = AddFloat3(position, ScaleFloat3(noiseOffset, noiseStrength));

	}

	return position;

}

float ParticleEffectManager::EvaluateEase(ParticleEaseType easeType, float t) const{

	t = Clamp01(t);

	if (easeType == ParticleEaseType::EaseInOutSine){

		return -(std::cos(DirectX::XM_PI * t) - 1.0f) * 0.5f;

	}

	if (easeType == ParticleEaseType::EaseOutCubic){

		const float oneMinusT = 1.0f - t;
		return 1.0f - oneMinusT * oneMinusT * oneMinusT;

	}

	if (easeType == ParticleEaseType::EaseOutBack){

		const float shiftedT = t - 1.0f;
		return 1.0f + (EaseOutBackOvershoot + 1.0f) * shiftedT * shiftedT * shiftedT
			+ EaseOutBackOvershoot * shiftedT * shiftedT;

	}

	if (easeType == ParticleEaseType::EaseOutExpo){

		if (t >= 1.0f){

			return 1.0f;

		}

		return 1.0f - std::pow(2.0f, -10.0f * t);

	}

	return t;

}
