#pragma once

#include <Core/CoreAPI.h>

#include "AudioSystem.h"
#include "ParticleEffectSystem.h"
#include "PhysicsSystem.h"

/// <summary>
/// NativeAudioDebugStateで受け渡すDataをまとめる構造体。
/// </summary>
struct NativeAudioDebugState {

	// Output Device Namesを保持する。
	const std::vector<std::string> *outputDeviceNames = nullptr;
	// Default Output Device Nameを保持する。
	const std::string *defaultOutputDeviceName = nullptr;
	// Current Output Device Nameを保持する。
	const std::string *currentOutputDeviceName = nullptr;
	// Selected Output Device Indexを保持する。
	int selectedOutputDeviceIndex = 0;
	// Initialization Time Millisecondsを保持する。
	float initializationTimeMilliseconds = 0.0f;

};

// 描画以外のNative Subsystemと、そのRuntime Handleを所有する。
// Rendererは必要な描画データだけを参照し、LifecycleはこのClassが管理する。
/// <summary>
/// Audio、Gameplay Physics Body、Particle EffectのNative Runtime Resourceを所有する。
/// </summary>
class NativeSubsystems final {
public:
	/// <summary>
	/// 現在接続中の音声出力先を列挙する。
	/// </summary>
	/// <returns>OpenALが切替先として受け付けるUTF-8名の一覧</returns>
	std::vector<std::string> GetAudioOutputDevices();
	/// <summary>
	/// 実際に使用中の音声出力先を取得する。
	/// </summary>
	/// <returns>使用中のUTF-8名</returns>
	std::string GetCurrentAudioOutputDevice() const;
	/// <summary>
	/// 既存の音源と再生状態を保って音声出力先を切り替える。
	/// </summary>
	/// <param name="deviceName">列挙された名前。空ならシステム既定</param>
	void SetAudioOutputDevice(const std::string &deviceName);
	/// <summary>
	/// Native Subsystemsを初期化する。
	/// </summary>
	NativeSubsystems() = default;
	/// <summary>
	/// Native Subsystemsを破棄する。
	/// </summary>
	~NativeSubsystems();
	/// <summary>
	/// Native SubsystemsのCopyを禁止する。
	/// </summary>
	NativeSubsystems(const NativeSubsystems &) = delete;
	/// <summary>
	/// Native SubsystemsのCopy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	NativeSubsystems &operator=(const NativeSubsystems &) = delete;
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	/// <param name="gravity">Worldへ適用するGravity Vector</param>
	/// <param name="initialCamera">初期Audio Listenerにも使用するCamera Data</param>
	void Initialize(const DirectX::XMFLOAT3 &gravity, const CoreCameraData &initialCamera);
	/// <summary>
	/// 所有するResourceを終了処理して解放する。
	/// </summary>
	void Shutdown();
	/// <summary>
	/// Audioを更新する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateAudio(float deltaSeconds);
	/// <summary>
	/// Physicsを更新する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	/// <param name="fixedDeltaSeconds">Physics Simulationの固定更新間隔（秒）</param>
	void UpdatePhysics(double deltaSeconds, double fixedDeltaSeconds);
	/// <summary>
	/// Particlesを更新する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateParticles(float deltaSeconds);
	/// <summary>
	/// Audio Listenerを更新する。
	/// </summary>
	/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateAudioListener(const CoreCameraData &camera, double deltaSeconds);
	/// <summary>
	/// 描画側のSway / Debug Draw連携にPhysicsSystemを参照させ、所有権はNativeSubsystemsに保持する。
	/// </summary>
	/// <returns>所有権を移さずPhysicsSystemへの参照を返す。</returns>
	PhysicsSystem &Physics();
	/// <summary>
	/// 描画側のSway / Debug Draw連携にPhysicsSystemを参照させ、所有権はNativeSubsystemsに保持する。
	/// </summary>
	/// <returns>所有権を移さずPhysicsSystemへのconst参照を返す。</returns>
	const PhysicsSystem &Physics() const;
	/// <summary>
	/// 描画側がParticleEffectManagerのDraw Dataを参照できるよう、所有権を移さず参照を返す。
	/// </summary>
	/// <returns>所有権を移さずParticleEffectManagerへの参照を返す。</returns>
	ParticleEffectManager &Particles();
	/// <summary>
	/// 描画側がParticleEffectManagerのDraw Dataを参照できるよう、所有権を移さず参照を返す。
	/// </summary>
	/// <returns>所有権を移さずParticleEffectManagerへのconst参照を返す。</returns>
	const ParticleEffectManager &Particles() const;
	/// <summary>
	/// Audio Debug Stateを取得する。
	/// </summary>
	/// <returns>取得したAudioDebugStateを返す。</returns>
	NativeAudioDebugState GetAudioDebugState() const;
	/// <summary>
	/// Selected Audio Output Device Indexを設定する。
	/// </summary>
	/// <param name="selectedIndex">selectedの0始まりIndex</param>
	void SetSelectedAudioOutputDeviceIndex(int selectedIndex);
	/// <summary>
	/// Audio Assetを事前準備する。
	/// </summary>
	/// <param name="audioPath">Audio AssetのPath</param>
	/// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
	void PrepareAudioAsset(const std::filesystem::path &audioPath, bool spatial);
	/// <summary>
	/// Audio Sourceを生成する。
	/// </summary>
	/// <param name="audioPath">Audio AssetのPath</param>
	/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
	/// <returns>生成したAudio Sourceを返す。</returns>
	std::uint64_t CreateAudioSource(const std::filesystem::path &audioPath, const CoreAudioSourceData &sourceData);
	/// <summary>
	/// Audio Source Dataを設定する。
	/// </summary>
	/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
	/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
	void SetAudioSourceData(std::uint64_t audioSourceId, const CoreAudioSourceData &sourceData);
	/// <summary>
	/// Audio Sourceを再生する。
	/// </summary>
	/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
	void PlayAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// Audio Sourceを一時停止する。
	/// </summary>
	/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
	void PauseAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// Audio Sourceを停止する。
	/// </summary>
	/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
	void StopAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// Audio Sourceを破棄する。
	/// </summary>
	/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
	void DestroyAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// Physics Bodyを生成する。
	/// </summary>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
	/// <returns>生成したPhysics Bodyを返す。</returns>
	std::uint64_t CreatePhysicsBody(const Transform &transform, const CorePhysicsBodyData &bodyData);
	/// <summary>
	/// Physics Body Transformを設定する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	void SetPhysicsBodyTransform(std::uint64_t bodyId, const Transform &transform);
	/// <summary>
	/// Physics Body Dataを設定する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
	void SetPhysicsBodyData(std::uint64_t bodyId, const CorePhysicsBodyData &bodyData);
	/// <summary>
	/// Physics Body Enabledを設定する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="enabled">有効にする場合はtrue</param>
	void SetPhysicsBodyEnabled(std::uint64_t bodyId, bool enabled);
	/// <summary>
	/// Physics Body Kinematic Targetを設定する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	void SetPhysicsBodyKinematicTarget(std::uint64_t bodyId, const Transform &transform);
	/// <summary>
	/// Dynamic Physics Bodyを初期状態へ戻す。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	void ResetDynamicPhysicsBody(std::uint64_t bodyId, const Transform &transform);
	/// <summary>
	/// Physics Body Linear Velocityを設定する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
	void SetPhysicsBodyLinearVelocity(std::uint64_t bodyId, const DirectX::XMFLOAT3 &velocity);
	/// <summary>
	/// Physics Body Linear Velocityを取得する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <returns>取得したPhysics Body Linear Velocityを返す。</returns>
	DirectX::XMFLOAT3 GetPhysicsBodyLinearVelocity(std::uint64_t bodyId) const;
	/// <summary>
	/// Physics Body Impulseを追加する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="impulse">Dynamic Bodyへ加えるImpulse</param>
	void AddPhysicsBodyImpulse(std::uint64_t bodyId, const DirectX::XMFLOAT3 &impulse);
	/// <summary>
	/// Physics Body Transformを取得する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <returns>取得したPhysics Body Transformを返す。</returns>
	Transform GetPhysicsBodyTransform(std::uint64_t bodyId) const;
	/// <summary>
	/// Actorを維持して形状の寸法を更新する。
	/// </summary>
	/// <param name="bodyId">更新するBody</param>
	/// <param name="size">正の有限な全寸法</param>
	void ResizePhysicsBody(std::uint64_t bodyId, const DirectX::XMFLOAT3 &size);
	/// <summary>
	/// 最新のPhysX形状を移動前から現在位置まで掃引する。
	/// </summary>
	/// <param name="triggerBodyId">移動するTrigger</param>
	/// <param name="otherBodyId">検査するBody</param>
	/// <param name="previousPosition">移動前の中心</param>
	/// <param name="fraction">最初の接触割合</param>
	/// <returns>接触した場合はtrue</returns>
	bool SweepPhysicsBody(std::uint64_t triggerBodyId, std::uint64_t otherBodyId,
	                      const DirectX::XMFLOAT3 &previousPosition, float &fraction) const;
	/// <summary>
	/// Physics Body Trigger Overlappingかどうかを確認する。
	/// </summary>
	/// <param name="triggerBodyId">操作対象triggerBodyのRuntime ID</param>
	/// <param name="otherBodyId">操作対象otherBodyのRuntime ID</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsPhysicsBodyTriggerOverlapping(std::uint64_t triggerBodyId, std::uint64_t otherBodyId) const;
	/// <summary>
	/// PhysX SceneへRaycastする。
	/// </summary>
	/// <param name="raycastData">RayとCollision Filter設定</param>
	/// <param name="outHit">Hit結果を書き込む出力先</param>
	/// <returns>Hitした場合はtrueを返す。</returns>
	bool RaycastPhysics(const CorePhysicsRaycastData &raycastData, CorePhysicsRaycastHit &outHit) const;
	/// <summary>
	/// Physics Bodyを破棄する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	void DestroyPhysicsBody(std::uint64_t bodyId);
	/// <summary>
	/// Particle Effectを再生する。
	/// </summary>
	/// <param name="effectAssetPath">Particle Effect AssetのPath</param>
	/// <param name="position">対象のPosition</param>
	/// <returns>再生したParticle Effect InstanceのIDを返す。</returns>
	int PlayParticleEffect(const std::filesystem::path &effectAssetPath, const DirectX::XMFLOAT3 &position);
	/// <summary>
	/// Particle Effect Positionを設定する。
	/// </summary>
	/// <param name="effectHandle">対象Particle EffectのHandle</param>
	/// <param name="position">対象のPosition</param>
	void SetParticleEffectPosition(int effectHandle, const DirectX::XMFLOAT3 &position);
	/// <summary>
	/// Particle Effectの広がりと粒の大きさへ掛ける倍率を設定する。
	/// </summary>
	/// <param name="effectHandle">対象Particle EffectのHandle</param>
	/// <param name="scale">倍率</param>
	void SetParticleEffectScale(int effectHandle, float scale);
	/// <summary>
	/// Instance位置を中心にParticle本体とTrailを回転する。
	/// </summary>
	/// <param name="effectHandle">対象Particle EffectのHandle</param>
	/// <param name="rotation">X・Y・ZのEuler角、度</param>
	void SetParticleEffectRotation(int effectHandle, const DirectX::XMFLOAT3 &rotation);
	/// <summary>
	/// Particle Effect Instance単位の時間倍率を設定する。
	/// </summary>
	/// <param name="effectHandle">対象Particle EffectのHandle</param>
	/// <param name="timeScale">時間倍率</param>
	void SetParticleEffectTimeScale(int effectHandle, float timeScale);
	/// <summary>
	/// Particle Effect Flagを設定する。
	/// </summary>
	/// <param name="effectHandle">対象Particle EffectのHandle</param>
	/// <param name="flagName">Particle State Machineへ渡すFlag名</param>
	/// <param name="value">Particle Flagへ設定するbool値</param>
	void SetParticleEffectFlag(int effectHandle, std::string_view flagName, bool value);
	/// <summary>
	/// Particle Effect Playingかどうかを確認する。
	/// </summary>
	/// <param name="effectHandle">対象Particle EffectのHandle</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsParticleEffectPlaying(int effectHandle) const;
	/// <summary>
	/// Particle Effectを停止する。
	/// </summary>
	/// <param name="effectHandle">対象Particle EffectのHandle</param>
	void StopParticleEffect(int effectHandle);

private:
	/// <summary>
	/// 音声機器の操作が初期化したThread上かを検証する。
	/// </summary>
	void RequireAudioThread() const;
	/// <summary>
	/// RuntimeAudioSourceで受け渡すDataをまとめる構造体。
	/// </summary>
	struct RuntimeAudioSource {

