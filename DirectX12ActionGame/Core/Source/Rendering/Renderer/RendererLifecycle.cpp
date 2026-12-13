#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

/// <summary>
/// Build設定とSubsystem参照をRenderer内部状態へ適用する。
/// </summary>
/// <param name="settings">起動設定（画面の大きさ・影の解像度・上限など）</param>
void D3D12Renderer::Configure(const CoreBuildSettings &settings) {

	m_vsyncEnabled = settings.vsyncEnabled;
	m_clientWidth = settings.windowWidth;
	m_clientHeight = settings.windowHeight;
	m_frameBufferCount = settings.backBufferCount;
	m_shadowMapSize = settings.shadowMapSize;
	m_textureCapacity = settings.textureCapacity;
	m_spriteCapacity = settings.spriteCapacity;
	m_particleDrawCapacity = settings.particleDrawCapacity;
	m_effekseerInstanceCapacity = settings.effekseerInstanceCapacity;
	SetRenderSettings(settings.renderSettings);

}

/// <summary>
/// Dependenciesを接続する。
/// </summary>
/// <param name="preparedAssets">Workerで準備済みCPU Asset Cache</param>
/// <param name="physicsSystem">Bone Sway連携に参照するPhysicsSystem</param>
/// <param name="particleEffects">描画対象Particle一覧</param>
void D3D12Renderer::BindDependencies(PreparedAssetCache &preparedAssets, PhysicsSystem &physicsSystem,
                      const ParticleEffectManager &particleEffects) {

	m_preparedAssets = &preparedAssets;
	m_physicsSystem = &physicsSystem;
	m_modelPhysics.Bind(physicsSystem, m_modelInstances);
	m_particleEffectManager = &particleEffects;

}

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
/// <param name="window">描画対象WindowとMessageを処理する管理元</param>
/// <param name="audioInitializationTimeMilliseconds">Audio Subsystem初期化に要した時間（ms）</param>
void D3D12Renderer::Initialize(WindowSystem &window, float audioInitializationTimeMilliseconds) {

	using Clock = std::chrono::steady_clock;
	m_windowSystem = &window;
	const HWND hwnd = window.Handle();

	m_startupTimings.clear();
	m_modelImportTimeMilliseconds = 0.0f;
	m_textureDecodeTimeMilliseconds = 0.0f;
	m_textureResourceTimeMilliseconds = 0.0f;
	const auto startupStartTime = Clock::now();
	const auto measureInitializationStep = [this](const char *name, auto &&initializeStep) {

		const auto stepStartTime = Clock::now();
		initializeStep();
		const float elapsedMilliseconds =
		    std::chrono::duration<float, std::milli>(Clock::now() - stepStartTime).count();
		m_startupTimings.push_back({name, elapsedMilliseconds});
		return elapsedMilliseconds;

	};

	measureInitializationStep("DirectX12 setup", [this, hwnd]() {

		m_graphics.Create();
		m_swapChain = m_graphics.CreateSwapChain(hwnd, m_clientWidth, m_clientHeight, m_frameBufferCount);
		m_frameIndex = m_swapChain->GetCurrentBackBufferIndex();
		CreateRenderTargetViews();
		CreateTextureDescriptorHeap();
		CreateDepthBuffer();
		CreateCommandObjects();
		CreateFence();

	});

	measureInitializationStep("Render resources", [this]() {

		CreateSceneColorTexture();
		CreateFogColorTexture();
		CreateBloomTextures();
		CreateShadowMap();
		CreateMeshPipeline();
		m_materialConstants.Initialize(m_graphics.Device(), MaximumFrameBufferCount);

	});

	m_uploader.BeginBatch();
	const float modelAndTextureTimeMilliseconds = measureInitializationStep("Models and textures", [this]() {

		CreateMeshBuffers(m_runtimeModelDefinitions);

	});
	m_startupTimings.push_back({"  Model import", m_modelImportTimeMilliseconds});
	m_startupTimings.push_back({"  Texture decode", m_textureDecodeTimeMilliseconds});
	m_startupTimings.push_back({"  Texture GPU setup", m_textureResourceTimeMilliseconds});
	const float overlappedLoadTimeMilliseconds = std::max(
	    m_modelImportTimeMilliseconds, m_textureDecodeTimeMilliseconds + m_textureResourceTimeMilliseconds);
	const float meshAndInstanceTimeMilliseconds =
	    std::max(modelAndTextureTimeMilliseconds - overlappedLoadTimeMilliseconds, 0.0f);
	m_startupTimings.push_back({"  Mesh and instance setup", meshAndInstanceTimeMilliseconds});

	measureInitializationStep("Model physics and draw lists", [this]() {

		m_modelPhysics.InitializeModelPhysics();
		CreateDrawItemLists();

	});

	measureInitializationStep("Frame resources", [this]() {

		CreateInstanceBuffers();
		CreateConstantBuffer();
		CreateParticleBuffers();
		// EffekseerはHDR Scene ColorとScene Depthへ描くため、同じ形式でPipelineを作る。
		m_effekseer.Initialize(m_graphics.Device(), m_graphics.Queue(), m_frameBufferCount, SceneColorFormat,
		                       DepthBufferFormat, [this](const ImageData &image) { return CreateStandaloneTexture(image); },
		                       m_effekseerInstanceCapacity);
		m_spriteRenderer.Initialize(m_graphics.Device(), ColorBufferFormat, m_frameBufferCount, m_spriteCapacity);

	});

	measureInitializationStep("GPU upload wait", [this]() {

		m_uploader.EndBatch();

	});

	measureInitializationStep("Scene light", [this]() {

		m_sceneLightManager.Initialize();

	});

	m_startupTimings.push_back({"Audio device and context", audioInitializationTimeMilliseconds});

	if (m_debugUiEnabled) {

		measureInitializationStep("Debug UI", [this, hwnd]() {

			m_debugUi.Initialize(hwnd, m_graphics.Device(), m_graphics.Queue(), m_frameBufferCount, ColorBufferFormat);

		});

	}

	m_startupTimeMilliseconds = std::chrono::duration<float, std::milli>(Clock::now() - startupStartTime).count();

}

