#include "pch.h"

#include "AudioSystem.h"

namespace{

struct DefaultRenderEndpointInfo{

	std::wstring id;
	std::wstring friendlyName;

};

std::string WideStringToUtf8(std::wstring_view text){

	if (text.empty()){

		return "";

	}

	const int utf8Length = WideCharToMultiByte(
		CP_UTF8,
		0,
		text.data(),
		static_cast<int>(text.size()),
		nullptr,
		0,
		nullptr,
		nullptr);
	if (utf8Length <= 0){

		return "";

	}

	std::string utf8Text(static_cast<size_t>(utf8Length), '\0');
	WideCharToMultiByte(
		CP_UTF8,
		0,
		text.data(),
		static_cast<int>(text.size()),
		utf8Text.data(),
		utf8Length,
		nullptr,
		nullptr);
	return utf8Text;

}

DefaultRenderEndpointInfo GetDefaultRenderEndpointInfo(){

	DefaultRenderEndpointInfo endpointInfo;

	ComPtr<IMMDeviceEnumerator> deviceEnumerator;
	const HRESULT createEnumeratorResult = CoCreateInstance(
		__uuidof(MMDeviceEnumerator),
		nullptr,
		CLSCTX_INPROC_SERVER,
		IID_PPV_ARGS(&deviceEnumerator));
	if (FAILED(createEnumeratorResult)){

		return endpointInfo;

	}

	ComPtr<IMMDevice> defaultEndpoint;
	const HRESULT getEndpointResult = deviceEnumerator->GetDefaultAudioEndpoint(
		eRender,
		eConsole,
		&defaultEndpoint);
	if (FAILED(getEndpointResult)){

		return endpointInfo;

	}

	LPWSTR endpointId = nullptr;
	const HRESULT getIdResult = defaultEndpoint->GetId(&endpointId);
	if (FAILED(getIdResult) || endpointId == nullptr){

		return endpointInfo;

	}

	endpointInfo.id = endpointId;
	CoTaskMemFree(endpointId);

	ComPtr<IPropertyStore> propertyStore;
	if (SUCCEEDED(defaultEndpoint->OpenPropertyStore(
		STGM_READ,
		&propertyStore))){

		PROPVARIANT friendlyName;
		PropVariantInit(&friendlyName);
		if (SUCCEEDED(propertyStore->GetValue(
			PKEY_Device_FriendlyName,
			&friendlyName)) &&
			friendlyName.vt == VT_LPWSTR &&
			friendlyName.pwszVal != nullptr){

			endpointInfo.friendlyName = friendlyName.pwszVal;

		}
		PropVariantClear(&friendlyName);

	}

	return endpointInfo;

}

bool ClearOpenAlError(){

	bool foundError = false;
	while (alGetError() != AL_NO_ERROR){

		foundError = true;

	}
	return foundError;

}

DirectX::XMFLOAT3 ConvertToOpenAlCoordinates(
	const DirectX::XMFLOAT3& directXCoordinates){

	return {
		directXCoordinates.x,
		directXCoordinates.y,
		-directXCoordinates.z
	};

}

void ThrowIfOpenAlError(const char* operation){

	const ALenum error = alGetError();
	if (error == AL_NO_ERROR){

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

ALenum GetOpenAlFormat(ma_uint32 channelCount){

	if (channelCount == 1){

		return AL_FORMAT_MONO16;

	}

	if (channelCount == 2){

		return AL_FORMAT_STEREO16;

	}

	throw std::runtime_error("OpenAL playback supports one or two decoded channels.");

}

void ApplySourceSettings(
	ALuint sourceId,
	const AudioSourceSettings& settings,
	bool openAlLooping){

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

std::vector<std::string> ParseDeviceNameList(const ALCchar* deviceNames){

	std::vector<std::string> names;
	if (deviceNames == nullptr){

		return names;

	}

	for (const ALCchar* name = deviceNames;
		*name != '\0';
		name += std::strlen(name) + 1){

		if (std::find(names.begin(), names.end(), name) == names.end()){

			names.emplace_back(name);

		}

	}

	return names;

}

}

struct AudioSystem::Implementation{

	struct SourceRecord{

		ALuint sourceId = 0;
		AudioBufferHandle bufferHandle = InvalidAudioBufferHandle;

	};

	ALuint GetBufferId(AudioBufferHandle bufferHandle) const{

		const auto iterator = buffers.find(bufferHandle);
		if (iterator == buffers.end()){

			throw std::runtime_error("Audio buffer handle was not found.");

		}

		return iterator->second;

	}

	SourceRecord& GetSource(AudioSourceHandle sourceHandle){

		const auto iterator = sources.find(sourceHandle);
		if (iterator == sources.end()){

			throw std::runtime_error("Audio source handle was not found.");

		}

		return iterator->second;

	}

	const SourceRecord& GetSource(AudioSourceHandle sourceHandle) const{

		const auto iterator = sources.find(sourceHandle);
		if (iterator == sources.end()){

			throw std::runtime_error("Audio source handle was not found.");

		}

		return iterator->second;

	}

	void RequestDefaultDeviceRecovery(){

		requestedDeviceName.clear();
		lastDefaultEndpointId.clear();
		defaultDeviceCheckElapsedSeconds = 0.5f;

	}

	void DeleteSource(SourceRecord& source){

		alSourceStop(source.sourceId);
		alDeleteSources(1, &source.sourceId);

	}

	ALCdevice* device = nullptr;
	ALCcontext* context = nullptr;
	std::unordered_map<AudioBufferHandle, ALuint> buffers;
	std::unordered_map<AudioSourceHandle, SourceRecord> sources;
	AudioBufferHandle nextBufferHandle = 1;
	AudioSourceHandle nextSourceHandle = 1;
	std::string requestedDeviceName;
	std::wstring lastDefaultEndpointId;
	float defaultDeviceCheckElapsedSeconds = 0.0f;
	bool initialized = false;

};

AudioSystem::AudioSystem()
	: m_implementation(std::make_unique<Implementation>()){

}

AudioSystem::~AudioSystem(){

	Shutdown();

}

void AudioSystem::Initialize(){

	if (m_implementation->initialized){

		return;

	}

	m_implementation->device = alcOpenDevice(nullptr);
	if (m_implementation->device == nullptr){

		throw std::runtime_error("alcOpenDevice failed.");

	}

	if (alcIsExtensionPresent(
		m_implementation->device,
		"ALC_SOFT_HRTF") == ALC_TRUE){

		const ALCint contextAttributes[] = {
			ALC_HRTF_SOFT,
			ALC_TRUE,
			0
		};
		m_implementation->context = alcCreateContext(
			m_implementation->device,
			contextAttributes);

	}

	if (m_implementation->context == nullptr){

		m_implementation->context = alcCreateContext(
			m_implementation->device,
			nullptr);

	}

	if (m_implementation->context == nullptr){

		alcCloseDevice(m_implementation->device);
		m_implementation->device = nullptr;
		throw std::runtime_error("alcCreateContext failed.");

	}

	if (alcMakeContextCurrent(m_implementation->context) == ALC_FALSE){

		alcDestroyContext(m_implementation->context);
		alcCloseDevice(m_implementation->device);
		m_implementation->context = nullptr;
		m_implementation->device = nullptr;
		throw std::runtime_error("alcMakeContextCurrent failed.");

	}

	m_implementation->initialized = true;
	m_implementation->lastDefaultEndpointId = GetDefaultRenderEndpointInfo().id;
	try{

		ClearOpenAlError();
		alDistanceModel(AL_INVERSE_DISTANCE_CLAMPED);
		alDopplerFactor(1.0f);
		alSpeedOfSound(343.0f);
		ThrowIfOpenAlError("OpenAL global setup");

	}
	catch (...){

		Shutdown();
		throw;

	}

}

void AudioSystem::Shutdown(){

	if (!m_implementation || !m_implementation->initialized){

		return;

	}

	if (m_implementation->context != nullptr){

		alcMakeContextCurrent(m_implementation->context);

	}

	for (auto& [sourceHandle, source] : m_implementation->sources){

		static_cast<void>(sourceHandle);
		m_implementation->DeleteSource(source);

	}
	m_implementation->sources.clear();

	for (const auto& [bufferHandle, bufferId] : m_implementation->buffers){

		static_cast<void>(bufferHandle);
		alDeleteBuffers(1, &bufferId);

	}
	m_implementation->buffers.clear();

	alcMakeContextCurrent(nullptr);
	if (m_implementation->context != nullptr){

		alcDestroyContext(m_implementation->context);
		m_implementation->context = nullptr;

	}
	if (m_implementation->device != nullptr){

		alcCloseDevice(m_implementation->device);
		m_implementation->device = nullptr;

	}

	m_implementation->initialized = false;
	m_implementation->requestedDeviceName.clear();
	m_implementation->lastDefaultEndpointId.clear();
	m_implementation->defaultDeviceCheckElapsedSeconds = 0.0f;

}

bool AudioSystem::IsInitialized() const{

	return m_implementation->initialized;

}

void AudioSystem::Update(float deltaSeconds){

	if (m_implementation->requestedDeviceName.empty()){

		m_implementation->defaultDeviceCheckElapsedSeconds +=
			std::max(deltaSeconds, 0.0f);
		if (m_implementation->defaultDeviceCheckElapsedSeconds >= 0.5f){

			m_implementation->defaultDeviceCheckElapsedSeconds = 0.0f;
			const std::wstring defaultEndpointId =
				GetDefaultRenderEndpointInfo().id;
			if (!defaultEndpointId.empty() &&
				defaultEndpointId != m_implementation->lastDefaultEndpointId){

				SetOutputDevice("");

			}

		}

	}

}

std::vector<std::string> AudioSystem::GetOutputDeviceNames() const{

	const bool enumerateAllSupported =
		alcIsExtensionPresent(nullptr, "ALC_ENUMERATE_ALL_EXT") == ALC_TRUE;
	const ALCenum deviceSpecifier = enumerateAllSupported
		? ALC_ALL_DEVICES_SPECIFIER
		: ALC_DEVICE_SPECIFIER;
	return ParseDeviceNameList(alcGetString(nullptr, deviceSpecifier));

}

std::string AudioSystem::GetDefaultOutputDeviceName() const{

	const DefaultRenderEndpointInfo endpointInfo =
		GetDefaultRenderEndpointInfo();
	return WideStringToUtf8(endpointInfo.friendlyName);

}

std::string AudioSystem::GetCurrentOutputDeviceName() const{

	if (!m_implementation->initialized){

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

bool AudioSystem::SetOutputDevice(const std::string& deviceName){

	if (!m_implementation->initialized){

		return false;

	}
	m_implementation->requestedDeviceName = deviceName;
	m_implementation->defaultDeviceCheckElapsedSeconds = 0.0f;

	if (alcIsExtensionPresent(
		m_implementation->device,
		"ALC_SOFT_reopen_device") != ALC_TRUE){

		return false;

	}

	const auto reopenDevice = reinterpret_cast<LPALCREOPENDEVICESOFT>(
		alcGetProcAddress(
			m_implementation->device,
			"alcReopenDeviceSOFT"));
	if (reopenDevice == nullptr){

		return false;

	}

	while (alcGetError(m_implementation->device) != ALC_NO_ERROR){

	}
	const ALCchar* requestedDeviceName =
		deviceName.empty() ? nullptr : deviceName.c_str();
	if (reopenDevice(
		m_implementation->device,
		requestedDeviceName,
		nullptr) == ALC_FALSE){

		return false;

	}

	m_implementation->lastDefaultEndpointId = GetDefaultRenderEndpointInfo().id;
	return true;

}

AudioBufferHandle AudioSystem::LoadBuffer(
	const std::filesystem::path& filePath,
	AudioChannelMode channelMode){

	if (!m_implementation->initialized){

		throw std::runtime_error("AudioSystem is not initialized.");

	}

	const ma_uint32 requestedChannelCount =
		channelMode == AudioChannelMode::Mono ? 1 : 0;
	const ma_decoder_config decoderConfig = ma_decoder_config_init(
		ma_format_s16,
		requestedChannelCount,
		0);

	ma_decoder decoder{};
	const ma_result initializeResult = ma_decoder_init_file_w(
		filePath.c_str(),
		&decoderConfig,
		&decoder);
	if (initializeResult != MA_SUCCESS){

		std::ostringstream message;
		message
			<< "ma_decoder_init_file_w failed: "
			<< ma_result_description(initializeResult);
		throw std::runtime_error(message.str());

	}

	ma_uint64 frameCount = 0;
	const ma_result lengthResult = ma_decoder_get_length_in_pcm_frames(
		&decoder,
		&frameCount);
	if (lengthResult != MA_SUCCESS || frameCount == 0){

		ma_decoder_uninit(&decoder);
		throw std::runtime_error("Audio frame count could not be read.");

	}

	if (decoder.outputChannels == 0 ||
		frameCount > std::numeric_limits<size_t>::max() / decoder.outputChannels){

		ma_decoder_uninit(&decoder);
		throw std::runtime_error("Decoded audio is too large.");

	}

	std::vector<ma_int16> pcmSamples(
		static_cast<size_t>(frameCount) * decoder.outputChannels);
	ma_uint64 framesRead = 0;
	const ma_result readResult = ma_decoder_read_pcm_frames(
		&decoder,
		pcmSamples.data(),
		frameCount,
		&framesRead);
	const ma_uint32 outputChannelCount = decoder.outputChannels;
	const ma_uint32 outputSampleRate = decoder.outputSampleRate;
	ma_decoder_uninit(&decoder);

	if ((readResult != MA_SUCCESS && readResult != MA_AT_END) || framesRead == 0){

		throw std::runtime_error("Audio PCM frames could not be decoded.");

	}

	pcmSamples.resize(
		static_cast<size_t>(framesRead) * outputChannelCount);
	const size_t byteCount = pcmSamples.size() * sizeof(ma_int16);
	if (byteCount > static_cast<size_t>(std::numeric_limits<ALsizei>::max())){

		throw std::runtime_error("Decoded audio exceeds the OpenAL buffer size.");

	}

	ClearOpenAlError();
	ALuint bufferId = 0;
	alGenBuffers(1, &bufferId);
	ThrowIfOpenAlError("alGenBuffers");

	try{

		alBufferData(
			bufferId,
			GetOpenAlFormat(outputChannelCount),
			pcmSamples.data(),
			static_cast<ALsizei>(byteCount),
			static_cast<ALsizei>(outputSampleRate));
		ThrowIfOpenAlError("alBufferData");

	}
	catch (...){

		alDeleteBuffers(1, &bufferId);
		throw;

	}

	const AudioBufferHandle bufferHandle =
		m_implementation->nextBufferHandle++;
	m_implementation->buffers.emplace(bufferHandle, bufferId);
	return bufferHandle;

}

void AudioSystem::DestroyBuffer(AudioBufferHandle bufferHandle){

	for (auto iterator = m_implementation->sources.begin();
		iterator != m_implementation->sources.end();){

		if (iterator->second.bufferHandle != bufferHandle){

			++iterator;
			continue;

		}

		m_implementation->DeleteSource(iterator->second);
		iterator = m_implementation->sources.erase(iterator);

	}

	const auto bufferIterator = m_implementation->buffers.find(bufferHandle);
	if (bufferIterator == m_implementation->buffers.end()){

		return;

	}

	alDeleteBuffers(1, &bufferIterator->second);
	m_implementation->buffers.erase(bufferIterator);

}

AudioSourceHandle AudioSystem::CreateSource(
	AudioBufferHandle bufferHandle,
	const AudioSourceSettings& settings){

	const ALuint bufferId = m_implementation->GetBufferId(bufferHandle);

	ClearOpenAlError();
	ALuint sourceId = 0;
	alGenSources(1, &sourceId);
	ThrowIfOpenAlError("alGenSources");

	try{

		alSourcei(sourceId, AL_BUFFER, static_cast<ALint>(bufferId));
		ApplySourceSettings(sourceId, settings, settings.loop);
		ThrowIfOpenAlError("OpenAL source setup");

	}
	catch (...){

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

void AudioSystem::DestroySource(AudioSourceHandle sourceHandle){

	const auto iterator = m_implementation->sources.find(sourceHandle);
	if (iterator == m_implementation->sources.end()){

		return;

	}

	m_implementation->DeleteSource(iterator->second);
	m_implementation->sources.erase(iterator);

}

void AudioSystem::Play(AudioSourceHandle sourceHandle){

	ClearOpenAlError();
	Implementation::SourceRecord& source =
		m_implementation->GetSource(sourceHandle);
	alSourcePlay(source.sourceId);
	if (ClearOpenAlError()){

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

void AudioSystem::Pause(AudioSourceHandle sourceHandle){

	ClearOpenAlError();
	Implementation::SourceRecord& source =
		m_implementation->GetSource(sourceHandle);
	alSourcePause(source.sourceId);
	if (ClearOpenAlError()){

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

void AudioSystem::Stop(AudioSourceHandle sourceHandle){

	ClearOpenAlError();
	Implementation::SourceRecord& source =
		m_implementation->GetSource(sourceHandle);
	alSourceStop(source.sourceId);
	if (ClearOpenAlError()){

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

bool AudioSystem::IsPlaying(AudioSourceHandle sourceHandle) const{

	return GetPlaybackState(sourceHandle) == AudioPlaybackState::Playing;

}

AudioPlaybackState AudioSystem::GetPlaybackState(
	AudioSourceHandle sourceHandle) const{

	ClearOpenAlError();
	const Implementation::SourceRecord& source =
		m_implementation->GetSource(sourceHandle);
	ALint sourceState = AL_STOPPED;
	alGetSourcei(source.sourceId, AL_SOURCE_STATE, &sourceState);
	if (ClearOpenAlError()){

		m_implementation->RequestDefaultDeviceRecovery();
		return AudioPlaybackState::Stopped;

	}
	if (sourceState == AL_PLAYING){

		return AudioPlaybackState::Playing;

	}

	if (sourceState == AL_PAUSED){

		return AudioPlaybackState::Paused;

	}

	return AudioPlaybackState::Stopped;

}

void AudioSystem::SetLoop(AudioSourceHandle sourceHandle, bool loop){

	ClearOpenAlError();
	Implementation::SourceRecord& source =
		m_implementation->GetSource(sourceHandle);
	alSourcei(source.sourceId, AL_LOOPING, loop ? AL_TRUE : AL_FALSE);
	if (ClearOpenAlError()){

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

void AudioSystem::SetGain(AudioSourceHandle sourceHandle, float gain){

	ClearOpenAlError();
	const ALuint sourceId = m_implementation->GetSource(sourceHandle).sourceId;
	alSourcef(sourceId, AL_GAIN, std::max(gain, 0.0f));
	if (ClearOpenAlError()){

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

void AudioSystem::SetPitch(AudioSourceHandle sourceHandle, float pitch){

	ClearOpenAlError();
	const ALuint sourceId = m_implementation->GetSource(sourceHandle).sourceId;
	alSourcef(sourceId, AL_PITCH, std::max(pitch, 0.01f));
	if (ClearOpenAlError()){

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

void AudioSystem::SetSourcePosition(
	AudioSourceHandle sourceHandle,
	const DirectX::XMFLOAT3& position){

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
	if (ClearOpenAlError()){

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

void AudioSystem::SetSourceVelocity(
	AudioSourceHandle sourceHandle,
	const DirectX::XMFLOAT3& velocity){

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
	if (ClearOpenAlError()){

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

void AudioSystem::SetListener(
	const DirectX::XMFLOAT3& position,
	const DirectX::XMFLOAT3& forward,
	const DirectX::XMFLOAT3& up,
	const DirectX::XMFLOAT3& velocity){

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
	if (ClearOpenAlError()){

		m_implementation->RequestDefaultDeviceRecovery();

	}

}
