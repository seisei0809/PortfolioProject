#include "pch.h"

#include "NativeSubsystems.h"

/// <summary>
/// Native Subsystemsを破棄する。
/// </summary>
NativeSubsystems::~NativeSubsystems() {

	Shutdown();

}

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
/// <param name="gravity">Worldへ適用するGravity Vector</param>
/// <param name="initialCamera">初期Audio Listenerにも使用するCamera Data</param>
void NativeSubsystems::Initialize(const DirectX::XMFLOAT3 &gravity, const CoreCameraData &initialCamera) {

	if (m_initialized) {

		return;

	}

	// Initialize途中でAudioやListener設定が失敗しても、先に作ったPhysics/Audioを
	// 必ずShutdownできるよう、このScopeでLifecycleを完結させる。
	try {

		m_physicsSystem.Initialize(gravity);
		const auto audioStartTime = std::chrono::steady_clock::now();
		m_audioThreadId = GetCurrentThreadId();
		m_audioSystem.Initialize();
		RefreshAudioOutputDevices();
		m_audioDeviceInitializationTimeMilliseconds =
		    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - audioStartTime).count();
		m_previousListenerPosition = {initialCamera.position[0], initialCamera.position[1], initialCamera.position[2]};
		UpdateAudioListener(initialCamera, 0.0);
		m_initialized = true;

	} catch (...) {

		m_physicsSystem.Shutdown();
		m_audioSystem.Shutdown();
		m_audioOutputDeviceNames.clear();
		m_defaultAudioOutputDeviceName.clear();
		m_currentAudioOutputDeviceName.clear();
		m_selectedAudioOutputDeviceIndex = 0;
		m_audioDeviceUiRefreshElapsedSeconds = 0.0f;
		m_audioDeviceInitializationTimeMilliseconds = 0.0f;
		throw;

	}

}

/// <summary>
/// 所有するResourceを終了処理して解放する。
/// </summary>
void NativeSubsystems::Shutdown() {

	for (const RuntimeAudioSource &source : m_audioSources) {

		if (source.sourceHandle != InvalidAudioSourceHandle) {

			m_audioSystem.DestroySource(source.sourceHandle);

		}
		if (source.bufferHandle != InvalidAudioBufferHandle) {

			m_audioSystem.DestroyBuffer(source.bufferHandle);

		}

	}
	m_audioSources.clear();
	m_physicsBodies.clear();
	m_physicsSystem.Shutdown();
	m_audioSystem.Shutdown();
	m_audioOutputDeviceNames.clear();
	m_defaultAudioOutputDeviceName.clear();
	m_currentAudioOutputDeviceName.clear();
	m_selectedAudioOutputDeviceIndex = 0;
	m_audioDeviceUiRefreshElapsedSeconds = 0.0f;
	m_audioDeviceInitializationTimeMilliseconds = 0.0f;
	m_initialized = false;

}

/// <summary>
/// Audioを更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void NativeSubsystems::UpdateAudio(float deltaSeconds) {

	m_audioSystem.Update(deltaSeconds);
	m_audioDeviceUiRefreshElapsedSeconds += std::max(deltaSeconds, 0.0f);
	if (m_audioDeviceUiRefreshElapsedSeconds >= 0.5f) {

		m_audioDeviceUiRefreshElapsedSeconds = 0.0f;
		RefreshAudioOutputDevices();

	}

}

/// <summary>
/// Physicsを更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
/// <param name="fixedDeltaSeconds">Physics Simulationの固定更新間隔（秒）</param>
void NativeSubsystems::UpdatePhysics(double deltaSeconds, double fixedDeltaSeconds) {

	m_physicsSystem.Update(deltaSeconds, fixedDeltaSeconds);

}

/// <summary>
/// Particlesを更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void NativeSubsystems::UpdateParticles(float deltaSeconds) {

	m_particleEffectManager.Update(deltaSeconds);

}

