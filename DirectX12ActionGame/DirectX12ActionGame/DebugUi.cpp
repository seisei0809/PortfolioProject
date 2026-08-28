#include "pch.h"

#include "DebugUi.h"

namespace{

std::string GetAudioDeviceDisplayName(const std::string& deviceName){

	constexpr std::string_view OpenAlDevicePrefix = "OpenAL Soft on ";
	std::string_view displayName = deviceName;
	if (displayName.starts_with(OpenAlDevicePrefix)){

		displayName.remove_prefix(OpenAlDevicePrefix.size());

	}

	const size_t parenthesisStart = displayName.find('(');
	const size_t parenthesisEnd = displayName.rfind(')');
	if (parenthesisStart != std::string_view::npos &&
		parenthesisEnd > parenthesisStart){

		displayName = displayName.substr(
			parenthesisStart + 1,
			parenthesisEnd - parenthesisStart - 1);

	}

	return std::string(displayName);

}

}

extern IMGUI_IMPL_API LRESULT ImGui_ImplWin32_WndProcHandler(
	HWND hwnd,
	UINT message,
	WPARAM wparam,
	LPARAM lparam);

void DebugUi::Initialize(
	HWND hwnd,
	ID3D12Device* device,
	ID3D12CommandQueue* commandQueue,
	UINT frameBufferCount,
	DXGI_FORMAT renderTargetFormat){

	D3D12_DESCRIPTOR_HEAP_DESC heapDesc{};
	heapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV;
	heapDesc.NumDescriptors = DescriptorCount;
	heapDesc.Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE;
	const HRESULT createHeapResult =
		device->CreateDescriptorHeap(&heapDesc, IID_PPV_ARGS(&m_srvHeap));
	if (FAILED(createHeapResult)){

		throw std::runtime_error("CreateDescriptorHeap DebugUi SRV failed.");

	}
	m_descriptorSize = device->GetDescriptorHandleIncrementSize(
		D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV);

	IMGUI_CHECKVERSION();
	ImGui::CreateContext();
	ImGuiIO& io = ImGui::GetIO();
	io.IniFilename = nullptr;

	ImGui::StyleColorsDark();
	ImGuiStyle& style = ImGui::GetStyle();
	style.WindowRounding = 4.0f;
	style.FrameRounding = 3.0f;

	if (!ImGui_ImplWin32_Init(hwnd)){

		ImGui::DestroyContext();
		throw std::runtime_error("ImGui Win32 initialization failed.");

	}

	ImGui_ImplDX12_InitInfo initInfo{};
	initInfo.Device = device;
	initInfo.CommandQueue = commandQueue;
	initInfo.NumFramesInFlight = static_cast<int>(frameBufferCount);
	initInfo.RTVFormat = renderTargetFormat;
	initInfo.UserData = this;
	initInfo.SrvDescriptorHeap = m_srvHeap.Get();
	initInfo.SrvDescriptorAllocFn = AllocateSrvDescriptor;
	initInfo.SrvDescriptorFreeFn = FreeSrvDescriptor;

	if (!ImGui_ImplDX12_Init(&initInfo)){

		ImGui_ImplWin32_Shutdown();
		ImGui::DestroyContext();
		throw std::runtime_error("ImGui DirectX12 initialization failed.");

	}

	m_initialized = true;

}

void DebugUi::BeginFrame(){

	if (!m_initialized){

		return;

	}

	ImGui_ImplDX12_NewFrame();
	ImGui_ImplWin32_NewFrame();
	ImGui::NewFrame();

}

