#pragma once

// 同時に再生できるParticle Effect Instance最大数。
constexpr UINT ParticleEffectMaxInstances = 128;
// 1Effect Instanceが保持できるParticle最大数。
constexpr UINT ParticleEffectMaxParticlesPerInstance = 128;
// 1Frameで描画するParticle最大数。全Instanceの合計で、超えた分は描画しない。
constexpr UINT ParticleEffectMaxDrawParticles = 4096;
// 1Particleへ保持するTrail履歴Sample数。
constexpr UINT ParticleEffectTrailSampleCount = 18;
// Trail履歴を追加する時間間隔。
constexpr float ParticleEffectTrailSampleInterval = 1.0f / 60.0f;

/// <summary>
/// ParticleSpawnModeで使用する列挙値を定義する。
/// </summary>
enum class ParticleSpawnMode {

	// Effect開始時に全粒を出し、Effectと同じ寿命で生き続ける
	Burst,
	// 毎秒rate個ずつ湧き、粒ごとのlifetimeが尽きたら消える
	Rate

};

/// <summary>
/// 粒の合成方法を定義する。Effect JSONの render.blend で選ぶ。
/// </summary>
enum class ParticleBlendMode {

	// 加算合成。背景へ光を足す（既定）。黒は描けない
	Additive,
	// 通常のアルファ合成。背景を (1 - alpha) 倍して粒の色を重ねる。加算の粒をすべて描いた後に描く
	Alpha

};

/// <summary>
/// ParticleMotionTypeで使用する列挙値を定義する。
/// </summary>
enum class ParticleMotionType {

	Stationary,
	Relative,
	Orbit,
	Sphere,
	Bezier

};

/// <summary>
/// ParticleEaseTypeで使用する列挙値を定義する。
/// </summary>
enum class ParticleEaseType {

	Linear,
	EaseInOutSine,
	EaseOutCubic,
	EaseOutBack,
	EaseOutExpo

};

/// <summary>
/// ParticleMotionParamsで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleMotionParams {

	// Local Positionを保持する。
	DirectX::XMFLOAT3 localPosition = {0.0f, 0.0f, 0.0f};
	// Control Offsetを保持する。
	DirectX::XMFLOAT3 controlOffset = {0.0f, 0.0f, 0.0f};
	// Directionを保持する。
	DirectX::XMFLOAT3 direction = {0.0f, 1.0f, 0.0f};
	// Radiusを保持する。
	float radius = 1.0f;
	// Radius Toを保持する。
	float radiusTo = 1.0f;
	// Height Fromを保持する。
	float heightFrom = 0.0f;
	// Height Toを保持する。
	float heightTo = 0.0f;
	// Angular Speedを保持する。
	float angularSpeed = 1.0f;
	// Noise Strengthを保持する。
	float noiseStrength = 0.0f;
	// Noise Speedを保持する。
	float noiseSpeed = 1.0f;
	// Spreadを保持する。
	float spread = 0.0f;
	// Staggerを保持する。
	float stagger = 0.0f;

};

/// <summary>
/// ParticleStateTransitionで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleStateTransition {

	// Flag Nameを保持する。
	std::string flagName;
	// Next State Nameを保持する。
	std::string nextStateName;
	// Next State Indexを保持する。
	int nextStateIndex = -1;

};

/// <summary>
/// ParticleEffectStateで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleEffectState {

	// Nameを保持する。
	std::string name;
	// Motion Typeを保持する。
	ParticleMotionType motionType = ParticleMotionType::Stationary;
	// Ease Typeを保持する。
	ParticleEaseType easeType = ParticleEaseType::Linear;
	// Durationを保持する。
	float duration = 0.0f;
	// Loopかどうかを保持する。
	bool loop = false;
	// Next State Nameを保持する。
	std::string nextStateName;
	// Next State Indexを保持する。
	int nextStateIndex = -1;
	// Transitionsを保持する。
	std::vector<ParticleStateTransition> transitions;
	// Paramsを保持する。
	ParticleMotionParams params;

};

