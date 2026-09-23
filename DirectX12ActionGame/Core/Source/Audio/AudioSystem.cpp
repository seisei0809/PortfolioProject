#include "pch.h"

#include "AudioSystem.h"
#include "AssetPack.h"
#include "CoreUtilities.h"

namespace {

/// <summary>
/// DefaultRenderEndpointInfoで受け渡すDataをまとめる構造体。
/// </summary>
struct DefaultRenderEndpointInfo {

	// idを保持する。
	std::wstring id;
	// friendly Nameを保持する。
	std::wstring friendlyName;

};

/// <summary>
/// PreparedAudioDataで受け渡すDataをまとめる構造体。
/// </summary>
struct PreparedAudioData {

	// samplesを保持する。
	std::vector<ma_int16> samples;
	// channel Countを保持する。
	ma_uint32 channelCount = 0;
	// sample Rateを保持する。
	ma_uint32 sampleRate = 0;

};

/// <summary>
/// Prepared Audio Keyを構築する。
/// </summary>
/// <param name="filePath">対象FileのPath</param>
/// <param name="channelMode">Audio Channelの変換方法</param>
/// <returns>構築したPrepared Audio Keyを返す。</returns>
std::string BuildPreparedAudioKey(
	const std::filesystem::path& filePath,
	AudioChannelMode channelMode) {

	const std::u8string utf8Path = filePath.lexically_normal().generic_u8string();
	std::string key(utf8Path.begin(), utf8Path.end());
	key += channelMode == AudioChannelMode::Mono ? "|mono" : "|preserve";
	return key;

}

/// <summary>
/// miniaudioでAudio AssetをPCM SampleへDecodeする。
/// </summary>
/// <param name="filePath">対象FileのPath</param>
/// <param name="channelMode">Audio Channelの変換方法</param>
/// <returns>DecodeしたAudio Dataを返す。</returns>
PreparedAudioData DecodeAudioData(
	const std::filesystem::path& filePath,
	AudioChannelMode channelMode) {

	const ma_uint32 requestedChannelCount =
		channelMode == AudioChannelMode::Mono ? 1 : 0;
	const ma_decoder_config decoderConfig = ma_decoder_config_init(
		ma_format_s16,
		requestedChannelCount,
		0);

	ma_decoder decoder{};
	const AssetView audioAsset = AssetStore::Read(filePath);
	const ma_result initializeResult = ma_decoder_init_memory(
		audioAsset.data,
		audioAsset.size,
		&decoderConfig,
		&decoder);
	if (initializeResult != MA_SUCCESS) {

		std::ostringstream message;
		message
			<< "ma_decoder_init_memory failed: "
			<< ma_result_description(initializeResult);
		throw std::runtime_error(message.str());

	}

	ma_uint64 frameCount = 0;
	const ma_result lengthResult = ma_decoder_get_length_in_pcm_frames(
		&decoder,
		&frameCount);
	if (lengthResult != MA_SUCCESS || frameCount == 0) {

		ma_decoder_uninit(&decoder);
		throw std::runtime_error("Audio frame count could not be read.");

	}

	if (decoder.outputChannels == 0 ||
		frameCount > std::numeric_limits<size_t>::max() / decoder.outputChannels) {

		ma_decoder_uninit(&decoder);
		throw std::runtime_error("Decoded audio is too large.");

	}

	PreparedAudioData preparedAudio;
	preparedAudio.samples.resize(
		static_cast<size_t>(frameCount) * decoder.outputChannels);
	ma_uint64 framesRead = 0;
	const ma_result readResult = ma_decoder_read_pcm_frames(
		&decoder,
		preparedAudio.samples.data(),
		frameCount,
		&framesRead);
	preparedAudio.channelCount = decoder.outputChannels;
	preparedAudio.sampleRate = decoder.outputSampleRate;
	ma_decoder_uninit(&decoder);

	if ((readResult != MA_SUCCESS && readResult != MA_AT_END) || framesRead == 0) {

		throw std::runtime_error("Audio PCM frames could not be decoded.");

	}

	preparedAudio.samples.resize(
		static_cast<size_t>(framesRead) * preparedAudio.channelCount);
	return preparedAudio;

}

/// <summary>
/// UTF-16 Wide StringをUTF-8文字列へ変換する。
/// </summary>
/// <param name="text">設定または変換する文字列</param>
/// <returns>文字列変換結果を返す。</returns>
std::string WideStringToUtf8(std::wstring_view text) {

	try {

		return CoreUtilities::WideStringToUtf8(text);

	}
	catch (...) {

		return "";

	}

}

/// <summary>
/// Default Render Endpoint Infoを取得する。
/// </summary>
/// <returns>取得したDefaultRenderEndpointInfoを返す。</returns>
DefaultRenderEndpointInfo GetDefaultRenderEndpointInfo() {

	DefaultRenderEndpointInfo endpointInfo;

	ComPtr<IMMDeviceEnumerator> deviceEnumerator;
	const HRESULT createEnumeratorResult = CoCreateInstance(
		__uuidof(MMDeviceEnumerator),
		nullptr,
		CLSCTX_INPROC_SERVER,
		IID_PPV_ARGS(&deviceEnumerator));
	if (FAILED(createEnumeratorResult)) {

		return endpointInfo;

	}

	ComPtr<IMMDevice> defaultEndpoint;
	const HRESULT getEndpointResult = deviceEnumerator->GetDefaultAudioEndpoint(
		eRender,
		eConsole,
		&defaultEndpoint);
	if (FAILED(getEndpointResult)) {

		return endpointInfo;

	}

	LPWSTR endpointId = nullptr;
	const HRESULT getIdResult = defaultEndpoint->GetId(&endpointId);
	if (FAILED(getIdResult) || endpointId == nullptr) {

		return endpointInfo;

	}

	endpointInfo.id = endpointId;
	CoTaskMemFree(endpointId);

	ComPtr<IPropertyStore> propertyStore;
	if (SUCCEEDED(defaultEndpoint->OpenPropertyStore(
		STGM_READ,
		&propertyStore))) {

		PROPVARIANT friendlyName;
		PropVariantInit(&friendlyName);
		if (SUCCEEDED(propertyStore->GetValue(
			PKEY_Device_FriendlyName,
			&friendlyName)) &&
			friendlyName.vt == VT_LPWSTR &&
			friendlyName.pwszVal != nullptr) {

			endpointInfo.friendlyName = friendlyName.pwszVal;

		}
		PropVariantClear(&friendlyName);

	}

	return endpointInfo;

}

/// <summary>
/// Open Al Errorをクリアする。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool ClearOpenAlError() {

