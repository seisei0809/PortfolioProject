#include "pch.h"

#include "ParticleEffectSystem.h"

#include "AssetPack.h"
#include "JsonHelpers.h"

namespace {

// Scatter Yaw Multiplierを保持する。
constexpr float ScatterYawMultiplier = 3.0f;
// Scatter Pitch Multiplierを保持する。
constexpr float ScatterPitchMultiplier = 2.0f;
// Noise XTime Scaleを保持する。
constexpr float NoiseXTimeScale = 1.7f;
// Noise YTime Scaleを保持する。
constexpr float NoiseYTimeScale = 2.3f;
// Noise ZTime Scaleを保持する。
constexpr float NoiseZTimeScale = 1.3f;
// Noise XPhase Scaleを保持する。
constexpr float NoiseXPhaseScale = 3.0f;
// Noise YPhase Scaleを保持する。
constexpr float NoiseYPhaseScale = 5.0f;
// Noise ZPhase Scaleを保持する。
constexpr float NoiseZPhaseScale = 7.0f;
// State Transition Blend Secondsを保持する。
constexpr float StateTransitionBlendSeconds = 0.2f;
// Sphere Vertical Angle Scaleを保持する。
constexpr float SphereVerticalAngleScale = 0.7f;
// Sphere Vertical Radius Scaleを保持する。
constexpr float SphereVerticalRadiusScale = 0.5f;
// Ease Out Back Overshootを保持する。
constexpr float EaseOutBackOvershoot = 1.7f;
// Direction Length Epsilonを保持する。
constexpr float DirectionLengthEpsilon = 0.0001f;
// Direction Parallel Thresholdを保持する。
constexpr float DirectionParallelThreshold = 0.99f;
// Ping Pong Period Scaleを保持する。
constexpr float PingPongPeriodScale = 2.0f;

/// <summary>
/// OrbitBasisで受け渡すDataをまとめる構造体。
/// </summary>
struct OrbitBasis {

	// axisを保持する。
	DirectX::XMFLOAT3 axis = {0.0f, 1.0f, 0.0f};
	// rightを保持する。
	DirectX::XMFLOAT3 right = {1.0f, 0.0f, 0.0f};
	// forwardを保持する。
	DirectX::XMFLOAT3 forward = {0.0f, 0.0f, 1.0f};

};

/// <summary>
/// Float3を追加する。
/// </summary>
/// <param name="a">Alpha成分</param>
/// <param name="b">青成分</param>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT3 AddFloat3(const DirectX::XMFLOAT3 &a, const DirectX::XMFLOAT3 &b) {

	return {a.x + b.x, a.y + b.y, a.z + b.z};

}

/// <summary>
/// 2つのfloat3の差Vectorを計算する。
/// </summary>
/// <param name="a">Alpha成分</param>
/// <param name="b">青成分</param>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT3 SubtractFloat3(const DirectX::XMFLOAT3 &a, const DirectX::XMFLOAT3 &b) {

	return {a.x - b.x, a.y - b.y, a.z - b.z};

}

/// <summary>
/// float3の各成分へScalarを掛ける。
/// </summary>
/// <param name="value">Material float Parameterへ設定する値</param>
/// <param name="scale">PositionまたはSizeへ適用するScale</param>
/// <returns>Scale適用後のVectorを返す。</returns>
DirectX::XMFLOAT3 ScaleFloat3(const DirectX::XMFLOAT3 &value, float scale) {

	return {value.x * scale, value.y * scale, value.z * scale};

}

/// <summary>
/// 2つのfloat3のCross Productを計算する。
/// </summary>
/// <param name="a">Alpha成分</param>
/// <param name="b">青成分</param>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT3 CrossFloat3(const DirectX::XMFLOAT3 &a, const DirectX::XMFLOAT3 &b) {

	return {a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x};

}

/// <summary>
/// 2つのfloat3のDot Productを計算する。
/// </summary>
/// <param name="a">Alpha成分</param>
/// <param name="b">青成分</param>
/// <returns>2 VectorのDot積を返す。</returns>
float DotFloat3(const DirectX::XMFLOAT3 &a, const DirectX::XMFLOAT3 &b) {

	return a.x * b.x + a.y * b.y + a.z * b.z;

}

/// <summary>
/// Float3を比較・検索に使える表記へ正規化する。
/// </summary>
/// <param name="value">Material float Parameterへ設定する値</param>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT3 NormalizeFloat3(const DirectX::XMFLOAT3 &value) {

	const float lengthSquared = DotFloat3(value, value);
	if (lengthSquared <= DirectionLengthEpsilon) {

		return {0.0f, 1.0f, 0.0f};

	}

	const float inverseLength = 1.0f / std::sqrt(lengthSquared);
	return ScaleFloat3(value, inverseLength);

}