/// <summary>
/// Audio Listenerを更新する。
/// </summary>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void NativeSubsystems::UpdateAudioListener(const CoreCameraData &camera, double deltaSeconds) {

	const DirectX::XMFLOAT3 position = {camera.position[0], camera.position[1], camera.position[2]};
	DirectX::XMVECTOR forward = DirectX::XMVectorSet(camera.forward[0], camera.forward[1], camera.forward[2], 0.0f);
	if (DirectX::XMVectorGetX(DirectX::XMVector3LengthSq(forward)) < 0.0001f) {

		forward = DirectX::XMVectorSet(0.0f, 0.0f, 1.0f, 0.0f);

	} else {

		forward = DirectX::XMVector3Normalize(forward);

	}
	DirectX::XMVECTOR up = DirectX::XMVectorSet(camera.up[0], camera.up[1], camera.up[2], 0.0f);
	if (DirectX::XMVectorGetX(DirectX::XMVector3LengthSq(up)) < 0.0001f) {

		up = DirectX::XMVectorSet(0.0f, 1.0f, 0.0f, 0.0f);

	} else {

		up = DirectX::XMVector3Normalize(up);

	}

	DirectX::XMFLOAT3 forwardFloat;
	DirectX::XMFLOAT3 upFloat;
	DirectX::XMStoreFloat3(&forwardFloat, forward);
	DirectX::XMStoreFloat3(&upFloat, up);

	DirectX::XMFLOAT3 velocity{};
	if (deltaSeconds > 0.0) {

		const float inverseDeltaSeconds = 1.0f / static_cast<float>(deltaSeconds);
		velocity = {(position.x - m_previousListenerPosition.x) * inverseDeltaSeconds,
		            (position.y - m_previousListenerPosition.y) * inverseDeltaSeconds,
		            (position.z - m_previousListenerPosition.z) * inverseDeltaSeconds};

	}

	m_audioSystem.SetListener(position, forwardFloat, upFloat, velocity);
	m_previousListenerPosition = position;

}

/// <summary>
/// 描画側のSway / Debug Draw連携にPhysicsSystemを参照させ、所有権はNativeSubsystemsに保持する。
/// </summary>
/// <returns>所有権を移さずPhysicsSystemへの参照を返す。</returns>
PhysicsSystem &NativeSubsystems::Physics() {

	return m_physicsSystem;

}

/// <summary>
/// 描画側のSway / Debug Draw連携にPhysicsSystemを参照させ、所有権はNativeSubsystemsに保持する。
/// </summary>
/// <returns>所有権を移さずPhysicsSystemへのconst参照を返す。</returns>
const PhysicsSystem &NativeSubsystems::Physics() const {

	return m_physicsSystem;

}

/// <summary>
/// 描画側がParticleEffectManagerのDraw Dataを参照できるよう、所有権を移さず参照を返す。
/// </summary>
/// <returns>所有権を移さずParticleEffectManagerへの参照を返す。</returns>
ParticleEffectManager &NativeSubsystems::Particles() {

	return m_particleEffectManager;

}

/// <summary>
/// 描画側がParticleEffectManagerのDraw Dataを参照できるよう、所有権を移さず参照を返す。
/// </summary>
/// <returns>所有権を移さずParticleEffectManagerへのconst参照を返す。</returns>
const ParticleEffectManager &NativeSubsystems::Particles() const {

	return m_particleEffectManager;

}

/// <summary>
/// Audio Debug Stateを取得する。
/// </summary>
/// <returns>取得したAudioDebugStateを返す。</returns>
NativeAudioDebugState NativeSubsystems::GetAudioDebugState() const {

	NativeAudioDebugState state;
	state.outputDeviceNames = &m_audioOutputDeviceNames;
	state.defaultOutputDeviceName = &m_defaultAudioOutputDeviceName;
	state.currentOutputDeviceName = &m_currentAudioOutputDeviceName;
	state.selectedOutputDeviceIndex = m_selectedAudioOutputDeviceIndex;
	state.initializationTimeMilliseconds = m_audioDeviceInitializationTimeMilliseconds;
	return state;

}

/// <summary>
/// Selected Audio Output Device Indexを設定する。
/// </summary>
/// <param name="selectedIndex">selectedの0始まりIndex</param>
void NativeSubsystems::SetSelectedAudioOutputDeviceIndex(int selectedIndex) {

	if (selectedIndex == m_selectedAudioOutputDeviceIndex) {

		return;

	}
	m_selectedAudioOutputDeviceIndex = selectedIndex;
	ApplyAudioOutputDevice();

}

/// <summary>
/// Audio Assetを事前準備する。
/// </summary>
/// <param name="audioPath">Audio AssetのPath</param>
/// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
void NativeSubsystems::PrepareAudioAsset(const std::filesystem::path &audioPath, bool spatial) {

	m_audioSystem.PrepareBuffer(audioPath, spatial ? AudioChannelMode::Mono : AudioChannelMode::Preserve);

}

