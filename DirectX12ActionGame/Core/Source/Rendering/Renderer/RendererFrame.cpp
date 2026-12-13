#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

/// <summary>
/// 全non-instanced ModelのAnimation再生時刻をdeltaSeconds分進める。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void D3D12Renderer::AdvanceAnimations(double deltaSeconds) {

	UpdateAnimations(deltaSeconds);
	m_modelPhysics.SetFrameDelta(static_cast<float>(std::clamp(deltaSeconds, 1.0 / 1000.0, 0.1)));
	m_modelPhysics.ApplySwayRootInertia(deltaSeconds);

}

/// <summary>
/// Physics Frameを事前準備する。
/// </summary>
void D3D12Renderer::PreparePhysicsFrame() {

	m_modelPhysics.ResetDiscontinuousSwayPoses();
	m_modelPhysics.UpdateSwayKinematicTargets();

}

/// <summary>
/// 物理を進めた後、揺れ物の骨の姿勢を物理の結果へ合わせる。
/// </summary>
void D3D12Renderer::ApplyPhysicsFrame() {

	if (m_modelPhysics.IsEnabled()) {

		m_modelPhysics.UpdateSwayChains();

	}

}

/// <summary>
/// Debug表示を組み立て、表示で変えた設定を描画へ反映する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
/// <param name="fps">計測したFrames Per Second</param>
/// <param name="toggleVisibility">Debug UI表示切替要求</param>
/// <param name="audioDebugData">パネルへ出す音声出力の一覧と選択中の番号</param>
/// <returns>パネルで選ばれた音声出力の番号</returns>
int D3D12Renderer::UpdateDebugUi(double deltaSeconds, double fps, bool toggleVisibility,
                  const RenderingAudioDebugData &audioDebugData) {

	if (!m_debugUiEnabled) {

		return audioDebugData.selectedOutputDeviceIndex;

	}

	m_debugUi.BeginFrame();
	if (toggleVisibility) {

		m_debugUi.ToggleVisibility();

	}
	DebugUiFrameData frameData{};
	frameData.fps = static_cast<float>(fps);
	frameData.frameTimeMilliseconds = static_cast<float>(deltaSeconds * 1000.0);
	frameData.startupTimeMilliseconds = m_startupTimeMilliseconds;
	frameData.startupTimings = &m_startupTimings;
	frameData.audioOutputDeviceNames = audioDebugData.outputDeviceNames;
	frameData.defaultAudioOutputDeviceName = audioDebugData.defaultOutputDeviceName;
	frameData.currentAudioOutputDeviceName = audioDebugData.currentOutputDeviceName;

	DebugUiControls controls{};
	controls.vsyncEnabled = m_vsyncEnabled;
	controls.gpuInstancingEnabled = m_gpuInstancingEnabled;
	controls.bloomEnabled = m_bloomEnabled;
	controls.particleTrailEnabled = m_particleTrailEnabled;
	controls.physicsDebugDrawEnabled = m_physicsDebugDrawEnabled;
	controls.sceneView = m_sceneView;
	controls.swayEnabled = m_modelPhysics.IsEnabled();
	controls.selectedAudioOutputDeviceIndex = audioDebugData.selectedOutputDeviceIndex;
	m_debugUi.Build(frameData, controls);

	m_vsyncEnabled = controls.vsyncEnabled;
	m_gpuInstancingEnabled = controls.gpuInstancingEnabled;
	m_bloomEnabled = controls.bloomEnabled;
	m_particleTrailEnabled = controls.particleTrailEnabled;
	m_physicsDebugDrawEnabled = controls.physicsDebugDrawEnabled;
	m_sceneView = controls.sceneView;
	m_modelPhysics.SetEnabled(controls.swayEnabled);
	return controls.selectedAudioOutputDeviceIndex;

}

/// <summary>
/// Debug UIが表示中か返す。
/// </summary>
/// <returns>表示中ならtrue</returns>
bool D3D12Renderer::IsDebugUiVisible() const {

	return m_debugUiEnabled && m_debugUi.IsVisible();

}

/// <summary>
/// 現在の描画状態をCommandへ反映する。
/// </summary>
void D3D12Renderer::Render() {

	BeginExternalFrame();
	EndExternalFrame();

}

