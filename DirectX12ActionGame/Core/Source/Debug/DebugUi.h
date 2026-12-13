#pragma once
#include <Core/CoreAPI.h>

/// <summary>
/// 起動の1段階にかかった時間。
/// </summary>
struct StartupTiming {

	// 起動の段階の名前。
	std::string name;
	// かかった時間（ms）。
	float milliseconds = 0.0f;

};

/// <summary>
/// Debug表示へ渡す、このFrameのFPS・Frame時間・起動時間。
/// </summary>
struct DebugUiFrameData {

	// 1秒あたりのFrame数。
	float fps = 0.0f;
	// 1Frameにかかった時間（ms）。
	float frameTimeMilliseconds = 0.0f;
	// 起動にかかった時間（ms）。
	float startupTimeMilliseconds = 0.0f;
	// 起動の段階ごとの時間を借りて保持する。
	const std::vector<StartupTiming> *startupTimings = nullptr;
	// 選べる出力先の名前を借りて保持する。
	const std::vector<std::string> *audioOutputDeviceNames = nullptr;
	// OSの既定の出力先の名前を借りて保持する。
	const std::string *defaultAudioOutputDeviceName = nullptr;
	// 今の出力先の名前を借りて保持する。
	const std::string *currentAudioOutputDeviceName = nullptr;

};

/// <summary>
/// Debug表示で切り替える描画の設定（垂直同期・Instancing・Bloomなど）。
/// </summary>
struct DebugUiControls {

	// 選んだ出力先の番号。0はOSの既定。
	int selectedAudioOutputDeviceIndex = 0;
	// 垂直同期を待って表示するか。
	bool vsyncEnabled = true;
	// 同じModelをまとめて描くInstancingを使うか。
	bool gpuInstancingEnabled = true;
	// 明るい所をにじませるBloomを掛けるか。
	bool bloomEnabled = true;
	// 粒の尾を描くか。
	bool particleTrailEnabled = true;
	// 物理の形とRaycastを線で描くか。
	bool physicsDebugDrawEnabled = true;
	// 場面の表示を保持する。
	CoreSceneView sceneView = CoreSceneView_Lit;
	// 髪などの揺れ物を動かすか。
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
	/// <param name="device">Resourceを作るDevice</param>
	/// <param name="commandQueue">GPU CommandをSubmitするDirect Command Queue</param>
	/// <param name="frameBufferCount">frameBufferの要素数</param>
	/// <param name="renderTargetFormat">Render TargetのDXGI_FORMAT</param>
	void Initialize(HWND hwnd, ID3D12Device *device, ID3D12CommandQueue *commandQueue, UINT frameBufferCount,
	                DXGI_FORMAT renderTargetFormat);
	/// <summary>
	/// Dear ImGuiの1Frameを始める。
	/// </summary>
	void BeginFrame();
	/// <summary>
	/// Performance Debug UIの表示内容を構築する。
	/// </summary>
	/// <param name="frameData">パネルへ表示するこのFrameの計測値</param>
	/// <param name="controls">Dear ImGuiへ表示・更新するDebug Control集合</param>
	void Build(const DebugUiFrameData &frameData, DebugUiControls &controls);
	/// <summary>
	/// 現在の描画状態をCommandへ反映する。
	/// </summary>
	/// <param name="commandList">Commandを記録するID3D12GraphicsCommandList</param>
	void Render(ID3D12GraphicsCommandList *commandList);
	/// <summary>
	/// 組み立てたまま描かなかったFrameを、描かずに閉じる。Frameが開いていなければ何もしない。
	/// </summary>
	void CloseFrame();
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
	/// <summary>
	/// Build・FPS・Frame Time・表示の更新間隔とFrame Timeの履歴のGraphを表示する。
	/// </summary>
	void BuildPerformanceSection();
	/// <summary>
	/// 今の出力先・OSの既定の出力先と、出力先を選ぶ一覧を表示する。
	/// </summary>
	/// <param name="frameData">出力先の一覧を持つData</param>
	/// <param name="controls">選んだ出力先を書き込む先</param>
	void BuildAudioSection(const DebugUiFrameData &frameData, DebugUiControls &controls);
	/// <summary>
	/// 起動の合計時間と、段階ごとの時間の表を表示する。
	/// </summary>
	void BuildStartupSection() const;
	/// <summary>
	/// 描画とDebug表示の切り替えを表示する。
	/// </summary>
	/// <param name="controls">切り替えを書き込む先</param>
	void BuildRenderingSection(DebugUiControls &controls);

	// ImGui用SRV Descriptorとして確保する最大数。
	static constexpr UINT DescriptorCount = 16;
	// Frame Time Graphへ保持する履歴数。
	static constexpr size_t FrameTimeHistoryCount = 120;
	/// <summary>
	/// Srv Descriptorを未使用Poolから確保する。
	/// </summary>
	/// <param name="initInfo">Dear ImGui DirectX12初期化情報</param>
	/// <param name="cpuHandle">Dear ImGuiが使うViewのCPU側の位置</param>
	/// <param name="gpuHandle">Dear ImGuiが使うViewのGPU側の位置</param>
	static void AllocateSrvDescriptor(struct ImGui_ImplDX12_InitInfo *initInfo, D3D12_CPU_DESCRIPTOR_HANDLE *cpuHandle,
	                                  D3D12_GPU_DESCRIPTOR_HANDLE *gpuHandle);
	/// <summary>
	/// Srv Descriptorを解放して再利用Poolへ戻す。
	/// </summary>
	/// <param name="initInfo">Dear ImGui DirectX12初期化情報</param>
	/// <param name="cpuHandle">Dear ImGuiが使うViewのCPU側の位置</param>
	/// <param name="gpuHandle">Dear ImGuiが使うViewのGPU側の位置</param>
	static void FreeSrvDescriptor(struct ImGui_ImplDX12_InitInfo *initInfo, D3D12_CPU_DESCRIPTOR_HANDLE cpuHandle,
	                              D3D12_GPU_DESCRIPTOR_HANDLE gpuHandle);

	// Dear ImGuiのFontのTextureを読むViewのHeap。
	Microsoft::WRL::ComPtr<ID3D12DescriptorHeap> m_srvHeap;
	// Dear ImGuiが使うViewの各位置が使用中か。
	std::array<bool, DescriptorCount> m_descriptorUsed{};
	// Graphに描くFrame時間の履歴（ms）。古い順。
	std::array<float, FrameTimeHistoryCount> m_frameTimeHistory{};
	// 表示している値。更新の間隔ごとに入れ替える。
	DebugUiFrameData m_displayFrameData{};
	// Viewの1つの大きさ（バイト）。
	UINT m_descriptorSize = 0;
	// 表示の値を入れ替える間隔（秒）。
	float m_refreshIntervalSeconds = 0.5f;
	// 最後に表示の値を入れ替えてからの秒数。
	float m_refreshElapsedSeconds = 0.5f;
	// 初期化が済んでいるか。
	bool m_initialized = false;
	// 組み立てを始めて、まだ描いていないFrameがあるか。
	bool m_frameOpen = false;
	// 表示しているか。
	bool m_visible = false;
	// 表示に使う1Frame分の値をすでに受け取ったか。
	bool m_hasDisplayFrameData = false;

};