/// <summary>
/// Orbit Particle用に軸Vectorから直交Basisを構築する。
/// </summary>
/// <param name="direction">World Spaceの正規化方向Vector</param>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
OrbitBasis MakeOrbitBasis(const DirectX::XMFLOAT3 &direction) {

	OrbitBasis basis{};
	basis.axis = NormalizeFloat3(direction);

	const DirectX::XMFLOAT3 worldUp = {0.0f, 1.0f, 0.0f};
	if (std::abs(DotFloat3(basis.axis, worldUp)) > DirectionParallelThreshold) {

		basis.right = {1.0f, 0.0f, 0.0f};
		basis.forward =
		    basis.axis.y >= 0.0f ? DirectX::XMFLOAT3{0.0f, 0.0f, 1.0f} : DirectX::XMFLOAT3{0.0f, 0.0f, -1.0f};
		return basis;

	}

	basis.right = NormalizeFloat3(CrossFloat3(worldUp, basis.axis));
	basis.forward = NormalizeFloat3(CrossFloat3(basis.axis, basis.right));
	return basis;

}

/// <summary>
/// 2つのfloat3を0〜1進行率で線形補間する。
/// </summary>
/// <param name="a">Alpha成分</param>
/// <param name="b">青成分</param>
/// <param name="t">補間またはEase計算に使う0〜1の正規化時間</param>
/// <returns>線形補間したVectorを返す。</returns>
DirectX::XMFLOAT3 LerpFloat3(const DirectX::XMFLOAT3 &a, const DirectX::XMFLOAT3 &b, float t) {

	return {a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t};

}

/// <summary>
/// 4つの制御点と0〜1進行率からCubic Bezier Positionを計算する。
/// </summary>
/// <param name="start">補間開始Transform</param>
/// <param name="control">Dear ImGuiから変更するDebug Control値</param>
/// <param name="end">補間終了Transform</param>
/// <param name="t">補間またはEase計算に使う0〜1の正規化時間</param>
/// <returns>Bezier補間したVectorを返す。</returns>
DirectX::XMFLOAT3 BezierFloat3(const DirectX::XMFLOAT3 &start, const DirectX::XMFLOAT3 &control,
                               const DirectX::XMFLOAT3 &end, float t) {

	const float oneMinusT = 1.0f - t;
	const float startWeight = oneMinusT * oneMinusT;
	const float controlWeight = 2.0f * oneMinusT * t;
	const float endWeight = t * t;

	return {start.x * startWeight + control.x * controlWeight + end.x * endWeight,
	        start.y * startWeight + control.y * controlWeight + end.y * endWeight,
	        start.z * startWeight + control.z * controlWeight + end.z * endWeight};

}

/// <summary>
/// float値を0〜1範囲へClampする。
/// </summary>
/// <param name="value">Clamp01へ適用する値</param>
/// <returns>0.0から1.0へClampした値を返す。</returns>
float Clamp01(float value) {

	return std::clamp(value, 0.0f, 1.0f);

}

/// <summary>
/// 経過時間とDurationからLoopする0〜1進行率を計算する。
/// </summary>
/// <param name="time">AnimationまたはEffectの現在時刻</param>
/// <param name="duration">AnimationまたはEffectの継続時間（秒またはSource単位）</param>
/// <returns>EvaluateLoopProgressで補間・評価した値を返す。</returns>
float EvaluateLoopProgress(float time, float duration) {

	if (duration <= 0.0f) {

		return 1.0f;

	}

	const float loopTime = std::fmod(time, duration * PingPongPeriodScale);
	if (loopTime <= duration) {

		return loopTime / duration;

	}

	return 1.0f - (loopTime - duration) / duration;

}

// phaseから粒ごとに違う向きの単位ベクトルを作る。
// spreadで粒を散らすときや、ノイズの向きを変えるときに使う
/// <summary>
/// 基準方向へRandom Scatterを加えた正規化方向Vectorを生成する。
/// </summary>
/// <param name="phase">Effect State内の正規化進行率</param>
/// <returns>生成したScatter Directionを返す。</returns>
DirectX::XMFLOAT3 MakeScatterDirection(float phase) {

	const float yaw = phase * ScatterYawMultiplier;
	const float pitch = phase * ScatterPitchMultiplier;

	return {std::cos(pitch) * std::sin(yaw), std::sin(pitch), std::cos(pitch) * std::cos(yaw)};

}