	bool foundError = false;
	while (alGetError() != AL_NO_ERROR) {

		foundError = true;

	}
	return foundError;

}

/// <summary>
/// To Open Al Coordinatesを変換する。
/// </summary>
/// <param name="directXCoordinates">DirectX左手座標系として解釈する場合はtrue</param>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT3 ConvertToOpenAlCoordinates(
	const DirectX::XMFLOAT3& directXCoordinates) {

	return {
		directXCoordinates.x,
		directXCoordinates.y,
		-directXCoordinates.z
	};

}

/// <summary>
/// 直前のOpenAL Errorを確認し、操作名を含む例外へ変換する。
/// </summary>
/// <param name="operation">失敗時Messageへ表示する操作名</param>
void ThrowIfOpenAlError(const char* operation) {

	const ALenum error = alGetError();
	if (error == AL_NO_ERROR) {

		return;

	}

	std::ostringstream message;
	message
		<< operation
		<< " failed with OpenAL error 0x"
		<< std::hex
		<< error;
	throw std::runtime_error(message.str());

}

/// <summary>
/// Open Al Formatを取得する。
/// </summary>
/// <param name="channelCount">channelの要素数</param>
/// <returns>取得したOpenAlFormatを返す。</returns>
ALenum GetOpenAlFormat(ma_uint32 channelCount) {

	if (channelCount == 1) {

		return AL_FORMAT_MONO16;

	}

	if (channelCount == 2) {

		return AL_FORMAT_STEREO16;

	}

	throw std::runtime_error("OpenAL playback supports one or two decoded channels.");

}

