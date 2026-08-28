#pragma once

struct StartupTiming{

	std::string name;
	float milliseconds = 0.0f;

};

struct DebugUiFrameData{

	float fps = 0.0f;
	float frameTimeMilliseconds = 0.0f;
	float startupTimeMilliseconds = 0.0f;
	const std::vector<StartupTiming>* startupTimings = nullptr;
	const std::vector<std::string>* audioOutputDeviceNames = nullptr;
	const std::string* defaultAudioOutputDeviceName = nullptr;
	const std::string* currentAudioOutputDeviceName = nullptr;

};

struct DebugUiControls{

	float backgroundMusicGain = 0.25f;
	int selectedAudioOutputDeviceIndex = 0;
	bool vsyncEnabled = true;
	bool gpuInstancingEnabled = true;
	bool bloomEnabled = true;
	bool particleTrailEnabled = true;
	bool physicsDebugDrawEnabled = true;
	bool swayEnabled = true;
	bool backgroundMusicPlaying = false;
	bool backgroundMusicPaused = false;
	bool spatialAudioPlaying = false;
	bool playBackgroundMusicRequested = false;
	bool pauseBackgroundMusicRequested = false;
	bool stopBackgroundMusicRequested = false;
	bool playSpatialAudioRequested = false;

};

class DebugUi{

public:
	void Initialize(
		HWND hwnd,
		ID3D12Device* device,
		ID3D12CommandQueue* commandQueue,
		UINT frameBufferCount,
		DXGI_FORMAT renderTargetFormat);

	void BeginFrame();

	void Build(const DebugUiFrameData& frameData, DebugUiControls& controls);

	void Render(ID3D12GraphicsCommandList* commandList);

	void Shutdown();

	void ToggleVisibility();

	bool WantsKeyboard() const;

	static bool HandleWindowMessage(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam);

private:
	static constexpr UINT DescriptorCount = 16;
	static constexpr size_t FrameTimeHistoryCount = 120;

	static void AllocateSrvDescriptor(
		struct ImGui_ImplDX12_InitInfo* initInfo,
		D3D12_CPU_DESCRIPTOR_HANDLE* cpuHandle,
		D3D12_GPU_DESCRIPTOR_HANDLE* gpuHandle);

	static void FreeSrvDescriptor(
		struct ImGui_ImplDX12_InitInfo* initInfo,
		D3D12_CPU_DESCRIPTOR_HANDLE cpuHandle,
		D3D12_GPU_DESCRIPTOR_HANDLE gpuHandle);

	Microsoft::WRL::ComPtr<ID3D12DescriptorHeap> m_srvHeap;
	std::array<bool, DescriptorCount> m_descriptorUsed{};
	std::array<float, FrameTimeHistoryCount> m_frameTimeHistory{};
	DebugUiFrameData m_displayFrameData{};
	UINT m_descriptorSize = 0;
	float m_refreshIntervalSeconds = 0.5f;
	float m_refreshElapsedSeconds = 0.5f;
	bool m_initialized = false;
	bool m_visible = true;
	bool m_hasDisplayFrameData = false;

};
