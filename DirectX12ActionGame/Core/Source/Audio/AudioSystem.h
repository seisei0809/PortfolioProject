#pragma once

// Decode済みAudio Bufferを識別するHandle型。
using AudioBufferHandle = std::uint32_t;
// 再生中Audio Sourceを識別するHandle型。
using AudioSourceHandle = std::uint32_t;
// 無効なAudio Buffer Handleを表す値。
constexpr AudioBufferHandle InvalidAudioBufferHandle = 0;
// 無効なAudio Source Handleを表す値。
constexpr AudioSourceHandle InvalidAudioSourceHandle = 0;

/// <summary>
/// AudioChannelModeで使用する列挙値を定義する。
/// </summary>
enum class AudioChannelMode {

	Preserve,
	Mono

};

/// <summary>
/// AudioPlaybackStateで使用する列挙値を定義する。
/// </summary>
enum class AudioPlaybackState {

	Stopped,
	Playing,
	Paused

};

/// <summary>
/// AudioSourceSettingsで受け渡すDataをまとめる構造体。
/// </summary>
struct AudioSourceSettings {

	// Positionを保持する。
	DirectX::XMFLOAT3 position = {0.0f, 0.0f, 0.0f};
	// Velocityを保持する。
	DirectX::XMFLOAT3 velocity = {0.0f, 0.0f, 0.0f};
	// Gainを保持する。
	float gain = 1.0f;
	// Pitchを保持する。
	float pitch = 1.0f;
	// Reference Distanceを保持する。
	float referenceDistance = 1.0f;
	// Maximum Distanceを保持する。
	float maximumDistance = 100.0f;
	// Rolloff Factorを保持する。
	float rolloffFactor = 1.0f;
	// Spatialかどうかを保持する。
	bool spatial = false;
	// Loopかどうかを保持する。
	bool loop = false;

};

/// <summary>
/// AudioSystem Subsystemの初期化、更新、Resource解放を担当する。
/// </summary>
class AudioSystem {
public:
	/// <summary>
	/// Audio Systemを初期化する。
	/// </summary>
	AudioSystem();
	/// <summary>
	/// Audio Systemを破棄する。
	/// </summary>
	~AudioSystem();
	/// <summary>
	/// Audio SystemのCopyを禁止する。
	/// </summary>
	AudioSystem(const AudioSystem &) = delete;
	/// <summary>
	/// Audio SystemのCopy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	AudioSystem &operator=(const AudioSystem &) = delete;
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	void Initialize();
	/// <summary>
	/// 所有するResourceを終了処理して解放する。
	/// </summary>
	void Shutdown();
	/// <summary>
	/// Initializedかどうかを確認する。
	/// </summary>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsInitialized() const;
	/// <summary>
	/// 1Frame分の状態を更新する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void Update(float deltaSeconds);
	/// <summary>
	/// Output Device Namesを取得する。
	/// </summary>
	/// <returns>取得したOutput Device Namesを返す。</returns>
	std::vector<std::string> GetOutputDeviceNames() const;
	/// <summary>
	/// Default Output Device Nameを取得する。
	/// </summary>
	/// <returns>取得したDefault Output Device Nameを返す。</returns>
	std::string GetDefaultOutputDeviceName() const;
	/// <summary>
	/// Current Output Device Nameを取得する。
	/// </summary>
	/// <returns>取得したCurrent Output Device Nameを返す。</returns>
	std::string GetCurrentOutputDeviceName() const;
	/// <summary>
	/// Output Deviceを設定する。
	/// </summary>
	/// <param name="deviceName">切替先Audio Device名</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool SetOutputDevice(const std::string &deviceName);
	/// <summary>
	/// 最後に切替が成功した指定名を返す。空ならシステム既定へ追従する。
	/// </summary>
	/// <returns>選択中の指定名</returns>
	std::string GetRequestedOutputDeviceName() const;