/// <summary>
/// GPUの使用完了後にFullscreenを切り替え、次のPresentまでにBufferを更新する。
/// </summary>
/// <param name="fullscreenEnabled">Exclusive Fullscreenを要求する場合はtrue</param>
/// <returns>指定状態へ切り替えられた場合はtrue</returns>
bool D3D12Renderer::SetFullscreen(bool fullscreenEnabled) {

	if (m_swapChain == nullptr) {

		throw std::runtime_error("スワップチェーンは初期化されていません。");

	}
	if (m_externalFrameContext != nullptr) {

		throw std::runtime_error("描画フレーム中にフルスクリーンを切り替えることはできません。");

	}
	if (IsExclusiveFullscreen() == fullscreenEnabled) {

		return true;

	}

	WaitForGpu();
	const HRESULT result = m_swapChain->SetFullscreenState(fullscreenEnabled, nullptr);
	if (fullscreenEnabled && (result == DXGI_ERROR_NOT_CURRENTLY_AVAILABLE || result == DXGI_ERROR_UNSUPPORTED)) {

		return false;

	}
	CoreUtilities::CheckHResult(result, "SetFullscreenState");
	// Flip Modelは同じ解像度でもMode切替後のResizeBuffersを必要とする。
	// Resizeが全Resourceを再作成し終わるまで、この要求を保持する。
	m_swapChainResizeRequired = true;
	return true;

}

/// <summary>
/// Exclusive Fullscreenかどうかを確認する。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool D3D12Renderer::IsExclusiveFullscreen() const {

	if (m_swapChain == nullptr) {

		return false;

	}
	BOOL fullscreen = FALSE;
	CoreUtilities::CheckHResult(m_swapChain->GetFullscreenState(&fullscreen, nullptr), "GetFullscreenState");
	return fullscreen != FALSE;

}

/// <summary>
/// 次回Presentから使用する垂直同期を設定する。
/// </summary>
/// <param name="enabled">有効ならtrue</param>
void D3D12Renderer::SetVSync(bool enabled) {

	m_vsyncEnabled = enabled;

}

/// <summary>
/// Presentが参照する垂直同期を取得する。
/// </summary>
/// <returns>有効ならtrue</returns>
bool D3D12Renderer::GetVSync() const {

	return m_vsyncEnabled;

}