/// <summary>
/// Source Settingsを適用する。
/// </summary>
/// <param name="sourceId">操作対象sourceのRuntime ID</param>
/// <param name="settings">ApplySourceSettingsへ適用する設定Data</param>
/// <param name="openAlLooping">OpenAL SourceへLoop設定を反映する場合はtrue</param>
void ApplySourceSettings(
	ALuint sourceId,
	const AudioSourceSettings& settings,
	bool openAlLooping) {

	const DirectX::XMFLOAT3 openAlPosition = ConvertToOpenAlCoordinates(
		settings.spatial ? settings.position : DirectX::XMFLOAT3{});
	const DirectX::XMFLOAT3 openAlVelocity = ConvertToOpenAlCoordinates(
		settings.spatial ? settings.velocity : DirectX::XMFLOAT3{});

	alSourcei(sourceId, AL_LOOPING, openAlLooping ? AL_TRUE : AL_FALSE);
	alSourcef(sourceId, AL_GAIN, std::max(settings.gain, 0.0f));
	alSourcef(sourceId, AL_PITCH, std::max(settings.pitch, 0.01f));
	alSourcei(
		sourceId,
		AL_SOURCE_RELATIVE,
		settings.spatial ? AL_FALSE : AL_TRUE);
	alSource3f(
		sourceId,
		AL_POSITION,
		openAlPosition.x,
		openAlPosition.y,
		openAlPosition.z);
	alSource3f(
		sourceId,
		AL_VELOCITY,
		openAlVelocity.x,
		openAlVelocity.y,
		openAlVelocity.z);
	alSourcef(
		sourceId,
		AL_ROLLOFF_FACTOR,
		settings.spatial ? std::max(settings.rolloffFactor, 0.0f) : 0.0f);
	const float referenceDistance =
		std::max(settings.referenceDistance, 0.01f);
	alSourcef(sourceId, AL_REFERENCE_DISTANCE, referenceDistance);
	alSourcef(
		sourceId,
		AL_MAX_DISTANCE,
		std::max(settings.maximumDistance, referenceDistance));

}

/// <summary>
/// Device Name Listを文字列またはJSON値から解析する。
/// </summary>
/// <param name="deviceNames">列挙したAudio Output Device名一覧</param>
/// <returns>解析したDevice Name Listを返す。</returns>
std::vector<std::string> ParseDeviceNameList(const ALCchar* deviceNames) {

	std::vector<std::string> names;
	if (deviceNames == nullptr) {

		return names;

	}

	for (const ALCchar* name = deviceNames;
		*name != '\0';
		name += std::strlen(name) + 1) {

		if (std::find(names.begin(), names.end(), name) == names.end()) {

			names.emplace_back(name);

		}

	}

	return names;

}

}

/// <summary>
/// AudioSystemで受け渡すDataをまとめる構造体。
/// </summary>
struct AudioSystem::Implementation {

	/// <summary>
	/// SourceRecordで受け渡すDataをまとめる構造体。
	/// </summary>
	struct SourceRecord {

		// source Idを保持する。
		ALuint sourceId = 0;
		// buffer Handleを保持する。
		AudioBufferHandle bufferHandle = InvalidAudioBufferHandle;

	};

	/// <summary>
	/// Buffer Idを取得する。
	/// </summary>
	/// <param name="bufferHandle">対象Audio BufferのHandle</param>
	/// <returns>取得したBufferIdを返す。</returns>
	ALuint GetBufferId(AudioBufferHandle bufferHandle) const{

		const auto iterator = buffers.find(bufferHandle);
		if (iterator == buffers.end()) {

			throw std::runtime_error("Audio buffer handle was not found.");

		}

		return iterator->second;

	}

	/// <summary>
	/// Sourceを取得する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <returns>取得したSourceを返す。</returns>
	SourceRecord& GetSource(AudioSourceHandle sourceHandle) {

		const auto iterator = sources.find(sourceHandle);
		if (iterator == sources.end()) {

			throw std::runtime_error("Audio source handle was not found.");

		}

		return iterator->second;

	}

	/// <summary>
	/// Sourceを取得する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <returns>取得したSourceを返す。</returns>
	const SourceRecord& GetSource(AudioSourceHandle sourceHandle) const{

		const auto iterator = sources.find(sourceHandle);
		if (iterator == sources.end()) {

			throw std::runtime_error("Audio source handle was not found.");

		}

		return iterator->second;

	}

