#pragma once

#include <Core/CoreAPI.h>

#include "AudioSystem.h"

/// <summary>
/// Debug表示へ渡す音声出力の一覧と、選んでいる出力先。
/// </summary>
struct AudioDebugState {

	// 選べる出力先の名前を借りて保持する。
	const std::vector<std::string> *outputDeviceNames = nullptr;
	// OSの既定の出力先の名前を借りて保持する。
	const std::string *defaultOutputDeviceName = nullptr;
	// 今の出力先の名前を借りて保持する。
	const std::string *currentOutputDeviceName = nullptr;
	// Debug表示で選んだ出力先の番号。0はOSの既定。
	int selectedOutputDeviceIndex = 0;
	// 音の初期化にかかった時間（ms）。
	float initializationTimeMilliseconds = 0.0f;

};

/// <summary>
/// C APIの音源の識別子と、音声機器・出力先・Listenerを所有する。
/// </summary>
class AudioService final {
public:
	/// <summary>
	/// 音声機器を開く前の状態で作る。
	/// </summary>
	AudioService() = default;
	/// <summary>
	/// 音声機器と音源を解放する。
	/// </summary>
	~AudioService();
	/// <summary>
	/// 音源の識別子の表を複製しないよう、Copyを禁止する。
	/// </summary>
	AudioService(const AudioService &) = delete;
	/// <summary>
	/// 音源の識別子の表を複製しないよう、Copy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	AudioService &operator=(const AudioService &) = delete;
	/// <summary>
	/// 音声機器を開き、出力先の一覧と最初のListenerを設定する。
	/// </summary>
	/// <param name="initialCamera">最初のAudio Listenerに使うCamera Data</param>
	/// <param name="dopplerFactor">音源・聞く位置の速さで音の高さを変える強さ</param>
	void Initialize(const CoreCameraData &initialCamera, float dopplerFactor);
	/// <summary>
	/// 音源を破棄して音声機器を閉じる。
	/// </summary>
	void Shutdown();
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
	/// 音源の状態を進め、0.5秒ごとに再生機器の一覧を取り直す。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateAudio(float deltaSeconds);
	/// <summary>
	/// 聞く位置と向きを、Cameraに合わせる。
	/// </summary>
	/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void UpdateAudioListener(const CoreCameraData &camera, double deltaSeconds);
	/// <summary>
	/// Debug表示に出す出力先と音源の数を返す。
	/// </summary>
	/// <returns>取得したAudioDebugStateを返す。</returns>
	AudioDebugState GetAudioDebugState() const;
	/// <summary>
	/// Debug表示で選んだ出力先の番号を覚える。
	/// </summary>
	/// <param name="selectedIndex">選んだ再生機器の番号</param>
	void SetSelectedAudioOutputDeviceIndex(int selectedIndex);
	/// <summary>
	/// Audio Assetを事前準備する。
	/// </summary>
	/// <param name="audioPath">Audio AssetのPath</param>
	/// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
	void PrepareAudioAsset(const std::filesystem::path &audioPath, bool spatial);
	/// <summary>
	/// 準備済みの音から音源を作り、実行時IDを返す。
	/// </summary>
	/// <param name="audioPath">Audio AssetのPath</param>
	/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
	/// <returns>作った音源のID</returns>
	std::uint64_t CreateAudioSource(const std::filesystem::path &audioPath, const CoreAudioSourceData &sourceData);
	/// <summary>
	/// 音源の音量・高さ・位置・繰り返しを変える。
	/// </summary>
	/// <param name="audioSourceId">音源の実行時ID</param>
	/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
	void SetAudioSourceData(std::uint64_t audioSourceId, const CoreAudioSourceData &sourceData);
	/// <summary>
	/// Audio Sourceを再生する。
	/// </summary>
	/// <param name="audioSourceId">音源の実行時ID</param>
	void PlayAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// Audio Sourceを一時停止する。
	/// </summary>
	/// <param name="audioSourceId">音源の実行時ID</param>
	void PauseAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// Audio Sourceを停止する。
	/// </summary>
	/// <param name="audioSourceId">音源の実行時ID</param>
	void StopAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// 音源の素材内の再生位置を取得する。
	/// </summary>
	/// <param name="audioSourceId">音源の実行時ID</param>
	/// <returns>素材内の秒数</returns>
	float GetAudioSourcePlaybackSeconds(std::uint64_t audioSourceId);
	/// <summary>
	/// Audio Sourceを破棄する。
	/// </summary>
	/// <param name="audioSourceId">音源の実行時ID</param>
	void DestroyAudioSource(std::uint64_t audioSourceId);

private:
	/// <summary>
	/// C APIへ渡した音源1つ。音のBufferと再生する音源のHandleを持つ。
	/// </summary>
	struct RuntimeAudioSource {

		// C APIへ返した実行時ID。
		std::uint64_t id = 0;
		// 音のDataのBufferのHandle。
		AudioBufferHandle bufferHandle = InvalidAudioBufferHandle;
		// 再生する音源のHandle。
		AudioSourceHandle sourceHandle = InvalidAudioSourceHandle;

	};
	/// <summary>
	/// 音声機器の操作が初期化したThread上かを検証する。
	/// </summary>
	void RequireAudioThread() const;
	/// <summary>
	/// Audio Sourceを検索する。
	/// </summary>
	/// <param name="audioSourceId">音源の実行時ID</param>
	/// <returns>検索したAudio Sourceを返す。</returns>
	RuntimeAudioSource &FindAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// C APIの音源の指定を、内部の設定へ変換する。
	/// </summary>
	/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
	/// <returns>Coreの再生設定</returns>
	AudioSourceSettings CreateAudioSourceSettings(const CoreAudioSourceData &sourceData) const;
	/// <summary>
	/// 音声出力先の一覧と、既定・今の出力先を読み直す。選んでいる出力先が一覧に無ければ番号を0（既定）にする。
	/// </summary>
	void RefreshAudioOutputDevices();
	/// <summary>
	/// 出力先を切り替える。失敗したら元の出力先のまま続ける。
	/// </summary>
	void ApplyAudioOutputDevice();

	// OpenALの出力先・Buffer・音源。
	AudioSystem m_audioSystem;
	// C APIから作った音源。
	std::vector<RuntimeAudioSource> m_audioSources;
	// 音声機器操作を許可する初期化ThreadのIDを保持する。
	DWORD m_audioThreadId = 0;
	// 選べる出力先の名前。一定の間隔で取り直す。
	std::vector<std::string> m_audioOutputDeviceNames;
	// OSの既定の出力先の名前。
	std::string m_defaultAudioOutputDeviceName;
	// 今の出力先の名前。
	std::string m_currentAudioOutputDeviceName;
	// 前のFrameの聞き手の位置。速度の計算に使う。
	DirectX::XMFLOAT3 m_previousListenerPosition{};
	// 次に配る音源の識別子を保持する。
	std::uint64_t m_nextRuntimeResourceId = 1;
	// 音の初期化にかかった時間（ms）。
	float m_audioDeviceInitializationTimeMilliseconds = 0.0f;
	// 出力先の名前を最後に取り直してからの秒数。
	float m_audioDeviceUiRefreshElapsedSeconds = 0.0f;
	// Debug表示で選んだ出力先の番号。0はOSの既定。
	int m_selectedAudioOutputDeviceIndex = 0;
	// 初期化が済んでいるか。
	bool m_initialized = false;

};