/// <summary>
/// Audio Sourceを生成する。
/// </summary>
/// <param name="audioPath">Audio AssetのPath</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
/// <returns>生成したAudio Sourceを返す。</returns>
std::uint64_t NativeSubsystems::CreateAudioSource(const std::filesystem::path &audioPath,
                                                  const CoreAudioSourceData &sourceData) {

	RuntimeAudioSource audioSource;
	audioSource.id = m_nextRuntimeResourceId++;
	audioSource.bufferHandle = m_audioSystem.LoadBuffer(
	    audioPath, sourceData.spatial != 0 ? AudioChannelMode::Mono : AudioChannelMode::Preserve);
	audioSource.sourceHandle =
	    m_audioSystem.CreateSource(audioSource.bufferHandle, CreateAudioSourceSettings(sourceData));
	m_audioSources.push_back(audioSource);
	if (sourceData.playOnStart != 0) {

		m_audioSystem.Play(audioSource.sourceHandle);

	}
	return audioSource.id;

}

/// <summary>
/// Audio Source Dataを設定する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
void NativeSubsystems::SetAudioSourceData(std::uint64_t audioSourceId, const CoreAudioSourceData &sourceData) {

	RuntimeAudioSource &audioSource = FindAudioSource(audioSourceId);
	m_audioSystem.SetGain(audioSource.sourceHandle, sourceData.gain);
	m_audioSystem.SetPitch(audioSource.sourceHandle, sourceData.pitch);
	m_audioSystem.SetLoop(audioSource.sourceHandle, sourceData.loop != 0);
	m_audioSystem.SetSourcePosition(audioSource.sourceHandle,
	                                {sourceData.position[0], sourceData.position[1], sourceData.position[2]});

}

/// <summary>
/// Audio Sourceを再生する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
void NativeSubsystems::PlayAudioSource(std::uint64_t audioSourceId) {

	m_audioSystem.Play(FindAudioSource(audioSourceId).sourceHandle);

}

/// <summary>
/// Audio Sourceを一時停止する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
void NativeSubsystems::PauseAudioSource(std::uint64_t audioSourceId) {

	m_audioSystem.Pause(FindAudioSource(audioSourceId).sourceHandle);

}

/// <summary>
/// Audio Sourceを停止する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
void NativeSubsystems::StopAudioSource(std::uint64_t audioSourceId) {

	m_audioSystem.Stop(FindAudioSource(audioSourceId).sourceHandle);

}

/// <summary>
/// Audio Sourceを破棄する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
void NativeSubsystems::DestroyAudioSource(std::uint64_t audioSourceId) {

	const auto iterator =
	    std::find_if(m_audioSources.begin(), m_audioSources.end(),
	                 [audioSourceId](const RuntimeAudioSource &source) { return source.id == audioSourceId; });
	if (iterator == m_audioSources.end()) {

		throw std::runtime_error("AudioSourceのリソースが見つかりません。");

	}
	m_audioSystem.DestroySource(iterator->sourceHandle);
	m_audioSystem.DestroyBuffer(iterator->bufferHandle);
	m_audioSources.erase(iterator);

}

/// <summary>
/// Physics Bodyを生成する。
/// </summary>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
/// <returns>生成したPhysics Bodyを返す。</returns>
std::uint64_t NativeSubsystems::CreatePhysicsBody(const Transform &transform, const CorePhysicsBodyData &bodyData) {

	auto body = std::make_unique<RuntimePhysicsBody>();
	body->id = m_nextRuntimeResourceId++;
	body->transform = transform;
	body->settings = CreatePhysicsSettings(bodyData);
	body->linearDamping = bodyData.linearDamping;
	body->angularDamping = bodyData.angularDamping;
	CreatePhysicsActor(*body);
	const std::uint64_t bodyId = body->id;
	m_physicsBodies.push_back(std::move(body));
	return bodyId;

}

/// <summary>
/// Physics Body Transformを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void NativeSubsystems::SetPhysicsBodyTransform(std::uint64_t bodyId, const Transform &transform) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	body.transform = transform;
	m_physicsSystem.SetBodyTransform(body.physicsHandle, body.transform);

}

/// <summary>
/// Physics Body Dataを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
void NativeSubsystems::SetPhysicsBodyData(std::uint64_t bodyId, const CorePhysicsBodyData &bodyData) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	const PhysicsSettings newSettings = CreatePhysicsSettings(bodyData);
	if (newSettings.bodyType != body.settings.bodyType || newSettings.shapeType != body.settings.shapeType) {

		throw std::invalid_argument("PhysicsBodyのbodyTypeとshapeTypeは作成時に設定してください。");

	}

	DirectX::XMFLOAT3 preservedVelocity{};
	if (body.settings.bodyType == PhysicsBodyType::Dynamic) {

		preservedVelocity =
		    body.enabled ? m_physicsSystem.GetLinearVelocity(body.physicsHandle) : body.suspendedLinearVelocity;

	}
	m_physicsSystem.RemoveBody(body.physicsHandle);
	body.physicsHandle = PhysicsSystem::InvalidBodyHandle;
	body.settings = newSettings;
	body.linearDamping = bodyData.linearDamping;
	body.angularDamping = bodyData.angularDamping;
	CreatePhysicsActor(body);
	if (!body.enabled) {

		m_physicsSystem.SetBodyEnabled(body.physicsHandle, false);
		body.suspendedLinearVelocity = preservedVelocity;

	} else if (body.settings.bodyType == PhysicsBodyType::Dynamic) {

		m_physicsSystem.SetLinearVelocity(body.physicsHandle, preservedVelocity);

	}

}

