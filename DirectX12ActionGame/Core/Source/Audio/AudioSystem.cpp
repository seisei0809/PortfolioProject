#include "pch.h"

#include "AudioSystem.h"
#include "AssetPack.h"
#include "CoreUtilities.h"

namespace {

/// <summary>
/// OSの既定の音声出力先の識別子と表示名。
/// </summary>
struct DefaultRenderEndpointInfo {

	// OSの既定の出力先の識別子。変わったかの判定に使う。
	std::wstring id;
	// OSの既定の出力先の表示名。
	std::wstring friendlyName;

};

/// <summary>
/// 音のFileを16bitの標本へ復号した結果。
/// </summary>
struct PreparedAudioData {

	// 16bitに復号した音の標本。Channelを交互に並べる。
	std::vector<ma_int16> samples;
	// Channelの数。
	ma_uint32 channelCount = 0;
	// 1秒あたりの標本の数。
	ma_uint32 sampleRate = 0;

};

/// <summary>
/// 音のPathから、同じ音を見分ける文字列を作る。
/// </summary>
/// <param name="filePath">対象FileのPath</param>
/// <param name="channelMode">Audio Channelの変換方法</param>
/// <returns>構築したPrepared Audio Keyを返す。</returns>
std::string BuildPreparedAudioKey(const std::filesystem::path &filePath, AudioChannelMode channelMode) {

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
PreparedAudioData DecodeAudioData(const std::filesystem::path &filePath, AudioChannelMode channelMode) {

	const ma_uint32 requestedChannelCount = channelMode == AudioChannelMode::Mono ? 1 : 0;
	const ma_decoder_config decoderConfig = ma_decoder_config_init(ma_format_s16, requestedChannelCount, 0);

	ma_decoder decoder{};
	const AssetView audioAsset = AssetStore::Read(filePath);
	const ma_result initializeResult =
	    ma_decoder_init_memory(audioAsset.data, audioAsset.size, &decoderConfig, &decoder);
	if (initializeResult != MA_SUCCESS) {

		std::ostringstream message;
		message << "ma_decoder_init_memoryに失敗しました: " << ma_result_description(initializeResult);
		throw std::runtime_error(message.str());

	}

	ma_uint64 frameCount = 0;
	const ma_result lengthResult = ma_decoder_get_length_in_pcm_frames(&decoder, &frameCount);
	if (lengthResult != MA_SUCCESS || frameCount == 0) {

		ma_decoder_uninit(&decoder);
		throw std::runtime_error("音声のフレーム数を読み取れませんでした。");

	}

	if (decoder.outputChannels == 0 || frameCount > std::numeric_limits<size_t>::max() / decoder.outputChannels) {

		ma_decoder_uninit(&decoder);
		throw std::runtime_error("復号した音声が大きすぎます。");

	}

	PreparedAudioData preparedAudio;
	preparedAudio.samples.resize(static_cast<size_t>(frameCount) * decoder.outputChannels);
	ma_uint64 framesRead = 0;
	const ma_result readResult =
	    ma_decoder_read_pcm_frames(&decoder, preparedAudio.samples.data(), frameCount, &framesRead);
	preparedAudio.channelCount = decoder.outputChannels;
	preparedAudio.sampleRate = decoder.outputSampleRate;
	ma_decoder_uninit(&decoder);

	if ((readResult != MA_SUCCESS && readResult != MA_AT_END) || framesRead == 0) {

		throw std::runtime_error("音声のPCMフレームを復号できませんでした。");

	}

	preparedAudio.samples.resize(static_cast<size_t>(framesRead) * preparedAudio.channelCount);
	return preparedAudio;

}

/// <summary>
/// UTF-16 Wide StringをUTF-8文字列へ変換する。
/// </summary>
/// <param name="text">変換するUTF-16の文字列</param>
/// <returns>文字列変換結果を返す。</returns>
std::string WideStringToUtf8(std::wstring_view text) {

	try {

		return CoreUtilities::WideStringToUtf8(text);

	} catch (...) {

		return "";

	}

}

/// <summary>
/// Windowsの既定の再生機器の名前とIDを問い合わせる。
/// </summary>
/// <returns>取得したDefaultRenderEndpointInfoを返す。</returns>
DefaultRenderEndpointInfo GetDefaultRenderEndpointInfo() {

	DefaultRenderEndpointInfo endpointInfo;

	ComPtr<IMMDeviceEnumerator> deviceEnumerator;
	const HRESULT createEnumeratorResult =
	    CoCreateInstance(__uuidof(MMDeviceEnumerator), nullptr, CLSCTX_INPROC_SERVER, IID_PPV_ARGS(&deviceEnumerator));
	if (FAILED(createEnumeratorResult)) {

		return endpointInfo;

	}

	ComPtr<IMMDevice> defaultEndpoint;
	const HRESULT getEndpointResult = deviceEnumerator->GetDefaultAudioEndpoint(eRender, eConsole, &defaultEndpoint);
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
	if (SUCCEEDED(defaultEndpoint->OpenPropertyStore(STGM_READ, &propertyStore))) {

		PROPVARIANT friendlyName;
		PropVariantInit(&friendlyName);
		if (SUCCEEDED(propertyStore->GetValue(PKEY_Device_FriendlyName, &friendlyName)) &&
		    friendlyName.vt == VT_LPWSTR && friendlyName.pwszVal != nullptr) {

			endpointInfo.friendlyName = friendlyName.pwszVal;

		}
		PropVariantClear(&friendlyName);

	}

	return endpointInfo;

}

/// <summary>
/// OpenALに残ったエラーを読み捨てる。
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
/// DirectXの座標（左手系）を、OpenALの座標（右手系）へ変える。
/// </summary>
/// <param name="directXCoordinates">DirectX左手座標系として解釈する場合はtrue</param>
/// <returns>OpenALの座標系（右手系）の値</returns>
DirectX::XMFLOAT3 ConvertToOpenAlCoordinates(const DirectX::XMFLOAT3 &directXCoordinates) {

	return {directXCoordinates.x, directXCoordinates.y, -directXCoordinates.z};

}

/// <summary>
/// 直前のOpenAL Errorを確認し、操作名を含む例外へ変換する。
/// </summary>
/// <param name="operation">失敗時Messageへ表示する操作名</param>
void ThrowIfOpenAlError(const char *operation) {

	const ALenum error = alGetError();
	if (error == AL_NO_ERROR) {

		return;

	}

	std::ostringstream message;
	message << operation << "が失敗しました。OpenALエラー: 0x" << std::hex << error;
	throw std::runtime_error(message.str());

}

/// <summary>
/// Channel数とbit数から、OpenALの音の形式を選ぶ。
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

	throw std::runtime_error("OpenALで再生できる復号後の音声は1チャンネルまたは2チャンネルです。");

}

/// <summary>
/// 音源の音量を設定し、基準より大きい音量もOpenALの上限に反映する。
/// </summary>
/// <param name="sourceId">音源の実行時ID</param>
/// <param name="gain">設定する音量</param>
void ApplySourceGain(ALuint sourceId, float gain) {

	alSourcef(sourceId, AL_MAX_GAIN, std::max(gain, 1.0f));
	alSourcef(sourceId, AL_GAIN, std::max(gain, 0.0f));

}

/// <summary>
/// 音源へ音量・高さ・位置・距離の減衰・繰り返しを設定する。
/// </summary>
/// <param name="sourceId">音源の実行時ID</param>
/// <param name="settings">音量・ループなどの再生設定</param>
/// <param name="openAlLooping">OpenAL SourceへLoop設定を反映する場合はtrue</param>
void ApplySourceSettings(ALuint sourceId, const AudioSourceSettings &settings, bool openAlLooping) {

	const DirectX::XMFLOAT3 openAlPosition =
	    ConvertToOpenAlCoordinates(settings.spatial ? settings.position : DirectX::XMFLOAT3{});
	const DirectX::XMFLOAT3 openAlVelocity =
	    ConvertToOpenAlCoordinates(settings.spatial ? settings.velocity : DirectX::XMFLOAT3{});

	alSourcei(sourceId, AL_LOOPING, openAlLooping ? AL_TRUE : AL_FALSE);
	ApplySourceGain(sourceId, settings.gain);
	alSourcef(sourceId, AL_PITCH, std::max(settings.pitch, 0.01f));
	alSourcei(sourceId, AL_SOURCE_RELATIVE, settings.spatial ? AL_FALSE : AL_TRUE);
	alSource3f(sourceId, AL_POSITION, openAlPosition.x, openAlPosition.y, openAlPosition.z);
	alSource3f(sourceId, AL_VELOCITY, openAlVelocity.x, openAlVelocity.y, openAlVelocity.z);
	alSourcef(sourceId, AL_ROLLOFF_FACTOR, settings.spatial ? std::max(settings.rolloffFactor, 0.0f) : 0.0f);
	const float referenceDistance = std::max(settings.referenceDistance, 0.01f);
	alSourcef(sourceId, AL_REFERENCE_DISTANCE, referenceDistance);
	alSourcef(sourceId, AL_MAX_DISTANCE, std::max(settings.maximumDistance, referenceDistance));

}

/// <summary>
/// OpenALが返すNULL区切りの機器名の並びを、一覧へ分ける。
/// </summary>
/// <param name="deviceNames">列挙したAudio Output Device名一覧</param>
/// <returns>解析したDevice Name Listを返す。</returns>
std::vector<std::string> ParseDeviceNameList(const ALCchar *deviceNames) {

	std::vector<std::string> names;
	if (deviceNames == nullptr) {

		return names;

	}

	for (const ALCchar *name = deviceNames; *name != '\0'; name += std::strlen(name) + 1) {

		if (std::find(names.begin(), names.end(), name) == names.end()) {

			names.emplace_back(name);

		}

	}

	return names;

}

} // namespace