/// <summary>
/// ParticleEmitterSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleEmitterSettings {

	// Countを保持する。
	UINT count = 12;
	// Phase Spreadかどうかを保持する。
	bool phaseSpread = true;
	// Phase Stepを保持する。
	float phaseStep = 2.4f;
	// Spawn Modeを保持する。
	ParticleSpawnMode spawnMode = ParticleSpawnMode::Burst;
	// Rateを保持する。
	float rate = 8.0f;
	// 生存時間を保持する。
	float lifetime = 2.0f;

};

/// <summary>
/// ParticleRenderSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleRenderSettings {

	// Colorを保持する。
	DirectX::XMFLOAT4 color = {1.0f, 1.0f, 1.0f, 1.0f};
	// Textureを保持する。
	std::string texture;
	// 粒の合成方法を保持する。
	ParticleBlendMode blend = ParticleBlendMode::Additive;
	// Head Sizeを保持する。
	float headSize = 0.16f;
	// Head Brightnessを保持する。
	float headBrightness = 7.0f;
	// Trail Enabledかどうかを保持する。
	bool trailEnabled = true;
	// Trail履歴を粒の列ではなく連続した帯として描くかを保持する。
	bool trailRibbon = false;
	// Trail Sample Countを保持する。
	UINT trailSampleCount = ParticleEffectTrailSampleCount;
	// Trail Sizeを保持する。
	float trailSize = 0.11f;
	// Trail Brightnessを保持する。
	float trailBrightness = 3.5f;

};

/// <summary>
/// ParticleEffectDefinitionで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleEffectDefinition {

	// Nameを保持する。
	std::string name;
	// Loopかどうかを保持する。
	bool loop = false;
	// Positionを保持する。
	DirectX::XMFLOAT3 position = {0.0f, 0.0f, 0.0f};
	// Emitterを保持する。
	ParticleEmitterSettings emitter;
	// Renderを保持する。
	ParticleRenderSettings render;
	// Statesを保持する。
	std::vector<ParticleEffectState> states;

};

/// <summary>
/// ParticleUnitで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleUnit {

	// Indexを保持する。
	UINT index = 0;
	// Aliveかどうかを保持する。
	bool alive = true;
	// Ageを保持する。
	float age = 0.0f;
	// Positionを保持する。
	DirectX::XMFLOAT3 position = {0.0f, 0.0f, 0.0f};
	// State Start Positionを保持する。
	DirectX::XMFLOAT3 stateStartPosition = {0.0f, 0.0f, 0.0f};
	// Scatter Directionを保持する。
	DirectX::XMFLOAT3 scatterDirection = {0.0f, 1.0f, 0.0f};
	// Base Colorを保持する。
	DirectX::XMFLOAT4 baseColor = {1.0f, 1.0f, 1.0f, 1.0f};
	// Trail Positionsを保持する。
	std::array<DirectX::XMFLOAT3, ParticleEffectTrailSampleCount> trailPositions{};
	// Phaseを保持する。
	float phase = 0.0f;

};

/// <summary>
/// ParticleEffectInstanceで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleEffectInstance {

	// Handleを保持する。
	int handle = -1;
	// Definitionを保持する。
	const ParticleEffectDefinition *definition = nullptr;
	// Current State Indexを保持する。
	int currentStateIndex = 0;
	// State Timeを保持する。
	float stateTime = 0.0f;
	// Effect Timeを保持する。
	float effectTime = 0.0f;
	// Trail Timerを保持する。
	float trailTimer = 0.0f;
	// Spawn Timerを保持する。
	float spawnTimer = 0.0f;
	// Spawn Counterを保持する。
	UINT spawnCounter = 0;
	// Activeかどうかを保持する。
	bool active = false;
	// Positionを保持する。
	DirectX::XMFLOAT3 position = {0.0f, 0.0f, 0.0f};
	// Instance位置からの広がりと粒の大きさへ掛ける倍率を保持する。
	float scale = 1.0f;
	// Instance位置を中心に本体とTrailを回転するQuaternionを保持する。
	DirectX::XMFLOAT4 rotation = {0.0f, 0.0f, 0.0f, 1.0f};
	// Instance単位の時間倍率(0で停止、1で通常速度)を保持する。
	float timeScale = 1.0f;
	// State Start Noise Strengthを保持する。
	float stateStartNoiseStrength = 0.0f;
	// Flagsかどうかを保持する。
	std::unordered_map<std::string, bool> flags;
	// Particlesを保持する。
	std::vector<ParticleUnit> particles;

};