void DebugUi::Build(const DebugUiFrameData& frameData, DebugUiControls& controls){

	if (!m_initialized){

		return;

	}

	m_refreshElapsedSeconds += frameData.frameTimeMilliseconds * 0.001f;
	if (!m_hasDisplayFrameData ||
		m_refreshElapsedSeconds >= m_refreshIntervalSeconds){

		m_displayFrameData = frameData;
		m_refreshElapsedSeconds = 0.0f;
		m_hasDisplayFrameData = true;

		std::rotate(
			m_frameTimeHistory.begin(),
			m_frameTimeHistory.begin() + 1,
			m_frameTimeHistory.end());
		m_frameTimeHistory.back() = frameData.frameTimeMilliseconds;

	}

	if (!m_visible){

		return;

	}

	ImGui::SetNextWindowSize(ImVec2(430.0f, 620.0f), ImGuiCond_FirstUseEver);
	if (!ImGui::Begin("Performance", &m_visible)){

		ImGui::End();
		return;

	}

#ifdef _DEBUG
	ImGui::TextUnformatted("Build               Debug");
#else
	ImGui::TextUnformatted("Build               Release");
#endif
	ImGui::Text("FPS                 %.1f", m_displayFrameData.fps);
	ImGui::Text("Frame Time          %.2f ms", m_displayFrameData.frameTimeMilliseconds);
	ImGui::SetNextItemWidth(100.0f);
	if (ImGui::InputFloat(
		"Refresh interval",
		&m_refreshIntervalSeconds,
		0.1f,
		0.5f,
		"%.1f s")){

		m_refreshIntervalSeconds = std::clamp(
			m_refreshIntervalSeconds,
			0.1f,
			5.0f);

	}

	const float historyMaximum = std::max(
		33.3f,
		*std::max_element(m_frameTimeHistory.begin(), m_frameTimeHistory.end()));
	ImGui::PlotLines(
		"##FrameTime",
		m_frameTimeHistory.data(),
		static_cast<int>(m_frameTimeHistory.size()),
		0,
		nullptr,
		0.0f,
		historyMaximum,
		ImVec2(-1.0f, 80.0f));

	if (ImGui::CollapsingHeader("Audio", ImGuiTreeNodeFlags_DefaultOpen)){

		const std::string currentDeviceName =
			frameData.currentAudioOutputDeviceName != nullptr
			? GetAudioDeviceDisplayName(
				*frameData.currentAudioOutputDeviceName)
			: "Unknown";
		const std::string defaultDeviceName =
			frameData.defaultAudioOutputDeviceName != nullptr
			? GetAudioDeviceDisplayName(
				*frameData.defaultAudioOutputDeviceName)
			: "Unknown";
		ImGui::TextWrapped("Current Output: %s", currentDeviceName.c_str());
		ImGui::TextWrapped("System Default: %s", defaultDeviceName.c_str());

		const std::vector<std::string>* outputDeviceNames =
			frameData.audioOutputDeviceNames;
		const int outputDeviceCount = outputDeviceNames != nullptr
			? static_cast<int>(outputDeviceNames->size())
			: 0;
		controls.selectedAudioOutputDeviceIndex = std::clamp(
			controls.selectedAudioOutputDeviceIndex,
			0,
			outputDeviceCount);
		std::string selectedDeviceName = "System Default";
		if (controls.selectedAudioOutputDeviceIndex > 0 &&
			outputDeviceNames != nullptr){

			selectedDeviceName = GetAudioDeviceDisplayName(
				(*outputDeviceNames)[static_cast<size_t>(
					controls.selectedAudioOutputDeviceIndex - 1)]);

		}

		if (ImGui::BeginCombo("Output Device", selectedDeviceName.c_str())){

			const bool defaultSelected =
				controls.selectedAudioOutputDeviceIndex == 0;
			if (ImGui::Selectable("System Default", defaultSelected)){

				controls.selectedAudioOutputDeviceIndex = 0;

			}
			for (int deviceIndex = 0;
				deviceIndex < outputDeviceCount;
				++deviceIndex){

				const bool selected =
					controls.selectedAudioOutputDeviceIndex == deviceIndex + 1;
				const std::string deviceDisplayName = GetAudioDeviceDisplayName(
					(*outputDeviceNames)[static_cast<size_t>(deviceIndex)]);
				if (ImGui::Selectable(
					deviceDisplayName.c_str(),
					selected)){

					controls.selectedAudioOutputDeviceIndex = deviceIndex + 1;

				}

			}
			ImGui::EndCombo();

		}

		const char* backgroundMusicState = "Stopped";
		if (controls.backgroundMusicPlaying){

			backgroundMusicState = "Playing";

		}
		else if (controls.backgroundMusicPaused){

			backgroundMusicState = "Paused";

		}

		ImGui::Text("BGM                 %s", backgroundMusicState);
		ImGui::Text(
			"3D Source           %s",
			controls.spatialAudioPlaying ? "Playing" : "Stopped");
		ImGui::SliderFloat(
			"BGM Gain",
			&controls.backgroundMusicGain,
			0.0f,
			1.0f,
			"%.2f");

		controls.playBackgroundMusicRequested = ImGui::Button("Play BGM");
		ImGui::SameLine();
		controls.pauseBackgroundMusicRequested = ImGui::Button("Pause BGM");
		ImGui::SameLine();
		controls.stopBackgroundMusicRequested = ImGui::Button("Stop BGM");
		controls.playSpatialAudioRequested = ImGui::Button("Play 3D Source");

	}

	if (ImGui::CollapsingHeader("Startup", ImGuiTreeNodeFlags_DefaultOpen)){

		ImGui::Text("Total               %.2f ms", m_displayFrameData.startupTimeMilliseconds);
		if (m_displayFrameData.startupTimings != nullptr &&
			ImGui::BeginTable("StartupTimings", 2, ImGuiTableFlags_BordersInnerH)){

			ImGui::TableSetupColumn("Step", ImGuiTableColumnFlags_WidthStretch);
			ImGui::TableSetupColumn("Time", ImGuiTableColumnFlags_WidthFixed, 90.0f);
			for (const StartupTiming& timing : *m_displayFrameData.startupTimings){

				ImGui::TableNextRow();
				ImGui::TableSetColumnIndex(0);
				ImGui::TextUnformatted(timing.name.c_str());
				ImGui::TableSetColumnIndex(1);
				ImGui::Text("%.2f ms", timing.milliseconds);

			}
			ImGui::EndTable();

		}

	}

	if (ImGui::CollapsingHeader("Rendering", ImGuiTreeNodeFlags_DefaultOpen)){

		ImGui::Checkbox("VSync", &controls.vsyncEnabled);
		ImGui::Checkbox("GPU Instancing", &controls.gpuInstancingEnabled);
		ImGui::Checkbox("Bloom", &controls.bloomEnabled);
		ImGui::Checkbox("Particle Trail", &controls.particleTrailEnabled);
		ImGui::Checkbox("Physics Debug", &controls.physicsDebugDrawEnabled);
		ImGui::Checkbox("Sway", &controls.swayEnabled);

	}

	ImGui::End();

}