/// <summary>
/// Physics Body Enabledを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void NativeSubsystems::SetPhysicsBodyEnabled(std::uint64_t bodyId, bool enabled) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	if (body.enabled == enabled) {

		return;

	}
	if (body.settings.bodyType == PhysicsBodyType::Dynamic) {

		if (!enabled) {

			body.suspendedLinearVelocity = m_physicsSystem.GetLinearVelocity(body.physicsHandle);

		}

	}
	body.enabled = enabled;
	m_physicsSystem.SetBodyEnabled(body.physicsHandle, enabled);
	if (enabled && body.settings.bodyType == PhysicsBodyType::Dynamic) {

		m_physicsSystem.SetLinearVelocity(body.physicsHandle, body.suspendedLinearVelocity);

	}

}

/// <summary>
/// Physics Body Kinematic Targetを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void NativeSubsystems::SetPhysicsBodyKinematicTarget(std::uint64_t bodyId, const Transform &transform) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	body.transform = transform;
	m_physicsSystem.SetKinematicTarget(body.physicsHandle, body.transform);

}

/// <summary>
/// Dynamic Physics Bodyを初期状態へ戻す。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void NativeSubsystems::ResetDynamicPhysicsBody(std::uint64_t bodyId, const Transform &transform) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	body.transform = transform;
	m_physicsSystem.ResetDynamicBody(body.physicsHandle, body.transform);

}

/// <summary>
/// Physics Body Linear Velocityを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
void NativeSubsystems::SetPhysicsBodyLinearVelocity(std::uint64_t bodyId, const DirectX::XMFLOAT3 &velocity) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	if (!body.enabled) {

		body.suspendedLinearVelocity = velocity;
		return;

	}
	m_physicsSystem.SetLinearVelocity(body.physicsHandle, velocity);

}

/// <summary>
/// Physics Body Linear Velocityを取得する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>取得したPhysics Body Linear Velocityを返す。</returns>
DirectX::XMFLOAT3 NativeSubsystems::GetPhysicsBodyLinearVelocity(std::uint64_t bodyId) const {

	const RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	if (!body.enabled) {

		return {};

	}
	return m_physicsSystem.GetLinearVelocity(body.physicsHandle);

}

/// <summary>
/// Physics Body Impulseを追加する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="impulse">Dynamic Bodyへ加えるImpulse</param>
void NativeSubsystems::AddPhysicsBodyImpulse(std::uint64_t bodyId, const DirectX::XMFLOAT3 &impulse) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	if (!body.enabled) {

		throw std::runtime_error("PhysicsBodyは無効になっています。");

	}
	m_physicsSystem.AddImpulse(body.physicsHandle, impulse);

}

/// <summary>
/// Physics Body Transformを取得する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>取得したPhysics Body Transformを返す。</returns>
Transform NativeSubsystems::GetPhysicsBodyTransform(std::uint64_t bodyId) const {

	return FindPhysicsBody(bodyId).transform;

}

/// <summary>
/// Actorを維持して形状の寸法を更新する。
/// </summary>
/// <param name="bodyId">更新するBody</param>
/// <param name="size">正の有限な全寸法</param>
void NativeSubsystems::ResizePhysicsBody(std::uint64_t bodyId, const DirectX::XMFLOAT3 &size) {

	RuntimePhysicsBody &body = FindPhysicsBody(bodyId);
	m_physicsSystem.ResizeBody(body.physicsHandle, size);
	body.settings.size = size;

}

/// <summary>
/// 最新のPhysX形状を移動前から現在位置まで掃引する。
/// </summary>
/// <param name="triggerBodyId">移動するTrigger</param>
/// <param name="otherBodyId">検査するBody</param>
/// <param name="previousPosition">移動前の中心</param>
/// <param name="fraction">最初の接触割合</param>
/// <returns>接触した場合はtrue</returns>
bool NativeSubsystems::SweepPhysicsBody(std::uint64_t triggerBodyId, std::uint64_t otherBodyId,
                                        const DirectX::XMFLOAT3 &previousPosition, float &fraction) const {

	const RuntimePhysicsBody &a = FindPhysicsBody(triggerBodyId);
	const RuntimePhysicsBody &b = FindPhysicsBody(otherBodyId);
	return m_physicsSystem.SweepTrigger(a.physicsHandle, b.physicsHandle, previousPosition, fraction);

}

