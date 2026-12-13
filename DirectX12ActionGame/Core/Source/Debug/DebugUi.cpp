#include "pch.h"

#include "DebugUi.h"

namespace {

/// <summary>
/// 再生機器の名前を、Debug表示用の短い形にする。
/// </summary>
/// <param name="deviceName">切替先Audio Device名</param>
/// <returns>取得したAudio Device Display Nameを返す。</returns>
std::string GetAudioDeviceDisplayName(const std::string &deviceName) {

	constexpr std::string_view OpenAlDevicePrefix = "OpenAL Soft on ";
	std::string_view displayName = deviceName;
	if (displayName.starts_with(OpenAlDevicePrefix)) {

		displayName.remove_prefix(OpenAlDevicePrefix.size());

	}

	const size_t parenthesisStart = displayName.find('(');
	const size_t parenthesisEnd = displayName.rfind(')');
	if (parenthesisStart != std::string_view::npos && parenthesisEnd > parenthesisStart) {

		displayName = displayName.substr(parenthesisStart + 1, parenthesisEnd - parenthesisStart - 1);

	}

	return std::string(displayName);

}

} // namespace

/// <summary>
/// Dear ImGui Win32 BackendへWindow Messageを転送する。
/// </summary>
/// <param name="hwnd">描画対象Win32 WindowのHWND</param>
/// <param name="message">Win32のメッセージ識別子</param>
/// <param name="wparam">Win32 MessageのWPARAM</param>
/// <param name="lparam">Win32 MessageのLPARAM</param>
/// <returns>ImGuiがWindow Messageを処理した結果を返す。</returns>
extern IMGUI_IMPL_API LRESULT ImGui_ImplWin32_WndProcHandler(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam);
/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
/// <param name="hwnd">描画対象Win32 WindowのHWND</param>
/// <param name="device">Resourceを作るDevice</param>
/// <param name="commandQueue">GPU CommandをSubmitするDirect Command Queue</param>
/// <param name="frameBufferCount">frameBufferの要素数</param>
/// <param name="renderTargetFormat">Render TargetのDXGI_FORMAT</param>
void DebugUi::Initialize(HWND hwnd, ID3D12Device *device, ID3D12CommandQueue *commandQueue, UINT frameBufferCount,
                         DXGI_FORMAT renderTargetFormat) {

	D3D12_DESCRIPTOR_HEAP_DESC heapDesc{};
	heapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV;
	heapDesc.NumDescriptors = DescriptorCount;
	heapDesc.Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE;
	const HRESULT createHeapResult = device->CreateDescriptorHeap(&heapDesc, IID_PPV_ARGS(&m_srvHeap));
	if (FAILED(createHeapResult)) {

		throw std::runtime_error("デバッグUI用SRVのCreateDescriptorHeapに失敗しました。");

	}
	m_descriptorSize = device->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV);

	IMGUI_CHECKVERSION();
	ImGui::CreateContext();
	ImGuiIO &io = ImGui::GetIO();
	io.IniFilename = nullptr;
    wchar_t windowsDirectory[MAX_PATH]{};
    if (GetWindowsDirectoryW(windowsDirectory, MAX_PATH) > 0) {

        const auto fontPath = std::filesystem::path(windowsDirectory) / L"Fonts" / L"meiryo.ttc";
        if (std::filesystem::exists(fontPath)) {

            io.Fonts->AddFontFromFileTTF(fontPath.string().c_str(), 16.0f, nullptr, io.Fonts->GetGlyphRangesJapanese());

        }

    }

	ImGui::StyleColorsDark();
	ImGuiStyle &style = ImGui::GetStyle();
	style.WindowRounding = 4.0f;
	style.FrameRounding = 3.0f;

	if (!ImGui_ImplWin32_Init(hwnd)) {

		ImGui::DestroyContext();
		throw std::runtime_error("ImGuiのWin32初期化に失敗しました。");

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

	if (!ImGui_ImplDX12_Init(&initInfo)) {

		ImGui_ImplWin32_Shutdown();
		ImGui::DestroyContext();
		throw std::runtime_error("ImGuiのDirectX12初期化に失敗しました。");

	}

	m_initialized = true;

}

/// <summary>
/// Dear ImGuiの1Frameを始める。
/// </summary>
void DebugUi::BeginFrame() {

	if (!m_initialized) {

		return;

	}

	// 前のFrameを描かずに終えた（パイプラインにDebug UIのパスが無い等）場合は、組み立てだけ閉じてから始める。
	CloseFrame();
	ImGui_ImplDX12_NewFrame();
	ImGui_ImplWin32_NewFrame();
	ImGui::NewFrame();
	m_frameOpen = true;

}