	/// <summary>
	/// Audio Output Device消失時にOS Default Deviceへの復帰を要求する。
	/// </summary>
	void RequestDefaultDeviceRecovery() {

		requestedDeviceName.clear();
		lastDefaultEndpointId.clear();
		defaultDeviceCheckElapsedSeconds = 0.5f;

	}

	/// <summary>
	/// OpenAL Sourceを停止・削除し、Handleを無効化する。
	/// </summary>
	/// <param name="source">変換または再生元となるSource Resource</param>
	void DeleteSource(SourceRecord& source) {

		alSourceStop(source.sourceId);
		alDeleteSources(1, &source.sourceId);

	}

	// deviceを保持する。
	ALCdevice* device = nullptr;
	// contextを保持する。
	ALCcontext* context = nullptr;
	// buffersを保持する。
	std::unordered_map<AudioBufferHandle, ALuint> buffers;
	// sourcesを保持する。
	std::unordered_map<AudioSourceHandle, SourceRecord> sources;
	// prepared Audio Mutexを保持する。
	std::mutex preparedAudioMutex;
	// prepared Audioを保持する。
	std::unordered_map<std::string, std::shared_ptr<const PreparedAudioData>> preparedAudio;
	// next Buffer Handleを保持する。
	AudioBufferHandle nextBufferHandle = 1;
	// next Source Handleを保持する。
	AudioSourceHandle nextSourceHandle = 1;
	// requested Device Nameを保持する。
	std::string requestedDeviceName;
	// last Default Endpoint Idを保持する。
	std::wstring lastDefaultEndpointId;
	// default Device Check Elapsed Secondsを保持する。
	float defaultDeviceCheckElapsedSeconds = 0.0f;
	// initializedかどうかを保持する。
	bool initialized = false;

};

/// <summary>
/// Audio Systemを初期化する。
/// </summary>
AudioSystem::AudioSystem()
	: m_implementation(std::make_unique<Implementation>()) {

}

/// <summary>
/// Audio Systemを破棄する。
/// </summary>
AudioSystem::~AudioSystem() {

	Shutdown();

}

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
void AudioSystem::Initialize() {

	if (m_implementation->initialized) {

		return;

	}

	m_implementation->device = alcOpenDevice(nullptr);
	if (m_implementation->device == nullptr) {

		throw std::runtime_error("alcOpenDevice failed.");

	}

	if (alcIsExtensionPresent(
		m_implementation->device,
		"ALC_SOFT_HRTF") == ALC_TRUE) {

		const ALCint contextAttributes[] = {
			ALC_HRTF_SOFT,
			ALC_TRUE,
			0
		};
		m_implementation->context = alcCreateContext(
			m_implementation->device,
			contextAttributes);

	}

	if (m_implementation->context == nullptr) {

		m_implementation->context = alcCreateContext(
			m_implementation->device,
			nullptr);

	}

	if (m_implementation->context == nullptr) {

		alcCloseDevice(m_implementation->device);
		m_implementation->device = nullptr;
		throw std::runtime_error("alcCreateContext failed.");

	}

	if (alcMakeContextCurrent(m_implementation->context) == ALC_FALSE) {

		alcDestroyContext(m_implementation->context);
		alcCloseDevice(m_implementation->device);
		m_implementation->context = nullptr;
		m_implementation->device = nullptr;
		throw std::runtime_error("alcMakeContextCurrent failed.");

	}

	m_implementation->initialized = true;
	m_implementation->lastDefaultEndpointId = GetDefaultRenderEndpointInfo().id;
	try {

		ClearOpenAlError();
		alDistanceModel(AL_INVERSE_DISTANCE_CLAMPED);
		alDopplerFactor(1.0f);
		alSpeedOfSound(343.0f);
		ThrowIfOpenAlError("OpenAL global setup");

	}
	catch (...) {

		Shutdown();
		throw;

	}

}