/// <summary>
/// Physics Body Trigger Overlappingかどうかを確認する。
/// </summary>
/// <param name="triggerBodyId">操作対象triggerBodyのRuntime ID</param>
/// <param name="otherBodyId">操作対象otherBodyのRuntime ID</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool NativeSubsystems::IsPhysicsBodyTriggerOverlapping(std::uint64_t triggerBodyId, std::uint64_t otherBodyId) const {

	const RuntimePhysicsBody &triggerBody = FindPhysicsBody(triggerBodyId);
	const RuntimePhysicsBody &otherBody = FindPhysicsBody(otherBodyId);
	if (!triggerBody.enabled || !otherBody.enabled || !triggerBody.settings.isTrigger ||
	    triggerBody.settings.disableCollision || otherBody.settings.disableCollision) {

		return false;

	}
	return m_physicsSystem.IsTriggerOverlapping(triggerBody.physicsHandle, otherBody.physicsHandle);

}

/// <summary>
/// PhysX SceneへRaycastする。
/// </summary>
/// <param name="raycastData">RayとCollision Filter設定</param>
/// <param name="outHit">Hit結果を書き込む出力先</param>
/// <returns>Hitした場合はtrueを返す。</returns>
bool NativeSubsystems::RaycastPhysics(const CorePhysicsRaycastData &raycastData, CorePhysicsRaycastHit &outHit) const {

	if ((raycastData.collisionLayer & ~PhysicsCollisionLayerGameplayMask) != 0 ||
	    (raycastData.collisionMask & ~PhysicsCollisionLayerGameplayMask) != 0) {

		throw std::invalid_argument("レイ判定の衝突レイヤーにはゲーム用レイヤーを指定してください。");

	}

	PhysicsSystem::RaycastQuery query;
	query.origin = {raycastData.origin[0], raycastData.origin[1], raycastData.origin[2]};
	query.direction = {raycastData.direction[0], raycastData.direction[1], raycastData.direction[2]};
	query.distance = raycastData.distance;
	query.collisionLayer = raycastData.collisionLayer;
	query.collisionMask = raycastData.collisionMask;
	query.collisionId = raycastData.collisionId;
	query.ignoredCollisionIds = raycastData.ignoredCollisionIds;
	query.hitTriggers = raycastData.hitTriggers != 0;
	query.hitStatic = raycastData.hitStatic != 0;
	query.hitDynamic = raycastData.hitDynamic != 0;

	PhysicsSystem::RaycastHit nativeHit;
	const bool didHit = m_physicsSystem.Raycast(query, nativeHit);
	outHit = {};
	outHit.hit = didHit ? 1 : 0;
	if (!didHit) {

		return false;

	}

	outHit.position[0] = nativeHit.position.x;
	outHit.position[1] = nativeHit.position.y;
	outHit.position[2] = nativeHit.position.z;
	outHit.normal[0] = nativeHit.normal.x;
	outHit.normal[1] = nativeHit.normal.y;
	outHit.normal[2] = nativeHit.normal.z;
	outHit.distance = nativeHit.distance;
	outHit.collisionId = nativeHit.collisionId;
	return true;

}

/// <summary>
/// Physics Bodyを破棄する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
void NativeSubsystems::DestroyPhysicsBody(std::uint64_t bodyId) {

	const auto iterator =
	    std::find_if(m_physicsBodies.begin(), m_physicsBodies.end(),
	                 [bodyId](const std::unique_ptr<RuntimePhysicsBody> &body) { return body->id == bodyId; });
	if (iterator == m_physicsBodies.end()) {

		throw std::runtime_error("PhysicsBodyのリソースが見つかりません。");

	}
	if ((*iterator)->physicsHandle != PhysicsSystem::InvalidBodyHandle) {

		m_physicsSystem.RemoveBody((*iterator)->physicsHandle);

	}
	m_physicsBodies.erase(iterator);

}

