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
/// 音源を作る時の位置・速度・音量・高さ・距離の減衰・繰り返し。
/// </summary>
struct AudioSourceSettings {

	// 音源のWorldの位置（m）。
	DirectX::XMFLOAT3 position = {0.0f, 0.0f, 0.0f};
	// 音源の速度（m/秒）。Dopplerに使う。
	DirectX::XMFLOAT3 velocity = {0.0f, 0.0f, 0.0f};
	// 音量の倍率。
	float gain = 1.0f;
	// 音の高さの倍率。
	float pitch = 1.0f;
	// この距離までは減衰しない（m）。
	float referenceDistance = 1.0f;
	// この距離より先は減衰を止める（m）。
	float maximumDistance = 100.0f;
	// 距離による減衰の強さ。
	float rolloffFactor = 1.0f;
	// 位置と距離で音量と左右を変える3Dの音か。
	bool spatial = false;
	// 終わったら最初から繰り返すか。
	bool loop = false;

};

/// <summary>
/// AudioSystem Subsystemの初期化、更新、Resource解放を担当する。
/// </summary>
class AudioSystem {
public:
	/// <summary>
	/// 未初期化の状態で作る。出力はInitializeで開く。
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
	/// <param name="dopplerFactor">音源・聞く位置の速さで音の高さを変える強さ。0で無効</param>
	void Initialize(float dopplerFactor);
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
	/// 使える再生機器の名前の一覧を返す。
	/// </summary>
	/// <returns>取得したOutput Device Namesを返す。</returns>
	std::vector<std::string> GetOutputDeviceNames() const;
	/// <summary>
	/// Windowsの既定の再生機器の名前を返す。
	/// </summary>
	/// <returns>取得したDefault Output Device Nameを返す。</returns>
	std::string GetDefaultOutputDeviceName() const;
	/// <summary>
	/// 今使っている再生機器の名前を返す。
	/// </summary>
	/// <returns>取得したCurrent Output Device Nameを返す。</returns>
	std::string GetCurrentOutputDeviceName() const;
	/// <summary>
	/// 再生機器を切り替える。音源は作り直さずに続ける。
	/// </summary>
	/// <param name="deviceName">切替先Audio Device名</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool SetOutputDevice(const std::string &deviceName);
	/// <summary>
	/// 最後に切替が成功した指定名を返す。空ならシステム既定へ追従する。
	/// </summary>
	/// <returns>選択中の指定名</returns>
	std::string GetRequestedOutputDeviceName() const;

	/// <summary>
	/// 音声ファイルをPCMへ復号して保持する。OpenALのBufferは作らないのでWorker Threadから呼べる。
	/// </summary>
	/// <param name="filePath">対象FileのPath</param>
	/// <param name="channelMode">Audio Channelの変換方法</param>
	void PrepareBuffer(const std::filesystem::path &filePath,
	                   AudioChannelMode channelMode = AudioChannelMode::Preserve);
	/// <summary>
	/// 復号済みの音をOpenAL Bufferへ送る。
	/// </summary>
	/// <param name="filePath">対象FileのPath</param>
	/// <param name="channelMode">Audio Channelの変換方法</param>
	/// <returns>作った音のBufferのHandle</returns>
	AudioBufferHandle LoadBuffer(const std::filesystem::path &filePath,
	                             AudioChannelMode channelMode = AudioChannelMode::Preserve);
	/// <summary>
	/// Bufferを破棄する。
	/// </summary>
	/// <param name="bufferHandle">対象Audio BufferのHandle</param>
	void DestroyBuffer(AudioBufferHandle bufferHandle);
	/// <summary>
	/// Bufferを鳴らす音源を作る。
	/// </summary>
	/// <param name="bufferHandle">対象Audio BufferのHandle</param>
	/// <param name="settings">音量・ループなどの再生設定</param>
	/// <returns>作った音源のHandle</returns>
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
	/// 音源が再生中・一時停止・停止のどれかを返す。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <returns>取得したPlaybackStateを返す。</returns>
	AudioPlaybackState GetPlaybackState(AudioSourceHandle sourceHandle) const;
	/// <summary>
	/// 再生中の素材の先頭からの秒数を取得する。
	/// </summary>
	/// <param name="sourceHandle">対象の音源</param>
	/// <returns>素材内の秒数</returns>
	float GetPlaybackSeconds(AudioSourceHandle sourceHandle) const;
	/// <summary>
	/// 終わったら最初から繰り返すかを設定する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <param name="loop">Loop再生する場合はtrue</param>
	void SetLoop(AudioSourceHandle sourceHandle, bool loop);
	/// <summary>
	/// 音量を設定する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <param name="gain">Audio SourceのGain</param>
	void SetGain(AudioSourceHandle sourceHandle, float gain);
	/// <summary>
	/// 再生の速さと音の高さを設定する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <param name="pitch">Audio Sourceの再生Pitch倍率</param>
	void SetPitch(AudioSourceHandle sourceHandle, float pitch);
	/// <summary>
	/// 3Dの音の発生位置を設定する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <param name="position">対象のPosition</param>
	void SetSourcePosition(AudioSourceHandle sourceHandle, const DirectX::XMFLOAT3 &position);
	/// <summary>
	/// 3Dの音の移動速度を設定する。
	/// </summary>
	/// <param name="sourceHandle">対象Audio SourceのHandle</param>
	/// <param name="velocity">音源の速度（m/秒）</param>
	void SetSourceVelocity(AudioSourceHandle sourceHandle, const DirectX::XMFLOAT3 &velocity);
	/// <summary>
	/// 聞く位置・向き・速度を設定する。
	/// </summary>
	/// <param name="position">対象のPosition</param>
	/// <param name="forward">聞く向き（前方向）</param>
	/// <param name="up">聞く向きの上方向</param>
	/// <param name="velocity">聞く位置の速度（m/秒）</param>
	void SetListener(const DirectX::XMFLOAT3 &position, const DirectX::XMFLOAT3 &forward, const DirectX::XMFLOAT3 &up,
	                 const DirectX::XMFLOAT3 &velocity);

private:
	struct Implementation;

	// OpenALの出力先・Buffer・音源の実体。
	std::unique_ptr<Implementation> m_implementation;

};
