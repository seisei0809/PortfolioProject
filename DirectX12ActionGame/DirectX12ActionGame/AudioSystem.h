#pragma once

using AudioBufferHandle = std::uint32_t;
using AudioSourceHandle = std::uint32_t;

constexpr AudioBufferHandle InvalidAudioBufferHandle = 0;
constexpr AudioSourceHandle InvalidAudioSourceHandle = 0;

enum class AudioChannelMode{

	Preserve,
	Mono

};

enum class AudioPlaybackState{

	Stopped,
	Playing,
	Paused

};

struct AudioSourceSettings{

	DirectX::XMFLOAT3 position = { 0.0f, 0.0f, 0.0f };
	DirectX::XMFLOAT3 velocity = { 0.0f, 0.0f, 0.0f };
	float gain = 1.0f;
	float pitch = 1.0f;
	float referenceDistance = 1.0f;
	float maximumDistance = 100.0f;
	float rolloffFactor = 1.0f;
	bool spatial = false;
	bool loop = false;

};

class AudioSystem{

public:
	AudioSystem();

	~AudioSystem();

	AudioSystem(const AudioSystem&) = delete;

	AudioSystem& operator=(const AudioSystem&) = delete;

	void Initialize();

	void Shutdown();

	bool IsInitialized() const;

	void Update(float deltaSeconds);

	std::vector<std::string> GetOutputDeviceNames() const;

	std::string GetDefaultOutputDeviceName() const;

	std::string GetCurrentOutputDeviceName() const;

	bool SetOutputDevice(const std::string& deviceName);

	AudioBufferHandle LoadBuffer(
		const std::filesystem::path& filePath,
		AudioChannelMode channelMode = AudioChannelMode::Preserve);

	void DestroyBuffer(AudioBufferHandle bufferHandle);

	AudioSourceHandle CreateSource(
		AudioBufferHandle bufferHandle,
		const AudioSourceSettings& settings = {});

	void DestroySource(AudioSourceHandle sourceHandle);

	void Play(AudioSourceHandle sourceHandle);

	void Pause(AudioSourceHandle sourceHandle);

	void Stop(AudioSourceHandle sourceHandle);

	bool IsPlaying(AudioSourceHandle sourceHandle) const;

	AudioPlaybackState GetPlaybackState(AudioSourceHandle sourceHandle) const;

	void SetLoop(AudioSourceHandle sourceHandle, bool loop);

	void SetGain(AudioSourceHandle sourceHandle, float gain);

	void SetPitch(AudioSourceHandle sourceHandle, float pitch);

	void SetSourcePosition(
		AudioSourceHandle sourceHandle,
		const DirectX::XMFLOAT3& position);

	void SetSourceVelocity(
		AudioSourceHandle sourceHandle,
		const DirectX::XMFLOAT3& velocity);

	void SetListener(
		const DirectX::XMFLOAT3& position,
		const DirectX::XMFLOAT3& forward,
		const DirectX::XMFLOAT3& up,
		const DirectX::XMFLOAT3& velocity);

private:
	struct Implementation;
	std::unique_ptr<Implementation> m_implementation;

};