	// 音声ファイルをPCMへデコードしてCPU Cacheへ保持する。
	// OpenAL Bufferは作らないため、AssetManagerのWorker Threadから呼べる。
	/// <summary>
	/// Bufferを事前準備する。
	/// </summary>
	/// <param name="filePath">対象FileのPath</param>
	/// <param name="channelMode">Audio Channelの変換方法</param>
	void PrepareBuffer(const std::filesystem::path &filePath,
	                   AudioChannelMode channelMode = AudioChannelMode::Preserve);
	/// <summary>
	/// Bufferを読み込む。
	/// </summary>
	/// <param name="filePath">対象FileのPath</param>
	/// <param name="channelMode">Audio Channelの変換方法</param>
	/// <returns>読み込んだBufferを返す。</returns>
	AudioBufferHandle LoadBuffer(const std::filesystem::path &filePath,
	                             AudioChannelMode channelMode = AudioChannelMode::Preserve);
	/// <summary>
	/// Bufferを破棄する。
	/// </summary>
	/// <param name="bufferHandle">対象Audio BufferのHandle</param>
	void DestroyBuffer(AudioBufferHandle bufferHandle);
	/// <summary>
	/// Sourceを生成する。
	/// </summary>
	/// <param name="bufferHandle">対象Audio BufferのHandle</param>
	/// <param name="settings">CreateSourceへ適用する設定Data</param>
	/// <returns>生成したSourceを返す。</returns>
	AudioSourceHandle CreateSource(AudioBufferHandle bufferHandle, const AudioSourceSettings &settings = {});
	/// <summary>
	/// Sourceを破棄する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	void DestroySource(AudioSourceHandle sourceHandle);
	/// <summary>
	/// 対象を再生する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	void Play(AudioSourceHandle sourceHandle);
	/// <summary>
	/// 対象を一時停止する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	void Pause(AudioSourceHandle sourceHandle);
	/// <summary>
	/// 対象を停止する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	void Stop(AudioSourceHandle sourceHandle);
	/// <summary>
	/// Playingかどうかを確認する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsPlaying(AudioSourceHandle sourceHandle) const;
	/// <summary>
	/// Playback Stateを取得する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <returns>取得したPlaybackStateを返す。</returns>
	AudioPlaybackState GetPlaybackState(AudioSourceHandle sourceHandle) const;
	/// <summary>
	/// Loopを設定する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <param name="loop">Loop再生する場合はtrue</param>
	void SetLoop(AudioSourceHandle sourceHandle, bool loop);
	/// <summary>
	/// Gainを設定する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <param name="gain">Audio SourceのGain</param>
	void SetGain(AudioSourceHandle sourceHandle, float gain);
	/// <summary>
	/// Pitchを設定する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <param name="pitch">Audio Sourceの再生Pitch倍率</param>
	void SetPitch(AudioSourceHandle sourceHandle, float pitch);
	/// <summary>
	/// Source Positionを設定する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <param name="position">対象のPosition</param>
	void SetSourcePosition(AudioSourceHandle sourceHandle, const DirectX::XMFLOAT3 &position);
	/// <summary>
	/// Source Velocityを設定する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
	void SetSourceVelocity(AudioSourceHandle sourceHandle, const DirectX::XMFLOAT3 &velocity);
	/// <summary>
	/// Listenerを設定する。
	/// </summary>
	/// <param name="position">対象のPosition</param>
	/// <param name="forward">CameraまたはListenerの前方向Vector</param>
	/// <param name="up">CameraまたはListenerの上方向Vector</param>
	/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
	void SetListener(const DirectX::XMFLOAT3 &position, const DirectX::XMFLOAT3 &forward, const DirectX::XMFLOAT3 &up,
	                 const DirectX::XMFLOAT3 &velocity);

private:
	struct Implementation;

	// Implementationを保持する。
	std::unique_ptr<Implementation> m_implementation;

};