		// Idを保持する。
		std::uint64_t id = 0;
		// Buffer Handleを保持する。
		AudioBufferHandle bufferHandle = InvalidAudioBufferHandle;
		// Source Handleを保持する。
		AudioSourceHandle sourceHandle = InvalidAudioSourceHandle;

	};
	/// <summary>
	/// RuntimePhysicsBodyで受け渡すDataをまとめる構造体。
	/// </summary>
	struct RuntimePhysicsBody {

		// Idを保持する。
		std::uint64_t id = 0;
		// Transformを保持する。
		Transform transform;
		// Settingsを保持する。
		PhysicsSettings settings;
		// Physics Handleを保持する。
		PhysicsSystem::BodyHandle physicsHandle = PhysicsSystem::InvalidBodyHandle;
		// Linear Dampingを保持する。
		float linearDamping = 0.0f;
		// Angular Dampingを保持する。
		float angularDamping = 0.0f;
		// Component無効中はPhysX Simulationから外す。
		bool enabled = true;
		// 無効化前または無効中に指定されたDynamic速度を再有効化まで保持する。
		DirectX::XMFLOAT3 suspendedLinearVelocity{};

	};
	/// <summary>
	/// Audio Sourceを検索する。
	/// </summary>
	/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
	/// <returns>検索したAudio Sourceを返す。</returns>
	RuntimeAudioSource &FindAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// Physics Bodyを検索する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <returns>検索したPhysics Bodyを返す。</returns>
	RuntimePhysicsBody &FindPhysicsBody(std::uint64_t bodyId);
	/// <summary>
	/// Physics Bodyを検索する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <returns>検索したPhysics Bodyを返す。</returns>
	const RuntimePhysicsBody &FindPhysicsBody(std::uint64_t bodyId) const;
	/// <summary>
	/// Audio Source Settingsを生成する。
	/// </summary>
	/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
	/// <returns>生成したAudio Source Settingsを返す。</returns>
	AudioSourceSettings CreateAudioSourceSettings(const CoreAudioSourceData &sourceData) const;
	/// <summary>
	/// Physics Settingsを生成する。
	/// </summary>
	/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
	/// <returns>生成したPhysics Settingsを返す。</returns>
	PhysicsSettings CreatePhysicsSettings(const CorePhysicsBodyData &bodyData) const;
	/// <summary>
	/// Physics Actorを生成する。
	/// </summary>
	/// <param name="body">操作対象Physics Body</param>
	void CreatePhysicsActor(RuntimePhysicsBody &body);
	/// <summary>
	/// Audio Output Devicesを現在状態から再計算して同期する。
	/// </summary>
	void RefreshAudioOutputDevices();
	/// <summary>
	/// Audio Output Deviceを適用する。
	/// </summary>
	void ApplyAudioOutputDevice();