void DebugUi::Render(ID3D12GraphicsCommandList* commandList){

	if (!m_initialized){

		return;

	}

	ImGui::Render();
	if (ImGui::GetDrawData()->CmdLists.Size == 0){

		return;

	}

	ID3D12DescriptorHeap* descriptorHeaps[] = { m_srvHeap.Get() };
	commandList->SetDescriptorHeaps(1, descriptorHeaps);
	ImGui_ImplDX12_RenderDrawData(ImGui::GetDrawData(), commandList);

}

void DebugUi::Shutdown(){

	if (!m_initialized){

		return;

	}

	ImGui_ImplDX12_Shutdown();
	ImGui_ImplWin32_Shutdown();
	ImGui::DestroyContext();
	m_srvHeap.Reset();
	m_descriptorUsed.fill(false);
	m_initialized = false;

}

void DebugUi::ToggleVisibility(){

	m_visible = !m_visible;

}

bool DebugUi::WantsKeyboard() const{

	return m_initialized && ImGui::GetIO().WantCaptureKeyboard;

}

bool DebugUi::HandleWindowMessage(
	HWND hwnd,
	UINT message,
	WPARAM wparam,
	LPARAM lparam){

	if (ImGui::GetCurrentContext() == nullptr){

		return false;

	}

	return ImGui_ImplWin32_WndProcHandler(hwnd, message, wparam, lparam) != 0;

}

void DebugUi::AllocateSrvDescriptor(
	ImGui_ImplDX12_InitInfo* initInfo,
	D3D12_CPU_DESCRIPTOR_HANDLE* cpuHandle,
	D3D12_GPU_DESCRIPTOR_HANDLE* gpuHandle){

	DebugUi* debugUi = static_cast<DebugUi*>(initInfo->UserData);
	for (UINT descriptorIndex = 0; descriptorIndex < DescriptorCount; ++descriptorIndex){

		if (debugUi->m_descriptorUsed[descriptorIndex]){

			continue;

		}

		debugUi->m_descriptorUsed[descriptorIndex] = true;
		*cpuHandle = debugUi->m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		cpuHandle->ptr += static_cast<SIZE_T>(descriptorIndex) * debugUi->m_descriptorSize;
		*gpuHandle = debugUi->m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		gpuHandle->ptr += static_cast<UINT64>(descriptorIndex) * debugUi->m_descriptorSize;
		return;

	}

	throw std::runtime_error("ImGui descriptor heap is full.");

}

void DebugUi::FreeSrvDescriptor(
	ImGui_ImplDX12_InitInfo* initInfo,
	D3D12_CPU_DESCRIPTOR_HANDLE cpuHandle,
	D3D12_GPU_DESCRIPTOR_HANDLE){

	DebugUi* debugUi = static_cast<DebugUi*>(initInfo->UserData);
	const D3D12_CPU_DESCRIPTOR_HANDLE heapStart =
		debugUi->m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	if (cpuHandle.ptr < heapStart.ptr || debugUi->m_descriptorSize == 0){

		return;

	}

	const SIZE_T descriptorOffset = cpuHandle.ptr - heapStart.ptr;
	const UINT descriptorIndex = static_cast<UINT>(descriptorOffset / debugUi->m_descriptorSize);
	if (descriptorIndex < DescriptorCount){

		debugUi->m_descriptorUsed[descriptorIndex] = false;

	}

}