/// <summary>
/// Particle Effectを再生する。
/// </summary>
/// <param name="effectAssetPath">Particle Effect AssetのPath</param>
/// <param name="position">対象のPosition</param>
/// <returns>再生したParticle Effect InstanceのIDを返す。</returns>
int NativeSubsystems::PlayParticleEffect(const std::filesystem::path &effectAssetPath,
                                         const DirectX::XMFLOAT3 &position) {

	const int handle = m_particleEffectManager.PlayAsset(effectAssetPath, position);
	if (handle < 0) {

		throw std::runtime_error("パーティクルエフェクトを再生できませんでした。");

	}
	return handle;

}

/// <summary>
/// Particle Effect Positionを設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="position">対象のPosition</param>
void NativeSubsystems::SetParticleEffectPosition(int effectHandle, const DirectX::XMFLOAT3 &position) {

	m_particleEffectManager.SetPosition(effectHandle, position);

}

/// <summary>
/// Particle Effectの広がりと粒の大きさへ掛ける倍率を設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="scale">倍率</param>
void NativeSubsystems::SetParticleEffectScale(int effectHandle, float scale) {

	m_particleEffectManager.SetScale(effectHandle, scale);

}

/// <summary>
/// Instance位置を中心にParticle本体とTrailを回転する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="rotation">X・Y・ZのEuler角、度</param>
void NativeSubsystems::SetParticleEffectRotation(int effectHandle, const DirectX::XMFLOAT3 &rotation) {

	m_particleEffectManager.SetRotation(effectHandle, rotation);

}

/// <summary>
/// Particle Effect Instance単位の時間倍率を設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="timeScale">時間倍率</param>
void NativeSubsystems::SetParticleEffectTimeScale(int effectHandle, float timeScale) {

	m_particleEffectManager.SetTimeScale(effectHandle, timeScale);

}

/// <summary>
/// Particle Effect Flagを設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="flagName">Particle State Machineへ渡すFlag名</param>
/// <param name="value">Particle Flagへ設定するbool値</param>
void NativeSubsystems::SetParticleEffectFlag(int effectHandle, std::string_view flagName, bool value) {

	if (flagName.empty()) {

		throw std::invalid_argument("パーティクルエフェクトのフラグ名は空にできません。");

	}
	m_particleEffectManager.SetFlag(effectHandle, std::string(flagName), value);

}

/// <summary>
/// Particle Effect Playingかどうかを確認する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool NativeSubsystems::IsParticleEffectPlaying(int effectHandle) const {

	return m_particleEffectManager.IsPlaying(effectHandle);

}

/// <summary>
/// Particle Effectを停止する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
void NativeSubsystems::StopParticleEffect(int effectHandle) {

	m_particleEffectManager.Stop(effectHandle);

}

/// <summary>
/// Audio Sourceを検索する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
/// <returns>検索したAudio Sourceを返す。</returns>
NativeSubsystems::RuntimeAudioSource &NativeSubsystems::FindAudioSource(std::uint64_t audioSourceId) {

	const auto iterator =
	    std::find_if(m_audioSources.begin(), m_audioSources.end(),
	                 [audioSourceId](const RuntimeAudioSource &source) { return source.id == audioSourceId; });
	if (iterator == m_audioSources.end()) {

		throw std::runtime_error("AudioSourceのリソースが見つかりません。");

	}
	return *iterator;

}

/// <summary>
/// Physics Bodyを検索する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>検索したPhysics Bodyを返す。</returns>
NativeSubsystems::RuntimePhysicsBody &NativeSubsystems::FindPhysicsBody(std::uint64_t bodyId) {

	const auto iterator =
	    std::find_if(m_physicsBodies.begin(), m_physicsBodies.end(),
	                 [bodyId](const std::unique_ptr<RuntimePhysicsBody> &body) { return body->id == bodyId; });
	if (iterator == m_physicsBodies.end()) {

		throw std::runtime_error("PhysicsBodyのリソースが見つかりません。");

	}
	return **iterator;

}

/// <summary>
/// Physics Bodyを検索する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>検索したPhysics Bodyを返す。</returns>
const NativeSubsystems::RuntimePhysicsBody &NativeSubsystems::FindPhysicsBody(std::uint64_t bodyId) const {

	const auto iterator =
	    std::find_if(m_physicsBodies.begin(), m_physicsBodies.end(),
	                 [bodyId](const std::unique_ptr<RuntimePhysicsBody> &body) { return body->id == bodyId; });
	if (iterator == m_physicsBodies.end()) {

		throw std::runtime_error("PhysicsBodyのリソースが見つかりません。");

	}
	return **iterator;

}