/// <summary>
/// 所有するResourceを終了処理して解放する。
/// </summary>
void AudioSystem::Shutdown() {

	if (!m_implementation || !m_implementation->initialized) {

		return;

	}

	if (m_implementation->context != nullptr) {

		alcMakeContextCurrent(m_implementation->context);

	}

	for (auto& [sourceHandle, source] : m_implementation->sources) {

		static_cast<void>(sourceHandle);
		m_implementation->DeleteSource(source);

	}
	m_implementation->sources.clear();

	for (const auto& [bufferHandle, bufferId] : m_implementation->buffers) {

		static_cast<void>(bufferHandle);
		alDeleteBuffers(1, &bufferId);

	}
	m_implementation->buffers.clear();
	{

		std::scoped_lock lock(m_implementation->preparedAudioMutex);
		m_implementation->preparedAudio.clear();

	}

	alcMakeContextCurrent(nullptr);
	if (m_implementation->context != nullptr) {

		alcDestroyContext(m_implementation->context);
		m_implementation->context = nullptr;

	}
	if (m_implementation->device != nullptr) {

		alcCloseDevice(m_implementation->device);
		m_implementation->device = nullptr;

	}

	m_implementation->initialized = false;
	m_implementation->requestedDeviceName.clear();
	m_implementation->lastDefaultEndpointId.clear();
	m_implementation->defaultDeviceCheckElapsedSeconds = 0.0f;

}

/// <summary>
/// Initializedかどうかを確認する。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool AudioSystem::IsInitialized() const{

	return m_implementation->initialized;

}

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void AudioSystem::Update(float deltaSeconds) {

	if (m_implementation->requestedDeviceName.empty()) {

		m_implementation->defaultDeviceCheckElapsedSeconds +=
			std::max(deltaSeconds, 0.0f);
		if (m_implementation->defaultDeviceCheckElapsedSeconds >= 0.5f) {

			m_implementation->defaultDeviceCheckElapsedSeconds = 0.0f;
			const std::wstring defaultEndpointId =
				GetDefaultRenderEndpointInfo().id;
			if (!defaultEndpointId.empty() &&
				defaultEndpointId != m_implementation->lastDefaultEndpointId) {

				SetOutputDevice("");

			}

		}

	}

}

/// <summary>
/// Output Device Namesを取得する。
/// </summary>
/// <returns>取得したOutput Device Namesを返す。</returns>
std::vector<std::string> AudioSystem::GetOutputDeviceNames() const{

	const bool enumerateAllSupported =
		alcIsExtensionPresent(nullptr, "ALC_ENUMERATE_ALL_EXT") == ALC_TRUE;
	const ALCenum deviceSpecifier = enumerateAllSupported
		? ALC_ALL_DEVICES_SPECIFIER
		: ALC_DEVICE_SPECIFIER;
	return ParseDeviceNameList(alcGetString(nullptr, deviceSpecifier));

}

/// <summary>
/// Default Output Device Nameを取得する。
/// </summary>
/// <returns>取得したDefault Output Device Nameを返す。</returns>
std::string AudioSystem::GetDefaultOutputDeviceName() const{

	const DefaultRenderEndpointInfo endpointInfo =
		GetDefaultRenderEndpointInfo();
	return WideStringToUtf8(endpointInfo.friendlyName);

}

/// <summary>
/// Current Output Device Nameを取得する。
/// </summary>
/// <returns>取得したCurrent Output Device Nameを返す。</returns>
std::string AudioSystem::GetCurrentOutputDeviceName() const{

	if (!m_implementation->initialized) {

		return "";

	}

	const bool enumerateAllSupported = alcIsExtensionPresent(
		m_implementation->device,
		"ALC_ENUMERATE_ALL_EXT") == ALC_TRUE;
	const ALCenum deviceSpecifier = enumerateAllSupported
		? ALC_ALL_DEVICES_SPECIFIER
		: ALC_DEVICE_SPECIFIER;
	const ALCchar* deviceName = alcGetString(
		m_implementation->device,
		deviceSpecifier);
	return deviceName != nullptr ? deviceName : "";

}