/// <summary>
/// OpenALの機器・Context・Buffer・音源を持つ、AudioSystemの内部の状態。
/// </summary>
struct AudioSystem::Implementation {

	/// <summary>
	/// OpenALの音源1つと、鳴らしているBuffer。
	/// </summary>
	struct SourceRecord {

		// OpenALの音源の番号。
		ALuint sourceId = 0;
		// 音源が鳴らすBufferのHandle。
		AudioBufferHandle bufferHandle = InvalidAudioBufferHandle;

	};
	/// <summary>
	/// 準備済みの音のOpenAL Bufferを返す。
	/// </summary>
	/// <param name="bufferHandle">対象Audio BufferのHandle</param>
	/// <returns>取得したBufferIdを返す。</returns>
	ALuint GetBufferId(AudioBufferHandle bufferHandle) const {

		const auto iterator = buffers.find(bufferHandle);
		if (iterator == buffers.end()) {

			throw std::runtime_error("音声バッファのハンドルが見つかりません。");

		}

		return iterator->second;

	}
	/// <summary>
	/// 実行時IDの音源を返す。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <returns>取得したSourceを返す。</returns>
	SourceRecord &GetSource(AudioSourceHandle sourceHandle) {

		const auto iterator = sources.find(sourceHandle);
		if (iterator == sources.end()) {

			throw std::runtime_error("音源のハンドルが見つかりません。");

		}

		return iterator->second;

	}
	/// <summary>
	/// 実行時IDの音源を返す。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <returns>取得したSourceを返す。</returns>
	const SourceRecord &GetSource(AudioSourceHandle sourceHandle) const {

		const auto iterator = sources.find(sourceHandle);
		if (iterator == sources.end()) {

			throw std::runtime_error("音源のハンドルが見つかりません。");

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
	/// <param name="source">破棄する音源</param>
	void DeleteSource(SourceRecord &source) {

		alSourceStop(source.sourceId);
		alDeleteSources(1, &source.sourceId);

	}
	/// <summary>
	/// OSの既定の出力先を開き、Contextを作って現在のContextにする。HRTF拡張があれば立体音響を有効にする。
	/// 途中で失敗した場合は、開いた物を閉じてから例外を投げる。
	/// </summary>
	void OpenDefaultDevice() {

		device = alcOpenDevice(nullptr);
		if (device == nullptr) {

			throw std::runtime_error("alcOpenDeviceに失敗しました。");

		}
		// 全ステージの再生枠と個別の環境音を準備できるよう、モノラルとステレオの音源数を指定する。
		constexpr ALCint monoSources = 512;
		constexpr ALCint stereoSources = 32;
		if (alcIsExtensionPresent(device, "ALC_SOFT_HRTF") == ALC_TRUE) {

			const ALCint contextAttributes[] = {ALC_HRTF_SOFT, ALC_TRUE, ALC_MONO_SOURCES, monoSources, ALC_STEREO_SOURCES, stereoSources, 0};
			context = alcCreateContext(device, contextAttributes);

		}
		if (context == nullptr) {

			const ALCint contextAttributes[] = {ALC_MONO_SOURCES, monoSources, ALC_STEREO_SOURCES, stereoSources, 0};
			context = alcCreateContext(device, contextAttributes);

		}
		if (context == nullptr) {

			alcCloseDevice(device);
			device = nullptr;
			throw std::runtime_error("alcCreateContextに失敗しました。");

		}
		if (alcMakeContextCurrent(context) == ALC_FALSE) {

			alcDestroyContext(context);
			alcCloseDevice(device);
			context = nullptr;
			device = nullptr;
			throw std::runtime_error("alcMakeContextCurrentに失敗しました。");

		}

	}
	/// <summary>
	/// 全Sourceと全Bufferを削除し、準備済みの音声Dataを捨てる。Contextが現在のContextである状態で呼ぶ。
	/// </summary>
	void ReleasePlaybackResources() {

		for (auto &[sourceHandle, source] : sources) {

			static_cast<void>(sourceHandle);
			DeleteSource(source);

		}
		sources.clear();
		for (const auto &[bufferHandle, bufferId] : buffers) {

			static_cast<void>(bufferHandle);
			alDeleteBuffers(1, &bufferId);

		}
		buffers.clear();
		std::scoped_lock lock(preparedAudioMutex);
		preparedAudio.clear();

	}
	/// <summary>
	/// 現在のContextを外し、Contextと出力先を閉じる。
	/// </summary>
	void CloseDevice() {

		alcMakeContextCurrent(nullptr);
		if (context != nullptr) {

			alcDestroyContext(context);
			context = nullptr;

		}
		if (device != nullptr) {

			alcCloseDevice(device);
			device = nullptr;

		}

	}

	// OpenALの出力先。
	ALCdevice *device = nullptr;
	// 出力先のOpenALのContext。
	ALCcontext *context = nullptr;
	// HandleごとのOpenALのBufferの番号。
	std::unordered_map<AudioBufferHandle, ALuint> buffers;
	// Handleごとの音源。
	std::unordered_map<AudioSourceHandle, SourceRecord> sources;
	// Worker Threadと描画Threadが復号済みの音を同時に読み書きしないための排他。
	std::mutex preparedAudioMutex;
	// Pathごとの、Worker Threadで復号した音。
	std::unordered_map<std::string, std::shared_ptr<const PreparedAudioData>> preparedAudio;
	// 次に作るBufferへ渡すHandle。
	AudioBufferHandle nextBufferHandle = 1;
	// 次に作る音源へ渡すHandle。
	AudioSourceHandle nextSourceHandle = 1;
	// 使うよう指定された出力先の名前。空ならOSの既定。
	std::string requestedDeviceName;
	// 前に確かめたOSの既定の出力先の識別子。
	std::wstring lastDefaultEndpointId;
	// 最後にOSの既定の出力先を確かめてからの秒数。
	float defaultDeviceCheckElapsedSeconds = 0.0f;
	// 初期化が済んでいるか。
	bool initialized = false;

};

/// <summary>
/// 未初期化の状態で作る。出力はInitializeで開く。
/// </summary>
AudioSystem::AudioSystem() : m_implementation(std::make_unique<Implementation>()) {

}

/// <summary>
/// Audio Systemを破棄する。
/// </summary>
AudioSystem::~AudioSystem() {

	Shutdown();

}

/// <summary>
/// OSの既定の出力先で音声を初期化し、距離減衰とDopplerの全体設定を行う。初期化済みなら何もしない。
/// </summary>
/// <param name="dopplerFactor">音源・聞く位置の速さで音の高さを変える強さ。0で無効</param>
void AudioSystem::Initialize(float dopplerFactor) {

	if (m_implementation->initialized) {

		return;

	}
	m_implementation->OpenDefaultDevice();
	m_implementation->initialized = true;
	m_implementation->lastDefaultEndpointId = GetDefaultRenderEndpointInfo().id;
	try {

		ClearOpenAlError();
		alDistanceModel(AL_INVERSE_DISTANCE_CLAMPED);
		alDopplerFactor(dopplerFactor);
		alSpeedOfSound(343.0f);
		ThrowIfOpenAlError("OpenAL global setup");

	} catch (...) {

		Shutdown();
		throw;

	}

}

/// <summary>
/// 全Sourceと全Bufferを削除し、出力先を閉じる。初期化していなければ何もしない。
/// </summary>
void AudioSystem::Shutdown() {

	if (!m_implementation || !m_implementation->initialized) {

		return;

	}
	// 削除するSourceとBufferが属するContextを、先に現在のContextへ戻す。
	if (m_implementation->context != nullptr) {

		alcMakeContextCurrent(m_implementation->context);

	}
	m_implementation->ReleasePlaybackResources();
	m_implementation->CloseDevice();
	m_implementation->initialized = false;
	m_implementation->requestedDeviceName.clear();
	m_implementation->lastDefaultEndpointId.clear();
	m_implementation->defaultDeviceCheckElapsedSeconds = 0.0f;

}

/// <summary>
/// Initializedかどうかを確認する。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool AudioSystem::IsInitialized() const {

	return m_implementation->initialized;

}

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void AudioSystem::Update(float deltaSeconds) {

	if (m_implementation->requestedDeviceName.empty()) {

		m_implementation->defaultDeviceCheckElapsedSeconds += std::max(deltaSeconds, 0.0f);
		if (m_implementation->defaultDeviceCheckElapsedSeconds >= 0.5f) {

			m_implementation->defaultDeviceCheckElapsedSeconds = 0.0f;
			const std::wstring defaultEndpointId = GetDefaultRenderEndpointInfo().id;
			if (!defaultEndpointId.empty() && defaultEndpointId != m_implementation->lastDefaultEndpointId) {

				SetOutputDevice("");

			}

		}

	}

}

/// <summary>
/// 使える再生機器の名前の一覧を返す。
/// </summary>
/// <returns>取得したOutput Device Namesを返す。</returns>
std::vector<std::string> AudioSystem::GetOutputDeviceNames() const {

	const bool enumerateAllSupported = alcIsExtensionPresent(nullptr, "ALC_ENUMERATE_ALL_EXT") == ALC_TRUE;
	const ALCenum deviceSpecifier = enumerateAllSupported ? ALC_ALL_DEVICES_SPECIFIER : ALC_DEVICE_SPECIFIER;
	return ParseDeviceNameList(alcGetString(nullptr, deviceSpecifier));

}

/// <summary>
/// Windowsの既定の再生機器の名前を返す。
/// </summary>
/// <returns>取得したDefault Output Device Nameを返す。</returns>
std::string AudioSystem::GetDefaultOutputDeviceName() const {

	const DefaultRenderEndpointInfo endpointInfo = GetDefaultRenderEndpointInfo();
	return WideStringToUtf8(endpointInfo.friendlyName);

}

/// <summary>
/// 今使っている再生機器の名前を返す。
/// </summary>
/// <returns>取得したCurrent Output Device Nameを返す。</returns>
std::string AudioSystem::GetCurrentOutputDeviceName() const {

	if (!m_implementation->initialized) {

		return "";

	}

	const bool enumerateAllSupported =
	    alcIsExtensionPresent(m_implementation->device, "ALC_ENUMERATE_ALL_EXT") == ALC_TRUE;
	const ALCenum deviceSpecifier = enumerateAllSupported ? ALC_ALL_DEVICES_SPECIFIER : ALC_DEVICE_SPECIFIER;
	const ALCchar *deviceName = alcGetString(m_implementation->device, deviceSpecifier);
	return deviceName != nullptr ? deviceName : "";

}

/// <summary>
/// 再生機器を切り替える。音源は作り直さずに続ける。
/// </summary>
/// <param name="deviceName">切替先Audio Device名</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool AudioSystem::SetOutputDevice(const std::string &deviceName) {