/// <summary>
/// Performance Debug UIの表示内容を構築する。表示の値は指定の間隔でだけ入れ替え、Frame Timeの履歴へ足す。
/// </summary>
/// <param name="frameData">パネルへ表示するこのFrameの計測値</param>
/// <param name="controls">Dear ImGuiへ表示・更新するDebug Control集合</param>
void DebugUi::Build(const DebugUiFrameData &frameData, DebugUiControls &controls) {

	if (!m_initialized) {

		return;

	}

	m_refreshElapsedSeconds += frameData.frameTimeMilliseconds * 0.001f;
	if (!m_hasDisplayFrameData || m_refreshElapsedSeconds >= m_refreshIntervalSeconds) {

		m_displayFrameData = frameData;
		m_refreshElapsedSeconds = 0.0f;
		m_hasDisplayFrameData = true;

		std::rotate(m_frameTimeHistory.begin(), m_frameTimeHistory.begin() + 1, m_frameTimeHistory.end());
		m_frameTimeHistory.back() = frameData.frameTimeMilliseconds;

	}

	if (!m_visible) {

		return;

	}

	ImGui::SetNextWindowSize(ImVec2(430.0f, 620.0f), ImGuiCond_FirstUseEver);
	if (!ImGui::Begin("Performance", &m_visible)) {

		ImGui::End();
		return;

	}

	BuildPerformanceSection();
	BuildAudioSection(frameData, controls);
	BuildStartupSection();
	BuildRenderingSection(controls);
	ImGui::End();

}

/// <summary>
/// Build・FPS・Frame Time・表示の更新間隔とFrame Timeの履歴のGraphを表示する。
/// </summary>
void DebugUi::BuildPerformanceSection() {

#ifdef _DEBUG
	ImGui::TextUnformatted("Build               Debug");
#else
	ImGui::TextUnformatted("Build               Release");
#endif
	ImGui::Text("FPS                 %.1f", m_displayFrameData.fps);
	ImGui::Text("Frame Time          %.2f ms", m_displayFrameData.frameTimeMilliseconds);
	ImGui::SetNextItemWidth(100.0f);
	if (ImGui::InputFloat("Refresh interval", &m_refreshIntervalSeconds, 0.1f, 0.5f, "%.1f s")) {

		m_refreshIntervalSeconds = std::clamp(m_refreshIntervalSeconds, 0.1f, 5.0f);

	}

	const float historyMaximum =
	    std::max(33.3f, *std::max_element(m_frameTimeHistory.begin(), m_frameTimeHistory.end()));
	ImGui::PlotLines("##FrameTime", m_frameTimeHistory.data(), static_cast<int>(m_frameTimeHistory.size()), 0, nullptr,
	                 0.0f, historyMaximum, ImVec2(-1.0f, 80.0f));

}

/// <summary>
/// 今の出力先・OSの既定の出力先と、出力先を選ぶ一覧を表示する。
/// </summary>
/// <param name="frameData">出力先の一覧を持つData</param>
/// <param name="controls">選んだ出力先を書き込む先</param>
void DebugUi::BuildAudioSection(const DebugUiFrameData &frameData, DebugUiControls &controls) {

	if (ImGui::CollapsingHeader("Audio", ImGuiTreeNodeFlags_DefaultOpen)) {

		const std::string currentDeviceName = frameData.currentAudioOutputDeviceName != nullptr
		                                          ? GetAudioDeviceDisplayName(*frameData.currentAudioOutputDeviceName)
		                                          : "Unknown";
		const std::string defaultDeviceName = frameData.defaultAudioOutputDeviceName != nullptr
		                                          ? GetAudioDeviceDisplayName(*frameData.defaultAudioOutputDeviceName)
		                                          : "Unknown";
		ImGui::TextWrapped("Current Output: %s", currentDeviceName.c_str());
		ImGui::TextWrapped("System Default: %s", defaultDeviceName.c_str());

		const std::vector<std::string> *outputDeviceNames = frameData.audioOutputDeviceNames;
		const int outputDeviceCount = outputDeviceNames != nullptr ? static_cast<int>(outputDeviceNames->size()) : 0;
		controls.selectedAudioOutputDeviceIndex =
		    std::clamp(controls.selectedAudioOutputDeviceIndex, 0, outputDeviceCount);
		std::string selectedDeviceName = "System Default";
		if (controls.selectedAudioOutputDeviceIndex > 0 && outputDeviceNames != nullptr) {

			selectedDeviceName = GetAudioDeviceDisplayName(
			    (*outputDeviceNames)[static_cast<size_t>(controls.selectedAudioOutputDeviceIndex - 1)]);

		}

		if (ImGui::BeginCombo("Output Device", selectedDeviceName.c_str())) {

			const bool defaultSelected = controls.selectedAudioOutputDeviceIndex == 0;
			if (ImGui::Selectable("System Default", defaultSelected)) {

				controls.selectedAudioOutputDeviceIndex = 0;

			}
			for (int deviceIndex = 0; deviceIndex < outputDeviceCount; ++deviceIndex) {

				const bool selected = controls.selectedAudioOutputDeviceIndex == deviceIndex + 1;
				const std::string deviceDisplayName =
				    GetAudioDeviceDisplayName((*outputDeviceNames)[static_cast<size_t>(deviceIndex)]);
				if (ImGui::Selectable(deviceDisplayName.c_str(), selected)) {

					controls.selectedAudioOutputDeviceIndex = deviceIndex + 1;

				}

			}
			ImGui::EndCombo();

		}

	}

}