/// <summary>
/// Output Deviceを設定する。
/// </summary>
/// <param name="deviceName">切替先Audio Device名</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool AudioSystem::SetOutputDevice(const std::string& deviceName) {

	if (!m_implementation->initialized) {

		return false;

	}
	m_implementation->requestedDeviceName = deviceName;
	m_implementation->defaultDeviceCheckElapsedSeconds = 0.0f;

	if (alcIsExtensionPresent(
		m_implementation->device,
		"ALC_SOFT_reopen_device") != ALC_TRUE) {

		return false;

	}

	const auto reopenDevice = reinterpret_cast<LPALCREOPENDEVICESOFT>(
		alcGetProcAddress(
			m_implementation->device,
			"alcReopenDeviceSOFT"));
	if (reopenDevice == nullptr) {

		return false;

	}

	while (alcGetError(m_implementation->device) != ALC_NO_ERROR) {

	}
	const ALCchar* requestedDeviceName =
		deviceName.empty() ? nullptr : deviceName.c_str();
	if (reopenDevice(
		m_implementation->device,
		requestedDeviceName,
		nullptr) == ALC_FALSE) {

		return false;

	}

	m_implementation->lastDefaultEndpointId = GetDefaultRenderEndpointInfo().id;
	return true;

}

/// <summary>
/// Bufferを事前準備する。
/// </summary>
/// <param name="filePath">対象FileのPath</param>
/// <param name="channelMode">Audio Channelの変換方法</param>
void AudioSystem::PrepareBuffer(
	const std::filesystem::path& filePath,
	AudioChannelMode channelMode) {

	const std::string cacheKey = BuildPreparedAudioKey(filePath, channelMode);
	{

		std::scoped_lock lock(m_implementation->preparedAudioMutex);
		if (m_implementation->preparedAudio.contains(cacheKey)) {

			return;

		}

	}

	// DecodeはOpenAL Contextへ触れないため、Main Thread外で実行できる。
	auto preparedAudio = std::make_shared<PreparedAudioData>(
		DecodeAudioData(filePath, channelMode));
	{

		std::scoped_lock lock(m_implementation->preparedAudioMutex);
		m_implementation->preparedAudio.emplace(cacheKey, std::move(preparedAudio));

	}

}

/// <summary>
/// Bufferを読み込む。
/// </summary>
/// <param name="filePath">対象FileのPath</param>
/// <param name="channelMode">Audio Channelの変換方法</param>
/// <returns>読み込んだBufferを返す。</returns>
AudioBufferHandle AudioSystem::LoadBuffer(
	const std::filesystem::path& filePath,
	AudioChannelMode channelMode) {

	if (!m_implementation->initialized) {

		throw std::runtime_error("AudioSystem is not initialized.");

	}

	const std::string cacheKey = BuildPreparedAudioKey(filePath, channelMode);
	std::shared_ptr<const PreparedAudioData> preparedAudio;
	{

		std::scoped_lock lock(m_implementation->preparedAudioMutex);
		const auto iterator = m_implementation->preparedAudio.find(cacheKey);
		if (iterator != m_implementation->preparedAudio.end()) {

			preparedAudio = iterator->second;

		}

	}
	if (preparedAudio == nullptr) {

		PrepareBuffer(filePath, channelMode);
		std::scoped_lock lock(m_implementation->preparedAudioMutex);
		preparedAudio = m_implementation->preparedAudio.at(cacheKey);

	}

	const size_t byteCount = preparedAudio->samples.size() * sizeof(ma_int16);
	if (byteCount > static_cast<size_t>(std::numeric_limits<ALsizei>::max())) {

		throw std::runtime_error("Decoded audio exceeds the OpenAL buffer size.");

	}

	ClearOpenAlError();
	ALuint bufferId = 0;
	alGenBuffers(1, &bufferId);
	ThrowIfOpenAlError("alGenBuffers");

	try {

			alBufferData(
				bufferId,
				GetOpenAlFormat(preparedAudio->channelCount),
				preparedAudio->samples.data(),
				static_cast<ALsizei>(byteCount),
				static_cast<ALsizei>(preparedAudio->sampleRate));
		ThrowIfOpenAlError("alBufferData");

	}
	catch (...) {

		alDeleteBuffers(1, &bufferId);
		throw;

	}

	const AudioBufferHandle bufferHandle =
		m_implementation->nextBufferHandle++;
	m_implementation->buffers.emplace(bufferHandle, bufferId);
	return bufferHandle;

}

