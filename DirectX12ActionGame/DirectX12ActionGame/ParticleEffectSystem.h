#pragma once

constexpr UINT ParticleEffectMaxInstances = 8;
constexpr UINT ParticleEffectMaxParticlesPerInstance = 32;
constexpr UINT ParticleEffectTrailSampleCount = 18;
constexpr float ParticleEffectTrailSampleInterval = 1.0f / 60.0f;

enum class ParticleSpawnMode{

	// Effect開始時に全粒を出し、Effectと同じ寿命で生き続ける
	Burst,
	// 毎秒rate個ずつ湧き、粒ごとのlifetimeが尽きたら消える
	Rate

};

enum class ParticleMotionType{

	Stationary,
	Relative,
	Orbit,
	Sphere,
	Bezier

};

enum class ParticleEaseType{

	Linear,
	EaseInOutSine,
	EaseOutCubic,
	EaseOutBack,
	EaseOutExpo

};

struct ParticleMotionParams{

	DirectX::XMFLOAT3 localPosition = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 controlOffset = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 direction = { 0.0f, 1.0f, 0.0f };
	float radius = 1.0f;
	float radiusTo = 1.0f;
	float heightFrom = 0.0f;
	float heightTo = 0.0f;
	float angularSpeed = 1.0f;
	float noiseStrength = 0.0f;
	float noiseSpeed = 1.0f;
	float spread = 0.0f;
	float stagger = 0.0f;

};

struct ParticleStateTransition{

	std::string flagName;
	std::string nextStateName;
	int nextStateIndex = -1;

};

struct ParticleEffectState{

	std::string name;
	ParticleMotionType motionType = ParticleMotionType::Stationary;
	ParticleEaseType easeType = ParticleEaseType::Linear;
	float duration = 0.0f;
	bool loop = false;
	std::string nextStateName;
	int nextStateIndex = -1;
	std::vector<ParticleStateTransition> transitions;
	ParticleMotionParams params;

};

struct ParticleEmitterSettings{

	UINT count = 12;
	bool phaseSpread = true;
	float phaseStep = 2.4f;
	ParticleSpawnMode spawnMode = ParticleSpawnMode::Burst;
	float rate = 8.0f;
	float lifetime = 2.0f;

};

struct ParticleRenderSettings{

	DirectX::XMFLOAT4 color = { 1.0f, 1.0f, 1.0f, 1.0f };
	std::string texture;
	float headSize = 0.16f;
	float headBrightness = 7.0f;
	bool trailEnabled = true;
	UINT trailSampleCount = ParticleEffectTrailSampleCount;
	float trailSize = 0.11f;
	float trailBrightness = 3.5f;

};

struct ParticleEffectDefinition{

	std::string name;
	bool loop = false;
	DirectX::XMFLOAT3 position = { 0.0f, 0.0f, 0.0f };
	ParticleEmitterSettings emitter;
	ParticleRenderSettings render;
	std::vector<ParticleEffectState> states;

};

struct ParticleUnit{

	UINT index = 0;
	bool alive = true;
	float age = 0.0f;
	DirectX::XMFLOAT3 position = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 stateStartPosition = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 scatterDirection = { 0.0f, 1.0f, 0.0f };
	DirectX::XMFLOAT4 baseColor = { 1.0f, 1.0f, 1.0f, 1.0f };
	std::array<DirectX::XMFLOAT3, ParticleEffectTrailSampleCount> trailPositions{};
	float phase = 0.0f;

};

struct ParticleEffectInstance{

	int handle = -1;
	const ParticleEffectDefinition* definition = nullptr;
	int currentStateIndex = 0;
	float stateTime = 0.0f;
	float effectTime = 0.0f;
	float trailTimer = 0.0f;
	float spawnTimer = 0.0f;
	UINT spawnCounter = 0;
	bool active = false;
	DirectX::XMFLOAT3 position = { 0.0f, 0.0f, 0.0f };
	float stateStartNoiseStrength = 0.0f;
	std::unordered_map<std::string, bool> flags;
	std::vector<ParticleUnit> particles;

};

struct ParticleDrawData{

	DirectX::XMFLOAT3 position = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT4 baseColor = { 1.0f, 1.0f, 1.0f, 1.0f };
	std::string texture;
	std::array<DirectX::XMFLOAT3, ParticleEffectTrailSampleCount> trailPositions{};
	float headSize = 0.16f;
	float headBrightness = 7.0f;
	bool trailEnabled = true;
	UINT trailSampleCount = ParticleEffectTrailSampleCount;
	float trailSize = 0.11f;
	float trailBrightness = 3.5f;

};

class ParticleEffectManager{

public:
	void LoadDefinitions(const std::filesystem::path& directoryPath);

	const std::vector<std::string>& GetAutoPlayEffectNames() const;

	int Play(const std::string& effectName);

	int Play(const std::string& effectName, const DirectX::XMFLOAT3& position);

	void Stop(int handle);

	void SetFlag(int handle, const std::string& flagName, bool value);

	bool IsPlaying(int handle) const;

	void Update(float deltaSeconds);

	const std::vector<ParticleDrawData>& GetDrawParticles() const;

private:
	ParticleEffectDefinition LoadDefinitionFile(const std::filesystem::path& filePath) const;

	ParticleMotionType ParseMotionType(const std::string& text) const;

	ParticleEaseType ParseEaseType(const std::string& text) const;

	void ResolveStateLinks(ParticleEffectDefinition& definition) const;

	void EnterState(ParticleEffectInstance& instance, int stateIndex);

	void SpawnParticle(ParticleEffectInstance& instance, ParticleUnit& particle) const;

	void UpdateSpawn(ParticleEffectInstance& instance, float deltaSeconds) const;

	void UpdateInstance(ParticleEffectInstance& instance, float deltaSeconds);

	void UpdateInstanceParticles(ParticleEffectInstance& instance, float deltaSeconds);

	void UpdateTrail(ParticleEffectInstance& instance);

	void AppendDrawParticles(const ParticleEffectInstance& instance);

	DirectX::XMFLOAT3 EvaluateParticlePosition(
		const ParticleEffectInstance& instance,
		const ParticleUnit& particle,
		const ParticleEffectState& state) const;

	float EvaluateEase(ParticleEaseType easeType, float t) const;

	std::vector<ParticleEffectDefinition> m_definitions;
	std::unordered_map<std::string, size_t> m_definitionIndices;
	std::vector<std::string> m_autoPlayEffectNames;
	std::vector<ParticleEffectInstance> m_instances;
	std::vector<ParticleDrawData> m_drawParticles;
	int m_nextHandle = 1;

};
