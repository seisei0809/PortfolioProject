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

	// 再生位置から見た、動きの基準の位置。
	DirectX::XMFLOAT3 localPosition = {0.0f, 0.0f, 0.0f};
	// 曲線で動く時の、途中の制御点のずれ。
	DirectX::XMFLOAT3 controlOffset = {0.0f, 0.0f, 0.0f};
	// 動く向き。
	DirectX::XMFLOAT3 direction = {0.0f, 1.0f, 0.0f};
	// Stateを始める時の、基準からの半径（m）。
	float radius = 1.0f;
	// Stateを終える時の半径（m）。
	float radiusTo = 1.0f;
	// Stateを始める時の高さ（m）。
	float heightFrom = 0.0f;
	// Stateを終える時の高さ（m）。
	float heightTo = 0.0f;
	// 基準の周りを回る速さ（ラジアン/秒）。
	float angularSpeed = 1.0f;
	// 位置へ足す揺らぎの大きさ（m）。
	float noiseStrength = 0.0f;
	// 揺らぎが変わる速さ。
	float noiseSpeed = 1.0f;
	// 粒ごとに散らす広がり。
	float spread = 0.0f;
	// 粒の番号ごとに動き出しを遅らせる秒数。
	float stagger = 0.0f;

};

/// <summary>
/// ParticleStateTransitionで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleStateTransition {

	// 遷移を起こすFlagの名前。
	std::string flagName;
	// 遷移先のStateの名前。
	std::string nextStateName;
	// 遷移先のStateの番号。読み込み後に名前から決める。
	int nextStateIndex = -1;

};

/// <summary>
/// ParticleEffectStateで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleEffectState {

	// Stateの名前。
	std::string name;
	// 粒の動き方。
	ParticleMotionType motionType = ParticleMotionType::Stationary;
	// Stateの中の進み方の緩急。
	ParticleEaseType easeType = ParticleEaseType::Linear;
	// Stateの長さ（秒）。
	float duration = 0.0f;
	// 終わったら最初から繰り返すか。
	bool loop = false;
	// 終わった後に移るStateの名前。空なら終わる。
	std::string nextStateName;
	// 終わった後に移るStateの番号。無ければ-1。
	int nextStateIndex = -1;
	// Flagで移る遷移。
	std::vector<ParticleStateTransition> transitions;
	// 動きの値。
	ParticleMotionParams params;

};

/// <summary>
/// ParticleEmitterSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleEmitterSettings {

	// 粒の数。
	UINT count = 12;
	// 粒ごとに動きの位相をずらすか。
	bool phaseSpread = true;
	// 連続で出す時に、1粒ごとに進める位相。
	float phaseStep = 2.4f;
	// 最初に全部出すか、一定の間隔で出すか。
	ParticleSpawnMode spawnMode = ParticleSpawnMode::Burst;
	// 一定の間隔で出す時の、1秒あたりの数。
	float rate = 8.0f;
	// 生存時間を保持する。
	float lifetime = 2.0f;

};

/// <summary>
/// ParticleRenderSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleRenderSettings {

	// 粒の色（RGBA）。
	DirectX::XMFLOAT4 color = {1.0f, 1.0f, 1.0f, 1.0f};
	// 粒のTextureのPack内のPath。
	std::string texture;
	// 粒の合成方法を保持する。
	ParticleBlendMode blend = ParticleBlendMode::Additive;
	// 尾の合成方法を保持する。設定を省略した場合は本体と同じ方法を使う。
	ParticleBlendMode trailBlend = ParticleBlendMode::Additive;
	// 粒の本体の大きさ（m）。
	float headSize = 0.16f;
	// 粒の本体の明るさの倍率。
	float headBrightness = 7.0f;
	// 粒の尾を描くか。
	bool trailEnabled = true;
	// Trail履歴を粒の列ではなく連続した帯として描くかを保持する。
	bool trailRibbon = false;
	// 尾に使う過去の位置の数。
	UINT trailSampleCount = ParticleEffectTrailSampleCount;
	// 尾の太さ（m）。
	float trailSize = 0.11f;
	// 尾の明るさの倍率。
	float trailBrightness = 3.5f;

};