/// <summary>
/// Bufferを破棄する。
/// </summary>
/// <param name="bufferHandle">対象Audio BufferのHandle</param>
void AudioSystem::DestroyBuffer(AudioBufferHandle bufferHandle) {

	for (auto iterator = m_implementation->sources.begin();
		iterator != m_implementation->sources.end();) {

		if (iterator->second.bufferHandle != bufferHandle) {

			++iterator;
			continue;

		}

		m_implementation->DeleteSource(iterator->second);
		iterator = m_implementation->sources.erase(iterator);

	}

	const auto bufferIterator = m_implementation->buffers.find(bufferHandle);
	if (bufferIterator == m_implementation->buffers.end()) {

		return;

	}

	alDeleteBuffers(1, &bufferIterator->second);
	m_implementation->buffers.erase(bufferIterator);

}

/// <summary>
/// Sourceを生成する。
/// </summary>
/// <param name="bufferHandle">対象Audio BufferのHandle</param>
/// <param name="settings">CreateSourceへ適用する設定Data</param>
/// <returns>生成したSourceを返す。</returns>
AudioSourceHandle AudioSystem::CreateSource(
	AudioBufferHandle bufferHandle,
	const AudioSourceSettings& settings) {

	const ALuint bufferId = m_implementation->GetBufferId(bufferHandle);

	ClearOpenAlError();
	ALuint sourceId = 0;
	alGenSources(1, &sourceId);
	ThrowIfOpenAlError("alGenSources");

	try {

		alSourcei(sourceId, AL_BUFFER, static_cast<ALint>(bufferId));
		ApplySourceSettings(sourceId, settings, settings.loop);
		ThrowIfOpenAlError("OpenAL source setup");

	}
	catch (...) {

		alDeleteSources(1, &sourceId);
		throw;

	}

	const AudioSourceHandle sourceHandle =
		m_implementation->nextSourceHandle++;
	Implementation::SourceRecord source;
	source.sourceId = sourceId;
	source.bufferHandle = bufferHandle;
	m_implementation->sources.emplace(sourceHandle, std::move(source));
	return sourceHandle;

}

/// <summary>
/// Sourceを破棄する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
void AudioSystem::DestroySource(AudioSourceHandle sourceHandle) {

	const auto iterator = m_implementation->sources.find(sourceHandle);
	if (iterator == m_implementation->sources.end()) {

		return;

	}

	m_implementation->DeleteSource(iterator->second);
	m_implementation->sources.erase(iterator);

}

