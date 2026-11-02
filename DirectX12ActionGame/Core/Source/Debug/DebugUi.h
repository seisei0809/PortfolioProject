#pragma once

/// <summary>
/// StartupTimingで受け渡すDataをまとめる構造体。
/// </summary>
struct StartupTiming {

	// nameを保持する。
	std::string name;
	// millisecondsを保持する。
	float milliseconds = 0.0f;

};

/// <summary>
/// DebugUiFrameDataで受け渡すDataをまとめる構造体。
/// </summary>
struct DebugUiFrameData {

	// fpsを保持する。
	float fps = 0.0f;
	// frame Time Millisecondsを保持する。
	float frameTimeMilliseconds = 0.0f;
	// startup Time Millisecondsを保持する。
	float startupTimeMilliseconds = 0.0f;
	// startup Timingsを保持する。
	const std::vector<StartupTiming> *startupTimings = nullptr;
	// audio Output Device Namesを保持する。
	const std::vector<std::string> *audioOutputDeviceNames = nullptr;
	// default Audio Output Device Nameを保持する。
	const std::string *defaultAudioOutputDeviceName = nullptr;
	// current Audio Output Device Nameを保持する。
	const std::string *currentAudioOutputDeviceName = nullptr;

};

/// <summary>
/// DebugUiControlsで受け渡すDataをまとめる構造体。
/// </summary>
struct DebugUiControls {

	// selected Audio Output Device Indexを保持する。
	int selectedAudioOutputDeviceIndex = 0;
	// vsync Enabledかどうかを保持する。
	bool vsyncEnabled = true;
	// gpu Instancing Enabledかどうかを保持する。
	bool gpuInstancingEnabled = true;
	// bloom Enabledかどうかを保持する。
	bool bloomEnabled = true;
	// particle Trail Enabledかどうかを保持する。
	bool particleTrailEnabled = true;
	// physics Debug Draw Enabledかどうかを保持する。
	bool physicsDebugDrawEnabled = true;
	// sway Enabledかどうかを保持する。
	bool swayEnabled = true;

};

/// <summary>
/// Dear ImGuiの初期化、1Frame更新、Engine診断表示をDirectX12描画へ接続する。
/// </summary>
class DebugUi {
public:
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	/// <param name="hwnd">描画対象Win32 WindowのHWND</param>
	/// <param name="device">Resource生成または出力に使用するDevice</param>
	/// <param name="commandQueue">GPU CommandをSubmitするDirect Command Queue</param>
	/// <param name="frameBufferCount">frameBufferの要素数</param>
	/// <param name="renderTargetFormat">Render TargetのDXGI_FORMAT</param>
	void Initialize(HWND hwnd, ID3D12Device *device, ID3D12CommandQueue *commandQueue, UINT frameBufferCount,
	                DXGI_FORMAT renderTargetFormat);
	/// <summary>
	/// Frameを開始する。
	/// </summary>
	void BeginFrame();
	/// <summary>
	/// Performance Debug UIの表示内容を構築する。
	/// </summary>
	/// <param name="frameData">frameへ適用するData</param>
	/// <param name="controls">Dear ImGuiへ表示・更新するDebug Control集合</param>
	void Build(const DebugUiFrameData &frameData, DebugUiControls &controls);
	/// <summary>
	/// 現在の描画状態をCommandへ反映する。
	/// </summary>
	/// <param name="commandList">Commandを記録するID3D12GraphicsCommandList</param>
	void Render(ID3D12GraphicsCommandList *commandList);
	/// <summary>
	/// 所有するResourceを終了処理して解放する。
	/// </summary>
	void Shutdown();
	/// <summary>
	/// F1入力でDear ImGuiの表示 / 非表示を切り替える。
	/// </summary>
	void ToggleVisibility();
	/// <summary>
	/// Debug UIが現在表示中か返す。
	/// </summary>
	/// <returns>表示中ならtrue</returns>
	bool IsVisible() const;
	/// <summary>
	/// Dear ImGuiがKeyboard入力をCapture中か返す。
	/// </summary>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool WantsKeyboard() const;
	/// <summary>
	/// Win32 MessageをInput / Close処理へ振り分け、処理済みか返す。
	/// </summary>
	/// <param name="hwnd">描画対象Win32 WindowのHWND</param>
	/// <param name="message">Win32のメッセージ識別子</param>
	/// <param name="wparam">Win32 MessageのWPARAM</param>
	/// <param name="lparam">Win32 MessageのLPARAM</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	static bool HandleWindowMessage(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam);

private:
	// ImGui用SRV Descriptorとして確保する最大数。
	static constexpr UINT DescriptorCount = 16;
	// Frame Time Graphへ保持する履歴数。
	static constexpr size_t FrameTimeHistoryCount = 120;
	/// <summary>
	/// Srv Descriptorを未使用Poolから確保する。
	/// </summary>
	/// <param name="initInfo">Dear ImGui DirectX12初期化情報</param>
	/// <param name="cpuHandle">操作対象cpuのOpaque Handle</param>
	/// <param name="gpuHandle">操作対象gpuのOpaque Handle</param>
	static void AllocateSrvDescriptor(struct ImGui_ImplDX12_InitInfo *initInfo, D3D12_CPU_DESCRIPTOR_HANDLE *cpuHandle,
	                                  D3D12_GPU_DESCRIPTOR_HANDLE *gpuHandle);
	/// <summary>
	/// Srv Descriptorを解放して再利用Poolへ戻す。
	/// </summary>
	/// <param name="initInfo">Dear ImGui DirectX12初期化情報</param>
	/// <param name="cpuHandle">操作対象cpuのOpaque Handle</param>
	/// <param name="gpuHandle">操作対象gpuのOpaque Handle</param>
	static void FreeSrvDescriptor(struct ImGui_ImplDX12_InitInfo *initInfo, D3D12_CPU_DESCRIPTOR_HANDLE cpuHandle,
	                              D3D12_GPU_DESCRIPTOR_HANDLE gpuHandle);

	// srv Heapを保持する。
	Microsoft::WRL::ComPtr<ID3D12DescriptorHeap> m_srvHeap;
	// descriptor Usedかどうかを保持する。
	std::array<bool, DescriptorCount> m_descriptorUsed{};
	// frame Time Historyを保持する。
	std::array<float, FrameTimeHistoryCount> m_frameTimeHistory{};
	// display Frame Dataを保持する。
	DebugUiFrameData m_displayFrameData{};
	// descriptor Sizeを保持する。
	UINT m_descriptorSize = 0;
	// refresh Interval Secondsを保持する。
	float m_refreshIntervalSeconds = 0.5f;
	// refresh Elapsed Secondsを保持する。
	float m_refreshElapsedSeconds = 0.5f;
	// initializedかどうかを保持する。
	bool m_initialized = false;
	// visibleかどうかを保持する。
	bool m_visible = false;
	// has Display Frame Dataかどうかを保持する。
	bool m_hasDisplayFrameData = false;

};