	// Audio Systemを保持する。
	AudioSystem m_audioSystem;
	// Physics Systemを保持する。
	PhysicsSystem m_physicsSystem;
	// Particle Effect Managerを保持する。
	ParticleEffectManager m_particleEffectManager;
	// Audio Sourcesを保持する。
	std::vector<RuntimeAudioSource> m_audioSources;
	// Physics Bodiesを保持する。
	std::vector<std::unique_ptr<RuntimePhysicsBody>> m_physicsBodies;
	// 音声機器操作を許可する初期化ThreadのIDを保持する。
	DWORD m_audioThreadId = 0;
	// Audio Output Device Namesを保持する。
	std::vector<std::string> m_audioOutputDeviceNames;
	// Default Audio Output Device Nameを保持する。
	std::string m_defaultAudioOutputDeviceName;
	// Current Audio Output Device Nameを保持する。
	std::string m_currentAudioOutputDeviceName;
	// Previous Listener Positionを保持する。
	DirectX::XMFLOAT3 m_previousListenerPosition{};
	// Next Runtime Resource Idを保持する。
	std::uint64_t m_nextRuntimeResourceId = 1;
	// Audio Device Initialization Time Millisecondsを保持する。
	float m_audioDeviceInitializationTimeMilliseconds = 0.0f;
	// Audio Device Ui Refresh Elapsed Secondsを保持する。
	float m_audioDeviceUiRefreshElapsedSeconds = 0.0f;
	// Selected Audio Output Device Indexを保持する。
	int m_selectedAudioOutputDeviceIndex = 0;
	// Initializedかどうかを保持する。
	bool m_initialized = false;

};