	if (!m_implementation->initialized) {

		return false;

	}

	if (alcIsExtensionPresent(m_implementation->device, "ALC_SOFT_reopen_device") != ALC_TRUE) {

		return false;

	}

	const auto reopenDevice =
	    reinterpret_cast<LPALCREOPENDEVICESOFT>(alcGetProcAddress(m_implementation->device, "alcReopenDeviceSOFT"));
	if (reopenDevice == nullptr) {

		return false;

	}

	while (alcGetError(m_implementation->device) != ALC_NO_ERROR) {

	}
	const ALCchar *requestedDeviceName = deviceName.empty() ? nullptr : deviceName.c_str();
	if (reopenDevice(m_implementation->device, requestedDeviceName, nullptr) == ALC_FALSE) {

		return false;

	}

	// 失敗時は旧出力と自動追従の設定を保ち、成功後に選択を確定する。
	m_implementation->requestedDeviceName = deviceName;
	m_implementation->defaultDeviceCheckElapsedSeconds = 0.0f;
	m_implementation->lastDefaultEndpointId = GetDefaultRenderEndpointInfo().id;
	return true;

}

/// <summary>
/// 最後に切替が成功した指定名を返す。空ならシステム既定へ追従する。
/// </summary>
/// <returns>選択中の指定名</returns>
std::string AudioSystem::GetRequestedOutputDeviceName() const {

	return m_implementation->requestedDeviceName;

}