/// <summary>
/// 起動の合計時間と、段階ごとの時間の表を表示する。
/// </summary>
void DebugUi::BuildStartupSection() const {

	if (ImGui::CollapsingHeader("Startup", ImGuiTreeNodeFlags_DefaultOpen)) {

		ImGui::Text("Total               %.2f ms", m_displayFrameData.startupTimeMilliseconds);
		if (m_displayFrameData.startupTimings != nullptr &&
		    ImGui::BeginTable("StartupTimings", 2, ImGuiTableFlags_BordersInnerH)) {

			ImGui::TableSetupColumn("Step", ImGuiTableColumnFlags_WidthStretch);
			ImGui::TableSetupColumn("Time", ImGuiTableColumnFlags_WidthFixed, 90.0f);
			for (const StartupTiming &timing : *m_displayFrameData.startupTimings) {

				ImGui::TableNextRow();
				ImGui::TableSetColumnIndex(0);
				ImGui::TextUnformatted(timing.name.c_str());
				ImGui::TableSetColumnIndex(1);
				ImGui::Text("%.2f ms", timing.milliseconds);

			}
			ImGui::EndTable();

		}

	}

}

/// <summary>
/// 描画とDebug表示の切り替えを表示する。
/// </summary>
/// <param name="controls">切り替えを書き込む先</param>
void DebugUi::BuildRenderingSection(DebugUiControls &controls) {

	if (ImGui::CollapsingHeader("Rendering", ImGuiTreeNodeFlags_DefaultOpen)) {

		// CoreSceneViewと同じ順番に並べる。
		constexpr const char *SceneViews[] = {"Lit", "Base Color", "Normal", "Depth", "Shadow", "Shadow Cascades"};
		int sceneView = static_cast<int>(controls.sceneView);
		if (ImGui::Combo("View", &sceneView, SceneViews, static_cast<int>(std::size(SceneViews)))) {

			controls.sceneView = static_cast<CoreSceneView>(sceneView);

		}
		ImGui::Checkbox("VSync", &controls.vsyncEnabled);
		ImGui::Checkbox("GPU Instancing", &controls.gpuInstancingEnabled);
		ImGui::Checkbox("Bloom", &controls.bloomEnabled);
		ImGui::Checkbox("Particle Trail", &controls.particleTrailEnabled);
		ImGui::Checkbox("Physics Debug", &controls.physicsDebugDrawEnabled);
		ImGui::Checkbox("Sway", &controls.swayEnabled);

	}

}

/// <summary>
/// 現在の描画状態をCommandへ反映する。
/// </summary>
/// <param name="commandList">Commandを記録するID3D12GraphicsCommandList</param>
void DebugUi::Render(ID3D12GraphicsCommandList *commandList) {

	if (!m_initialized) {

		return;

	}

	if (!m_frameOpen) {

		return;

	}
	m_frameOpen = false;
	ImGui::Render();
	if (ImGui::GetDrawData()->CmdLists.Size == 0) {

		return;

	}

	ID3D12DescriptorHeap *descriptorHeaps[] = {m_srvHeap.Get()};
	commandList->SetDescriptorHeaps(1, descriptorHeaps);
	ImGui_ImplDX12_RenderDrawData(ImGui::GetDrawData(), commandList);

}

/// <summary>
/// 組み立てたまま描かなかったFrameを、描かずに閉じる。Frameが開いていなければ何もしない。
/// </summary>
void DebugUi::CloseFrame() {

	if (!m_initialized || !m_frameOpen) {

		return;

	}
	ImGui::EndFrame();
	m_frameOpen = false;

}