/// <summary>
/// 対象を再生する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
void AudioSystem::Play(AudioSourceHandle sourceHandle) {

	ClearOpenAlError();
	Implementation::SourceRecord& source =
		m_implementation->GetSource(sourceHandle);
	alSourcePlay(source.sourceId);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

/// <summary>
/// 対象を一時停止する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
void AudioSystem::Pause(AudioSourceHandle sourceHandle) {

	ClearOpenAlError();
	Implementation::SourceRecord& source =
		m_implementation->GetSource(sourceHandle);
	alSourcePause(source.sourceId);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

/// <summary>
/// 対象を停止する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
void AudioSystem::Stop(AudioSourceHandle sourceHandle) {

	ClearOpenAlError();
	Implementation::SourceRecord& source =
		m_implementation->GetSource(sourceHandle);
	alSourceStop(source.sourceId);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

/// <summary>
/// Playingかどうかを確認する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool AudioSystem::IsPlaying(AudioSourceHandle sourceHandle) const{

	return GetPlaybackState(sourceHandle) == AudioPlaybackState::Playing;

}

/// <summary>
/// Playback Stateを取得する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>取得したPlaybackStateを返す。</returns>
AudioPlaybackState AudioSystem::GetPlaybackState(
	AudioSourceHandle sourceHandle) const{

	ClearOpenAlError();
	const Implementation::SourceRecord& source =
		m_implementation->GetSource(sourceHandle);
	ALint sourceState = AL_STOPPED;
	alGetSourcei(source.sourceId, AL_SOURCE_STATE, &sourceState);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();
		return AudioPlaybackState::Stopped;

	}
	if (sourceState == AL_PLAYING) {

		return AudioPlaybackState::Playing;

	}

	if (sourceState == AL_PAUSED) {

		return AudioPlaybackState::Paused;

	}

	return AudioPlaybackState::Stopped;

}

/// <summary>
/// Loopを設定する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <param name="loop">Loop再生する場合はtrue</param>
void AudioSystem::SetLoop(AudioSourceHandle sourceHandle, bool loop) {

	ClearOpenAlError();
	Implementation::SourceRecord& source =
		m_implementation->GetSource(sourceHandle);
	alSourcei(source.sourceId, AL_LOOPING, loop ? AL_TRUE : AL_FALSE);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

/// <summary>
/// Gainを設定する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <param name="gain">Audio SourceのGain</param>
void AudioSystem::SetGain(AudioSourceHandle sourceHandle, float gain) {

	ClearOpenAlError();
	const ALuint sourceId = m_implementation->GetSource(sourceHandle).sourceId;
	alSourcef(sourceId, AL_GAIN, std::max(gain, 0.0f));
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

/// <summary>
/// Pitchを設定する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <param name="pitch">Audio Sourceの再生Pitch倍率</param>
void AudioSystem::SetPitch(AudioSourceHandle sourceHandle, float pitch) {

	ClearOpenAlError();
	const ALuint sourceId = m_implementation->GetSource(sourceHandle).sourceId;
	alSourcef(sourceId, AL_PITCH, std::max(pitch, 0.01f));
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

/// <summary>
/// Source Positionを設定する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <param name="position">対象のPosition</param>
void AudioSystem::SetSourcePosition(
	AudioSourceHandle sourceHandle,
	const DirectX::XMFLOAT3& position) {

	ClearOpenAlError();
	const ALuint sourceId = m_implementation->GetSource(sourceHandle).sourceId;
	const DirectX::XMFLOAT3 openAlPosition =
		ConvertToOpenAlCoordinates(position);
	alSource3f(
		sourceId,
		AL_POSITION,
		openAlPosition.x,
		openAlPosition.y,
		openAlPosition.z);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

/// <summary>
/// Source Velocityを設定する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
void AudioSystem::SetSourceVelocity(
	AudioSourceHandle sourceHandle,
	const DirectX::XMFLOAT3& velocity) {

	ClearOpenAlError();
	const ALuint sourceId = m_implementation->GetSource(sourceHandle).sourceId;
	const DirectX::XMFLOAT3 openAlVelocity =
		ConvertToOpenAlCoordinates(velocity);
	alSource3f(
		sourceId,
		AL_VELOCITY,
		openAlVelocity.x,
		openAlVelocity.y,
		openAlVelocity.z);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

/// <summary>
/// Listenerを設定する。
/// </summary>
/// <param name="position">対象のPosition</param>
/// <param name="forward">CameraまたはListenerの前方向Vector</param>
/// <param name="up">CameraまたはListenerの上方向Vector</param>
/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
void AudioSystem::SetListener(
	const DirectX::XMFLOAT3& position,
	const DirectX::XMFLOAT3& forward,
	const DirectX::XMFLOAT3& up,
	const DirectX::XMFLOAT3& velocity) {

	const DirectX::XMFLOAT3 openAlPosition =
		ConvertToOpenAlCoordinates(position);
	const DirectX::XMFLOAT3 openAlForward =
		ConvertToOpenAlCoordinates(forward);
	const DirectX::XMFLOAT3 openAlUp = ConvertToOpenAlCoordinates(up);
	const DirectX::XMFLOAT3 openAlVelocity =
		ConvertToOpenAlCoordinates(velocity);
	const ALfloat orientation[] = {
		openAlForward.x,
		openAlForward.y,
		openAlForward.z,
		openAlUp.x,
		openAlUp.y,
		openAlUp.z
	};

	ClearOpenAlError();
	alListener3f(
		AL_POSITION,
		openAlPosition.x,
		openAlPosition.y,
		openAlPosition.z);
	alListener3f(
		AL_VELOCITY,
		openAlVelocity.x,
		openAlVelocity.y,
		openAlVelocity.z);
	alListenerfv(AL_ORIENTATION, orientation);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}