/// <summary>
/// Gameから始める1Frameの描画を開始する。必要ならModelのGPU資源を先に作り直す。
/// </summary>
void D3D12Renderer::BeginExternalFrame() {

	RebuildModelResourcesIfNeeded();
	// 読み込みの転送を終えた中間Bufferは、組が再利用されるのを待たずに捨てる。
	m_uploader.ReleaseCompleted();

	if (m_externalFrameContext != nullptr) {

		throw std::runtime_error("描画フレームはすでに開始されています。");

	}

	FrameContext &frameContext = BeginFrame();
	m_externalFrameContext = &frameContext;
	BeginCommandRecording(frameContext);
	SetCommonGraphicsState();

}

/// <summary>
/// ゲーム側が並べたパスの順で描き、Frameを表示する。
/// </summary>
void D3D12Renderer::EndExternalFrame() {

	if (m_externalFrameContext == nullptr) {

		throw std::runtime_error("描画フレームは開始されていません。");

	}

	if (!m_renderPasses.IsAssigned()) {

		throw std::runtime_error("描画パイプラインが設定されていません。Core_SetRenderPassesでパスの並びを設定してください。");

	}
	m_materialConstants.BeginFrame(m_frameIndex);
	ExecuteRenderPasses();
	// パイプラインにDebug UIのパスが無くても、組み立てたDebug UIのFrameを閉じて次のFrameへ持ち越さない。
	m_debugUi.CloseFrame();

	FrameContext *frameContext = m_externalFrameContext;
	m_externalFrameContext = nullptr;
	EndFrame(*frameContext);

}

/// <summary>
/// GPUがこのBack Bufferを使い終わるのを待ち、画面の上のUI・粒・定数を今のFrameの値にする。
/// </summary>
/// <returns>現在のFrameContextを返す。</returns>
FrameContext &D3D12Renderer::BeginFrame() {

	// 現在のバックバッファに対応するフレーム情報を使う。
	// GPUがまだこのFrameContextのCommandAllocatorを使っているなら、Reset前に待つ。
	FrameContext &frameContext = m_frameContexts[m_frameIndex];
	WaitForFrame(frameContext);
	// C# Scene.Renderで同期された最新Sprite / Text状態を、このFrameへ確定する。
	BuildScreenUi();
	BuildParticleVertices();
	m_spriteRenderer.Upload(m_frameIndex);
	UpdateConstantBuffer();
	return frameContext;

}

/// <summary>
/// Command AllocatorとCommand Listを開き、描画の記録を始める。
/// </summary>
/// <param name="frameContext">現在FrameのCommand AllocatorとFence状態</param>
void D3D12Renderer::BeginCommandRecording(FrameContext &frameContext) {

	CoreUtilities::CheckHResult(frameContext.commandAllocator->Reset(), "CommandAllocator Reset");
	CoreUtilities::CheckHResult(
	    m_commandList->Reset(frameContext.commandAllocator.Get(),
	                         m_pipelineStateManager.GetPipelineState(m_renderMode, BlendMode::Opaque)),
	    "CommandList Reset");

}

/// <summary>
/// 全Passで共通のRoot SignatureとDescriptor Heapを設定する。
/// </summary>
void D3D12Renderer::SetCommonGraphicsState() {

	ID3D12DescriptorHeap *descriptorHeaps[] = {m_srvHeap.Get()};
	m_commandList->SetDescriptorHeaps(1, descriptorHeaps);
	m_commandList->SetGraphicsRootSignature(m_rootSignature.Get());
	m_commandList->SetGraphicsRootDescriptorTable(9, m_morphTargetSrvGpuHandle);
	// レイヤーの深度をt7へ渡す。背景に隠れた所だけを描くなど、それを読む独自Shaderが使う。
	m_commandList->SetGraphicsRootDescriptorTable(14, m_layerDepthSrvGpuHandle);
	m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
	m_commandList->IASetIndexBuffer(&m_indexBufferView);

}