/// <summary>
/// Audio Source Settingsを生成する。
/// </summary>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
/// <returns>生成したAudio Source Settingsを返す。</returns>
AudioSourceSettings NativeSubsystems::CreateAudioSourceSettings(const CoreAudioSourceData &sourceData) const {

	AudioSourceSettings settings;
	settings.position = {sourceData.position[0], sourceData.position[1], sourceData.position[2]};
	settings.gain = sourceData.gain;
	settings.pitch = sourceData.pitch;
	settings.referenceDistance = sourceData.referenceDistance;
	settings.maximumDistance = sourceData.maximumDistance;
	settings.rolloffFactor = sourceData.rolloffFactor;
	settings.spatial = sourceData.spatial != 0;
	settings.loop = sourceData.loop != 0;
	return settings;

}

/// <summary>
/// Physics Settingsを生成する。
/// </summary>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
/// <returns>生成したPhysics Settingsを返す。</returns>
PhysicsSettings NativeSubsystems::CreatePhysicsSettings(const CorePhysicsBodyData &bodyData) const {

	PhysicsSettings settings;
	switch (bodyData.bodyType) {

	case CorePhysicsBodyType_Static:
		settings.bodyType = PhysicsBodyType::Static;
		break;
	case CorePhysicsBodyType_Dynamic:
		settings.bodyType = PhysicsBodyType::Dynamic;
		break;
	case CorePhysicsBodyType_Kinematic:
		settings.bodyType = PhysicsBodyType::Kinematic;
		break;
	default:
		throw std::invalid_argument("PhysicsBodyの種類が不正です。");

	}
	switch (bodyData.shapeType) {

	case CorePhysicsShapeType_Box:
		settings.shapeType = PhysicsShapeType::Box;
		break;
	case CorePhysicsShapeType_Capsule:
		settings.shapeType = PhysicsShapeType::Capsule;
		break;
	case CorePhysicsShapeType_Sphere:
		settings.shapeType = PhysicsShapeType::Sphere;
		break;
	case CorePhysicsShapeType_Cylinder:
		settings.shapeType = PhysicsShapeType::Cylinder;
		break;
	default:
		throw std::invalid_argument("PhysicsBodyの形状の種類が不正です。");

	}

	const std::array<float, 10> finiteValues = {

	    bodyData.size[0],         bodyData.size[1],       bodyData.size[2],        bodyData.density,
	    bodyData.gravityScale,    bodyData.linearDamping, bodyData.angularDamping, bodyData.staticFriction,
	    bodyData.dynamicFriction, bodyData.restitution};
	if (std::any_of(finiteValues.begin(), finiteValues.end(),
	                [](float value) {

		                return !std::isfinite(value);

	                }) ||
	    !std::isfinite(bodyData.maximumDepenetrationVelocity)) {

		throw std::invalid_argument("PhysicsBodyのデータには有限値を指定してください。");

	}
	if (bodyData.linearDamping < 0.0f || bodyData.angularDamping < 0.0f) {

		throw std::invalid_argument("PhysicsBodyの減衰には0以上を指定してください。");

	}
	if (bodyData.staticFriction < 0.0f || bodyData.dynamicFriction < 0.0f || bodyData.restitution < 0.0f ||
	    bodyData.restitution > 1.0f) {

		throw std::invalid_argument("PhysicsBodyの摩擦には0以上を、反発係数には0から1を指定してください。");

	}
	if ((bodyData.collisionLayer & ~PhysicsCollisionLayerGameplayMask) != 0 ||
	    (bodyData.collisionMask & ~PhysicsCollisionLayerGameplayMask) != 0) {

		throw std::invalid_argument("PhysicsBodyの衝突レイヤーにはゲーム用レイヤーを指定してください。");

	}

	if (bodyData.size[0] <= 0.0f || bodyData.size[1] <= 0.0f || bodyData.size[2] <= 0.0f) {

		throw std::invalid_argument("PhysicsBodyの大きさには正の値を指定してください。");

	}
	settings.size = {bodyData.size[0], bodyData.size[1], bodyData.size[2]};
	settings.density = bodyData.density;
	settings.gravityScale = bodyData.gravityScale;
	settings.staticFriction = bodyData.staticFriction;
	settings.dynamicFriction = bodyData.dynamicFriction;
	settings.restitution = bodyData.restitution;
	settings.isTrigger = bodyData.isTrigger != 0;
	settings.debugDraw = bodyData.debugDraw != 0;
	settings.disableGravity = bodyData.disableGravity != 0;
	settings.disableCollision = bodyData.disableCollision != 0;
	settings.enableSpeculativeCcd = bodyData.enableSpeculativeCcd != 0;
	settings.solverPositionIterations = bodyData.solverPositionIterations;
	settings.solverVelocityIterations = bodyData.solverVelocityIterations;
	settings.maximumDepenetrationVelocity = bodyData.maximumDepenetrationVelocity;
	settings.collisionLayer = bodyData.collisionLayer;
	settings.collisionMask = bodyData.collisionMask;
	settings.collisionId = bodyData.collisionId;
	settings.ignoredCollisionIds = bodyData.ignoredCollisionIds;
	return settings;

}