// 周波数の違うsin波を重ねて、揺らぎ用の擬似ノイズを作る。
// 乱数と違い、同じ時間と位相からは同じ値が出るので再現しやすい
/// <summary>
/// Particle Noise設定と時刻からPositionへ加えるNoise Offsetを計算する。
/// </summary>
/// <param name="time">AnimationまたはEffectの現在時刻</param>
/// <param name="phase">Effect State内の正規化進行率</param>
/// <returns>EvaluateNoiseOffsetで補間・評価した値を返す。</returns>
DirectX::XMFLOAT3 EvaluateNoiseOffset(float time, float phase) {

	return {std::sin(time * NoiseXTimeScale + phase * NoiseXPhaseScale),
	        std::sin(time * NoiseYTimeScale + phase * NoiseYPhaseScale),
	        std::sin(time * NoiseZTimeScale + phase * NoiseZPhaseScale)};

}

} // namespace

/// <summary>
/// Definition Assetを読み込む。
/// </summary>
/// <param name="effectAssetPath">Particle Effect AssetのPath</param>
/// <returns>読み込んだDefinition Assetを返す。</returns>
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
/// 対象を再生する。
/// </summary>
/// <param name="effectName">対象を識別するeffect名</param>
/// <param name="position">対象のPosition</param>
/// <returns>再生したParticle Effect InstanceのIDを返す。</returns>
int ParticleEffectManager::Play(const std::string &effectName, const DirectX::XMFLOAT3 &position) {

	m_instances.erase(std::remove_if(m_instances.begin(), m_instances.end(),
	                                 [](const ParticleEffectInstance &instance) {

		                                 return !instance.active;

	                                 }),
	                  m_instances.end());

	const auto definitionIterator = m_definitionIndices.find(effectName);
	if (definitionIterator == m_definitionIndices.end()) {

		return -1;

	}

	UINT activeInstanceCount = 0;
	for (const ParticleEffectInstance &instance : m_instances) {

		if (instance.active) {

			++activeInstanceCount;

		}

	}

	if (activeInstanceCount >= ParticleEffectMaxInstances) {

		return -1;

	}

	const ParticleEffectDefinition &definition = m_definitions[definitionIterator->second];
	if (definition.states.empty()) {

		return -1;

	}

	ParticleEffectInstance instance{};
	instance.handle = m_nextHandle++;
	instance.definition = &definition;
	instance.active = true;
	instance.position = position;
	instance.particles.resize(std::min(definition.emitter.count, ParticleEffectMaxParticlesPerInstance));

	const DirectX::XMFLOAT3 startPosition = AddFloat3(instance.position, definition.states[0].params.localPosition);
	for (UINT particleIndex = 0; particleIndex < static_cast<UINT>(instance.particles.size()); ++particleIndex) {

		ParticleUnit &particle = instance.particles[particleIndex];
		particle.index = particleIndex;
		particle.phase =
		    definition.emitter.phaseSpread
		        ? static_cast<float>(particleIndex) / static_cast<float>(instance.particles.size()) * DirectX::XM_2PI
		        : 0.0f;
		particle.scatterDirection = MakeScatterDirection(particle.phase);
		particle.baseColor = definition.render.color;
		particle.position = startPosition;
		particle.stateStartPosition = startPosition;
		// Rateの場合、粒は最初から存在せず、毎秒rate個ずつ湧く
		particle.alive = definition.emitter.spawnMode == ParticleSpawnMode::Burst;
		for (DirectX::XMFLOAT3 &trailPosition : particle.trailPositions) {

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

/// <summary>
/// Assetを再生する。
/// </summary>
/// <param name="effectAssetPath">Particle Effect AssetのPath</param>
/// <param name="position">対象のPosition</param>
/// <returns>再生したParticle Effect InstanceのIDを返す。</returns>
int ParticleEffectManager::PlayAsset(const std::filesystem::path &effectAssetPath, const DirectX::XMFLOAT3 &position) {

	return Play(LoadDefinitionAsset(effectAssetPath), position);

}

/// <summary>
/// 対象を停止する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
void ParticleEffectManager::Stop(int handle) {

	for (ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle) {

			instance.active = false;
			return;

		}

	}

}

/// <summary>
/// Instance位置からの広がりと粒の大きさへ掛ける倍率を設定する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="scale">倍率</param>
void ParticleEffectManager::SetScale(int handle, float scale) {

	for (ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle && instance.active) {

			instance.scale = scale;
			return;

		}

	}

}

/// <summary>
/// Instance位置を中心に本体とTrailを回転する角度を設定する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="rotation">X・Y・ZのEuler角、度</param>
void ParticleEffectManager::SetRotation(int handle, const DirectX::XMFLOAT3 &rotation) {

	for (ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle && instance.active) {

			// 各粒のSimulation位置を変更せず、描画へ渡す時に同じQuaternionを使う。
			DirectX::XMStoreFloat4(&instance.rotation,
			                       DirectX::XMQuaternionRotationRollPitchYaw(DirectX::XMConvertToRadians(rotation.x),
			                                                                 DirectX::XMConvertToRadians(rotation.y),
			                                                                 DirectX::XMConvertToRadians(rotation.z)));
			return;

		}

	}

}