/// <summary>
/// Bufferを事前準備する。
/// </summary>
/// <param name="filePath">対象FileのPath</param>
/// <param name="channelMode">Audio Channelの変換方法</param>
void AudioSystem::PrepareBuffer(const std::filesystem::path &filePath, AudioChannelMode channelMode) {

	const std::string cacheKey = BuildPreparedAudioKey(filePath, channelMode);
	{

		std::scoped_lock lock(m_implementation->preparedAudioMutex);
		if (m_implementation->preparedAudio.contains(cacheKey)) {

			return;

		}

	}

	// DecodeはOpenAL Contextへ触れないため、Main Thread外で実行できる。
	auto preparedAudio = std::make_shared<PreparedAudioData>(DecodeAudioData(filePath, channelMode));
	{

		std::scoped_lock lock(m_implementation->preparedAudioMutex);
		m_implementation->preparedAudio.emplace(cacheKey, std::move(preparedAudio));

	}

}

/// <summary>
/// 復号済みの音をOpenAL Bufferへ送る。
/// </summary>
/// <param name="filePath">対象FileのPath</param>
/// <param name="channelMode">Audio Channelの変換方法</param>
/// <returns>作った音のBufferのHandle</returns>
AudioBufferHandle AudioSystem::LoadBuffer(const std::filesystem::path &filePath, AudioChannelMode channelMode) {

	if (!m_implementation->initialized) {

		throw std::runtime_error("AudioSystemは初期化されていません。");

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

		throw std::runtime_error("復号した音声がOpenALのバッファ容量を超えています。");

	}

	ClearOpenAlError();
	ALuint bufferId = 0;
	alGenBuffers(1, &bufferId);
	ThrowIfOpenAlError("alGenBuffers");

	try {

		alBufferData(bufferId, GetOpenAlFormat(preparedAudio->channelCount), preparedAudio->samples.data(),
		             static_cast<ALsizei>(byteCount), static_cast<ALsizei>(preparedAudio->sampleRate));
		ThrowIfOpenAlError("alBufferData");

	} catch (...) {

		alDeleteBuffers(1, &bufferId);
		throw;

	}

	const AudioBufferHandle bufferHandle = m_implementation->nextBufferHandle++;
	m_implementation->buffers.emplace(bufferHandle, bufferId);
	return bufferHandle;

}

