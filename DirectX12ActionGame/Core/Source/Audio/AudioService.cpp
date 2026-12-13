#include "pch.h"

#include "AudioService.h"
#include "CoreUtilities.h"
#include "RuntimeTable.h"

/// <summary>
/// 音声機器と音源を解放する。
/// </summary>
AudioService::~AudioService() {

	Shutdown();

}

/// <summary>
/// 音声機器を開き、出力先の一覧と最初のListenerを設定する。
/// </summary>
/// <param name="initialCamera">最初のAudio Listenerに使うCamera Data</param>
/// <param name="dopplerFactor">音源・聞く位置の速さで音の高さを変える強さ</param>
void AudioService::Initialize(const CoreCameraData &initialCamera, float dopplerFactor) {

	if (m_initialized) {

		return;

	}

	// 途中で失敗しても、開いた音声機器を必ず閉じる。
	try {

		const auto audioStartTime = std::chrono::steady_clock::now();
		m_audioThreadId = GetCurrentThreadId();
		m_audioSystem.Initialize(dopplerFactor);
		RefreshAudioOutputDevices();
		m_audioDeviceInitializationTimeMilliseconds =
		    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - audioStartTime).count();
		m_previousListenerPosition = {initialCamera.position[0], initialCamera.position[1], initialCamera.position[2]};
		UpdateAudioListener(initialCamera, 0.0);
		m_initialized = true;

	} catch (...) {

		Shutdown();
		throw;

	}

}

/// <summary>
/// 音源を破棄して音声機器を閉じる。
/// </summary>
void AudioService::Shutdown() {

	for (const RuntimeAudioSource &source : m_audioSources) {

		if (source.sourceHandle != InvalidAudioSourceHandle) {

			m_audioSystem.DestroySource(source.sourceHandle);

		}
		if (source.bufferHandle != InvalidAudioBufferHandle) {

			m_audioSystem.DestroyBuffer(source.bufferHandle);

		}

	}
	m_audioSources.clear();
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
/// 音源の状態を進め、0.5秒ごとに再生機器の一覧を取り直す。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void AudioService::UpdateAudio(float deltaSeconds) {

	m_audioSystem.Update(deltaSeconds);
	m_audioDeviceUiRefreshElapsedSeconds += std::max(deltaSeconds, 0.0f);
	if (m_audioDeviceUiRefreshElapsedSeconds >= 0.5f) {

		m_audioDeviceUiRefreshElapsedSeconds = 0.0f;
		RefreshAudioOutputDevices();

	}

}

/// <summary>
/// 聞く位置と向きを、Cameraに合わせる。
/// </summary>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void AudioService::UpdateAudioListener(const CoreCameraData &camera, double deltaSeconds) {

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
/// Debug表示に出す出力先と音源の数を返す。
/// </summary>
/// <returns>取得したAudioDebugStateを返す。</returns>
AudioDebugState AudioService::GetAudioDebugState() const {

	AudioDebugState state;
	state.outputDeviceNames = &m_audioOutputDeviceNames;
	state.defaultOutputDeviceName = &m_defaultAudioOutputDeviceName;
	state.currentOutputDeviceName = &m_currentAudioOutputDeviceName;
	state.selectedOutputDeviceIndex = m_selectedAudioOutputDeviceIndex;
	state.initializationTimeMilliseconds = m_audioDeviceInitializationTimeMilliseconds;
	return state;

}