/// <summary>
/// 対象のSizeを変更する。
/// </summary>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
void D3D12Renderer::Resize(UINT width, UINT height) {

	if (width == 0 || height == 0 ||
	    (width == m_clientWidth && height == m_clientHeight && !m_swapChainResizeRequired)) {

		return;

	}
	if (m_externalFrameContext != nullptr) {

		throw std::runtime_error("描画フレーム中にスワップチェーンの大きさを変更することはできません。");

	}

	WaitForGpu();
	for (ComPtr<ID3D12Resource> &renderTarget : m_renderTargets) {

		renderTarget.Reset();

	}
	m_depthBuffer.Reset();
	for (ComPtr<ID3D12Resource> &layerDepth : m_layerDepths) {

		layerDepth.Reset();

	}
	m_isolatedDepth.Reset();
	m_sceneColor.texture.Reset();
	m_fogColor.texture.Reset();
	m_bloomExtract.texture.Reset();
	m_bloomHorizontalBlur.texture.Reset();
	m_bloomVerticalBlur.texture.Reset();
	m_cascadedShadowMap = {};
	m_rtvHeap.Reset();
	m_dsvHeap.Reset();

	const UINT swapChainFlags = m_graphics.TearingSupported() ? DXGI_SWAP_CHAIN_FLAG_ALLOW_TEARING : 0;
	CoreUtilities::CheckHResult(
	    m_swapChain->ResizeBuffers(m_frameBufferCount, width, height, ColorBufferFormat, swapChainFlags),
	    "ResizeBuffers");

	m_clientWidth = width;
	m_clientHeight = height;
	m_frameIndex = m_swapChain->GetCurrentBackBufferIndex();
	for (FrameContext &frameContext : m_frameContexts) {

		frameContext.fenceValue = 0;

	}

	CreateRenderTargetViews();
	CreateDepthBuffer();
	CreateSceneColorTexture();
	CreateFogColorTexture();
	CreateBloomTextures();
	CreateShadowMap();
	RecreateRenderTextures();

	ResetViewportToClient();
	m_swapChainResizeRequired = false;

}

/// <summary>
/// Tearing Enabledかどうかを確認する。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool D3D12Renderer::IsTearingEnabled() const {

	// TearingのPresent FlagはExclusive Fullscreenでは指定できない。
	return !m_vsyncEnabled && m_graphics.TearingSupported() && !IsExclusiveFullscreen();

}

/// <summary>
/// 所有するResourceを終了処理して解放する。
/// </summary>
void D3D12Renderer::Shutdown() {

	if (m_graphics.Queue() != nullptr && m_gpuFence.IsReady() && SUCCEEDED(m_graphics.Device()->GetDeviceRemovedReason())) {

		WaitForGpu();

	}

	// GPUが使い終わった後で、Effekseerが持つTexture・Pipelineを解放する。
	m_effekseer.Shutdown();
	m_debugUi.Shutdown();
	m_spriteRenderer.Shutdown();
	UnmapConstantBuffers();
	m_modelPhysics.ReleaseModelPhysics();

	m_gpuFence.Reset();

}

/// <summary>
/// Effekseer Systemを参照する。所有権はRendererに残る。
/// </summary>
/// <returns>Effekseer Systemへの参照</returns>
EffekseerSystem &D3D12Renderer::Effekseer() {

	return m_effekseer;

}

/// <summary>
/// ViewportとScissorを、Clientの大きさの全体へ合わせる。
/// Viewportはクリップ空間から変換した結果を出す範囲、Scissorは実際に描いてよい範囲を決める。
/// </summary>
void D3D12Renderer::ResetViewportToClient() {

	m_viewport.TopLeftX = 0.0f;
	m_viewport.TopLeftY = 0.0f;
	m_viewport.Width = static_cast<float>(m_clientWidth);
	m_viewport.Height = static_cast<float>(m_clientHeight);
	m_viewport.MinDepth = 0.0f;
	m_viewport.MaxDepth = 1.0f;
	m_scissorRect.left = 0;
	m_scissorRect.top = 0;
	m_scissorRect.right = static_cast<LONG>(m_clientWidth);
	m_scissorRect.bottom = static_cast<LONG>(m_clientHeight);

}