/// <summary>
/// Bufferを破棄する。
/// </summary>
/// <param name="bufferHandle">対象Audio BufferのHandle</param>
void AudioSystem::DestroyBuffer(AudioBufferHandle bufferHandle) {

	for (auto iterator = m_implementation->sources.begin(); iterator != m_implementation->sources.end();) {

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
/// Bufferを鳴らす音源を作る。
/// </summary>
/// <param name="bufferHandle">対象Audio BufferのHandle</param>
/// <param name="settings">音量・ループなどの再生設定</param>
/// <returns>作った音源のHandle</returns>
AudioSourceHandle AudioSystem::CreateSource(AudioBufferHandle bufferHandle, const AudioSourceSettings &settings) {

	const ALuint bufferId = m_implementation->GetBufferId(bufferHandle);

	ClearOpenAlError();
	ALuint sourceId = 0;
	alGenSources(1, &sourceId);
	ThrowIfOpenAlError("alGenSources");

	try {

		alSourcei(sourceId, AL_BUFFER, static_cast<ALint>(bufferId));
		ApplySourceSettings(sourceId, settings, settings.loop);
		ThrowIfOpenAlError("OpenAL source setup");

	} catch (...) {

		alDeleteSources(1, &sourceId);
		throw;

	}

	const AudioSourceHandle sourceHandle = m_implementation->nextSourceHandle++;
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
	Implementation::SourceRecord &source = m_implementation->GetSource(sourceHandle);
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
	Implementation::SourceRecord &source = m_implementation->GetSource(sourceHandle);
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
	Implementation::SourceRecord &source = m_implementation->GetSource(sourceHandle);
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
bool AudioSystem::IsPlaying(AudioSourceHandle sourceHandle) const {

	return GetPlaybackState(sourceHandle) == AudioPlaybackState::Playing;

}

/// <summary>
/// 音源が再生中・一時停止・停止のどれかを返す。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <returns>取得したPlaybackStateを返す。</returns>
AudioPlaybackState AudioSystem::GetPlaybackState(AudioSourceHandle sourceHandle) const {

	ClearOpenAlError();
	const Implementation::SourceRecord &source = m_implementation->GetSource(sourceHandle);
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
/// 再生中の素材の先頭からの秒数を取得する。
/// </summary>
/// <param name="sourceHandle">対象の音源</param>
/// <returns>素材内の秒数</returns>
float AudioSystem::GetPlaybackSeconds(AudioSourceHandle sourceHandle) const {

	ClearOpenAlError();
	const Implementation::SourceRecord &source = m_implementation->GetSource(sourceHandle);
	ALfloat seconds = 0.0f;
	alGetSourcef(source.sourceId, AL_SEC_OFFSET, &seconds);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();
		return 0.0f;

	}
	return seconds;

}

/// <summary>
/// 終わったら最初から繰り返すかを設定する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <param name="loop">Loop再生する場合はtrue</param>
void AudioSystem::SetLoop(AudioSourceHandle sourceHandle, bool loop) {

	ClearOpenAlError();
	Implementation::SourceRecord &source = m_implementation->GetSource(sourceHandle);
	alSourcei(source.sourceId, AL_LOOPING, loop ? AL_TRUE : AL_FALSE);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

/// <summary>
/// 音量を設定する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <param name="gain">Audio SourceのGain</param>
void AudioSystem::SetGain(AudioSourceHandle sourceHandle, float gain) {

	ClearOpenAlError();
	const ALuint sourceId = m_implementation->GetSource(sourceHandle).sourceId;
	ApplySourceGain(sourceId, gain);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

/// <summary>
/// 再生の速さと音の高さを設定する。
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
/// 3Dの音の発生位置を設定する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <param name="position">対象のPosition</param>
void AudioSystem::SetSourcePosition(AudioSourceHandle sourceHandle, const DirectX::XMFLOAT3 &position) {

	ClearOpenAlError();
	const ALuint sourceId = m_implementation->GetSource(sourceHandle).sourceId;
	const DirectX::XMFLOAT3 openAlPosition = ConvertToOpenAlCoordinates(position);
	alSource3f(sourceId, AL_POSITION, openAlPosition.x, openAlPosition.y, openAlPosition.z);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

/// <summary>
/// 3Dの音の移動速度を設定する。
/// </summary>
/// <param name="sourceHandle">対象Audio SourceのHandle</param>
/// <param name="velocity">音源の速度（m/秒）</param>
void AudioSystem::SetSourceVelocity(AudioSourceHandle sourceHandle, const DirectX::XMFLOAT3 &velocity) {

	ClearOpenAlError();
	const ALuint sourceId = m_implementation->GetSource(sourceHandle).sourceId;
	const DirectX::XMFLOAT3 openAlVelocity = ConvertToOpenAlCoordinates(velocity);
	alSource3f(sourceId, AL_VELOCITY, openAlVelocity.x, openAlVelocity.y, openAlVelocity.z);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}

/// <summary>
/// 聞く位置・向き・速度を設定する。
/// </summary>
/// <param name="position">対象のPosition</param>
/// <param name="forward">聞く向き（前方向）</param>
/// <param name="up">聞く向きの上方向</param>
/// <param name="velocity">聞く位置の速度（m/秒）</param>
void AudioSystem::SetListener(const DirectX::XMFLOAT3 &position, const DirectX::XMFLOAT3 &forward,
                              const DirectX::XMFLOAT3 &up, const DirectX::XMFLOAT3 &velocity) {

	const DirectX::XMFLOAT3 openAlPosition = ConvertToOpenAlCoordinates(position);
	const DirectX::XMFLOAT3 openAlForward = ConvertToOpenAlCoordinates(forward);
	const DirectX::XMFLOAT3 openAlUp = ConvertToOpenAlCoordinates(up);
	const DirectX::XMFLOAT3 openAlVelocity = ConvertToOpenAlCoordinates(velocity);
	const ALfloat orientation[] = {openAlForward.x, openAlForward.y, openAlForward.z,
	                               openAlUp.x,      openAlUp.y,      openAlUp.z};

	ClearOpenAlError();
	alListener3f(AL_POSITION, openAlPosition.x, openAlPosition.y, openAlPosition.z);
	alListener3f(AL_VELOCITY, openAlVelocity.x, openAlVelocity.y, openAlVelocity.z);
	alListenerfv(AL_ORIENTATION, orientation);
	if (ClearOpenAlError()) {

		m_implementation->RequestDefaultDeviceRecovery();

	}

}