/// <summary>
/// 所有するResourceを終了処理して解放する。
/// </summary>
void DebugUi::Shutdown() {

	if (!m_initialized) {

		return;

	}

	ImGui_ImplDX12_Shutdown();
	ImGui_ImplWin32_Shutdown();
	ImGui::DestroyContext();
	m_srvHeap.Reset();
	m_descriptorUsed.fill(false);
	m_initialized = false;

}

/// <summary>
/// F1入力でDear ImGuiの表示 / 非表示を切り替える。
/// </summary>
void DebugUi::ToggleVisibility() {

	m_visible = !m_visible;

}

/// <summary>
/// Debug UIが現在表示中か返す。
/// </summary>
/// <returns>表示中ならtrue</returns>
bool DebugUi::IsVisible() const {

	return m_initialized && m_visible;

}

/// <summary>
/// Dear ImGuiがKeyboard入力をCapture中か返す。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool DebugUi::WantsKeyboard() const {

	return m_initialized && ImGui::GetIO().WantCaptureKeyboard;

}

/// <summary>
/// Win32 MessageをInput / Close処理へ振り分け、処理済みか返す。
/// </summary>
/// <param name="hwnd">描画対象Win32 WindowのHWND</param>
/// <param name="message">Win32のメッセージ識別子</param>
/// <param name="wparam">Win32 MessageのWPARAM</param>
/// <param name="lparam">Win32 MessageのLPARAM</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool DebugUi::HandleWindowMessage(HWND hwnd, UINT message, WPARAM wparam, LPARAM lparam) {

	if (ImGui::GetCurrentContext() == nullptr) {

		return false;

	}

	return ImGui_ImplWin32_WndProcHandler(hwnd, message, wparam, lparam) != 0;

}

/// <summary>
/// Srv Descriptorを未使用Poolから確保する。
/// </summary>
/// <param name="initInfo">Dear ImGui DirectX12初期化情報</param>
/// <param name="cpuHandle">Dear ImGuiが使うViewのCPU側の位置</param>
/// <param name="gpuHandle">Dear ImGuiが使うViewのGPU側の位置</param>
void DebugUi::AllocateSrvDescriptor(ImGui_ImplDX12_InitInfo *initInfo, D3D12_CPU_DESCRIPTOR_HANDLE *cpuHandle,
                                    D3D12_GPU_DESCRIPTOR_HANDLE *gpuHandle) {

	DebugUi *debugUi = static_cast<DebugUi *>(initInfo->UserData);
	for (UINT descriptorIndex = 0; descriptorIndex < DescriptorCount; ++descriptorIndex) {

		if (debugUi->m_descriptorUsed[descriptorIndex]) {

			continue;

		}

		debugUi->m_descriptorUsed[descriptorIndex] = true;
		*cpuHandle = debugUi->m_srvHeap->GetCPUDescriptorHandleForHeapStart();
		cpuHandle->ptr += static_cast<SIZE_T>(descriptorIndex) * debugUi->m_descriptorSize;
		*gpuHandle = debugUi->m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		gpuHandle->ptr += static_cast<UINT64>(descriptorIndex) * debugUi->m_descriptorSize;
		return;

	}

	throw std::runtime_error("ImGuiのディスクリプターヒープがいっぱいです。");

}

/// <summary>
/// Srv Descriptorを解放して再利用Poolへ戻す。
/// </summary>
/// <param name="initInfo">Dear ImGui DirectX12初期化情報</param>
/// <param name="cpuHandle">Dear ImGuiが使うViewのCPU側の位置</param>
/// <param name="D3D12_GPU_DESCRIPTOR_HANDLE">Shaderから参照するGPU Descriptor Handle</param>
void DebugUi::FreeSrvDescriptor(ImGui_ImplDX12_InitInfo *initInfo, D3D12_CPU_DESCRIPTOR_HANDLE cpuHandle,
                                D3D12_GPU_DESCRIPTOR_HANDLE) {

	DebugUi *debugUi = static_cast<DebugUi *>(initInfo->UserData);
	const D3D12_CPU_DESCRIPTOR_HANDLE heapStart = debugUi->m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	if (cpuHandle.ptr < heapStart.ptr || debugUi->m_descriptorSize == 0) {

		return;

	}

	const SIZE_T descriptorOffset = cpuHandle.ptr - heapStart.ptr;
	const UINT descriptorIndex = static_cast<UINT>(descriptorOffset / debugUi->m_descriptorSize);
	if (descriptorIndex < DescriptorCount) {

		debugUi->m_descriptorUsed[descriptorIndex] = false;

	}

}