/// <summary>
/// ParticleEffectDefinitionで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleEffectDefinition {

	// 効果の名前。
	std::string name;
	// 終わったら最初から繰り返すか。
	bool loop = false;
	// 再生位置からのずれ。
	DirectX::XMFLOAT3 position = {0.0f, 0.0f, 0.0f};
	// 粒の数と出し方。
	ParticleEmitterSettings emitter;
	// 粒の見た目。
	ParticleRenderSettings render;
	// 粒の動きの段階。最初の物から始める。
	std::vector<ParticleEffectState> states;

};

/// <summary>
/// ParticleUnitで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleUnit {

	// 効果の中での粒の番号。
	UINT index = 0;
	// まだ寿命が残っているか。
	bool alive = true;
	// 粒が出てからの秒数。
	float age = 0.0f;
	// 粒のWorldの位置。
	DirectX::XMFLOAT3 position = {0.0f, 0.0f, 0.0f};
	// 今のStateを始めた時の位置。
	DirectX::XMFLOAT3 stateStartPosition = {0.0f, 0.0f, 0.0f};
	// 粒ごとに散らす向き。
	DirectX::XMFLOAT3 scatterDirection = {0.0f, 1.0f, 0.0f};
	// 粒ごとの色（RGBA）。
	DirectX::XMFLOAT4 baseColor = {1.0f, 1.0f, 1.0f, 1.0f};
	// 尾に使う過去の位置。新しい順。
	std::array<DirectX::XMFLOAT3, ParticleEffectTrailSampleCount> trailPositions{};
	// 粒ごとの位相。散らす向きや揺らぎを粒ごとに変える。
	float phase = 0.0f;

};

/// <summary>
/// ParticleEffectInstanceで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleEffectInstance {

	// C APIへ返したHandle。
	int handle = -1;
	// 再生している効果の定義を借りて保持する。ParticleEffectManagerが所有する。
	const ParticleEffectDefinition *definition = nullptr;
	// 今のStateの番号。
	int currentStateIndex = 0;
	// 今のStateに入ってからの秒数。
	float stateTime = 0.0f;
	// 再生を始めてからの秒数。
	float effectTime = 0.0f;
	// 次に尾の位置を記録するまでの時計。
	float trailTimer = 0.0f;
	// 次に粒を出すまでの時計。
	float spawnTimer = 0.0f;
	// 今までに出した粒の数。
	UINT spawnCounter = 0;
	// 再生中か。
	bool active = false;
	// 再生しているWorldの位置。
	DirectX::XMFLOAT3 position = {0.0f, 0.0f, 0.0f};
	// Instance位置からの広がりと粒の大きさへ掛ける倍率を保持する。
	float scale = 1.0f;
	// Instance位置を中心に本体とTrailを回転するQuaternionを保持する。
	DirectX::XMFLOAT4 rotation = {0.0f, 0.0f, 0.0f, 1.0f};
	// Instance単位の時間倍率(0で停止、1で通常速度)を保持する。
	float timeScale = 1.0f;
	// 今のStateを始めた時の揺らぎの大きさ。
	float stateStartNoiseStrength = 0.0f;
	// Gameから立てた名前付きの合図。立っている間だけ進む状態の切り替えに使う。
	std::unordered_map<std::string, bool> flags;
	// 今出ている粒。
	std::vector<ParticleUnit> particles;

};

/// <summary>
/// ParticleDrawDataで受け渡すDataをまとめる構造体。
/// </summary>
struct ParticleDrawData {