/// <summary>
/// Instance単位の時間倍率を設定する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="timeScale">時間倍率（0で停止）</param>
void ParticleEffectManager::SetTimeScale(int handle, float timeScale) {

	for (ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle && instance.active) {

			instance.timeScale = timeScale;
			return;

		}

	}

}

/// <summary>
/// Positionを設定する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="position">対象のPosition</param>
void ParticleEffectManager::SetPosition(int handle, const DirectX::XMFLOAT3 &position) {

	for (ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle && instance.active) {

			instance.position = position;
			return;

		}

	}
	throw std::runtime_error("パーティクルエフェクトの再生インスタンスが見つかりません。");

}

/// <summary>
/// Flagを設定する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <param name="flagName">Particle State Machineへ渡すFlag名</param>
/// <param name="value">Particle Flagへ設定するbool値</param>
void ParticleEffectManager::SetFlag(int handle, const std::string &flagName, bool value) {

	for (ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle && instance.active) {

			instance.flags[flagName] = value;
			return;

		}

	}

}

/// <summary>
/// Playingかどうかを確認する。
/// </summary>
/// <param name="handle">操作対象ResourceのHandle</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool ParticleEffectManager::IsPlaying(int handle) const {

	for (const ParticleEffectInstance &instance : m_instances) {

		if (instance.handle == handle && instance.active) {

			return true;

		}

	}

	return false;

}

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void ParticleEffectManager::Update(float deltaSeconds) {

	m_drawParticles.clear();

	for (ParticleEffectInstance &instance : m_instances) {

		if (!instance.active) {

			continue;

		}

		// Instance単位の時間倍率を掛けた経過秒数で、全Timerと粒の年齢を進める。
		UpdateInstance(instance, deltaSeconds * instance.timeScale);
		if (instance.active) {

			AppendDrawParticles(instance);

		}

	}

}

/// <summary>
/// Draw Particlesを取得する。
/// </summary>
/// <returns>取得したDraw Particlesを返す。</returns>
const std::vector<ParticleDrawData> &ParticleEffectManager::GetDrawParticles() const {

	return m_drawParticles;

}