/// <summary>
/// Physics Actorを生成する。
/// </summary>
/// <param name="body">操作対象Physics Body</param>
void NativeSubsystems::CreatePhysicsActor(RuntimePhysicsBody &body) {

	body.physicsHandle = m_physicsSystem.AddBody(body.transform, body.settings);
	if (body.settings.bodyType == PhysicsBodyType::Dynamic) {

		m_physicsSystem.SetBodyDamping(body.physicsHandle, body.linearDamping, body.angularDamping);

	}

}

/// <summary>
/// Audio Output Devicesを現在状態から再計算して同期する。
/// </summary>
void NativeSubsystems::RefreshAudioOutputDevices() {

	const std::string selectedDeviceName = m_audioSystem.GetRequestedOutputDeviceName();

	m_audioOutputDeviceNames = m_audioSystem.GetOutputDeviceNames();
	m_defaultAudioOutputDeviceName = m_audioSystem.GetDefaultOutputDeviceName();
	m_currentAudioOutputDeviceName = m_audioSystem.GetCurrentOutputDeviceName();
	m_selectedAudioOutputDeviceIndex = 0;
	if (!selectedDeviceName.empty()) {

		const auto selectedDeviceIterator =
		    std::find(m_audioOutputDeviceNames.begin(), m_audioOutputDeviceNames.end(), selectedDeviceName);
		if (selectedDeviceIterator != m_audioOutputDeviceNames.end()) {

			m_selectedAudioOutputDeviceIndex =
			    static_cast<int>(std::distance(m_audioOutputDeviceNames.begin(), selectedDeviceIterator)) + 1;

		}

	}

}

/// <summary>
/// Audio Output Deviceを適用する。
/// </summary>
void NativeSubsystems::ApplyAudioOutputDevice() {

	std::string deviceName;
	if (m_selectedAudioOutputDeviceIndex > 0) {

		const size_t deviceIndex = static_cast<size_t>(m_selectedAudioOutputDeviceIndex - 1);
		if (deviceIndex < m_audioOutputDeviceNames.size()) {

			deviceName = m_audioOutputDeviceNames[deviceIndex];

		}

	}

	if (!m_audioSystem.SetOutputDevice(deviceName)) {

		m_selectedAudioOutputDeviceIndex = 0;
		m_audioSystem.SetOutputDevice("");

	}
	RefreshAudioOutputDevices();

}

/// <summary>
/// 現在接続中の音声出力先を列挙する。
/// </summary>
/// <returns>切替先として受け付けるUTF-8名の一覧</returns>
std::vector<std::string> NativeSubsystems::GetAudioOutputDevices() {

	RequireAudioThread();
	RefreshAudioOutputDevices();
	return m_audioOutputDeviceNames;

}

/// <summary>
/// 実際に使用中の音声出力先を取得する。
/// </summary>
/// <returns>使用中のUTF-8名</returns>
std::string NativeSubsystems::GetCurrentAudioOutputDevice() const {

	RequireAudioThread();
	return m_audioSystem.GetCurrentOutputDeviceName();

}

/// <summary>
/// 既存の音源と再生状態を保って音声出力先を切り替える。
/// </summary>
/// <param name="deviceName">列挙された名前。空ならシステム既定</param>
void NativeSubsystems::SetAudioOutputDevice(const std::string &deviceName) {

	RequireAudioThread();
	// 機器の再接続や列挙順に依存せず、保存された名前で対象を決める。
	const auto devices = GetAudioOutputDevices();
	if (!deviceName.empty() && std::find(devices.begin(), devices.end(), deviceName) == devices.end()) {

		throw std::invalid_argument("音声出力デバイスが接続されていません。");

	}
	if (deviceName == m_audioSystem.GetRequestedOutputDeviceName()) {

		return;

	}
	if (!m_audioSystem.SetOutputDevice(deviceName)) {

		throw std::runtime_error("音声出力デバイスを変更できませんでした。");

	}
	RefreshAudioOutputDevices();

}

/// <summary>
/// 音声機器の操作が初期化したThread上かを検証する。
/// </summary>
void NativeSubsystems::RequireAudioThread() const {

	if (!m_initialized || m_audioThreadId != GetCurrentThreadId()) {

		throw std::logic_error("音声デバイスはCoreを初期化したスレッドから操作してください。");

	}

}