	// 粒のWorldの位置。
	DirectX::XMFLOAT3 position = {0.0f, 0.0f, 0.0f};
	// 粒の色（RGBA）。消える時の薄れも含む。
	DirectX::XMFLOAT4 baseColor = {1.0f, 1.0f, 1.0f, 1.0f};
	// 粒のTextureのPack内のPath。
	std::string texture;
	// 粒の合成方法を保持する。
	ParticleBlendMode blend = ParticleBlendMode::Additive;
	// 尾の合成方法を保持する。設定を省略した場合は本体と同じ方法を使う。
	ParticleBlendMode trailBlend = ParticleBlendMode::Additive;
	// 尾に使う過去の位置。新しい順。
	std::array<DirectX::XMFLOAT3, ParticleEffectTrailSampleCount> trailPositions{};
	// 粒の本体の大きさ（m）。
	float headSize = 0.16f;
	// 粒の本体の明るさの倍率。
	float headBrightness = 7.0f;
	// 寿命と終了フェードで消えていく割合（1で不透明、0で消える）を保持する。
	float opacity = 1.0f;
	// 粒の尾を描くか。
	bool trailEnabled = true;
	// Trail履歴を連続した帯として描くかを保持する。
	bool trailRibbon = false;
	// 尾に使う過去の位置の数。
	UINT trailSampleCount = ParticleEffectTrailSampleCount;
	// 尾の太さ（m）。
	float trailSize = 0.11f;
	// 尾の明るさの倍率。
	float trailBrightness = 3.5f;

};

/// <summary>
/// ParticleEffectManagerが担当するResource一覧とLifecycleを一元管理する。
/// </summary>
class ParticleEffectManager {
public:
	/// <summary>
	/// 粒の定義のJSONを読み、状態ごとの設定へ変換する。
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
	/// 再生中の粒の発生位置を動かす。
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
	/// 名前付きの合図を立てる・下ろす。合図を待つ状態の切り替えに使う。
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
	/// 今のFrameに描く粒の一覧を返す。
	/// </summary>
	/// <returns>取得したDraw Particlesを返す。</returns>
	const std::vector<ParticleDrawData> &GetDrawParticles() const;

private:
	/// <summary>
	/// Effectの定義FileをPackから読む。
	/// </summary>
	/// <param name="filePath">Pack内の定義FileのPath</param>
	/// <returns>読み込んだ定義。State間の参照はまだ解決していない</returns>
	ParticleEffectDefinition LoadDefinitionFile(const std::filesystem::path &filePath) const;
	/// <summary>
	/// 1つのStateの名前・動き・Ease・時間・次のState・動きの値・遷移を読む。
	/// </summary>
	/// <param name="json">1つのStateの設定</param>
	/// <returns>読み込んだState</returns>
	ParticleEffectState ReadState(const nlohmann::json &json) const;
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
	/// <param name="stateIndex">定義の中の状態の番号</param>
	void EnterState(ParticleEffectInstance &instance, int stateIndex);
	/// <summary>
	/// Effect定義からParticleの初期位置、速度、寿命、色などを生成する。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	/// <param name="particle">更新対象Particle Instance</param>
	void SpawnParticle(ParticleEffectInstance &instance, ParticleUnit &particle) const;
	/// <summary>
	/// 発生の間隔に従って、新しい粒を出す。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateSpawn(ParticleEffectInstance &instance, float deltaSeconds) const;
	/// <summary>
	/// 1つの再生の状態を進め、時間か合図で次の状態へ移す。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateInstance(ParticleEffectInstance &instance, float deltaSeconds);
	/// <summary>
	/// 1つの再生の粒を動かし、寿命の尽きた粒を消す。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateInstanceParticles(ParticleEffectInstance &instance, float deltaSeconds);
	/// <summary>
	/// 粒の尾に、今の位置を記録する。
	/// </summary>
	/// <param name="instance">更新または描画対象のRuntime Instance</param>
	void UpdateTrail(ParticleEffectInstance &instance);
	/// <summary>
	/// 1つの再生の粒を、描く一覧へ加える。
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
	// 効果の名前から、読み込んだ定義の番号を引く表。
	std::unordered_map<std::string, size_t> m_definitionIndices;
	// 効果の名前から、定義FileのPack内のPathを引く表。
	std::unordered_map<std::string, std::string> m_definitionAssetNames;
	// 再生中の効果。
	std::vector<ParticleEffectInstance> m_instances;
	// 今のFrameに描く粒。毎Frame作り直す。
	std::vector<ParticleDrawData> m_drawParticles;
	// 次に再生する効果へ渡すHandle。
	int m_nextHandle = 1;

};