/// <summary>
/// ParticleDrawDataで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleDrawData {

	// Positionを保持する。
	DirectX::XMFLOAT3 position = {0.0f, 0.0f, 0.0f};
	// Base Colorを保持する。
	DirectX::XMFLOAT4 baseColor = {1.0f, 1.0f, 1.0f, 1.0f};
	// Textureを保持する。
	std::string texture;
	// 粒の合成方法を保持する。
	ParticleBlendMode blend = ParticleBlendMode::Additive;
	// Trail Positionsを保持する。
	std::array<DirectX::XMFLOAT3, ParticleEffectTrailSampleCount> trailPositions{};
	// Head Sizeを保持する。
	float headSize = 0.16f;
	// Head Brightnessを保持する。
	float headBrightness = 7.0f;
	// Trail Enabledかどうかを保持する。
	bool trailEnabled = true;
	// Trail履歴を連続した帯として描くかを保持する。
	bool trailRibbon = false;
	// Trail Sample Countを保持する。
	UINT trailSampleCount = ParticleEffectTrailSampleCount;
	// Trail Sizeを保持する。
	float trailSize = 0.11f;
	// Trail Brightnessを保持する。
	float trailBrightness = 3.5f;

};

/// <summary>
/// ParticleEffectManagerが担当するResource一覧とLifecycleを一元管理する。
/// </summary>
class ParticleEffectManager {
public:
	/// <summary>
	/// Definition Assetを読み込む。
	/// </summary>
	/// <param name="effectAssetPath">Particle Effect AssetのPath</param>
	/// <returns>読み込んだDefinition Assetを返す。</returns>
	std::string LoadDefinitionAsset(const std::filesystem::path &effectAssetPath);
	/// <summary>
	/// 対象を再生する。
	/// </summary>
	/// <param name="effectName">対象を識別するeffect名</param>
	/// <param name="position">対象のPosition</param>
	/// <returns>再生したParticle Effect InstanceのIDを返す。</returns>
	int Play(const std::string &effectName, const DirectX::XMFLOAT3 &position);
	/// <summary>
	/// Assetを再生する。
	/// </summary>
	/// <param name="effectAssetPath">Particle Effect AssetのPath</param>
	/// <param name="position">対象のPosition</param>
	/// <returns>再生したParticle Effect InstanceのIDを返す。</returns>
	int PlayAsset(const std::filesystem::path &effectAssetPath, const DirectX::XMFLOAT3 &position);
	/// <summary>
	/// 対象を停止する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	void Stop(int handle);
	/// <summary>
	/// Positionを設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="position">対象のPosition</param>
	void SetPosition(int handle, const DirectX::XMFLOAT3 &position);
	/// <summary>
	/// Instance位置からの広がりと粒の大きさへ掛ける倍率を設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="scale">倍率</param>
	void SetScale(int handle, float scale);
	/// <summary>
	/// Instance位置を中心に本体とTrailを回転する角度を設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="rotation">X・Y・ZのEuler角、度</param>
	void SetRotation(int handle, const DirectX::XMFLOAT3 &rotation);
	/// <summary>
	/// Instance単位の時間倍率を設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="timeScale">時間倍率（0で停止）</param>
	void SetTimeScale(int handle, float timeScale);
	/// <summary>
	/// Flagを設定する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <param name="flagName">Particle State Machineへ渡すFlag名</param>
	/// <param name="value">Particle Flagへ設定するbool値</param>
	void SetFlag(int handle, const std::string &flagName, bool value);
	/// <summary>
	/// Playingかどうかを確認する。
	/// </summary>
	/// <param name="handle">操作対象ResourceのHandle</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsPlaying(int handle) const;
	/// <summary>
	/// 1Frame分の状態を更新する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void Update(float deltaSeconds);
	/// <summary>
	/// Draw Particlesを取得する。
	/// </summary>
	/// <returns>取得したDraw Particlesを返す。</returns>
	const std::vector<ParticleDrawData> &GetDrawParticles() const;

private:
	/// <summary>
	/// Definition Fileを読み込む。
	/// </summary>
	/// <param name="filePath">対象FileのPath</param>
	/// <returns>読み込んだDefinition Fileを返す。</returns>
	ParticleEffectDefinition LoadDefinitionFile(const std::filesystem::path &filePath) const;
	/// <summary>
	/// Motion Typeを文字列またはJSON値から解析する。
	/// </summary>
	/// <param name="text">設定または変換する文字列</param>
	/// <returns>解析したMotion Typeを返す。</returns>
	ParticleMotionType ParseMotionType(const std::string &text) const;
	/// <summary>
	/// Ease Typeを文字列またはJSON値から解析する。
	/// </summary>
	/// <param name="text">設定または変換する文字列</param>
	/// <returns>解析したEase Typeを返す。</returns>
	ParticleEaseType ParseEaseType(const std::string &text) const;
	/// <summary>
	/// State Linksを設定値や登録情報から解決する。
	/// </summary>
	/// <param name="definition">再生Instanceが参照するParticle Effect定義</param>
	void ResolveStateLinks(ParticleEffectDefinition &definition) const;
	/// <summary>
	/// Stateへ遷移し、必要なRuntime状態を設定する。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	/// <param name="stateIndex">stateの0始まりIndex</param>
	void EnterState(ParticleEffectInstance &instance, int stateIndex);
	/// <summary>
	/// Effect定義からParticleの初期位置、速度、寿命、色などを生成する。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	/// <param name="particle">更新対象Particle Instance</param>
	void SpawnParticle(ParticleEffectInstance &instance, ParticleUnit &particle) const;
	/// <summary>
	/// Spawnを更新する。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateSpawn(ParticleEffectInstance &instance, float deltaSeconds) const;
	/// <summary>
	/// Instanceを更新する。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateInstance(ParticleEffectInstance &instance, float deltaSeconds);
	/// <summary>
	/// Instance Particlesを更新する。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateInstanceParticles(ParticleEffectInstance &instance, float deltaSeconds);
	/// <summary>
	/// Trailを更新する。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	void UpdateTrail(ParticleEffectInstance &instance);
	/// <summary>
	/// Draw Particlesを追加する。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	void AppendDrawParticles(const ParticleEffectInstance &instance);
	/// <summary>
	/// ParticleのSpawn状態と経過時間から現在World Positionを計算する。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	/// <param name="particle">更新対象Particle Instance</param>
	/// <param name="state">現在または遷移先のRuntime State</param>
	/// <returns>現在状態から求めたベクトル値を返す。</returns>
	DirectX::XMFLOAT3 EvaluateParticlePosition(const ParticleEffectInstance &instance, const ParticleUnit &particle,
	                                           const ParticleEffectState &state) const;
	/// <summary>
	/// 0〜1の正規化進行率へ指定Ease Curveを適用する。
	/// </summary>
	/// <param name="easeType">Particle補間に使用するEase種別</param>
	/// <param name="t">補間またはEase計算に使う0〜1の正規化時間</param>
	/// <returns>EvaluateEaseで補間・評価した値を返す。</returns>
	float EvaluateEase(ParticleEaseType easeType, float t) const;

	// Runtime中に別Effectを追加Loadしても、再生中Instanceが持つDefinition Pointerを無効化しない。
	std::deque<ParticleEffectDefinition> m_definitions;
	// Definition Indicesを保持する。
	std::unordered_map<std::string, size_t> m_definitionIndices;
	// Definition Asset Namesを保持する。
	std::unordered_map<std::string, std::string> m_definitionAssetNames;
	// Instancesを保持する。
	std::vector<ParticleEffectInstance> m_instances;
	// Draw Particlesを保持する。
	std::vector<ParticleDrawData> m_drawParticles;
	// Next Handleを保持する。
	int m_nextHandle = 1;

};