/// <summary>
/// Definition Fileを読み込む。
/// </summary>
/// <param name="filePath">対象FileのPath</param>
/// <returns>読み込んだDefinition Fileを返す。</returns>
ParticleEffectDefinition ParticleEffectManager::LoadDefinitionFile(const std::filesystem::path &filePath) const {

	const nlohmann::json json = nlohmann::json::parse(AssetStore::ReadText(filePath));

	ParticleEffectDefinition definition;
	definition.name = filePath.stem().string();
	JsonHelpers::TryReadString(json, "name", definition.name);
	JsonHelpers::TryReadBool(json, "loop", definition.loop);

	const auto emitterIterator = json.find("emitter");
	if (emitterIterator != json.end() && emitterIterator->is_object()) {

		JsonHelpers::TryReadUnsignedInt(*emitterIterator, "count", definition.emitter.count);
		JsonHelpers::TryReadBool(*emitterIterator, "phaseSpread", definition.emitter.phaseSpread);
		JsonHelpers::TryReadFloat(*emitterIterator, "phaseStep", definition.emitter.phaseStep);
		definition.emitter.count = std::clamp<UINT>(definition.emitter.count, 1, ParticleEffectMaxParticlesPerInstance);

		std::string spawnModeText;
		if (JsonHelpers::TryReadString(*emitterIterator, "spawnMode", spawnModeText)) {

			if (JsonHelpers::ToLowerString(spawnModeText) == "rate") {

				definition.emitter.spawnMode = ParticleSpawnMode::Rate;

			}

		}

		JsonHelpers::TryReadFloat(*emitterIterator, "rate", definition.emitter.rate);
		JsonHelpers::TryReadFloat(*emitterIterator, "lifetime", definition.emitter.lifetime);

	}

	const auto renderIterator = json.find("render");
	if (renderIterator != json.end() && renderIterator->is_object()) {

		JsonHelpers::TryReadFloat4(*renderIterator, "color", definition.render.color);
		JsonHelpers::TryReadString(*renderIterator, "texture", definition.render.texture);
		std::string blendText;
		if (JsonHelpers::TryReadString(*renderIterator, "blend", blendText)) {

			const std::string blendName = JsonHelpers::ToLowerString(blendText);
			if (blendName == "additive") {

				definition.render.blend = ParticleBlendMode::Additive;

			} else if (blendName == "alpha") {

				definition.render.blend = ParticleBlendMode::Alpha;

			} else {

				throw std::runtime_error("パーティクルのrender.blendの値'" + blendText +
				                         "'は使えません。additiveまたはalphaを指定してください。エフェクト: " + definition.name);

			}

		}
		JsonHelpers::TryReadFloat(*renderIterator, "headSize", definition.render.headSize);
		JsonHelpers::TryReadFloat(*renderIterator, "headBrightness", definition.render.headBrightness);
		JsonHelpers::TryReadBool(*renderIterator, "trailEnabled", definition.render.trailEnabled);
		JsonHelpers::TryReadBool(*renderIterator, "trailRibbon", definition.render.trailRibbon);
		JsonHelpers::TryReadUnsignedInt(*renderIterator, "trailSampleCount", definition.render.trailSampleCount);
		definition.render.trailSampleCount =
		    std::min(definition.render.trailSampleCount, ParticleEffectTrailSampleCount);
		JsonHelpers::TryReadFloat(*renderIterator, "trailSize", definition.render.trailSize);
		JsonHelpers::TryReadFloat(*renderIterator, "trailBrightness", definition.render.trailBrightness);

	}

	const auto statesIterator = json.find("states");
	if (statesIterator == json.end() || !statesIterator->is_array()) {

		return definition;

	}

	for (const nlohmann::json &stateJson : *statesIterator) {

		if (!stateJson.is_object()) {

			continue;

		}

		ParticleEffectState state;
		JsonHelpers::TryReadString(stateJson, "name", state.name);

		std::string motionTypeText;
		if (JsonHelpers::TryReadString(stateJson, "motion", motionTypeText)) {

			state.motionType = ParseMotionType(motionTypeText);

		}

		std::string easeTypeText;
		if (JsonHelpers::TryReadString(stateJson, "ease", easeTypeText)) {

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
		if (transitionsIterator != stateJson.end() && transitionsIterator->is_array()) {

			for (const nlohmann::json &transitionJson : *transitionsIterator) {

				if (!transitionJson.is_object()) {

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

/// <summary>
/// Motion Typeを文字列またはJSON値から解析する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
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
/// <param name="text">設定または変換する文字列</param>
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
/// State Linksを設定値や登録情報から解決する。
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

/// <summary>
/// Stateへ遷移し、必要なRuntime状態を設定する。
/// </summary>
/// <param name="instance">更新または描画対象のRuntime Instance</param>
/// <param name="stateIndex">stateの0始まりIndex</param>
void ParticleEffectManager::EnterState(ParticleEffectInstance &instance, int stateIndex) {

	if (instance.definition == nullptr || stateIndex < 0 ||
	    stateIndex >= static_cast<int>(instance.definition->states.size())) {

		instance.active = false;
		return;

	}

	// 遷移元Stateのノイズ量を保存し、次のStateのノイズ量へなめらかにつなぐ
	instance.stateStartNoiseStrength = instance.definition->states[instance.currentStateIndex].params.noiseStrength;

	instance.currentStateIndex = stateIndex;
	instance.stateTime = 0.0f;

	for (ParticleUnit &particle : instance.particles) {

		particle.stateStartPosition = particle.position;

	}

}

/// <summary>
/// Effect定義からParticleの初期位置、速度、寿命、色などを生成する。
/// </summary>
/// <param name="instance">更新または描画対象のRuntime Instance</param>
/// <param name="particle">更新対象Particle Instance</param>
void ParticleEffectManager::SpawnParticle(ParticleEffectInstance &instance, ParticleUnit &particle) const {

	particle.alive = true;
	particle.age = 0.0f;

	// Rate生成では、JSONで指定したphaseStepぶん湧くたびに位相を進める。
	// 角度差をEffectごとに変えると、螺旋の腕数や散らばり方を調整できる
	particle.phase = static_cast<float>(instance.spawnCounter) * instance.definition->emitter.phaseStep;
	particle.scatterDirection = MakeScatterDirection(particle.phase);
	++instance.spawnCounter;

	// 湧いた瞬間の位置を軌道上の開始点（age = 0）にする
	const ParticleEffectState &state = instance.definition->states[instance.currentStateIndex];
	particle.position = EvaluateParticlePosition(instance, particle, state);
	particle.stateStartPosition = particle.position;

	// 前の粒のTrailが残らないように、履歴を湧いた位置で埋める
	for (DirectX::XMFLOAT3 &trailPosition : particle.trailPositions) {

		trailPosition = particle.position;

	}

}

/// <summary>
/// Spawnを更新する。
/// </summary>
/// <param name="instance">更新または描画対象のRuntime Instance</param>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void ParticleEffectManager::UpdateSpawn(ParticleEffectInstance &instance, float deltaSeconds) const {

	const ParticleEmitterSettings &emitter = instance.definition->emitter;
	if (emitter.spawnMode != ParticleSpawnMode::Rate || emitter.rate <= 0.0f) {

		return;

	}

	instance.spawnTimer += deltaSeconds;
	const float spawnInterval = 1.0f / emitter.rate;
	while (instance.spawnTimer >= spawnInterval) {

		instance.spawnTimer -= spawnInterval;

		// 死んでいる粒を1つ探して湧き直す。空きがなければ今回は湧かない
		for (ParticleUnit &particle : instance.particles) {

			if (!particle.alive) {

				SpawnParticle(instance, particle);
				break;

			}

		}

	}

}

/// <summary>
/// Instanceを更新する。
/// </summary>
/// <param name="instance">更新または描画対象のRuntime Instance</param>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void ParticleEffectManager::UpdateInstance(ParticleEffectInstance &instance, float deltaSeconds) {

	if (instance.definition == nullptr || instance.definition->states.empty()) {

		instance.active = false;
		return;

	}

	instance.stateTime += deltaSeconds;
	instance.effectTime += deltaSeconds;
	instance.trailTimer += deltaSeconds;

	const ParticleEffectState &state = instance.definition->states[instance.currentStateIndex];
	for (const ParticleStateTransition &transition : state.transitions) {

		const auto flagIterator = instance.flags.find(transition.flagName);
		if (flagIterator != instance.flags.end() && flagIterator->second && transition.nextStateIndex >= 0) {

			EnterState(instance, transition.nextStateIndex);
			instance.flags[transition.flagName] = false;
			UpdateInstanceParticles(instance, 0.0f);
			return;

		}

	}

	// staggerを使うStateは、最後の粒が動き終わるまでStateを終わらせない
	const float staggerTotal =
	    instance.particles.empty() ? 0.0f : state.params.stagger * static_cast<float>(instance.particles.size() - 1);
	if (!state.loop && state.duration > 0.0f && instance.stateTime >= state.duration + staggerTotal) {

		if (state.nextStateIndex >= 0) {

			EnterState(instance, state.nextStateIndex);

		} else if (instance.definition->loop) {

			EnterState(instance, 0);

		} else {

			instance.active = false;
			return;

		}

	}

	UpdateSpawn(instance, deltaSeconds);
	UpdateInstanceParticles(instance, deltaSeconds);
	while (instance.trailTimer >= ParticleEffectTrailSampleInterval) {

		UpdateTrail(instance);
		instance.trailTimer -= ParticleEffectTrailSampleInterval;

	}

}

/// <summary>
/// Instance Particlesを更新する。
/// </summary>
/// <param name="instance">更新または描画対象のRuntime Instance</param>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void ParticleEffectManager::UpdateInstanceParticles(ParticleEffectInstance &instance, float deltaSeconds) {

	if (instance.definition == nullptr) {

		return;

	}

	const ParticleEmitterSettings &emitter = instance.definition->emitter;
	const ParticleEffectState &state = instance.definition->states[instance.currentStateIndex];
	for (ParticleUnit &particle : instance.particles) {

		if (!particle.alive) {

			continue;

		}

		// Rateの粒は自分の年齢を持ち、寿命が尽きたら消える
		if (emitter.spawnMode == ParticleSpawnMode::Rate) {

			particle.age += deltaSeconds;
			if (particle.age >= emitter.lifetime) {

				particle.alive = false;
				continue;

			}

		}

		particle.position = EvaluateParticlePosition(instance, particle, state);

	}

}

/// <summary>
/// Trailを更新する。
/// </summary>
/// <param name="instance">更新または描画対象のRuntime Instance</param>
void ParticleEffectManager::UpdateTrail(ParticleEffectInstance &instance) {

	for (ParticleUnit &particle : instance.particles) {

		if (!particle.alive) {

			continue;

		}

		for (UINT trailIndex = ParticleEffectTrailSampleCount - 1; trailIndex > 0; --trailIndex) {

			particle.trailPositions[trailIndex] = particle.trailPositions[trailIndex - 1];

		}

		particle.trailPositions[0] = particle.position;

	}

}

/// <summary>
/// Draw Particlesを追加する。
/// </summary>
/// <param name="instance">更新または描画対象のRuntime Instance</param>
void ParticleEffectManager::AppendDrawParticles(const ParticleEffectInstance &instance) {

	if (instance.definition == nullptr) {

		return;

	}

	const ParticleEmitterSettings &emitter = instance.definition->emitter;
	const ParticleEffectState &state = instance.definition->states[instance.currentStateIndex];
	// 次へ遷移せず再生を終えるStateだけ、終了までに本体とTrailをフェードする。
	// 循環するEffectや途中のStateには掛けず、溜め・再集合の明るさを保つ。
	const bool fadesOnFinish =
	    !instance.definition->loop && !state.loop && state.duration > 0.0f && state.nextStateIndex < 0;
	const DirectX::XMVECTOR origin = DirectX::XMLoadFloat3(&instance.position);
	const DirectX::XMVECTOR rotation = DirectX::XMLoadFloat4(&instance.rotation);
	const bool hasRotation = instance.rotation.x != 0.0f || instance.rotation.y != 0.0f ||
	                         instance.rotation.z != 0.0f || instance.rotation.w != 1.0f;
	for (const ParticleUnit &particle : instance.particles) {

		if (!particle.alive) {

			continue;

		}

		// 寿命持ちの粒は、消える瞬間にパッと消えないよう、寿命に向かって明るさを線形に落とす
		float lifeFade = 1.0f;
		if (emitter.spawnMode == ParticleSpawnMode::Rate && emitter.lifetime > 0.0f) {

			lifeFade = 1.0f - Clamp01(particle.age / emitter.lifetime);

		}
		if (fadesOnFinish) {

			// staggerで遅れて動く粒は、その粒自身の開始時刻からフェードを進める。
			const float particleStateTime =
			    instance.stateTime - state.params.stagger * static_cast<float>(particle.index);
			lifeFade *= 1.0f - Clamp01(particleStateTime / state.duration);

		}

		ParticleDrawData drawData;
		drawData.position = particle.position;
		drawData.baseColor = particle.baseColor;
		drawData.texture = instance.definition->render.texture;
		drawData.blend = instance.definition->render.blend;
		drawData.trailPositions = particle.trailPositions;
		// 角度を指定したInstanceだけ、本体と全Trailを同じ原点で回す。履歴へ累積しない。
		if (hasRotation) {

			DirectX::XMStoreFloat3(
			    &drawData.position,
			    DirectX::XMVectorAdd(
			        origin,
			        DirectX::XMVector3Rotate(
			            DirectX::XMVectorSubtract(DirectX::XMLoadFloat3(&particle.position), origin), rotation)));
			for (DirectX::XMFLOAT3 &sample : drawData.trailPositions) {

				DirectX::XMStoreFloat3(
				    &sample,
				    DirectX::XMVectorAdd(
				        origin, DirectX::XMVector3Rotate(
				                    DirectX::XMVectorSubtract(DirectX::XMLoadFloat3(&sample), origin), rotation)));

			}

		}
		drawData.headSize = instance.definition->render.headSize * instance.scale;
		drawData.headBrightness = instance.definition->render.headBrightness * lifeFade;
		drawData.trailEnabled = instance.definition->render.trailEnabled;
		drawData.trailRibbon = instance.definition->render.trailRibbon;
		drawData.trailSampleCount = instance.definition->render.trailSampleCount;
		drawData.trailSize = instance.definition->render.trailSize * instance.scale;
		drawData.trailBrightness = instance.definition->render.trailBrightness * lifeFade;
		m_drawParticles.push_back(drawData);

	}

}

/// <summary>
/// ParticleのSpawn状態と経過時間から現在World Positionを計算する。
/// </summary>
/// <param name="instance">更新または描画対象のRuntime Instance</param>
/// <param name="particle">更新対象Particle Instance</param>
/// <param name="state">現在または遷移先のRuntime State</param>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT3 ParticleEffectManager::EvaluateParticlePosition(const ParticleEffectInstance &instance,
                                                                  const ParticleUnit &particle,
                                                                  const ParticleEffectState &state) const {

	const ParticleMotionParams &params = state.params;
	const ParticleEmitterSettings &emitter = instance.definition->emitter;
	const bool isRateMode = emitter.spawnMode == ParticleSpawnMode::Rate;

	// Rateの粒は、Stateの時間ではなく自分の年齢で動く。
	// Burstの粒は、staggerが指定されていると粒番号ぶんだけ動き出しが遅れる
	const float particleTime =
	    isRateMode ? particle.age
	               : std::max(instance.stateTime - params.stagger * static_cast<float>(particle.index), 0.0f);
	const float motionDuration = isRateMode ? emitter.lifetime : state.duration;
	const float durationT = state.loop && !isRateMode
	                            ? EvaluateLoopProgress(particleTime, motionDuration)
	                            : (motionDuration > 0.0f ? Clamp01(particleTime / motionDuration) : 1.0f);
	const float easedT = EvaluateEase(state.easeType, durationT);
	const DirectX::XMFLOAT3 basePosition = AddFloat3(instance.position, params.localPosition);
	const float angleTime = state.loop && !isRateMode ? instance.effectTime : particleTime;
	const float angle = angleTime * params.angularSpeed + particle.phase;

	// spreadは、全粒が同じ点へ集まらないように、粒ごとの向きへ散らす距離
	const DirectX::XMFLOAT3 scatterOffset = ScaleFloat3(particle.scatterDirection, params.spread);

	// Rateの粒は湧いた瞬間から自分の軌道上にいるため、開始位置からの補間は使わない（blendT = 1）。
	// Burstの粒は、State切り替え時の開始位置から目標位置へ補間する
	const float blendT =
	    isRateMode ? 1.0f : (state.duration > 0.0f ? easedT : Clamp01(particleTime / StateTransitionBlendSeconds));

	DirectX::XMFLOAT3 position;
	if (state.motionType == ParticleMotionType::Bezier) {

		const DirectX::XMFLOAT3 start = particle.stateStartPosition;
		const DirectX::XMFLOAT3 end = AddFloat3(basePosition, scatterOffset);
		const DirectX::XMFLOAT3 midpoint = ScaleFloat3(AddFloat3(start, end), 0.5f);
		const DirectX::XMFLOAT3 control = AddFloat3(midpoint, params.controlOffset);
		position = BezierFloat3(start, control, end, easedT);

	} else {

		DirectX::XMFLOAT3 targetPosition = basePosition;
		if (state.motionType == ParticleMotionType::Orbit) {

			const float radius = params.radius + (params.radiusTo - params.radius) * easedT;
			const float height = params.heightFrom + (params.heightTo - params.heightFrom) * easedT;
			const OrbitBasis basis = MakeOrbitBasis(params.direction);
			const DirectX::XMFLOAT3 radialOffset = AddFloat3(ScaleFloat3(basis.right, std::sin(angle) * radius),
			                                                 ScaleFloat3(basis.forward, std::cos(angle) * radius));
			const DirectX::XMFLOAT3 axisOffset = ScaleFloat3(basis.axis, height);
			targetPosition = AddFloat3(basePosition, AddFloat3(radialOffset, axisOffset));

		} else if (state.motionType == ParticleMotionType::Sphere) {

			targetPosition = AddFloat3(basePosition, {std::sin(angle) * params.radius,
			                                          std::sin(angle * SphereVerticalAngleScale + particle.phase) *
			                                              params.radius * SphereVerticalRadiusScale,
			                                          std::cos(angle) * params.radius});

		}

		targetPosition = AddFloat3(targetPosition, scatterOffset);
		position = LerpFloat3(particle.stateStartPosition, targetPosition, blendT);

	}

	// ノイズは前Stateの強さから現在Stateの強さへ補間し、State切り替えで揺らぎが急変しないようにする。
	// 揺らぎ自体はeffectTime基準なので、Stateをまたいでも波が途切れない
	const float noiseStrength =
	    instance.stateStartNoiseStrength + (params.noiseStrength - instance.stateStartNoiseStrength) * blendT;
	if (noiseStrength > 0.0f) {

		const DirectX::XMFLOAT3 noiseOffset =
		    EvaluateNoiseOffset(instance.effectTime * params.noiseSpeed, particle.phase);
		position = AddFloat3(position, ScaleFloat3(noiseOffset, noiseStrength));

	}

	// Instance位置を中心に広がりを拡大・縮小する。Trailは位置の履歴なので同じ倍率で広がる。
	if (instance.scale != 1.0f) {

		const DirectX::XMFLOAT3 offset = {position.x - instance.position.x, position.y - instance.position.y,
		                                  position.z - instance.position.z};
		position = AddFloat3(instance.position, ScaleFloat3(offset, instance.scale));

	}

	return position;

}

/// <summary>
/// 0〜1の正規化進行率へ指定Ease Curveを適用する。
/// </summary>
/// <param name="easeType">Particle補間に使用するEase種別</param>
/// <param name="t">補間またはEase計算に使う0〜1の正規化時間</param>
/// <returns>EvaluateEaseで補間・評価した値を返す。</returns>
float ParticleEffectManager::EvaluateEase(ParticleEaseType easeType, float t) const {

	t = Clamp01(t);

	if (easeType == ParticleEaseType::EaseInOutSine) {

		return -(std::cos(DirectX::XM_PI * t) - 1.0f) * 0.5f;

	}

	if (easeType == ParticleEaseType::EaseOutCubic) {

		const float oneMinusT = 1.0f - t;
		return 1.0f - oneMinusT * oneMinusT * oneMinusT;

	}

	if (easeType == ParticleEaseType::EaseOutBack) {

		const float shiftedT = t - 1.0f;
		return 1.0f + (EaseOutBackOvershoot + 1.0f) * shiftedT * shiftedT * shiftedT +
		       EaseOutBackOvershoot * shiftedT * shiftedT;

	}

	if (easeType == ParticleEaseType::EaseOutExpo) {

		if (t >= 1.0f) {

			return 1.0f;

		}

		return 1.0f - std::pow(2.0f, -10.0f * t);

	}

	return t;

}