/// <summary>
/// 記録を閉じてGPUへ送り、表示して次のBack Bufferへ進む。
/// </summary>
/// <param name="frameContext">現在FrameのCommand AllocatorとFence状態</param>
void D3D12Renderer::EndFrame(FrameContext &frameContext) {

	CoreUtilities::CheckHResult(m_commandList->Close(), "CommandList Close");

	ID3D12CommandList *commandLists[] = {m_commandList.Get()};
	m_graphics.Queue()->ExecuteCommandLists(1, commandLists);

	// VSync OFFかつTearing対応環境なら、DXGI_PRESENT_ALLOW_TEARINGを付ける。
	// これを付けないと、環境によってはPresent(0, 0)でもリフレッシュレート付近に制限される。
	const UINT syncInterval = m_vsyncEnabled ? 1 : 0;
	const UINT presentFlags = IsTearingEnabled() ? DXGI_PRESENT_ALLOW_TEARING : 0;

	CoreUtilities::CheckHResult(m_swapChain->Present(syncInterval, presentFlags), "SwapChain Present");

	// このFrameContextのCommandAllocatorが、どのFence値までGPUに使われるかを記録する。
	frameContext.fenceValue = Signal();

	m_frameIndex = m_swapChain->GetCurrentBackBufferIndex();

}

/// <summary>
/// 指定D3D12 ResourceへBarrierを記録してResource Stateを遷移する。
/// </summary>
/// <param name="resource">状態を移すResource</param>
/// <param name="stateBefore">Resource Barrier前のD3D12 Resource State</param>
/// <param name="stateAfter">Resource Barrier後のD3D12 Resource State</param>
void D3D12Renderer::TransitionResource(ID3D12Resource *resource, D3D12_RESOURCE_STATES stateBefore,
                        D3D12_RESOURCE_STATES stateAfter) {

	D3D12_RESOURCE_BARRIER barrier{};
	barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
	barrier.Transition.pResource = resource;
	barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
	barrier.Transition.StateBefore = stateBefore;
	barrier.Transition.StateAfter = stateAfter;
	m_commandList->ResourceBarrier(1, &barrier);

}

/// <summary>
/// 今のBack BufferのRender Target Viewを返す。
/// </summary>
/// <returns>取得したCurrentBackBufferRtvHandleを返す。</returns>
D3D12_CPU_DESCRIPTOR_HANDLE D3D12Renderer::GetCurrentBackBufferRtvHandle() const {

	D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();
	rtvHandle.ptr += static_cast<SIZE_T>(m_frameIndex) * m_rtvDescriptorSize;
	return rtvHandle;

}

/// <summary>
/// 固定Pose以外のAnimationを進める。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void D3D12Renderer::UpdateAnimations(double deltaSeconds) {

	for (ModelInstance &model : m_modelInstances) {

		if (!model.visual.poseFrozen) {

			UpdateAnimationPlayback(model, deltaSeconds);

		}

	}

	for (InstancedModelGroup &group : m_instancedModelGroups) {

		UpdateAnimationPlayback(group, deltaSeconds);

	}

}

/// <summary>
/// For Gpuの完了を待つ。
/// </summary>
void D3D12Renderer::WaitForGpu() {

	const uint64_t fenceValue = Signal();
	WaitForFenceValue(fenceValue);

}

/// <summary>
/// Command QueueへFence Signalを発行し、今回のFence値を返す。
/// </summary>
/// <returns>SignalしたFence値を返す。</returns>
uint64_t D3D12Renderer::Signal() {

	return m_gpuFence.Signal();

}

/// <summary>
/// For Frameの完了を待つ。
/// </summary>
/// <param name="frameContext">現在FrameのCommand AllocatorとFence状態</param>
void D3D12Renderer::WaitForFrame(const FrameContext &frameContext) {

	if (frameContext.fenceValue == 0) {

		return;

	}

	WaitForFenceValue(frameContext.fenceValue);

}

/// <summary>
/// Message処理とDevice切断の確認を続けながらFence完了を待つ。
/// </summary>
/// <param name="fenceValue">GPU完了待ちの対象Fence値</param>
void D3D12Renderer::WaitForFenceValue(uint64_t fenceValue) {

	m_gpuFence.WaitForFenceValue(fenceValue);

}