/// <summary>
/// Debug表示で選んだ出力先の番号を覚える。
/// </summary>
/// <param name="selectedIndex">選んだ再生機器の番号</param>
void AudioService::SetSelectedAudioOutputDeviceIndex(int selectedIndex) {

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
void AudioService::PrepareAudioAsset(const std::filesystem::path &audioPath, bool spatial) {

	m_audioSystem.PrepareBuffer(audioPath, spatial ? AudioChannelMode::Mono : AudioChannelMode::Preserve);

}

/// <summary>
/// 準備済みの音から音源を作り、実行時IDを返す。
/// </summary>
/// <param name="audioPath">Audio AssetのPath</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
/// <returns>作った音源のID</returns>
std::uint64_t AudioService::CreateAudioSource(const std::filesystem::path &audioPath,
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
/// 音源の音量・高さ・位置・繰り返しを変える。
/// </summary>
/// <param name="audioSourceId">音源の実行時ID</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
void AudioService::SetAudioSourceData(std::uint64_t audioSourceId, const CoreAudioSourceData &sourceData) {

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
/// <param name="audioSourceId">音源の実行時ID</param>
void AudioService::PlayAudioSource(std::uint64_t audioSourceId) {

	m_audioSystem.Play(FindAudioSource(audioSourceId).sourceHandle);

}

/// <summary>
/// Audio Sourceを一時停止する。
/// </summary>
/// <param name="audioSourceId">音源の実行時ID</param>
void AudioService::PauseAudioSource(std::uint64_t audioSourceId) {

	m_audioSystem.Pause(FindAudioSource(audioSourceId).sourceHandle);

}

/// <summary>
/// Audio Sourceを停止する。
/// </summary>
/// <param name="audioSourceId">音源の実行時ID</param>
void AudioService::StopAudioSource(std::uint64_t audioSourceId) {

	m_audioSystem.Stop(FindAudioSource(audioSourceId).sourceHandle);

}

/// <summary>
/// 音源の素材内の再生位置を取得する。
/// </summary>
/// <param name="audioSourceId">音源の実行時ID</param>
/// <returns>素材内の秒数</returns>
float AudioService::GetAudioSourcePlaybackSeconds(std::uint64_t audioSourceId) {

	return m_audioSystem.GetPlaybackSeconds(FindAudioSource(audioSourceId).sourceHandle);

}

/// <summary>
/// Audio Sourceを破棄する。
/// </summary>
/// <param name="audioSourceId">音源の実行時ID</param>
void AudioService::DestroyAudioSource(std::uint64_t audioSourceId) {

	const auto iterator = FindRuntimeEntry(m_audioSources, audioSourceId, "AudioSource");
	m_audioSystem.DestroySource(iterator->sourceHandle);
	m_audioSystem.DestroyBuffer(iterator->bufferHandle);
	m_audioSources.erase(iterator);

}

/// <summary>
/// Audio Sourceを検索する。
/// </summary>
/// <param name="audioSourceId">音源の実行時ID</param>
/// <returns>検索したAudio Sourceを返す。</returns>
AudioService::RuntimeAudioSource &AudioService::FindAudioSource(std::uint64_t audioSourceId) {

	const auto iterator = FindRuntimeEntry(m_audioSources, audioSourceId, "AudioSource");
	return *iterator;

}

/// <summary>
/// C APIの音源の指定を、内部の設定へ変換する。
/// </summary>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
/// <returns>Coreの再生設定</returns>
AudioSourceSettings AudioService::CreateAudioSourceSettings(const CoreAudioSourceData &sourceData) const {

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
/// 音声出力先の一覧と、既定・今の出力先を読み直す。選んでいる出力先が一覧に無ければ番号を0（既定）にする。
/// </summary>
void AudioService::RefreshAudioOutputDevices() {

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
/// 出力先を切り替える。失敗したら元の出力先のまま続ける。
/// </summary>
void AudioService::ApplyAudioOutputDevice() {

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
std::vector<std::string> AudioService::GetAudioOutputDevices() {

	RequireAudioThread();
	RefreshAudioOutputDevices();
	return m_audioOutputDeviceNames;

}

/// <summary>
/// 実際に使用中の音声出力先を取得する。
/// </summary>
/// <returns>使用中のUTF-8名</returns>
std::string AudioService::GetCurrentAudioOutputDevice() const {

	RequireAudioThread();
	return m_audioSystem.GetCurrentOutputDeviceName();

}

/// <summary>
/// 既存の音源と再生状態を保って音声出力先を切り替える。
/// </summary>
/// <param name="deviceName">列挙された名前。空ならシステム既定</param>
void AudioService::SetAudioOutputDevice(const std::string &deviceName) {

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
void AudioService::RequireAudioThread() const {

	if (!m_initialized || m_audioThreadId != GetCurrentThreadId()) {

		throw std::logic_error("音声デバイスはCoreを初期化したスレッドから操作してください。");

	}

}
