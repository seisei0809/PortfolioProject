#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

/// <summary>
/// Build設定とSubsystem参照をRenderer内部状態へ適用する。
/// </summary>
/// <param name="settings">Configureへ適用する設定Data</param>
void D3D12Renderer::Configure(const CoreBuildSettings &settings) {

	m_vsyncEnabled = settings.vsyncEnabled;
	m_clientWidth = settings.windowWidth;
	m_clientHeight = settings.windowHeight;
	m_frameBufferCount = settings.backBufferCount;
	m_shadowMapSize = settings.shadowMapSize;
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
		CreatePostProcessTextures();
		CreateShadowMap();
		CreateMeshPipeline();
		m_materialConstants.Initialize(m_graphics.Device(), MaximumFrameBufferCount);
		CreatePostProcessPipelines();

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
		                       DepthBufferFormat);
		m_spriteRenderer.Initialize(m_graphics.Device(), ColorBufferFormat, m_frameBufferCount, MaximumSpriteCount);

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
/// <param name="audioDebugData">audioDebugへ適用するData</param>
/// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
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
	controls.swayEnabled = m_modelPhysics.IsEnabled();
	controls.selectedAudioOutputDeviceIndex = audioDebugData.selectedOutputDeviceIndex;
	m_debugUi.Build(frameData, controls);

	m_vsyncEnabled = controls.vsyncEnabled;
	m_gpuInstancingEnabled = controls.gpuInstancingEnabled;
	m_bloomEnabled = controls.bloomEnabled;
	m_particleTrailEnabled = controls.particleTrailEnabled;
	m_physicsDebugDrawEnabled = controls.physicsDebugDrawEnabled;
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

	if (m_externalFrameContext != nullptr) {

		throw std::runtime_error("描画フレームはすでに開始されています。");

	}

	FrameContext &frameContext = BeginFrame();
	m_externalFrameContext = &frameContext;
	BeginCommandRecording(frameContext);
	SetCommonGraphicsState();

}

/// <summary>
/// 影・場面・Bloom・画面への順で描き、Frameを表示する。
/// </summary>
void D3D12Renderer::EndExternalFrame() {

	if (m_externalFrameContext == nullptr) {

		throw std::runtime_error("描画フレームは開始されていません。");

	}

	m_materialConstants.BeginFrame(m_frameIndex);
	DrawShadowMapPass();
	DrawSceneColorPass();
	if (m_bloomEnabled) {

		DrawBloomPass();

	}
	DrawBackBufferPass();

	FrameContext *frameContext = m_externalFrameContext;
	m_externalFrameContext = nullptr;
	EndFrame(*frameContext);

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
/// 今のFrameのCameraを設定する。
/// </summary>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
void D3D12Renderer::SetCamera(const CoreCameraData &camera) {

	const DirectX::XMFLOAT3 position = {camera.position[0], camera.position[1], camera.position[2]};
	const DirectX::XMFLOAT3 forward = {camera.forward[0], camera.forward[1], camera.forward[2]};
	const DirectX::XMFLOAT3 up = {camera.up[0], camera.up[1], camera.up[2]};
	if (!std::isfinite(camera.fovYDegrees) || camera.fovYDegrees <= 0.0f || camera.fovYDegrees >= 180.0f ||
	    !std::isfinite(camera.nearZ) || !std::isfinite(camera.farZ) || camera.nearZ <= 0.0f ||
	    camera.farZ <= camera.nearZ) {

		throw std::invalid_argument("カメラの投影設定が不正です。");

	}
	m_camera.eye = position;
	m_camera.target = {position.x + forward.x, position.y + forward.y, position.z + forward.z};
	m_camera.up = up;
	m_camera.fovY = camera.fovYDegrees;
	m_camera.nearZ = camera.nearZ;
	m_camera.farZ = camera.farZ;

}

/// <summary>
/// 背景の色・Bloom・影・描画の方式を変える。
/// </summary>
/// <param name="settings">SetRenderSettingsへ適用する設定Data</param>
void D3D12Renderer::SetRenderSettings(const CoreRenderSettingsData &settings) {

	const std::array<float, 16> finiteValues = {settings.clearColor[0],
	                                            settings.clearColor[1],
	                                            settings.clearColor[2],
	                                            settings.clearColor[3],
	                                            settings.bloomThreshold,
	                                            settings.bloomKnee,
	                                            settings.bloomStrength,
	                                            settings.bloomBlurScale,
	                                            settings.directionalShadowDistance,
	                                            settings.directionalShadowSize,
	                                            settings.directionalShadowNearZ,
	                                            settings.directionalShadowFarZ,
	                                            settings.directionalShadowViewDistance,
	                                            settings.directionalShadowNearSplit,
	                                            settings.directionalShadowMiddleSplit,
	                                            settings.directionalShadowBlendFraction};
	if (std::any_of(finiteValues.begin(), finiteValues.end(),
	                [](float value) {

		                return !std::isfinite(value);

	                }) ||
	    settings.bloomThreshold < 0.0f || settings.bloomKnee < 0.0f || settings.bloomStrength < 0.0f ||
	    settings.bloomBlurScale <= 0.0f || settings.directionalShadowDistance <= 0.0f ||
	    settings.directionalShadowViewDistance <= 0.0f || settings.directionalShadowSize <= 0.0f ||
	    settings.directionalShadowNearZ <= 0.0f ||
	    settings.directionalShadowFarZ <= settings.directionalShadowNearZ ||
	    settings.directionalShadowNearSplit <= 0 ||
	    settings.directionalShadowMiddleSplit <= settings.directionalShadowNearSplit ||
	    settings.directionalShadowMiddleSplit >= settings.directionalShadowViewDistance ||
	    settings.directionalShadowBlendFraction < 0 || settings.directionalShadowBlendFraction > 0.5f) {

		throw std::invalid_argument("描画の設定が不正です。");

	}

	m_clearColor = {settings.clearColor[0], settings.clearColor[1], settings.clearColor[2], settings.clearColor[3]};
	m_normalTextureEnabled = settings.normalMappingEnabled != 0;
	m_gpuInstancingEnabled = settings.gpuInstancingEnabled != 0;
	m_bloomEnabled = settings.bloomEnabled != 0;
	m_particleTrailEnabled = settings.particleTrailEnabled != 0;
	m_debugUiEnabled = settings.debugUiEnabled != 0;
	m_physicsDebugDrawEnabled = settings.physicsDebugDrawEnabled != 0;
	m_modelPhysics.SetEnabled(settings.swayEnabled != 0);
	m_bloomThreshold = settings.bloomThreshold;
	m_bloomKnee = settings.bloomKnee;
	m_bloomStrength = settings.bloomStrength;
	m_bloomBlurScale = settings.bloomBlurScale;
	m_shadowCameraDistance = settings.directionalShadowDistance;
	m_shadowCameraSize = settings.directionalShadowSize;
	m_shadowCameraNearZ = settings.directionalShadowNearZ;
	m_shadowCameraFarZ = settings.directionalShadowFarZ;
	m_shadowViewDistance = settings.directionalShadowViewDistance;
	m_shadowNearSplit = settings.directionalShadowNearSplit;
	m_shadowMiddleSplit = settings.directionalShadowMiddleSplit;
	m_shadowBlendFraction = settings.directionalShadowBlendFraction;

}

/// <summary>
/// 環境ShaderとSkybox Textureを準備し設定を適用する。
/// </summary>
/// <param name="environment">SkyboxとFogの設定</param>
void D3D12Renderer::SetEnvironment(const CoreEnvironmentData &environment) {

	EnvironmentRenderer::Validate(environment);
	const std::string path = environment.skyboxTexturePathUtf8 != nullptr ? environment.skyboxTexturePathUtf8 : "";
	const UINT index =
	    path.empty() ? InvalidTextureIndex : CreateTextureFromFile(CoreUtilities::PathFromUtf8(path));
	if (index != InvalidTextureIndex) {

		const auto description = m_textureSlots.Resource(index)->GetDesc();
		if (description.Width % 4 != 0 || description.Height % 3 != 0 ||
		    description.Width / 4 != description.Height / 3) {

			throw std::invalid_argument("スカイボックスには正方形の面を4×3に並べた十字型のキューブマップが必要です。");

		}

	}
	m_environment.Configure(environment, m_pipelineStateManager);
	m_directionalShadowStrength = environment.directionalShadowStrength;
	m_skyboxTextureIndex = index;
	m_skyboxTextureCacheKey =
	    path.empty() ? std::wstring{} : NormalizeTextureCacheKey(CoreUtilities::PathFromUtf8(path));

}

/// <summary>
/// Materialと全投影箱の検証が成功した場合だけ一覧を更新する。
/// </summary>
/// <param name="decals">新しいデカールの一覧</param>
void D3D12Renderer::SetDecals(const std::vector<DecalDrawData> &decals) {

	if (!decals.empty()) {

		m_decals.Prepare(m_pipelineStateManager);

	}
	for (const auto &decal : decals) {

		const auto &resource = FindRuntimeMaterial(decal.materialId);
		if (!resource.customShader && resource.builtinShader != "Decal") {

			throw std::invalid_argument("投影デカールにはDecalまたは独自のデカール用PixelShaderが必要です。");

		}
		m_decals.Pipeline(resource.material.blendMode);
		if (resource.customShader) {

			ResolveFullscreenPipelineState(resource, true, decal.renderLayer == CoreRenderLayer_Scene);

		}

	}
	m_decals.Set(decals);

}

/// <summary>
/// Modelの定義を登録し、実行時IDを返す。GPU資源は次のFrameの前にまとめて作る。
/// </summary>
/// <param name="createData">createへ適用するData</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>生成したModelを返す。</returns>
std::uint64_t D3D12Renderer::CreateModel(const CoreModelCreateData &createData, const Transform &transform) {

	ModelLoadSettings settings =
	    ModelLoader::LoadModelConfig(CoreUtilities::Utf8ToWideString(createData.configAssetPathUtf8));
	const std::uint64_t modelId = m_nextRuntimeResourceId++;
	const std::string requestedName =
	    createData.instanceNameUtf8 == nullptr ? "Model" : createData.instanceNameUtf8;
	settings.runtimeId = modelId;
	settings.name = requestedName + "#" + std::to_string(modelId);
	settings.transform = transform;
	settings.useInstancing = createData.useInstancing != 0;
	if (!std::isfinite(createData.sourceUnitScale) || createData.sourceUnitScale < 0) {

		throw std::invalid_argument("モデルのsourceUnitScaleには0以上の有限値を指定してください。");

	}
	if (createData.sourceUnitScale > 0) {

		settings.sourceUnitScale = createData.sourceUnitScale;

	}
	ModelLoader::ApplyRuntimeImportOptions(settings, createData.useSkinning != 0, createData.useMorphTargets != 0);
	settings.useSway = createData.useSway != 0;
	if (createData.initialAnimationUtf8 != nullptr) {

		settings.initialAnimationName = createData.initialAnimationUtf8;

	}
	m_runtimeModelDefinitions.push_back({modelId, std::move(settings)});
	m_modelResourcesDirty = true;
	return modelId;

}

/// <summary>
/// Modelを破棄する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void D3D12Renderer::DestroyModel(std::uint64_t modelId) {

	const auto iterator = FindRuntimeEntry(m_runtimeModelDefinitions, modelId, "モデル");
	m_runtimeModelDefinitions.erase(iterator);
	m_modelResourcesDirty = true;

}

/// <summary>
/// Model Materialを初期状態へ戻す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
void D3D12Renderer::ResetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.materialOverrides.size() <= materialSlot) {

		return;

	}
	definition.materialOverrides[materialSlot] = 0;
	m_modelResourcesDirty = true;

}

/// <summary>
/// Modelを描くかを切り替える。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void D3D12Renderer::SetModelEnabled(std::uint64_t modelId, bool enabled) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.enabled == enabled) {

		return;

	}
	definition.enabled = enabled;
	// 固定配置は非表示個体も同じBufferへ残し、Cameraと影の可視範囲だけを更新する。
	if (definition.settings.useInstancing) {

		if (!m_modelResourcesDirty) {

			for (InstancedModelGroup &group : m_instancedModelGroups) {

				if (!IsStaticShadowCaster(group)) {

					continue;

				}
				const auto found = std::find(group.instanceIds.begin(), group.instanceIds.end(), modelId);
				if (found != group.instanceIds.end()) {

					const size_t index = static_cast<size_t>(found - group.instanceIds.begin());
					group.instanceEnabled[index] = enabled ? 1 : 0;
					group.visibility.SetEnabled(index, enabled);
					m_cascadedShadowMap.InvalidateStatic();
					return;

				}

			}

		}
		// 変形・半透明・境界未準備の群は描画資源の再構築で整合させる。
		m_modelResourcesDirty = true;

	} else {

		if (ModelInstance *model = FindModelInstance(modelId)) {

			model->enabled = enabled;

		}

	}

}

/// <summary>
/// Modelの位置・回転・拡大を設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void D3D12Renderer::SetModelTransform(std::uint64_t modelId, const Transform &transform) {

	const auto finiteFloat3 = [](const DirectX::XMFLOAT3 &value) {

		return std::isfinite(value.x) && std::isfinite(value.y) && std::isfinite(value.z);

	};
	if (!finiteFloat3(transform.position) || !finiteFloat3(transform.rotation) || !finiteFloat3(transform.scale)) {

		throw std::invalid_argument("モデルのTransformには有限値を指定してください。");

	}

	const auto definitionIterator = FindRuntimeEntry(m_runtimeModelDefinitions, modelId, "モデル");
	definitionIterator->settings.transform = transform;
	if (!definitionIterator->enabled && definitionIterator->settings.useInstancing) {

		// 隠している間に座標が変わった場合も、再表示時に古い固定Worldを使わない。
		m_modelResourcesDirty = true;
		return;

	}
	if (ModelInstance *model = FindModelInstance(modelId)) {

		m_modelPhysics.RebaseSwayRootTransform(*model, transform);
		model->transform = transform;
		return;

	}
	for (InstancedModelGroup &group : m_instancedModelGroups) {

		const auto idIterator = std::find(group.instanceIds.begin(), group.instanceIds.end(), modelId);
		if (idIterator == group.instanceIds.end()) {

			continue;

		}
		const size_t instanceIndex = static_cast<size_t>(std::distance(group.instanceIds.begin(), idIterator));
		DirectX::XMStoreFloat4x4(&group.instances[instanceIndex].world, CreateWorldMatrix(transform));
		return;

	}
	if (!m_modelResourcesDirty) {

		throw std::runtime_error("実行時IDに対応するモデルが見つかりません: " + std::to_string(modelId));

	}

}

/// <summary>
/// ModelのSlotのMaterialを差し替える。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void D3D12Renderer::SetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot, std::uint64_t materialId) {

	const RuntimeMaterialResource &runtimeMaterial = FindRuntimeMaterial(materialId);
	if (!runtimeMaterial.customShader && CoreUtilities::ToLowerAscii(runtimeMaterial.builtinShader) != "phong") {

		throw std::invalid_argument(
		    "モデルのマテリアルには組み込みのPhongか独自のモデル用PixelShaderを指定してください。");

	}
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.materialOverrides.size() <= materialSlot) {

		definition.materialOverrides.resize(static_cast<size_t>(materialSlot) + 1, 0);

	}
	definition.materialOverrides[materialSlot] = materialId;
	// Material Slot変更はInstancing GroupとDraw Listの分類にも影響するため、
	// 次のFrame開始時にModel Resourceを安全に組み直す。
	m_modelResourcesDirty = true;

}

/// <summary>
/// Modelで再生するAnimationを切り替える。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="clipName">再生するAnimation Clip名</param>
/// <param name="restart">先頭から再開する場合はtrue</param>
void D3D12Renderer::SetModelAnimation(std::uint64_t modelId, std::string_view clipName, bool restart) {

	if (clipName.empty()) {

		throw std::invalid_argument("アニメーション名は空にできません。");

	}
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("実行時のアニメーション制御には、インスタンシングを使わないモデルが必要です。");

	}
	// 最初のGPU再構築前でも要求を失わないよう、Clip名とRestart時の
	// 再生位置をRuntime Definitionへ保存してから既存Instanceへ反映する。
	definition.settings.initialAnimationName = std::string(clipName);
	if (restart) {

		definition.animationPlayback.timeSeconds = 0.0;

	}
	for (ModelInstance &model : m_modelInstances) {

		if (model.runtimeId != modelId) {

			continue;

		}
		const size_t nextClipIndex = FindAnimationClipIndex(model, clipName);
		const bool poseDiscontinuous = restart || model.animationPlayback.activeClipIndex != nextClipIndex;
		const bool swayResetAnimation = IsSwayResetTransition(model, model.animationPlayback.activeClipIndex, nextClipIndex);
		const bool crossfade = poseDiscontinuous && model.animationPlayback.crossfadeSeconds > 0.0f;
		if (crossfade) {

			BeginAnimationCrossfade(model.animationPlayback);

		}
		model.animationPlayback.activeClipIndex = nextClipIndex;
		if (restart) {

			model.animationPlayback.timeSeconds = 0.0;

		}
		// 姿勢が補間でつながる場合は揺れ物を再同期せず、そのまま揺れを続ける。
		if (poseDiscontinuous && swayResetAnimation && !crossfade &&
		    (!model.swayChains.empty() || !model.swayColliders.empty())) {

			model.swayPoseResetPending = true;

		}
		definition.animationPlayback = model.animationPlayback;
		return;

	}
	if (!m_modelResourcesDirty) {

		throw std::runtime_error("実行時IDに対応するモデルが見つかりません: " + std::to_string(modelId));

	}

}

/// <summary>
/// Animationの速さと繰り返しを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="loop">Loop再生する場合はtrue</param>
/// <param name="speed">再生または移動に使用するSpeed</param>
void D3D12Renderer::SetModelAnimationPlayback(std::uint64_t modelId, bool loop, float speed) {

	// Playback設定はRuntime Definitionにも保存し、無関係なModel追加や
	// Material変更でModel Resourceを組み直しても同じ状態を復元する。
	if (!std::isfinite(speed) || speed < 0.0f) {

		throw std::invalid_argument("アニメーションの再生速度には0以上の有限値を指定してください。");

	}
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("実行時のアニメーション制御には、インスタンシングを使わないモデルが必要です。");

	}
	definition.animationPlayback.loop = loop;
	definition.animationPlayback.speed = speed;
	if (ModelInstance *model = FindModelInstance(modelId)) {

		model->animationPlayback.loop = loop;
		model->animationPlayback.speed = speed;
		return;

	}
	if (!m_modelResourcesDirty) {

		throw std::runtime_error("実行時IDに対応するモデルが見つかりません: " + std::to_string(modelId));

	}

}

/// <summary>
/// 現在Clipの指定秒へ移り、切替中の補間と揺れ物を再同期する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="seconds">0以上の有限秒。準備済みClipの終端を超える値は終端へ収める</param>
void D3D12Renderer::SetModelAnimationTime(std::uint64_t modelId, float seconds) {

	if (!std::isfinite(seconds) || seconds < 0.0f) {

		throw std::invalid_argument("アニメーション時刻には0以上の有限値を指定してください。");

	}
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("実行時のアニメーション制御には、インスタンシングを使わないモデルが必要です。");

	}
	for (ModelInstance &model : m_modelInstances) {

		if (model.runtimeId != modelId) {

			continue;

		}
		if (model.animationPlayback.activeClipIndex >= model.animationClips.size()) {

			throw std::invalid_argument("アニメーション時刻の設定には再生中のアニメーションが必要です。");

		}
		const AnimationClip &clip = model.animationClips[model.animationPlayback.activeClipIndex];
		const double duration =
		    clip.ticksPerSecond > 0.0 ? std::max(0.0, clip.durationTicks / clip.ticksPerSecond) : 0.0;
		// 古いPoseを混ぜず指定時刻を評価し、次の通常のClip切替用の設定は残す。
		model.animationPlayback.timeSeconds = std::clamp(static_cast<double>(seconds), 0.0, duration);
		model.animationPlayback.blendDuration = 0.0f;
		model.animationPlayback.blendElapsed = 0.0f;
		model.swayPoseResetPending = !model.swayChains.empty() || !model.swayColliders.empty();
		definition.animationPlayback = model.animationPlayback;
		return;

	}
	throw std::runtime_error("アニメーション時刻の設定には準備済みのモデルが必要です。");

}

/// <summary>
/// 現在のAnimation時刻でのSkeleton NodeのModel空間位置を取得する。
/// Skinningと同じ順でNodeのGlobal Transformを組み立て、Root逆行列と正規化を掛けた原点を返す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="nodeName">Skeleton Node名</param>
/// <param name="outPosition">見つかった場合のModel空間位置</param>
/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
bool D3D12Renderer::TryGetModelNodePosition(std::uint64_t modelId, std::string_view nodeName, DirectX::XMFLOAT3 &outPosition) {

	FindRuntimeModelDefinition(modelId);
	for (const ModelInstance &model : m_modelInstances) {

		if (model.runtimeId != modelId) {

			continue;

		}
		const int nodeIndex = FindSkeletonNodeIndex(model.skeletonNodes, std::string(nodeName));
		if (nodeIndex < 0) {

			return false;

		}

		// Skinning Matrixと同じ空間へ揃えるため、Root逆行列と正規化を同じ順で掛ける。
		const std::vector<DirectX::XMMATRIX> globalNodeTransforms =
		    BuildGlobalNodeTransforms(model, EvaluateAnimatedLocalTransforms(model));
		const DirectX::XMMATRIX nodeToModel = globalNodeTransforms[nodeIndex] *
		                                      DirectX::XMLoadFloat4x4(&model.rootInverseTransform) *
		                                      DirectX::XMLoadFloat4x4(&model.normalizationTransform);
		DirectX::XMStoreFloat3(&outPosition,
		                       DirectX::XMVector3TransformCoord(DirectX::XMVectorZero(), nodeToModel));
		return true;

	}
	return false;

}

/// <summary>
/// 次のClip切り替えから使うCrossfadeの秒数を設定する。0ならカットで切り替える。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="seconds">補間にかける秒数</param>
void D3D12Renderer::SetModelAnimationCrossfade(std::uint64_t modelId, float seconds) {

	if (!std::isfinite(seconds) || seconds < 0.0f) {

		throw std::invalid_argument("アニメーションの切り替え時間には0以上の有限値を指定してください。");

	}
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	definition.animationPlayback.crossfadeSeconds = seconds;
	if (ModelInstance *model = FindModelInstance(modelId)) {

		model->animationPlayback.crossfadeSeconds = seconds;

	}

}

/// <summary>
/// Skeleton NodeのLocal回転へ、Animationの上から重ねる回転Offsetを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="nodeName">Skeleton Node名</param>
/// <param name="rotation">重ねる回転（Quaternion）</param>
/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
bool D3D12Renderer::SetModelNodeRotationOffset(std::uint64_t modelId, std::string_view nodeName,
                                const DirectX::XMFLOAT4 &rotation) {

	FindRuntimeModelDefinition(modelId);
	for (ModelInstance &model : m_modelInstances) {

		if (model.runtimeId != modelId) {

			continue;

		}
		const int nodeIndex = FindSkeletonNodeIndex(model.skeletonNodes, std::string(nodeName));
		if (nodeIndex < 0) {

			return false;

		}
		if (model.poseRotationEnabled.size() != model.skeletonNodes.size()) {

			model.poseRotationEnabled.assign(model.skeletonNodes.size(), 0);
			model.poseRotationOffsets.assign(model.skeletonNodes.size(), DirectX::XMFLOAT4(0.0f, 0.0f, 0.0f, 1.0f));

		}
		DirectX::XMStoreFloat4(&model.poseRotationOffsets[nodeIndex],
		                       DirectX::XMQuaternionNormalize(DirectX::XMLoadFloat4(&rotation)));
		model.poseRotationEnabled[nodeIndex] = 1;
		return true;

	}
	return false;

}

/// <summary>
/// Animationの上から重ねた回転Offsetをすべて外す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void D3D12Renderer::ClearModelNodeRotationOffsets(std::uint64_t modelId) {

	FindRuntimeModelDefinition(modelId);
	if (ModelInstance *model = FindModelInstance(modelId)) {

		std::fill(model->poseRotationEnabled.begin(), model->poseRotationEnabled.end(), 0);

	}

}

/// <summary>
/// 再生中Clipの現在秒と全長を取得する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>現在秒と全長秒の組。繰返し時の現在秒はClip内へ戻る</returns>
std::pair<double, double> D3D12Renderer::GetModelAnimationClock(std::uint64_t modelId) {

	FindRuntimeModelDefinition(modelId);
	for (const ModelInstance &model : m_modelInstances) {

		if (model.runtimeId != modelId) {

			continue;

		}
		if (model.animationPlayback.activeClipIndex >= model.animationClips.size()) {

			throw std::invalid_argument("アニメーション時刻の取得には、再生中のアニメーションが必要です。");

		}
		const AnimationClip &clip = model.animationClips[model.animationPlayback.activeClipIndex];
		const double duration =
		    clip.ticksPerSecond > 0.0 ? std::max(0.0, clip.durationTicks / clip.ticksPerSecond) : 0.0;
		return {model.animationPlayback.timeSeconds, duration};

	}
	throw std::invalid_argument("アニメーション時刻の取得には、準備済みでインスタンシングを使わないモデルが必要です。");

}

/// <summary>
/// Model Animation Finishedかどうかを確認する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool D3D12Renderer::IsModelAnimationFinished(std::uint64_t modelId) const {

	// 存在しないIDは例外にする。個体がまだ作られていない（再構築待ちの）Modelは終わっていない扱いにする。
	FindRuntimeEntry(m_runtimeModelDefinitions, modelId, "モデル");
	const ModelInstance *model = FindModelInstance(modelId);
	if (model == nullptr || model->animationPlayback.loop || model->animationClips.empty()) {

		return false;

	}
	const size_t clipIndex = std::min(model->animationPlayback.activeClipIndex, model->animationClips.size() - 1);
	const AnimationClip &clip = model->animationClips[clipIndex];
	if (clip.durationTicks <= 0.0 || clip.ticksPerSecond <= 0.0) {

		return true;

	}
	return model->animationPlayback.timeSeconds >= clip.durationTicks / clip.ticksPerSecond;

}

/// <summary>
/// TargetごとのWeightを一括で置き換える。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="requests">最大8個の名前とWeight</param>
void D3D12Renderer::SetModelMorphWeights(std::uint64_t modelId, const std::vector<std::pair<std::string, float>> &requests) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing || !definition.settings.useMorphTargets ||
	    requests.size() > MorphTargetSlotCount) {

		throw std::invalid_argument(
		    "個別のモーフ制御にはインスタンシングを使わないモーフモデルが必要です。対象は8個まで指定できます。");

	}
	if (ModelInstance *model = FindModelInstance(modelId)) {

		ApplyIndependentMorphs(*model, requests);
		definition.morphRequests = requests;
		definition.independentMorphs = true;
		return;

	}
	if (m_modelResourcesDirty && m_preparedAssets != nullptr) {

		const auto prepared = m_preparedAssets->FindModel(definition.settings.modelKey);
		if (prepared != nullptr) {

			ModelInstance validationModel;
			validationModel.morphTargetNames = prepared->morphTargetNames;
			ApplyIndependentMorphs(validationModel, requests);
			definition.morphRequests = requests;
			definition.independentMorphs = true;
			return;

		}

	}
	throw std::runtime_error("モーフモデルの準備が完了していません。");

}

/// <summary>
/// 読み込み済みのModelからMorph名を改行区切りで取得する。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <returns>UTF-8の名前一覧</returns>
std::string D3D12Renderer::GetModelMorphNames(std::uint64_t modelId) {

	const RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (const ModelInstance *model = FindModelInstance(modelId)) {

		std::string result;
		for (const std::string &name : model->morphTargetNames) {

			result += name + "\n";

		}
		return result;

	}
	if (m_preparedAssets != nullptr) {

		const auto prepared = m_preparedAssets->FindModel(definition.settings.modelKey);
		if (prepared != nullptr) {

			std::string result;
			for (const std::string &name : prepared->morphTargetNames) {

				result += name + "\n";

			}
			return result;

		}

	}
	throw std::runtime_error("モーフモデルの準備が完了していません。");

}

/// <summary>
/// 表情などのMorphの要求を、分類ごとの再生状態へ渡す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="targetName">AnimationまたはMorphの対象名</param>
/// <param name="weight">Morph Targetへ適用するWeight</param>
void D3D12Renderer::SetModelMorph(std::uint64_t modelId, std::string_view targetName, float weight) {

	if (targetName.empty() || !std::isfinite(weight)) {

		throw std::invalid_argument("モーフの対象名と重みを正しく指定してください。");

	}
	weight = std::clamp(weight, 0.0f, 1.0f);
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("実行時のモーフ制御には、インスタンシングを使わないモデルが必要です。");

	}
	if (!definition.settings.useMorphTargets) {

		throw std::invalid_argument("このモデルにはモーフの対象がありません。");

	}
	definition.morphRequests.erase(std::remove_if(definition.morphRequests.begin(), definition.morphRequests.end(),
	                                              [targetName](const auto &request) {

		                                              return request.first == targetName;

	                                              }),
	                               definition.morphRequests.end());
	definition.morphRequests.emplace_back(std::string(targetName), weight);
	definition.independentMorphs = false;
	for (ModelInstance &model : m_modelInstances) {

		if (model.runtimeId != modelId) {

			continue;

		}
		ApplyMorphTargetRequest(model, targetName, weight);
		return;

	}
	if (!m_modelResourcesDirty) {

		throw std::runtime_error("実行時IDに対応するモデルが見つかりません: " + std::to_string(modelId));

	}

}

/// <summary>
/// Model Morphsをクリアする。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void D3D12Renderer::ClearModelMorphs(std::uint64_t modelId) {

	// Clear要求もDefinitionへ保存し、後続のModel Resource再構築で
	// 破棄済みMorph状態が復活しないようにする。
	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("実行時のモーフ制御には、インスタンシングを使わないモデルが必要です。");

	}
	definition.morphRequests.clear();
	definition.independentMorphs = false;
	if (ModelInstance *model = FindModelInstance(modelId)) {

		ClearMorphTargets(*model);
		return;

	}
	if (!m_modelResourcesDirty) {

		throw std::runtime_error("実行時IDに対応するモデルが見つかりません: " + std::to_string(modelId));

	}

}

/// <summary>
/// 実行時Materialを作り、実行時IDを返す。
/// </summary>
/// <returns>生成したMaterialを返す。</returns>
std::uint64_t D3D12Renderer::CreateMaterial() {

	RuntimeMaterialResource material;
	material.id = m_nextRuntimeResourceId++;
	m_runtimeMaterials.push_back(std::move(material));
	return m_runtimeMaterials.back().id;

}

/// <summary>
/// Materialを破棄する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void D3D12Renderer::DestroyMaterial(std::uint64_t materialId) {

	const auto iterator = FindRuntimeEntry(m_runtimeMaterials, materialId, "マテリアル");
	m_postProcessMaterialIds.erase(
	    std::remove(m_postProcessMaterialIds.begin(), m_postProcessMaterialIds.end(), materialId),
	    m_postProcessMaterialIds.end());
	bool modelReferenceRemoved = false;
	for (RuntimeModelDefinition &definition : m_runtimeModelDefinitions) {

		if (definition.visual.allSlotsMaterialId == materialId) {

			definition.visual.allSlotsMaterialId = 0;
			modelReferenceRemoved = true;

		}
		for (std::uint64_t &materialOverride : definition.materialOverrides) {

			if (materialOverride == materialId) {

				materialOverride = 0;
				modelReferenceRemoved = true;

			}

		}

	}
	m_runtimeMaterials.erase(iterator);
	m_decals.RemoveMaterial(materialId);
	if (modelReferenceRemoved) {

		m_modelResourcesDirty = true;

	}
	RebuildPostProcessStack();

}

/// <summary>
/// Materialで使う組み込みのShaderを選ぶ。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderName">BuiltinまたはCustom Shader名</param>
void D3D12Renderer::SetMaterialBuiltinShader(std::uint64_t materialId, std::string_view shaderName) {

	if (shaderName.empty()) {

		throw std::invalid_argument("組み込みシェーダー名は空にできません。");

	}
	const std::string normalizedShaderName = CoreUtilities::ToLowerAscii(std::string(shaderName));
	if (normalizedShaderName != "phong" && normalizedShaderName != "fullscreen" &&
	    normalizedShaderName != "decal") {

		throw std::invalid_argument(
		    "組み込みのマテリアル用シェーダーにはPhong、Fullscreen、Decalを指定してください。Spriteは専用APIを使います。");

	}
	RuntimeMaterialResource &material = FindRuntimeMaterial(materialId);
	material.builtinShader = normalizedShaderName == "phong"   ? "Phong"
	                         : normalizedShaderName == "decal" ? "Decal"
	                                                           : "Fullscreen";
	material.customShader = false;
	material.customShaderPath.clear();
	material.material.customShaderPath.clear();
	material.customPixelShader.clear();
	// Model PSO CacheはShader PathをKeyにしており、旧PSOを保持しても描画選択へ影響しない。
	// GPU使用中PSOの早期Releaseを避けるため、Runtime Shader切替ではCacheを破棄しない。
	RebuildPostProcessIfUsed(materialId);

}

/// <summary>
/// Materialの影を描く時のCustom Pixel Shaderを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderAssetPath">影用shaderAssetのLogical Path</param>
void D3D12Renderer::SetMaterialCustomShadowShader(std::uint64_t materialId, std::string_view shaderAssetPath) {

	if (shaderAssetPath.empty()) {

		throw std::invalid_argument("影用の独自シェーダーのアセットパスは空にできません。");

	}
	// 存在とバイトコードを先に確かめ、影用PSOは用途ごとに描画時またはPrepareで作ってCacheする。
	RuntimeMaterialResource &material = FindRuntimeMaterial(materialId);
	const std::filesystem::path path = CoreUtilities::PathFromUtf8(shaderAssetPath);
	if (FileLoader::LoadBinaryFile(path).empty()) {

		throw std::invalid_argument("影用の独自シェーダーが空です: " + std::string(shaderAssetPath));

	}
	material.material.customShadowShaderPath = path;

}

/// <summary>
/// MaterialでCustom ShaderのCSOを使う。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderAssetPath">shaderAssetのLogical PathまたはFile Path</param>
void D3D12Renderer::SetMaterialCustomShader(std::uint64_t materialId, std::string_view shaderAssetPath) {

	if (shaderAssetPath.empty()) {

		throw std::invalid_argument("独自シェーダーのアセットパスは空にできません。");

	}
	RuntimeMaterialResource &material = FindRuntimeMaterial(materialId);
	material.customShader = true;
	material.customShaderPath = CoreUtilities::PathFromUtf8(shaderAssetPath);
	material.material.customShaderPath = material.customShaderPath;
	material.customPixelShader = FileLoader::LoadBinaryFile(material.customShaderPath);
	// Custom Model PSOはPath + Skinning + Instancing + BlendMode単位でCacheする。
	// Cacheを維持し、GPU実行中のPSOをFence待機なしで早期解放しない。
	RebuildPostProcessIfUsed(materialId);

}

/// <summary>
/// Materialの名前付きの数値を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="parameterName">Material Parameter名</param>
/// <param name="value">Material float Parameterへ設定する値</param>
void D3D12Renderer::SetMaterialFloat(std::uint64_t materialId, std::string_view parameterName, float value) {

	if (!std::isfinite(value)) {

		throw std::invalid_argument("マテリアルのfloatパラメーターには有限値を指定してください。");

	}
	RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	const std::string name = CoreUtilities::ToLowerAscii(std::string(parameterName));
	if (name == "shininess") {

		resource.material.constants.options[0] = value;

	} else if (name == "shadowthreshold") {

		resource.material.constants.options[1] = value;

	} else if (name == "shadowsmoothness") {

		resource.material.constants.options[2] = value;

	} else if (name == "specularstrength") {

		resource.material.constants.options[3] = value;

	} else if (name == "normalstrength") {

		resource.material.constants.normalStrength = value;

	} else if (name == "alphacutoff") {

		if (value < 0 || value > 1) {

			throw std::invalid_argument("AlphaCutoffは0から1の範囲で指定してください。");

		}
		resource.material.constants.alphaCutoff = value;

	} else if (name == "strength") {

		resource.material.constants.customParameters[0] = value;

	} else if (name.starts_with("customfloat")) {

		const std::string indexText = name.substr(std::string("customfloat").size());
		// 0から15までの10進数だけを受け付け、先頭の0付き表記は別名として扱わない。
		constexpr int CustomFloatCount = static_cast<int>(std::size(MaterialConstants{}.customParameters));
		int index = -1;
		if (!indexText.empty() && indexText.size() <= 2 &&
		    std::all_of(indexText.begin(), indexText.end(), [](char c) { return c >= '0' && c <= '9'; }) &&
		    (indexText.size() == 1 || indexText[0] != '0')) {

			index = std::stoi(indexText);

		}
		if (index < 0 || index >= CustomFloatCount) {

			throw std::invalid_argument("独自マテリアルのfloatパラメーターにはCustomFloat0からCustomFloat15を指定してください。");

		}
		resource.material.constants.customParameters[index] = value;

	} else {

		throw std::invalid_argument("未定義のマテリアルのfloatパラメーターです: " + std::string(parameterName));

	}
	RebuildPostProcessIfUsed(materialId);

}

/// <summary>
/// Material Vector4を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="parameterName">Material Parameter名</param>
/// <param name="value">SetMaterialVector4へ適用する値</param>
void D3D12Renderer::SetMaterialVector4(std::uint64_t materialId, std::string_view parameterName,
                        const std::array<float, 4> &value) {

	for (float component : value) {

		if (!std::isfinite(component)) {

			throw std::invalid_argument("マテリアルのベクトルパラメーターには有限値を指定してください。");

		}

	}
	RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	float *destination = nullptr;
	const std::string name = CoreUtilities::ToLowerAscii(std::string(parameterName));
	if (name == "diffusecolor") {

		destination = resource.material.constants.diffuseColor;

	} else if (name == "ambientcolor") {

		destination = resource.material.constants.ambientColor;

	} else if (name == "specularcolor") {

		destination = resource.material.constants.specularColor;

	} else if (name == "emissivecolor") {

		destination = resource.material.constants.emissiveColor;

	} else if (name == "shadecolor") {

		destination = resource.material.constants.shadeColor;

	} else if (name == "tint") {

		destination = resource.material.constants.customParameters + 4;

	} else if (name == "customvector0") {

		destination = resource.material.constants.customParameters;

	} else if (name == "customvector1") {

		destination = resource.material.constants.customParameters + 4;

	} else if (name == "customvector2") {

		destination = resource.material.constants.customParameters + 8;

	} else if (name == "customvector3") {

		destination = resource.material.constants.customParameters + 12;

	} else {

		throw std::invalid_argument("未定義のマテリアルのベクトルパラメーターです: " + std::string(parameterName));

	}
	std::copy(value.begin(), value.end(), destination);
	RebuildPostProcessIfUsed(materialId);

}

/// <summary>
/// Materialの名前付きのTextureを差し替える。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="textureName">MaterialまたはModelが参照するTexture名</param>
/// <param name="texturePath">Texture AssetのPath</param>
void D3D12Renderer::SetMaterialTexture(std::uint64_t materialId, std::string_view textureName,
                        const std::filesystem::path &texturePath) {

	RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	const std::string name = CoreUtilities::ToLowerAscii(std::string(textureName));
	if (name == "base") {

		resource.material.baseTexturePath = texturePath;

	} else if (name == "shadow") {

		resource.material.shadowTexturePath = texturePath;

	} else if (name == "specular") {

		resource.material.specularTexturePath = texturePath;

	} else if (name == "emission") {

		resource.material.emissionTexturePath = texturePath;

	} else if (name == "normal") {

		resource.material.normalTexturePath = texturePath;

	} else {

		throw std::invalid_argument("未定義のマテリアルのテクスチャスロットです: " + std::string(textureName));

	}
	m_modelResourcesDirty = true;

}

/// <summary>
/// Materialを使う面を描くかを切り替える。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="visible">描画対象にする場合はtrue</param>
void D3D12Renderer::SetMaterialVisible(std::uint64_t materialId, bool visible) {

	RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	resource.material.visible = visible;
	if (!m_modelResourcesDirty) {

		CreateDrawItemLists();

	}

}

/// <summary>
/// 元Slotの質感をどこまで引き継ぐかを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="inheritance">引き継ぐ範囲</param>
void D3D12Renderer::SetMaterialSurfaceInheritance(std::uint64_t materialId, CoreSurfaceInheritance inheritance) {

	Material &material = FindRuntimeMaterial(materialId).material;
	material.inheritSurface = inheritance != CoreSurfaceInheritance_None;
	material.inheritLighting = inheritance == CoreSurfaceInheritance_Lighting;

}

/// <summary>
/// 元の合成方法とSlot名で演出の描画対象を制限する。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="opaqueOnly">元SlotがOpaqueの時だけ表示するか</param>
/// <param name="excludedSlots">除外する元Slot名</param>
void D3D12Renderer::SetMaterialSurfaceSelection(std::uint64_t materialId, bool opaqueOnly,
                                 const std::vector<std::string> &excludedSlots) {

	Material &material = FindRuntimeMaterial(materialId).material;
	material.opaqueSurfaceOnly = opaqueOnly;
	material.excludedSourceSlots.clear();
	for (const std::string &slot : excludedSlots) {

		material.excludedSourceSlots.insert(CoreUtilities::ToLowerAscii(slot));

	}
	if (!m_modelResourcesDirty) {

		CreateDrawItemLists();

	}

}

/// <summary>
/// 再生前にModelまたはFullscreenのPSOをCacheへ用意する。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="useSkinning">Skinningを使用するか</param>
/// <param name="usage">Model・Fullscreen・Decalの準備用途</param>
void D3D12Renderer::PrepareMaterial(std::uint64_t materialId, bool useSkinning, CoreMaterialUsage usage) {

	const RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	if (usage == CoreMaterialUsage_Decal) {

		if (!resource.customShader && resource.builtinShader != "Decal") {

			throw std::invalid_argument("デカールの準備にはDecalまたは独自のデカール用PixelShaderが必要です。");

		}
		m_decals.Prepare(m_pipelineStateManager);
		m_decals.Pipeline(resource.material.blendMode);
		if (resource.customShader) {

			// 共有Materialは両層で使えるため、両出力形式をロード中に準備する。
			ResolveFullscreenPipelineState(resource, true, true);
			ResolveFullscreenPipelineState(resource, true, false);

		}
		return;

	}
	if (usage == CoreMaterialUsage_Fullscreen) {

		ResolveFullscreenPipelineState(resource);

	} else {

		ResolveModelPipelineState(resource.material, useSkinning, false, resource.material.blendMode);
		if (!resource.material.customShadowShaderPath.empty()) {

			ResolveCustomShadowPipelineState(resource.material, useSkinning, false);

		}

	}

}

/// <summary>
/// Materialの合成方法を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="blendMode">合成方法</param>
void D3D12Renderer::SetMaterialBlendMode(std::uint64_t materialId, CoreBlendMode blendMode) {

	RuntimeMaterialResource &resource = FindRuntimeMaterial(materialId);
	switch (blendMode) {

	case CoreBlendMode_Opaque:
		resource.material.blendMode = BlendMode::Opaque;
		break;
	case CoreBlendMode_Transparent:
		resource.material.blendMode = BlendMode::Transparent;
		break;
	case CoreBlendMode_Additive:
		resource.material.blendMode = BlendMode::Additive;
		break;
	default:
		throw std::invalid_argument("対応していないMaterialのBlendModeです。");

	}
	if (!m_modelResourcesDirty) {

		CreateDrawItemLists();

	}

}

/// <summary>
/// Post Processをクリアする。
/// </summary>
void D3D12Renderer::ClearPostProcess() {

	m_postProcessMaterialIds.clear();
	m_postProcess.clear();

}

/// <summary>
/// 全画面効果を描く順の最後へ加える。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void D3D12Renderer::AddPostProcess(std::uint64_t materialId) {

	FindRuntimeMaterial(materialId);
	m_postProcessMaterialIds.push_back(materialId);
	RebuildPostProcessStack();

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
/// 画面に描くSpriteを作り、実行時IDを返す。
/// </summary>
/// <param name="texturePath">Texture AssetのPath</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
/// <returns>生成したSpriteを返す。</returns>
std::uint64_t D3D12Renderer::CreateSprite(const std::filesystem::path &texturePath, const CoreSpriteData &spriteData) {

	RuntimeSprite sprite;
	sprite.id = m_nextRuntimeResourceId++;
	if (texturePath.empty()) {

		// Texture未指定Spriteは1x1 White TextureへColorを掛ける単色矩形として扱う。
		if (m_whiteTextureIndex == InvalidTextureIndex) {

			m_whiteTextureIndex = CreateWhiteTexture();

		}
		sprite.textureIndex = m_whiteTextureIndex;

	} else {

		sprite.textureCacheKey = NormalizeTextureCacheKey(texturePath);
		sprite.textureIndex = CreateTextureFromFile(texturePath);

	}
	const auto description = m_textureSlots.Resource(sprite.textureIndex)->GetDesc();
	sprite.textureSize = {static_cast<float>(description.Width), static_cast<float>(description.Height)};
	ValidateSpriteTexture(spriteData, sprite.textureSize);
	sprite.data = spriteData;
	m_runtimeSprites.push_back(sprite);
	return sprite.id;

}

/// <summary>
/// Spriteの位置・大きさ・色・塗る割合を変える。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
void D3D12Renderer::SetSpriteData(std::uint64_t spriteId, const CoreSpriteData &spriteData) {

	RuntimeSprite &sprite = FindRuntimeSprite(spriteId);
	ValidateSpriteTexture(spriteData, sprite.textureSize);
	sprite.data = spriteData;

}

/// <summary>
/// Spriteを破棄する。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
void D3D12Renderer::DestroySprite(std::uint64_t spriteId) {

	const auto iterator = FindRuntimeEntry(m_runtimeSprites, spriteId, "Sprite");
	m_runtimeSprites.erase(iterator);

}

/// <summary>
/// 準備済みのFontからGPUのAtlasを作り、実行時IDを返す。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
/// <returns>生成したFont Resourceを返す。</returns>
std::uint64_t D3D12Renderer::CreateFontResource(const CoreFontCreateData &fontData) {

	if (m_preparedAssets == nullptr) {

		throw std::runtime_error("PreparedAssetCacheは接続されていません。");

	}
	auto font = m_preparedAssets->GetFont(fontData);
	const auto fontId = m_nextRuntimeResourceId++;
	const UINT textureIndex = CreateTextureFromImage(font->atlasImage);
	m_textResources.AddFont(fontId, std::move(font), textureIndex);
	return fontId;

}

/// <summary>
/// Fontを破棄する。
/// </summary>
/// <param name="fontId">対象FontのRuntime ID</param>
void D3D12Renderer::DestroyFont(std::uint64_t fontId) {

	const UINT textureIndex = m_textResources.FontTextureForRemoval(fontId);
	WaitForGpu();
	m_textResources.RemoveFont(fontId);
	ReleaseTextureDescriptorIndex(textureIndex);

}

/// <summary>
/// Fontに対応するTextをStoreへ生成する。
/// </summary>
/// <param name="fontId">参照するFontのID</param>
/// <param name="text">表示する文字列</param>
/// <param name="textData">文字の表示設定</param>
/// <returns>生成したTextのID</returns>
std::uint64_t D3D12Renderer::CreateText(std::uint64_t fontId, std::string_view text, const CoreTextData &textData) {

	return m_textResources.CreateText(m_nextRuntimeResourceId++, fontId, text, textData);

}

/// <summary>
/// Textの文字列を更新する。
/// </summary>
/// <param name="textId">更新するText</param>
/// <param name="text">新しい文字列</param>
void D3D12Renderer::SetTextContent(std::uint64_t textId, std::string_view text) {

	m_textResources.SetTextContent(textId, text);

}

/// <summary>
/// Textの表示設定を更新する。
/// </summary>
/// <param name="textId">更新するText</param>
/// <param name="textData">新しい表示設定</param>
void D3D12Renderer::SetTextData(std::uint64_t textId, const CoreTextData &textData) {

	m_textResources.SetTextData(textId, textData);

}

/// <summary>
/// Textを破棄しFontへの参照を解除する。
/// </summary>
/// <param name="textId">破棄するText</param>
void D3D12Renderer::DestroyText(std::uint64_t textId) {

	m_textResources.DestroyText(textId);

}

/// <summary>
/// 平行光かPoint / Spot Lightを作り、実行時IDを返す。
/// </summary>
/// <param name="lightData">Lightへ適用する描画Data</param>
/// <returns>生成したLightを返す。</returns>
std::uint64_t D3D12Renderer::CreateLight(const CoreLightData &lightData) {

	const std::uint64_t lightId = m_nextRuntimeResourceId++;
	m_sceneLightManager.CreateLight(lightId, lightData);
	return lightId;

}

/// <summary>
/// Lightの色・強さ・向き・範囲を変える。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="lightData">Lightへ適用する描画Data</param>
void D3D12Renderer::SetLightData(std::uint64_t lightId, const CoreLightData &lightData) {

	m_sceneLightManager.SetLightData(lightId, lightData);

}

/// <summary>
/// Lightを点けるか消すかを切り替える。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void D3D12Renderer::SetLightEnabled(std::uint64_t lightId, bool enabled) {

	m_sceneLightManager.SetLightEnabled(lightId, enabled);

}

/// <summary>
/// Lightを破棄する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
void D3D12Renderer::DestroyLight(std::uint64_t lightId) {

	m_sceneLightManager.DestroyLight(lightId);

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
	m_decalReceiverDepth.Reset();
	m_sceneColor.texture.Reset();
	m_fogColor.texture.Reset();
	m_bloomExtract.texture.Reset();
	m_bloomHorizontalBlur.texture.Reset();
	m_bloomVerticalBlur.texture.Reset();
	m_postProcessFirst.texture.Reset();
	m_postProcessSecond.texture.Reset();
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
	CreatePostProcessTextures();
	CreateShadowMap();

	ResetViewportToClient();
	m_swapChainResizeRequired = false;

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
/// <param name="resource">Resource Barrierまたは生存期間管理対象のD3D12 Resource</param>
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
/// 平行光から見た深度を、影の3段のMapへ描く。
/// </summary>
void D3D12Renderer::DrawShadowMapPass() {

	m_materialConstants.BindData(m_commandList.Get(), &m_shadowFrame.constants, sizeof(m_shadowFrame.constants),
	                             12);
	const auto staticCasters = m_gpuInstancingEnabled ? StaticShadowCasterKey() : std::vector<std::uint8_t>{};
	m_staticShadowActive = !staticCasters.empty();
	m_staticShadowActive = m_staticShadowActive && m_cascadedShadowMap.CanCacheStatic(m_shadowFrame.projections);
	if (m_staticShadowActive) {

		const auto updates = m_cascadedShadowMap.StaticUpdates(m_shadowFrame.projections, staticCasters);
		if (std::any_of(updates.begin(), updates.end(), [](bool update) { return update; })) {

			m_cascadedShadowMap.BeginStaticUpdate(m_commandList.Get());
			for (m_shadowCascadeIndex = 0; m_shadowCascadeIndex < DirectionalShadowCascadeCount;
			     ++m_shadowCascadeIndex) {

				if (updates[m_shadowCascadeIndex]) {

					m_cascadedShadowMap.SelectStatic(m_commandList.Get(), m_shadowCascadeIndex);
					DrawInstancedShadowPass(true);

				}

			}
			m_cascadedShadowMap.EndStaticUpdate(m_commandList.Get());

		}

	}
	m_cascadedShadowMap.Begin(m_commandList.Get(), m_staticShadowActive);
	for (m_shadowCascadeIndex = 0; m_shadowCascadeIndex < DirectionalShadowCascadeCount; ++m_shadowCascadeIndex) {

		m_cascadedShadowMap.Select(m_commandList.Get(), m_shadowCascadeIndex);
		for (const ModelSubMeshDrawItem &drawItem : m_shadowModelDrawItems) {

			const ModelInstance &model = m_modelInstances[drawItem.modelIndex];
			if (!model.enabled || model.visual.renderLayer != CoreRenderLayer_Scene) {

				continue;

			}
			ID3D12PipelineState *pipelineState = model.useSkinning
			                                         ? m_pipelineStateManager.GetSkinnedShadowPipelineState()
			                                         : m_pipelineStateManager.GetShadowPipelineState();
			m_commandList->SetPipelineState(pipelineState);
			m_commandList->SetGraphicsRootConstantBufferView(
			    0, model.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
			if (model.useSkinning) {

				m_commandList->SetGraphicsRootConstantBufferView(
				    8, model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
			if (model.useSkinning) {

				SetMorphTargetConstants(subMesh, model.morphTargetNames, model.morphPlayback);

			}
			BindShadowMaterial(ResolveMaterial(model, subMesh), model.useSkinning, false);
			m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

		}

		DrawInstancedShadowPass();

	}
	m_cascadedShadowMap.End(m_commandList.Get());

}

/// <summary>
/// 空・不透明の面・Decal・霧・半透明・粒を、HDRの色の描画先へ描く。
/// </summary>
void D3D12Renderer::DrawSceneColorPass() {

	TransitionResource(m_sceneColor.texture.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
	                   D3D12_RESOURCE_STATE_RENDER_TARGET);

	D3D12_CPU_DESCRIPTOR_HANDLE dsvHandle = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();

	m_commandList->OMSetRenderTargets(1, &m_sceneColor.rtv, FALSE, &dsvHandle);
	m_commandList->ClearRenderTargetView(m_sceneColor.rtv, m_clearColor.data(), 0, nullptr);

	// DepthBufferは前フレームの深度値が残るので、毎フレーム1.0でクリアする。
	// DirectX12では、1.0が一番奥、0.0が一番手前として扱われる。
	m_commandList->ClearDepthStencilView(dsvHandle, D3D12_CLEAR_FLAG_DEPTH, 1.0f, 0, 0, nullptr);

	m_commandList->RSSetViewports(1, &m_viewport);
	m_commandList->RSSetScissorRects(1, &m_scissorRect);
	if (m_skyboxTextureIndex != InvalidTextureIndex) {

		m_commandList->OMSetRenderTargets(1, &m_sceneColor.rtv, FALSE, nullptr);
		m_commandList->SetPipelineState(m_environment.SkyPipeline());
		auto texture = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		texture.ptr += static_cast<UINT64>(m_skyboxTextureIndex) * m_srvDescriptorSize;
		m_commandList->SetGraphicsRootDescriptorTable(1, texture);
		const auto constants =
		    m_environment.SkyConstants(m_camera, static_cast<float>(m_clientWidth) / m_clientHeight);
		m_materialConstants.Bind(m_commandList.Get(), constants);
		DrawFullscreenQuad();
		m_commandList->OMSetRenderTargets(1, &m_sceneColor.rtv, FALSE, &dsvHandle);

	}
	m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
	m_commandList->IASetIndexBuffer(&m_indexBufferView);

	// 受信面へ投影した後に対象外の不透明面を描き、奥行きを保ったまま投影を隠す。
	DrawModelPass(BlendMode::Opaque, true);
	CaptureDecalReceiverDepth();
	DrawDecalPass(CoreRenderLayer_Scene, m_sceneColor.rtv);
	DrawModelPass(BlendMode::Opaque, false);
	DrawFogPass();
	DrawModelPass(BlendMode::Transparent);
	// 透過エフェクトの後に独自の粒子を重ね、発光色が後から覆われるのを防ぐ。
	DrawEffekseerPass();
	DrawParticlePass();

	TransitionResource(m_sceneColor.texture.Get(), D3D12_RESOURCE_STATE_RENDER_TARGET,
	                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

}

/// <summary>
/// 不透明面だけへ背景の深度で霧を重ね、透過演出の描画先を戻す。
/// </summary>
void D3D12Renderer::DrawFogPass() {

	if (m_environment.FogEnabled()) {

		// 手前の透過演出を背景の深度で減衰させないよう、不透明描画の直後に合成する。
		TransitionResource(m_sceneColor.texture.Get(), D3D12_RESOURCE_STATE_RENDER_TARGET,
		                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
		m_commandList->OMSetRenderTargets(0, nullptr, FALSE, nullptr);
		TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE,
		                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
		const auto constants =
		    m_environment.FogConstants(m_camera, static_cast<float>(m_clientWidth) / m_clientHeight);
		DrawPostEffectPass(m_fogColor.texture.Get(), m_fogColor.rtv, m_environment.FogPipeline(),
		                   m_sceneColor.srv, m_sceneDepthSrvGpuHandle, constants);
		TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
		                   D3D12_RESOURCE_STATE_DEPTH_WRITE);
		std::swap(m_sceneColor.texture, m_fogColor.texture);
		std::swap(m_sceneColor.rtv, m_fogColor.rtv);
		std::swap(m_sceneColor.srv, m_fogColor.srv);
		// HDR出力を透過物の描画先にし、元の深度で遮蔽できる状態へ戻す。
		TransitionResource(m_sceneColor.texture.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
		                   D3D12_RESOURCE_STATE_RENDER_TARGET);
		const auto depth = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
		m_commandList->OMSetRenderTargets(1, &m_sceneColor.rtv, FALSE, &depth);
		SetCommonGraphicsState();

	}

}

/// <summary>
/// 後描画の投影があるFrameだけ、受信する不透明面の深度を保存する。
/// </summary>
void D3D12Renderer::CaptureDecalReceiverDepth() {

	const bool needed =
	    std::any_of(m_decals.Items().begin(), m_decals.Items().end(), [](const DecalDrawData &decal) {

		    return decal.renderLayer == CoreRenderLayer_AfterPostProcess && decal.opacity > 0;

	    });
	if (!needed) {

		return;

	}
	m_commandList->OMSetRenderTargets(0, nullptr, FALSE, nullptr);
	TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE, D3D12_RESOURCE_STATE_COPY_SOURCE);
	TransitionResource(m_decalReceiverDepth.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
	                   D3D12_RESOURCE_STATE_COPY_DEST);
	m_commandList->CopyResource(m_decalReceiverDepth.Get(), m_depthBuffer.Get());
	TransitionResource(m_decalReceiverDepth.Get(), D3D12_RESOURCE_STATE_COPY_DEST,
	                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
	TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_COPY_SOURCE, D3D12_RESOURCE_STATE_DEPTH_WRITE);
	const auto depth = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
	m_commandList->OMSetRenderTargets(1, &m_sceneColor.rtv, FALSE, &depth);

}

/// <summary>
/// 指定層の投影を、共通の深度復元とMaterialのPSOで合成する。
/// </summary>
/// <param name="layer">Sceneまたは画面効果後</param>
/// <param name="target">合成先のRTV</param>
void D3D12Renderer::DrawDecalPass(CoreRenderLayer layer, D3D12_CPU_DESCRIPTOR_HANDLE target) {

	const bool needed =
	    std::any_of(m_decals.Items().begin(), m_decals.Items().end(), [layer](const DecalDrawData &decal) {

		    return decal.renderLayer == layer && decal.opacity > 0;

	    });
	if (!needed) {

		return;

	}
	m_commandList->OMSetRenderTargets(1, &target, FALSE, nullptr);
	TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_DEPTH_WRITE,
	                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);
	m_commandList->SetGraphicsRootDescriptorTable(2, m_sceneDepthSrvGpuHandle);
	m_commandList->SetGraphicsRootDescriptorTable(3, m_decalReceiverDepthSrvGpuHandle);
	const auto viewProjection = CreateViewMatrix() * CreateProjectionMatrix();
	for (const auto &decal : m_decals.Items()) {

		const auto &resource = FindRuntimeMaterial(decal.materialId);
		const auto &material = resource.material;
		if (!material.visible || decal.opacity == 0 || decal.renderLayer != layer) {

			continue;

		}
		const auto scissor = m_decals.Scissor(decal, viewProjection, m_viewport);
		if (scissor.left >= scissor.right || scissor.top >= scissor.bottom) {

			continue;

		}
		m_commandList->RSSetScissorRects(1, &scissor);
		const bool hdrTarget = layer == CoreRenderLayer_Scene;
		m_commandList->SetPipelineState(resource.customShader
		                                    ? ResolveFullscreenPipelineState(resource, true, hdrTarget).Get()
		                                    : m_decals.Pipeline(material.blendMode, hdrTarget));
		auto texture = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
		texture.ptr +=
		    static_cast<UINT64>(material.baseTextureIndex == InvalidTextureIndex ? 0 : material.baseTextureIndex) *
		    m_srvDescriptorSize;
		m_commandList->SetGraphicsRootDescriptorTable(1, texture);
		const auto constants = m_decals.Constants(decal, viewProjection, material);
		m_materialConstants.BindData(m_commandList.Get(), &constants, sizeof(constants), 11);
		if (resource.customShader) {

			m_materialConstants.Bind(m_commandList.Get(), material.constants);

		}
		DrawFullscreenQuad(&scissor);

	}
	m_commandList->RSSetScissorRects(1, &m_scissorRect);
	m_commandList->OMSetRenderTargets(0, nullptr, FALSE, nullptr);
	TransitionResource(m_depthBuffer.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
	                   D3D12_RESOURCE_STATE_DEPTH_WRITE);
	const auto depth = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
	m_commandList->OMSetRenderTargets(1, &target, FALSE, &depth);
	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
	m_commandList->IASetIndexBuffer(&m_indexBufferView);

}

/// <summary>
/// 全画面効果を掛けた場面・効果の後に描くModel・物理のDebug線・UIを、Back Bufferへ描く。
/// </summary>
void D3D12Renderer::DrawBackBufferPass() {

	TransitionResource(m_renderTargets[m_frameIndex].Get(), D3D12_RESOURCE_STATE_PRESENT,
	                   D3D12_RESOURCE_STATE_RENDER_TARGET);

	D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = GetCurrentBackBufferRtvHandle();
	m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);
	m_commandList->ClearRenderTargetView(rtvHandle, m_clearColor.data(), 0, nullptr);
	if (m_postProcess.empty()) {

		DrawFullscreenPass();

	} else {

		DrawPostProcessStack();

	}
	DrawDecalPass(CoreRenderLayer_AfterPostProcess, rtvHandle);
	// Scene Depthを保持したまま画面効果後のModelを重ね、UIはその後に描く。
	D3D12_CPU_DESCRIPTOR_HANDLE dsvHandle = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
	m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, &dsvHandle);
	m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
	m_commandList->IASetIndexBuffer(&m_indexBufferView);
	DrawNonOpaqueModelPass(CoreRenderLayer_AfterPostProcess);
	m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);
	DrawPhysicsDebugPass();
	m_spriteRenderer.Render(m_commandList.Get(), m_frameIndex, m_srvHeap.Get(),
	                        m_srvHeap->GetGPUDescriptorHandleForHeapStart(), m_srvDescriptorSize);
	if (m_debugUiEnabled) {

		m_debugUi.Render(m_commandList.Get());

	}

	TransitionResource(m_renderTargets[m_frameIndex].Get(), D3D12_RESOURCE_STATE_RENDER_TARGET,
	                   D3D12_RESOURCE_STATE_PRESENT);

}

/// <summary>
/// 明るい所の抜き出し・横と縦のぼかしを描く。
/// </summary>
void D3D12Renderer::DrawBloomPass() {

	MaterialConstants fullscreenConstants{};
	fullscreenConstants.diffuseColor[0] = m_bloomThreshold;
	fullscreenConstants.diffuseColor[1] = m_bloomKnee;

	DrawPostEffectPass(m_bloomExtract.texture.Get(), m_bloomExtract.rtv,
	                   m_pipelineStateManager.GetBloomExtractPipelineState(), m_sceneColor.srv, {},
	                   fullscreenConstants);

	fullscreenConstants = {};
	fullscreenConstants.diffuseColor[0] = 1.0f / static_cast<float>(m_clientWidth);
	fullscreenConstants.diffuseColor[1] = 1.0f / static_cast<float>(m_clientHeight);
	fullscreenConstants.diffuseColor[2] = m_bloomBlurScale;
	fullscreenConstants.diffuseColor[3] = 0.0f;

	DrawPostEffectPass(m_bloomHorizontalBlur.texture.Get(), m_bloomHorizontalBlur.rtv,
	                   m_pipelineStateManager.GetBloomBlurPipelineState(), m_bloomExtract.srv, {},
	                   fullscreenConstants);

	fullscreenConstants.diffuseColor[2] = 0.0f;
	fullscreenConstants.diffuseColor[3] = m_bloomBlurScale;

	DrawPostEffectPass(m_bloomVerticalBlur.texture.Get(), m_bloomVerticalBlur.rtv,
	                   m_pipelineStateManager.GetBloomBlurPipelineState(), m_bloomHorizontalBlur.srv, {},
	                   fullscreenConstants);

}

/// <summary>
/// Effekseer EffectをScene Color・Scene Depthへ描画する。Bloomの前なので発光はBloomに乗る。
/// </summary>
void D3D12Renderer::DrawEffekseerPass() {

	const DirectX::XMFLOAT3 forward = {m_camera.target.x - m_camera.eye.x, m_camera.target.y - m_camera.eye.y,
	                                   m_camera.target.z - m_camera.eye.z};
	CoreCameraData camera{};
	camera.position[0] = m_camera.eye.x;
	camera.position[1] = m_camera.eye.y;
	camera.position[2] = m_camera.eye.z;
	camera.forward[0] = forward.x;
	camera.forward[1] = forward.y;
	camera.forward[2] = forward.z;
	camera.up[0] = m_camera.up.x;
	camera.up[1] = m_camera.up.y;
	camera.up[2] = m_camera.up.z;
	camera.fovYDegrees = m_camera.fovY;
	camera.nearZ = m_camera.nearZ;
	camera.farZ = m_camera.farZ;
	if (m_effekseer.Draw(m_commandList.Get(), camera, m_clientWidth, m_clientHeight, m_frameIndex)) {

		// EffekseerはDescriptor Heap・Root Signature・Vertex Bufferを差し替えるため、Engineの共通状態へ戻す。
		SetCommonGraphicsState();

	}

}

/// <summary>
/// 粒をTextureと合成方法の組ごとにまとめて描く。
/// </summary>
void D3D12Renderer::DrawParticlePass() {

	if (m_particleVertices.Batches().empty()) {

		return;

	}

	m_commandList->SetGraphicsRootConstantBufferView(
	    0, m_particleConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());
	m_commandList->IASetVertexBuffers(0, 1, &m_particleVertexBufferViews[m_frameIndex]);
	m_commandList->IASetIndexBuffer(nullptr);
	m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);

	// 加算の粒をすべて描いてから、アルファ合成の粒を重ねる。黒い粒が、内側や奥の光を隠せる。
	for (const bool alpha : {false, true}) {

		m_commandList->SetPipelineState(alpha ? m_pipelineStateManager.GetParticleAlphaPipelineState()
		                                      : m_pipelineStateManager.GetParticlePipelineState());
		for (const ParticleDrawBatch &batch : m_particleVertices.Batches()) {

			if (batch.alpha != alpha || batch.textureIndex == InvalidTextureIndex || batch.vertexCount == 0) {

				continue;

			}

			m_commandList->SetGraphicsRootDescriptorTable(1, m_textureSlots.Srv(batch.textureIndex));
			m_commandList->DrawInstanced(batch.vertexCount, 1, batch.startVertex, 0);

		}

	}

}

/// <summary>
/// 物理の形とRaycastの線を描く。
/// </summary>
void D3D12Renderer::DrawPhysicsDebugPass() {

	if (!m_physicsDebugDrawEnabled || m_physicsDebugVertexCount == 0 ||
	    m_whiteTextureIndex == InvalidTextureIndex) {

		return;

	}

	m_commandList->SetPipelineState(m_pipelineStateManager.GetPhysicsDebugPipelineState());
	m_commandList->SetGraphicsRootConstantBufferView(
	    0, m_particleConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());
	m_commandList->SetGraphicsRootDescriptorTable(1, m_textureSlots.Srv(m_whiteTextureIndex));
	m_commandList->IASetVertexBuffers(0, 1, &m_particleVertexBufferViews[m_frameIndex]);
	m_commandList->IASetIndexBuffer(nullptr);
	m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_LINELIST);
	m_commandList->DrawInstanced(m_physicsDebugVertexCount, 1, m_physicsDebugStartVertex, 0);

}

/// <summary>
/// 1つの全画面効果を、描画先へ描く。
/// </summary>
/// <param name="renderTarget">Resource Barrier対象のRender Target</param>
/// <param name="rtvHandle">描き込む先のRender Target View</param>
/// <param name="pipelineState">DrawでBindするPipeline State Object</param>
/// <param name="sourceSrvHandle">読む元のTextureのView</param>
/// <param name="secondSourceSrvHandle">2つ目に読む元のTextureのView</param>
/// <param name="fullscreenConstants">Fullscreen Passへ渡すRoot Constant値</param>
void D3D12Renderer::DrawPostEffectPass(ID3D12Resource *renderTarget, D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle,
                        ID3D12PipelineState *pipelineState, D3D12_GPU_DESCRIPTOR_HANDLE sourceSrvHandle,
                        D3D12_GPU_DESCRIPTOR_HANDLE secondSourceSrvHandle,
                        const MaterialConstants &fullscreenConstants) {

	TransitionResource(renderTarget, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
	                   D3D12_RESOURCE_STATE_RENDER_TARGET);

	const float clearColor[] = {0.0f, 0.0f, 0.0f, 1.0f};
	m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);
	m_commandList->ClearRenderTargetView(rtvHandle, clearColor, 0, nullptr);
	m_commandList->SetPipelineState(pipelineState);
	m_commandList->SetGraphicsRootDescriptorTable(1, sourceSrvHandle);
	if (secondSourceSrvHandle.ptr != 0) {

		m_commandList->SetGraphicsRootDescriptorTable(2, secondSourceSrvHandle);

	}
	m_materialConstants.Bind(m_commandList.Get(), fullscreenConstants);
	DrawFullscreenQuad();

	TransitionResource(renderTarget, D3D12_RESOURCE_STATE_RENDER_TARGET,
	                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

}

/// <summary>
/// 合成方法とDecalを受けるかが同じModelを描く。
/// </summary>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <param name="receivesDecals">不透明Passで受信面と対象外を分ける</param>
void D3D12Renderer::DrawModelPass(BlendMode blendMode, bool receivesDecals) {

	if (blendMode == BlendMode::Transparent) {

		DrawNonOpaqueModelPass();
		return;

	}

	for (const ModelSubMeshDrawItem &drawItem : m_opaqueModelDrawItems) {

		// 頂点シェーダーで使う行列用ConstantBufferをモデルごとに切り替える。
		const ModelInstance &model = m_modelInstances[drawItem.modelIndex];
		if (!model.enabled || model.visual.renderLayer != CoreRenderLayer_Scene ||
		    model.visual.receivesDecals != receivesDecals) {

			continue;

		}
		m_commandList->SetGraphicsRootConstantBufferView(
		    0, model.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
		if (model.useSkinning) {

			m_commandList->SetGraphicsRootConstantBufferView(
			    8, model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

		}
		const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
		DrawSubMesh(subMesh, ResolveMaterial(model, subMesh), model.useSkinning, false, model.morphTargetNames,
		            model.morphPlayback);

	}

	DrawInstancedModelPass(receivesDecals);

}

/// <summary>
/// 半透明と加算のSub Meshを、Cameraから遠い順に並べる。同じ距離ならModelの登録順、
/// 画面効果の後に描く層ではOpaqueの本体を先にし、その上へ元の透明・加算のSlotを重ねる。
/// 描く層の外のModelは距離を負にして、描く時に飛ばす。
/// </summary>
/// <param name="renderLayer">描く層</param>
void D3D12Renderer::SortNonOpaqueModelDrawItems(CoreRenderLayer renderLayer) {

	const DirectX::XMVECTOR cameraPosition = DirectX::XMLoadFloat3(&m_camera.eye);

	for (ModelSubMeshDrawItem &drawItem : m_nonOpaqueModelDrawItems) {

		const ModelInstance &model = m_modelInstances[drawItem.modelIndex];
		if (!model.enabled || model.visual.renderLayer != renderLayer) {

			drawItem.distanceSquared = -1.0f;
			continue;

		}
		const DirectX::XMVECTOR modelPosition = DirectX::XMLoadFloat3(&model.transform.position);
		const DirectX::XMVECTOR offset = DirectX::XMVectorSubtract(modelPosition, cameraPosition);
		DirectX::XMStoreFloat(&drawItem.distanceSquared, DirectX::XMVector3LengthSq(offset));

	}

	std::sort(m_nonOpaqueModelDrawItems.begin(), m_nonOpaqueModelDrawItems.end(),
	          [this](const ModelSubMeshDrawItem &left, const ModelSubMeshDrawItem &right) {

		          if (left.distanceSquared != right.distanceSquared) {

			          return left.distanceSquared > right.distanceSquared;

		          }
		          // 同じ位置の元の姿とOverlayを、Modelの登録順で安定して描く。
		          if (left.modelIndex != right.modelIndex) {

			          return left.modelIndex < right.modelIndex;

		          }
		          // 後描画でもOpaqueの本体を先に描き、元の透明・加算Slotをその上へ残す。
		          const ModelInstance &model = m_modelInstances[left.modelIndex];
		          if (model.visual.renderLayer == CoreRenderLayer_AfterPostProcess) {

			          const BlendMode leftSource =
			              ResolveMaterial<ModelInstance>(model, m_subMeshes[left.subMeshIndex]).blendMode;
			          const BlendMode rightSource =
			              ResolveMaterial<ModelInstance>(model, m_subMeshes[right.subMeshIndex]).blendMode;
			          if ((leftSource == BlendMode::Opaque) != (rightSource == BlendMode::Opaque)) {

				          return leftSource == BlendMode::Opaque;

			          }

		          }
		          return left.subMeshIndex < right.subMeshIndex;

	          });

}

/// <summary>
/// 半透明と加算のModelを、奥から順に描く。
/// </summary>
/// <param name="renderLayer">描画対象の層</param>
void D3D12Renderer::DrawNonOpaqueModelPass(CoreRenderLayer renderLayer) {

	if (!m_nonOpaqueModelDrawItems.empty()) {

		SortNonOpaqueModelDrawItems(renderLayer);

		for (const ModelSubMeshDrawItem &drawItem : m_nonOpaqueModelDrawItems) {

			const ModelInstance &model = m_modelInstances[drawItem.modelIndex];
			if (!model.enabled || model.visual.renderLayer != renderLayer) {

				continue;

			}
			m_commandList->SetGraphicsRootConstantBufferView(
			    0, model.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
			if (model.useSkinning) {

				m_commandList->SetGraphicsRootConstantBufferView(
				    8, model.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}
			const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
			DrawSubMesh(subMesh, ResolveMaterial(model, subMesh), model.useSkinning, false, model.morphTargetNames,
			            model.morphPlayback);

		}

	}

	if (renderLayer == CoreRenderLayer_Scene) {

		DrawNonOpaqueInstancedModelPass();

	}

}

namespace {

/// <summary>
/// ModelのMorphの名前を、このSub Meshの中のTargetとして探し、重みと一緒に定数の空き枠へ加える。
/// </summary>
/// <param name="morphConstants">加える先の定数</param>
/// <param name="subMesh">Targetを探すSub Mesh</param>
/// <param name="morphTargetNames">ModelのMorphの名前の一覧</param>
/// <param name="sourceIndex">加えるMorphの、Modelの一覧での番号</param>
/// <param name="weight">Morphの重み</param>
void AppendMorphTarget(MorphConstants &morphConstants, const SubMesh &subMesh,
                       const std::vector<std::string> &morphTargetNames, size_t sourceIndex, float weight) {

	if (sourceIndex >= morphTargetNames.size()) {

		return;

	}
	const auto found =
	    std::find(subMesh.morphTargetNames.begin(), subMesh.morphTargetNames.end(), morphTargetNames[sourceIndex]);
	if (found == subMesh.morphTargetNames.end()) {

		return;

	}
	const UINT targetIndex = static_cast<UINT>(std::distance(subMesh.morphTargetNames.begin(), found));
	const UINT slot = morphConstants.activeTargetCount++;
	morphConstants.targetDataOffsets[slot] = subMesh.morphTargetDataOffset + targetIndex * subMesh.morphVertexCount;
	morphConstants.weights[slot] = weight;

}

/// <summary>
/// Sub Meshを描く時のMorphの定数を作る。各Morphを独立した重みで重ねる指定ならその一覧を、
/// そうでなければ口・目などの分類ごとの再生状態を、空き枠の数まで加える。
/// </summary>
/// <param name="subMesh">描くSub Mesh</param>
/// <param name="morphTargetNames">ModelのMorphの名前の一覧</param>
/// <param name="morphPlayback">Morphの再生状態</param>
/// <returns>Shaderへ渡すMorphの定数。Morphが無ければ空</returns>
MorphConstants BuildMorphConstants(const SubMesh &subMesh, const std::vector<std::string> &morphTargetNames,
                                   const MorphPlaybackState &morphPlayback) {

	MorphConstants morphConstants{};
	if (subMesh.morphVertexCount == 0) {

		return morphConstants;

	}
	if (morphPlayback.independent) {

		for (UINT i = 0; i < morphPlayback.independentCount; ++i) {

			AppendMorphTarget(morphConstants, subMesh, morphTargetNames, morphPlayback.independentIndices[i],
			                  morphPlayback.independentWeights[i]);

		}
		morphConstants.vertexOffset = subMesh.morphVertexOffset;
		morphConstants.vertexCount = subMesh.morphVertexCount;
		return morphConstants;

	}
	for (const MorphCategoryPlaybackState &categoryState : morphPlayback.categories) {

		for (UINT categoryTargetIndex = 0;
		     categoryTargetIndex < categoryState.targetCount && morphConstants.activeTargetCount < MorphTargetSlotCount;
		     ++categoryTargetIndex) {

			AppendMorphTarget(morphConstants, subMesh, morphTargetNames,
			                  categoryState.targetIndices[categoryTargetIndex], categoryState.weight);

		}

	}
	if (morphConstants.activeTargetCount > 0) {

		morphConstants.vertexOffset = subMesh.morphVertexOffset;
		morphConstants.vertexCount = subMesh.morphVertexCount;

	}
	return morphConstants;

}

}

/// <summary>
/// Sub MeshのMorphの重みを、Shaderへ渡す定数にする。
/// </summary>
/// <param name="subMesh">Material解決対象SubMesh</param>
/// <param name="morphTargetNames">Modelが保持するMorph Target名一覧</param>
/// <param name="morphPlayback">保持・復元するMorph Playback状態</param>
void D3D12Renderer::SetMorphTargetConstants(const SubMesh &subMesh, const std::vector<std::string> &morphTargetNames,
                             const MorphPlaybackState &morphPlayback) {

	const MorphConstants morphConstants = BuildMorphConstants(subMesh, morphTargetNames, morphPlayback);
	m_commandList->SetGraphicsRoot32BitConstants(10, static_cast<UINT>(sizeof(MorphConstants) / sizeof(UINT)),
	                                             &morphConstants, 0);

}

/// <summary>
/// Sub Meshを1つ、そのMaterialで描く。
/// </summary>
/// <param name="subMesh">Material解決対象SubMesh</param>
/// <param name="material">割り当てまたは更新するMaterial Resource</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
/// <param name="morphTargetNames">Modelが保持するMorph Target名一覧</param>
/// <param name="morphPlayback">保持・復元するMorph Playback状態</param>
void D3D12Renderer::DrawSubMesh(const SubMesh &subMesh, const Material &material, bool useSkinning, bool useInstancing,
                 const std::vector<std::string> &morphTargetNames, const MorphPlaybackState &morphPlayback) {

	const BlendMode drawBlendMode = m_renderMode == RenderMode::Normal ? BlendMode::Opaque : material.blendMode;
	ID3D12PipelineState *pipelineState =
	    ResolveModelPipelineState(material, useSkinning, useInstancing, drawBlendMode);
	m_commandList->SetPipelineState(pipelineState);
	m_commandList->SetGraphicsRootDescriptorTable(1, m_textureSlots.Srv(material.baseTextureIndex));
	m_commandList->SetGraphicsRootDescriptorTable(2, m_textureSlots.Srv(material.shadowTextureIndex));
	m_commandList->SetGraphicsRootDescriptorTable(3, m_textureSlots.Srv(material.specularTextureIndex));
	m_commandList->SetGraphicsRootDescriptorTable(4, m_textureSlots.Srv(material.emissionTextureIndex));
	m_commandList->SetGraphicsRootDescriptorTable(5, m_textureSlots.Srv(material.normalTextureIndex));
	m_commandList->SetGraphicsRootDescriptorTable(6, m_shadowMapSrvGpuHandle);
	m_materialConstants.Bind(m_commandList.Get(), material.constants);
	if (useSkinning) {

		SetMorphTargetConstants(subMesh, morphTargetNames, morphPlayback);

	}

	m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

}

/// <summary>
/// 固定MeshのGroupをPassの近い側から並べ、画面外だけのGroupを外す。
/// </summary>
/// <param name="shadow">Lightの範囲を使うか</param>
/// <returns>描くGroupのIndex一覧</returns>
std::vector<UINT> D3D12Renderer::VisibleInstanceGroups(bool shadow) const {

	std::vector<UINT> result;
	for (UINT index = 0; index < m_instancedModelGroups.size(); ++index) {

		const auto &group = m_instancedModelGroups[index];
		if (!group.instances.empty() &&
		    (!group.visibility.IsPrepared() || !group.visibility.Ranges(shadow, m_shadowCascadeIndex).empty())) {

			result.push_back(index);

		}

	}
	const auto depth = [&](UINT index) {

		const auto &visibility = m_instancedModelGroups[index].visibility;
		return visibility.IsPrepared() ? visibility.Ranges(shadow, m_shadowCascadeIndex).front().depth
		                               : -std::numeric_limits<float>::max();

	};
	std::sort(result.begin(), result.end(), [&](UINT left, UINT right) {

		return depth(left) != depth(right) ? depth(left) < depth(right) : left < right;

	});
	return result;

}

/// <summary>
/// 可視個体の連続範囲だけを固定Instance Bufferから描く。
/// </summary>
/// <param name="group">描画条件と可視範囲</param>
/// <param name="subMesh">描くMesh</param>
/// <param name="shadow">Lightの可視範囲を使うか</param>
void D3D12Renderer::DrawVisibleInstances(const InstancedModelGroup &group, const SubMesh &subMesh, bool shadow) {

	if (!group.visibility.IsPrepared()) {

		m_commandList->DrawIndexedInstanced(subMesh.indexCount, static_cast<UINT>(group.instances.size()),
		                                    subMesh.startIndex, 0, 0);
		return;

	}
	for (const auto &range : group.visibility.Ranges(shadow, m_shadowCascadeIndex)) {

		m_commandList->DrawIndexedInstanced(subMesh.indexCount, range.count, subMesh.startIndex, 0, range.first);

	}

}

/// <summary>
/// 固定Bufferへ収録した非変形の不透明配置かを判定する。
/// </summary>
/// <param name="group">描画する配置群</param>
/// <returns>静止影へ分けられる場合はtrue</returns>
bool D3D12Renderer::IsStaticShadowCaster(const InstancedModelGroup &group) const {

	return group.visibility.IsPrepared() && !group.useSkinning && !group.useMorphTargets &&
	       group.animationClips.empty() && !group.hasNonOpaqueSubMeshes;

}

/// <summary>
/// 固定配置のGeometryと影の切り抜きに使う値を比較用Dataへまとめる。
/// </summary>
/// <returns>Hash衝突のない正確な前回比較用Data</returns>
std::vector<std::uint8_t> D3D12Renderer::StaticShadowCasterKey() const {

	std::vector<std::uint8_t> key;
	key.reserve(m_shadowInstancedDrawItems.size() * 32);
	const auto append = [&key](const auto &value) {

		const auto *bytes = reinterpret_cast<const std::uint8_t *>(&value);
		key.insert(key.end(), bytes, bytes + sizeof(value));

	};
	for (const InstancedSubMeshDrawItem &item : m_shadowInstancedDrawItems) {

		const InstancedModelGroup &group = m_instancedModelGroups[item.groupIndex];
		if (!IsStaticShadowCaster(group)) {

			continue;

		}
		const Material &material = ResolveMaterial(group, m_subMeshes[item.subMeshIndex]);
		append(item.groupIndex);
		append(item.subMeshIndex);
		append(group.instanceBufferView.BufferLocation);
		append(group.instanceBufferView.SizeInBytes);
		append(material.baseTextureIndex);
		append(material.constants.alphaCutoff);
		append(material.constants.diffuseColor[3]);

	}
	return key;

}

/// <summary>
/// 固定配置の影、または当Frameで動く配置の影を描画する。
/// </summary>
/// <param name="staticCasters">固定GPU Bufferの非変形配置だけを描くか</param>
void D3D12Renderer::DrawInstancedShadowPass(bool staticCasters) {

	if (m_instancedModelGroups.empty()) {

		return;

	}

	if (!m_gpuInstancingEnabled) {

		DrawNonInstancedShadowPass();
		return;

	}

	for (UINT groupIndex : VisibleInstanceGroups(true)) {

		const InstancedModelGroup &group = m_instancedModelGroups[groupIndex];
		if (group.instances.empty() || (m_staticShadowActive && IsStaticShadowCaster(group) != staticCasters)) {

			continue;

		}

		D3D12_VERTEX_BUFFER_VIEW vertexBufferViews[] = {

		    m_vertexBufferView,
		    group.hasNonOpaqueSubMeshes ? group.instanceBufferViews[m_frameIndex] : group.instanceBufferView};

		ID3D12PipelineState *pipelineState = group.useSkinning
		                                         ? m_pipelineStateManager.GetSkinnedInstancedShadowPipelineState()
		                                         : m_pipelineStateManager.GetInstancedShadowPipelineState();
		m_commandList->SetPipelineState(pipelineState);
		m_commandList->SetGraphicsRootConstantBufferView(
		    0, group.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
		if (group.useSkinning) {

			m_commandList->SetGraphicsRootConstantBufferView(
			    8, group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

		}
		m_commandList->IASetVertexBuffers(0, _countof(vertexBufferViews), vertexBufferViews);

		for (const InstancedSubMeshDrawItem &drawItem : m_shadowInstancedDrawItems) {

			if (drawItem.groupIndex != groupIndex) {

				continue;

			}

			const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
			BindShadowMaterial(ResolveMaterial(group, subMesh), group.useSkinning, true);
			if (group.useSkinning) {

				SetMorphTargetConstants(subMesh, group.morphTargetNames, group.morphPlayback);

			}
			DrawVisibleInstances(group, subMesh, true);

		}

	}

	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

}

/// <summary>
/// 通常描画と同じAlpha閾値とTextureを影の切り抜きへ渡す。
/// </summary>
/// <param name="material">解決済みの描画Material</param>
/// <param name="skinning">骨変形を使うか</param>
/// <param name="instancing">Instance用の頂点入力を使うか</param>
void D3D12Renderer::BindShadowMaterial(const Material &material, bool skinning, bool instancing) {

	// 固定Meshは通常描画と同じ前面だけを使い、葉だけAlphaを切り抜く。
	const bool alphaCutout = material.constants.alphaCutoff > 0;
	ID3D12PipelineState *pipeline =
	    !material.customShadowShaderPath.empty() ? ResolveCustomShadowPipelineState(material, skinning, instancing)
	    : skinning ? (instancing ? m_pipelineStateManager.GetSkinnedInstancedShadowPipelineState(alphaCutout)
	                             : m_pipelineStateManager.GetSkinnedShadowPipelineState(alphaCutout))
	               : (instancing ? m_pipelineStateManager.GetInstancedShadowPipelineState(alphaCutout)
	                             : m_pipelineStateManager.GetShadowPipelineState(alphaCutout));
	m_commandList->SetPipelineState(pipeline);

	m_commandList->SetGraphicsRootDescriptorTable(1, m_textureSlots.Srv(material.baseTextureIndex));
	m_materialConstants.Bind(m_commandList.Get(), material.constants);

}

/// <summary>
/// Materialの影用Custom Pixel ShaderからPSOを作り、Path・Skinning・Instancingごとに再利用する。
/// </summary>
/// <param name="material">影用Shaderを指定したMaterial</param>
/// <param name="skinning">Skinningする場合はtrue</param>
/// <param name="instancing">Instancingする場合はtrue</param>
/// <returns>Cacheが所有するPSO</returns>
ID3D12PipelineState *D3D12Renderer::ResolveCustomShadowPipelineState(const Material &material, bool skinning, bool instancing) {

	const std::string cacheKey = CoreUtilities::PathToUtf8(material.customShadowShaderPath) + "|" +
	                             (skinning ? "S" : "N") + "|" + (instancing ? "I" : "N");
	const auto cached = m_customShadowPipelineStates.find(cacheKey);
	if (cached != m_customShadowPipelineStates.end()) {

		return cached->second.Get();

	}
	const std::vector<std::uint8_t> pixelShader = FileLoader::LoadBinaryFile(material.customShadowShaderPath);
	ComPtr<ID3D12PipelineState> pipelineState =
	    m_pipelineStateManager.CreateCustomShadowPipelineState(pixelShader.data(), pixelShader.size(), skinning, instancing);
	ID3D12PipelineState *result = pipelineState.Get();
	m_customShadowPipelineStates.emplace(cacheKey, std::move(pipelineState));
	return result;

}

/// <summary>
/// 不透明のInstancingの群を、見えている個体だけ描く。
/// </summary>
/// <param name="receivesDecals">投影を受ける配置群を描くか</param>
void D3D12Renderer::DrawInstancedModelPass(bool receivesDecals) {

	if (m_instancedModelGroups.empty()) {

		return;

	}

	if (!m_gpuInstancingEnabled) {

		DrawNonInstancedModelPass(BlendMode::Opaque, receivesDecals);
		return;

	}

	for (UINT groupIndex : VisibleInstanceGroups(false)) {

		const InstancedModelGroup &group = m_instancedModelGroups[groupIndex];
		if (group.instances.empty() || group.receivesDecals != receivesDecals) {

			continue;

		}

		D3D12_VERTEX_BUFFER_VIEW vertexBufferViews[] = {

		    m_vertexBufferView,
		    group.hasNonOpaqueSubMeshes ? group.instanceBufferViews[m_frameIndex] : group.instanceBufferView};

		m_commandList->SetGraphicsRootConstantBufferView(
		    0, group.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
		if (group.useSkinning) {

			m_commandList->SetGraphicsRootConstantBufferView(
			    8, group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

		}
		m_commandList->IASetVertexBuffers(0, _countof(vertexBufferViews), vertexBufferViews);

		for (const InstancedSubMeshDrawItem &drawItem : m_opaqueInstancedDrawItems) {

			if (drawItem.groupIndex != groupIndex) {

				continue;

			}

			const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
			const Material &material = ResolveMaterial(group, subMesh);
			const BlendMode drawBlendMode =
			    m_renderMode == RenderMode::Normal ? BlendMode::Opaque : material.blendMode;
			ID3D12PipelineState *pipelineState =
			    ResolveModelPipelineState(material, group.useSkinning, true, drawBlendMode);
			m_commandList->SetPipelineState(pipelineState);
			m_commandList->SetGraphicsRootDescriptorTable(1, m_textureSlots.Srv(material.baseTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(2, m_textureSlots.Srv(material.shadowTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(3,
			                                              m_textureSlots.Srv(material.specularTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(4,
			                                              m_textureSlots.Srv(material.emissionTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(5, m_textureSlots.Srv(material.normalTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(6, m_shadowMapSrvGpuHandle);
			m_materialConstants.Bind(m_commandList.Get(), material.constants);
			if (group.useSkinning) {

				SetMorphTargetConstants(subMesh, group.morphTargetNames, group.morphPlayback);

			}
			DrawVisibleInstances(group, subMesh, false);

		}

	}

	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

}

/// <summary>
/// 半透明と加算のInstancingの群を描く。
/// </summary>
void D3D12Renderer::DrawNonOpaqueInstancedModelPass() {

	if (m_nonOpaqueInstancedDrawItems.empty()) {

		return;

	}

	if (!m_gpuInstancingEnabled) {

		DrawNonInstancedModelPass(BlendMode::Transparent);
		return;

	}

	for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex) {

		const InstancedModelGroup &group = m_instancedModelGroups[groupIndex];
		if (group.instances.empty() || !group.hasNonOpaqueSubMeshes) {

			continue;

		}

		D3D12_VERTEX_BUFFER_VIEW vertexBufferViews[] = {m_vertexBufferView,
		                                                group.instanceBufferViews[m_frameIndex]};

		m_commandList->SetGraphicsRootConstantBufferView(
		    0, group.constantBuffers[m_frameIndex]->GetGPUVirtualAddress());
		if (group.useSkinning) {

			m_commandList->SetGraphicsRootConstantBufferView(
			    8, group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

		}
		m_commandList->IASetVertexBuffers(0, _countof(vertexBufferViews), vertexBufferViews);

		for (const InstancedSubMeshDrawItem &drawItem : m_nonOpaqueInstancedDrawItems) {

			if (drawItem.groupIndex != groupIndex) {

				continue;

			}

			const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
			const Material &material = ResolveMaterial(group, subMesh);
			const BlendMode drawBlendMode =
			    m_renderMode == RenderMode::Normal ? BlendMode::Opaque : material.blendMode;
			ID3D12PipelineState *pipelineState =
			    ResolveModelPipelineState(material, group.useSkinning, true, drawBlendMode);
			m_commandList->SetPipelineState(pipelineState);
			m_commandList->SetGraphicsRootDescriptorTable(1, m_textureSlots.Srv(material.baseTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(2, m_textureSlots.Srv(material.shadowTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(3,
			                                              m_textureSlots.Srv(material.specularTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(4,
			                                              m_textureSlots.Srv(material.emissionTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(5, m_textureSlots.Srv(material.normalTextureIndex));
			m_commandList->SetGraphicsRootDescriptorTable(6, m_shadowMapSrvGpuHandle);
			m_materialConstants.Bind(m_commandList.Get(), material.constants);
			if (group.useSkinning) {

				SetMorphTargetConstants(subMesh, group.morphTargetNames, group.morphPlayback);

			}
			m_commandList->DrawIndexedInstanced(subMesh.indexCount, static_cast<UINT>(group.instances.size()),
			                                    subMesh.startIndex, 0, 0);

		}

	}

	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

}

/// <summary>
/// Instancingしない影を落とすModelを、影のMapへ描く。
/// </summary>
void D3D12Renderer::DrawNonInstancedShadowPass() {

	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);

	for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex) {

		const InstancedModelGroup &group = m_instancedModelGroups[groupIndex];
		ID3D12PipelineState *pipelineState = group.useSkinning
		                                         ? m_pipelineStateManager.GetSkinnedShadowPipelineState()
		                                         : m_pipelineStateManager.GetShadowPipelineState();
		m_commandList->SetPipelineState(pipelineState);

		for (size_t instanceIndex = 0; instanceIndex < group.instances.size(); ++instanceIndex) {

			if (!group.visibility.Contains(instanceIndex, true, m_shadowCascadeIndex)) {

				continue;

			}

			m_commandList->SetGraphicsRootConstantBufferView(
			    0, group.nonInstancedConstantBuffers[instanceIndex][m_frameIndex]->GetGPUVirtualAddress());
			if (group.useSkinning) {

				m_commandList->SetGraphicsRootConstantBufferView(
				    8, group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}

			for (const InstancedSubMeshDrawItem &drawItem : m_shadowInstancedDrawItems) {

				if (drawItem.groupIndex != groupIndex) {

					continue;

				}

				const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];
				BindShadowMaterial(ResolveMaterial(group, subMesh), group.useSkinning, false);
				if (group.useSkinning) {

					SetMorphTargetConstants(subMesh, group.morphTargetNames, group.morphPlayback);

				}

				m_commandList->DrawIndexedInstanced(subMesh.indexCount, 1, subMesh.startIndex, 0, 0);

			}

		}

	}

}

/// <summary>
/// Instancingしない、合成方法とDecalを受けるかが同じModelを描く。
/// </summary>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <param name="receivesDecals">不透明面の受信設定。透過面では使わない</param>
void D3D12Renderer::DrawNonInstancedModelPass(BlendMode blendMode, bool receivesDecals) {

	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
	const std::vector<InstancedSubMeshDrawItem> &drawItems =
	    blendMode == BlendMode::Opaque ? m_opaqueInstancedDrawItems : m_nonOpaqueInstancedDrawItems;

	for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex) {

		const InstancedModelGroup &group = m_instancedModelGroups[groupIndex];
		if (blendMode == BlendMode::Opaque && group.receivesDecals != receivesDecals) {

			continue;

		}

		for (size_t instanceIndex = 0; instanceIndex < group.instances.size(); ++instanceIndex) {

			if (!group.visibility.Contains(instanceIndex, false)) {

				continue;

			}

			m_commandList->SetGraphicsRootConstantBufferView(
			    0, group.nonInstancedConstantBuffers[instanceIndex][m_frameIndex]->GetGPUVirtualAddress());
			if (group.useSkinning) {

				m_commandList->SetGraphicsRootConstantBufferView(
				    8, group.skinningConstantBuffers[m_frameIndex]->GetGPUVirtualAddress());

			}

			for (const InstancedSubMeshDrawItem &drawItem : drawItems) {

				if (drawItem.groupIndex != groupIndex) {

					continue;

				}

				const SubMesh &subMesh = m_subMeshes[drawItem.subMeshIndex];

				DrawSubMesh(subMesh, ResolveMaterial(group, subMesh), group.useSkinning, true,
				            group.morphTargetNames, group.morphPlayback);

			}

		}

	}

}

/// <summary>
/// 場面を、全画面効果なしで描画先へ写す。
/// </summary>
void D3D12Renderer::DrawFullscreenPass() {

	MaterialConstants fullscreenConstants{};
	if (!m_bloomEnabled) {

		m_commandList->SetPipelineState(m_pipelineStateManager.GetFullscreenPipelineState());
		m_commandList->SetGraphicsRootDescriptorTable(1, m_sceneColor.srv);
		m_materialConstants.Bind(m_commandList.Get(), fullscreenConstants);
		DrawFullscreenQuad();
		return;

	}

	fullscreenConstants.diffuseColor[0] = m_bloomStrength;
	m_commandList->SetPipelineState(m_pipelineStateManager.GetBloomCompositePipelineState());
	m_commandList->SetGraphicsRootDescriptorTable(1, m_sceneColor.srv);
	m_commandList->SetGraphicsRootDescriptorTable(2, m_bloomVerticalBlur.srv);
	m_materialConstants.Bind(m_commandList.Get(), fullscreenConstants);
	DrawFullscreenQuad();

}

/// <summary>
/// 全画面効果を、2枚の描画先へ交互に描いて順に重ねる。
/// </summary>
void D3D12Renderer::DrawPostProcessStack() {

	MaterialConstants compositeConstants{};
	ID3D12PipelineState *compositePipelineState = m_pipelineStateManager.GetFullscreenPipelineState();
	D3D12_GPU_DESCRIPTOR_HANDLE secondSource{};
	if (m_bloomEnabled) {

		compositeConstants.diffuseColor[0] = m_bloomStrength;
		compositePipelineState = m_pipelineStateManager.GetBloomCompositePipelineState();
		secondSource = m_bloomVerticalBlur.srv;

	}
	DrawPostEffectPass(m_postProcessFirst.texture.Get(), m_postProcessFirst.rtv, compositePipelineState,
	                   m_sceneColor.srv, secondSource, compositeConstants);

	bool sourceIsFirst = true;
	for (const PostProcessRuntime &postProcess : m_postProcess) {

		ID3D12Resource *target = sourceIsFirst ? m_postProcessSecond.texture.Get() : m_postProcessFirst.texture.Get();
		const D3D12_CPU_DESCRIPTOR_HANDLE targetRtv =
		    sourceIsFirst ? m_postProcessSecond.rtv : m_postProcessFirst.rtv;
		const D3D12_GPU_DESCRIPTOR_HANDLE sourceSrv =
		    sourceIsFirst ? m_postProcessFirst.srv : m_postProcessSecond.srv;
		DrawPostEffectPass(target, targetRtv, postProcess.pipelineState.Get(), sourceSrv, {},
		                   postProcess.constants);
		sourceIsFirst = !sourceIsFirst;

	}

	const D3D12_GPU_DESCRIPTOR_HANDLE finalSourceSrv =
	    sourceIsFirst ? m_postProcessFirst.srv : m_postProcessSecond.srv;
	// DrawPostEffectPassは出力先をPostProcess Textureへ切り替える。
	// 最終結果をBackBufferへ戻す前にRTVを明示的にBindし直す。
	D3D12_CPU_DESCRIPTOR_HANDLE backBufferRtvHandle = GetCurrentBackBufferRtvHandle();
	m_commandList->OMSetRenderTargets(1, &backBufferRtvHandle, FALSE, nullptr);
	MaterialConstants copyConstants{};
	m_commandList->SetPipelineState(m_pipelineStateManager.GetFullscreenPipelineState());
	m_commandList->SetGraphicsRootDescriptorTable(1, finalSourceSrv);
	m_materialConstants.Bind(m_commandList.Get(), copyConstants);
	DrawFullscreenQuad();

}

/// <summary>
/// 画面全体を覆う三角形を描く。
/// </summary>
/// <param name="scissor">部分描画の矩形。nullは全画面</param>
void D3D12Renderer::DrawFullscreenQuad(const D3D12_RECT *scissor) {

	m_commandList->IASetVertexBuffers(0, 0, nullptr);
	m_commandList->IASetIndexBuffer(nullptr);
	m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
	m_commandList->RSSetViewports(1, &m_viewport);
	m_commandList->RSSetScissorRects(1, scissor != nullptr ? scissor : &m_scissorRect);
	m_commandList->DrawInstanced(6, 1, 0, 0);

}

/// <summary>
/// 同一Import Modelの表示Poseを固定先へ複写する。
/// </summary>
/// <param name="destinationId">SwayとInstancingを使用しない固定先</param>
/// <param name="sourceId">取得元のRuntime ID</param>
void D3D12Renderer::CopyModelPoseFrom(std::uint64_t destinationId, std::uint64_t sourceId) {

	RuntimeModelDefinition &destination = FindRuntimeModelDefinition(destinationId);
	const RuntimeModelDefinition &source = FindRuntimeModelDefinition(sourceId);
	if (destinationId == sourceId || destination.settings.modelKey != source.settings.modelKey ||
	    destination.settings.useInstancing || source.settings.useInstancing || !destination.settings.useSkinning ||
	    !source.settings.useSkinning || destination.settings.useSway ||
	    destination.settings.physics.bodyType != PhysicsBodyType::None) {

		throw std::invalid_argument(
		    "姿勢のコピーには同じ構造のスキニングモデルが必要です。コピー先は別のモデルとし、物理、揺れ物、インスタンシングを使わないでください。");

	}
	// 初回生成・再構築を済ませてから、物理を反映済みの表示Bone行列を取得する。
	RebuildModelResourcesIfNeeded();
	auto findInstance = [this](std::uint64_t id) -> ModelInstance & {

		ModelInstance *model = FindModelInstance(id);
		if (model == nullptr) {

			throw std::invalid_argument("姿勢をコピーするモデルが見つかりません。");

		}
		return *model;

	};
	const ModelInstance &sourceModel = findInstance(sourceId);
	ModelInstance &destinationModel = findInstance(destinationId);
	if (sourceModel.visual.poseFrozen) {

		destination.visual.frozenPose = sourceModel.visual.frozenPose;

	} else {

		BuildSkinningConstantBuffer(sourceModel, destination.visual.frozenPose);

	}
	destination.visual.poseFrozen = true;
	destinationModel.visual = destination.visual;
	// Morphも固定し、再構築後も同じShapeを維持する。
	destination.morphRequests = source.morphRequests;
	destination.independentMorphs = source.independentMorphs;
	destinationModel.morphPlayback = sourceModel.morphPlayback;

}

/// <summary>
/// 全SlotのMaterialをResource再構築なしで設定する。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="materialId">Material ID。0で解除</param>
void D3D12Renderer::SetModelMaterialForAllSlots(std::uint64_t modelId, std::uint64_t materialId) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("すべてのスロットのマテリアルを置き換えるには、インスタンシングを使わないモデルが必要です。");

	}
	if (materialId != 0) {

		const RuntimeMaterialResource &material = FindRuntimeMaterial(materialId);
		if (!material.customShader && CoreUtilities::ToLowerAscii(material.builtinShader) != "phong") {

			throw std::invalid_argument("モデルのマテリアルにはPhongか独自のモデル用PixelShaderが必要です。");

		}

	}
	definition.visual.allSlotsMaterialId = materialId;
	if (ModelInstance *model = FindModelInstance(modelId)) {

		model->visual.allSlotsMaterialId = materialId;

	}
	if (!m_modelInstances.empty()) {

		CreateDrawItemLists();

	}

}

/// <summary>
/// 指定した元SlotをこのModel Instanceだけ非表示にする。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="slots">非表示にする元Slot名</param>
void D3D12Renderer::SetModelHiddenSourceSlots(std::uint64_t modelId, const std::vector<std::string> &slots) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("元スロットの非表示には、インスタンシングを使わないモデルが必要です。");

	}
	definition.visual.hiddenSourceSlots.clear();
	for (const std::string &slot : slots) {

		definition.visual.hiddenSourceSlots.insert(CoreUtilities::ToLowerAscii(slot));

	}
	if (ModelInstance *model = FindModelInstance(modelId)) {

		model->visual.hiddenSourceSlots = definition.visual.hiddenSourceSlots;

	}
	if (!m_modelInstances.empty()) {

		CreateDrawItemLists();

	}

}

/// <summary>
/// 非Instanced Modelの描画層を設定する。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="renderLayer">Sceneまたは画面効果後</param>
void D3D12Renderer::SetModelRenderLayer(std::uint64_t modelId, CoreRenderLayer renderLayer) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("描画レイヤーの指定には、インスタンシングを使わないモデルが必要です。");

	}
	definition.visual.renderLayer = renderLayer;
	if (ModelInstance *model = FindModelInstance(modelId)) {

		model->visual.renderLayer = renderLayer;

	}
	if (!m_modelInstances.empty()) {

		CreateDrawItemLists();

	}

}

/// <summary>
/// 受信設定を保持し、通常Modelは即時、Instanced Modelは次の再構築で描画群を分ける。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="receivesDecals">投影を受けるか</param>
void D3D12Renderer::SetModelReceivesDecals(std::uint64_t modelId, bool receivesDecals) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.visual.receivesDecals == receivesDecals) {

		return;

	}
	definition.visual.receivesDecals = receivesDecals;
	if (ModelInstance *model = FindModelInstance(modelId)) {

		model->visual.receivesDecals = receivesDecals;

	}
	if (definition.settings.useInstancing) {

		// 異なる受信設定を同じDrawへ混ぜない。毎Frameでなく設定変更時だけ再構築する。
		m_modelResourcesDirty = true;

	}

}

/// <summary>
/// 共有Materialを触らずInstance固有の色・Alpha・合成を設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="tint">RGB倍率とAlpha倍率</param>
/// <param name="blendMode">Instance固有の合成方法</param>
void D3D12Renderer::SetModelTintOverride(std::uint64_t modelId, const DirectX::XMFLOAT4 &tint, CoreBlendMode blendMode) {

	RuntimeModelDefinition &definition = FindRuntimeModelDefinition(modelId);
	if (definition.settings.useInstancing) {

		throw std::invalid_argument("モデル別の色調整には、インスタンシングを使わないモデルが必要です。");

	}
	const bool changePass =
	    !definition.visual.tintEnabled || definition.visual.blendMode != static_cast<BlendMode>(blendMode);
	definition.visual.tintEnabled = true;
	definition.visual.tint = tint;
	definition.visual.blendMode = static_cast<BlendMode>(blendMode);
	if (ModelInstance *model = FindModelInstance(modelId)) {

		model->visual.tintEnabled = true;
		model->visual.tint = tint;
		model->visual.blendMode = definition.visual.blendMode;

	}
	if (changePass && !m_modelInstances.empty()) {

		CreateDrawItemLists();

	}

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
/// 実行時IDのModelの個体を返す。まだ個体を作っていない（再構築待ちの）Modelはnullptrを返す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>個体。無ければnullptr</returns>
ModelInstance *D3D12Renderer::FindModelInstance(std::uint64_t modelId) {

	const auto iterator = std::find_if(m_modelInstances.begin(), m_modelInstances.end(),
	                                   [modelId](const ModelInstance &model) { return model.runtimeId == modelId; });
	return iterator != m_modelInstances.end() ? &*iterator : nullptr;

}

/// <summary>
/// 実行時IDのModelの個体を返す。まだ個体を作っていない（再構築待ちの）Modelはnullptrを返す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>個体。無ければnullptr</returns>
const ModelInstance *D3D12Renderer::FindModelInstance(std::uint64_t modelId) const {

	const auto iterator = std::find_if(m_modelInstances.begin(), m_modelInstances.end(),
	                                   [modelId](const ModelInstance &model) { return model.runtimeId == modelId; });
	return iterator != m_modelInstances.end() ? &*iterator : nullptr;

}

/// <summary>
/// Runtime Model Definitionを検索する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>検索したRuntime Model Definitionを返す。</returns>
RuntimeModelDefinition &D3D12Renderer::FindRuntimeModelDefinition(std::uint64_t modelId) {

	const auto iterator = FindRuntimeEntry(m_runtimeModelDefinitions, modelId, "モデル");
	return *iterator;

}

/// <summary>
/// Runtime Materialを検索する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <returns>検索したRuntime Materialを返す。</returns>
RuntimeMaterialResource &D3D12Renderer::FindRuntimeMaterial(std::uint64_t materialId) {

	const auto iterator = FindRuntimeEntry(m_runtimeMaterials, materialId, "マテリアル");
	return *iterator;

}

/// <summary>
/// Runtime Materialを検索する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <returns>検索したRuntime Materialを返す。</returns>
const RuntimeMaterialResource &D3D12Renderer::FindRuntimeMaterial(std::uint64_t materialId) const {

	const auto iterator = FindRuntimeEntry(m_runtimeMaterials, materialId, "マテリアル");
	return *iterator;

}

/// <summary>
/// Materialを設定値や登録情報から解決する。
/// </summary>
/// <param name="source">変換または再生元となるSource Resource</param>
/// <param name="subMesh">Material解決対象SubMesh</param>
/// <returns>解決したMaterialを返す。</returns>
template <typename RenderSource>
const Material &D3D12Renderer::ResolveMaterial(const RenderSource &source, const SubMesh &subMesh) const {

	if (subMesh.materialIndex < source.materialStart ||
	    subMesh.materialIndex >= source.materialStart + source.materialCount) {

		throw std::runtime_error("サブメッシュのマテリアルスロットが範囲外です。");

	}
	const UINT localMaterialSlot = subMesh.materialIndex - source.materialStart;
	if (localMaterialSlot < source.materialOverrides.size()) {

		const std::uint64_t materialId = source.materialOverrides[localMaterialSlot];
		if (materialId != 0) {

			return FindRuntimeMaterial(materialId).material;

		}

	}
	return m_materials[subMesh.materialIndex];

}

/// <summary>
/// Instance固有の色・Alpha・合成を描画用のMaterialコピーへ適用する。
/// </summary>
/// <param name="model">描画対象Instance</param>
/// <param name="subMesh">Material Slotを持つSubMesh</param>
/// <returns>共有Assetを変更しない描画用Material</returns>
Material D3D12Renderer::ResolveMaterial(const ModelInstance &model, const SubMesh &subMesh) const {

	Material material = model.visual.allSlotsMaterialId != 0
	                        ? FindRuntimeMaterial(model.visual.allSlotsMaterialId).material
	                        : ResolveMaterial<ModelInstance>(model, subMesh);
	// 元のSlotを判定し、透明面や指定された発光・顔の部位へ演出を重ねない。
	const Material &surface = model.visual.allSlotsMaterialId != 0 ? ResolveMaterial<ModelInstance>(model, subMesh)
	                                                               : m_materials[subMesh.materialIndex];
	if ((material.inheritSurface && !surface.visible) ||
	    (material.opaqueSurfaceOnly && surface.blendMode != BlendMode::Opaque) ||
	    material.excludedSourceSlots.contains(m_materials[subMesh.materialIndex].sourceSlotName) ||
	    model.visual.hiddenSourceSlots.contains(m_materials[subMesh.materialIndex].sourceSlotName)) {

		material.visible = false;

	}
	if (material.inheritSurface) {

		// 全Slotの演出は下位Slot指定を引き継ぎ、Slot単独の演出はImport値を引き継ぐ。
		const Material &source = model.visual.allSlotsMaterialId != 0
		                             ? ResolveMaterial<ModelInstance>(model, subMesh)
		                             : m_materials[subMesh.materialIndex];
		material.baseTexturePath = source.baseTexturePath;
		material.baseTextureIndex = source.baseTextureIndex;
		for (UINT index = 0; index < 4; ++index) {

			material.constants.diffuseColor[index] *= source.constants.diffuseColor[index];

		}
		if (material.inheritLighting) {

			// 照明に使う残りのTextureと定数も元Slotから取り、演出の値はCustom Parameterだけで受け取る。
			// 目のハイライトなど透過・加算のSlotはその合成方法のまま非Opaqueの描画順で描く。
			material.blendMode = source.blendMode;
			material.shadowTexturePath = source.shadowTexturePath;
			material.shadowTextureIndex = source.shadowTextureIndex;
			material.specularTexturePath = source.specularTexturePath;
			material.specularTextureIndex = source.specularTextureIndex;
			material.emissionTexturePath = source.emissionTexturePath;
			material.emissionTextureIndex = source.emissionTextureIndex;
			material.normalTexturePath = source.normalTexturePath;
			material.normalTextureIndex = source.normalTextureIndex;
			std::copy_n(source.constants.ambientColor, 4, material.constants.ambientColor);
			std::copy_n(source.constants.specularColor, 4, material.constants.specularColor);
			std::copy_n(source.constants.emissiveColor, 4, material.constants.emissiveColor);
			std::copy_n(source.constants.shadeColor, 4, material.constants.shadeColor);
			std::copy_n(source.constants.options, 4, material.constants.options);
			material.constants.normalStrength = source.constants.normalStrength;
			material.constants.alphaCutoff = std::max(material.constants.alphaCutoff, source.constants.alphaCutoff);

		}

	}
	if (model.visual.tintEnabled) {

		const auto &tint = model.visual.tint;
		const float components[] = {tint.x, tint.y, tint.z};
		for (UINT index = 0; index < 3; ++index) {

			material.constants.diffuseColor[index] *= components[index];
			material.constants.shadeColor[index] *= components[index];
			material.constants.emissiveColor[index] *= components[index];

		}
		material.constants.diffuseColor[3] *= tint.w;
		material.blendMode = model.visual.blendMode;

	}
	if (model.visual.renderLayer == CoreRenderLayer_AfterPostProcess && material.blendMode == BlendMode::Opaque) {

		material.blendMode = BlendMode::Transparent;

	}
	return material;

}

/// <summary>
/// Model Pipeline Stateを設定値や登録情報から解決する。
/// </summary>
/// <param name="material">割り当てまたは更新するMaterial Resource</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useInstancing">Instancing機能を有効にする場合はtrue</param>
/// <param name="blendMode">適用するOpaque / Transparent / Additive Blend Mode</param>
/// <returns>現在状態が条件を満たす場合はtrueを返す。</returns>
ID3D12PipelineState *D3D12Renderer::ResolveModelPipelineState(const Material &material, bool useSkinning, bool useInstancing,
                                               BlendMode blendMode) {

	if (material.customShaderPath.empty()) {

		if (useSkinning && useInstancing) {

			return m_pipelineStateManager.GetSkinnedInstancedPipelineState(m_renderMode, blendMode);

		}
		if (useSkinning) {

			return m_pipelineStateManager.GetSkinnedPipelineState(m_renderMode, blendMode);

		}
		if (useInstancing) {

			return m_pipelineStateManager.GetInstancedPipelineState(m_renderMode, blendMode);

		}
		return m_pipelineStateManager.GetPipelineState(m_renderMode, blendMode);

	}

	const std::string cacheKey = CoreUtilities::PathToUtf8(material.customShaderPath) + "|" +
	                             (useSkinning ? "S" : "N") + "|" + (useInstancing ? "I" : "N") + "|" +
	                             std::to_string(static_cast<int>(blendMode));
	const auto cached = m_customModelPipelineStates.find(cacheKey);
	if (cached != m_customModelPipelineStates.end()) {

		return cached->second.Get();

	}

	const std::vector<std::uint8_t> pixelShader = FileLoader::LoadBinaryFile(material.customShaderPath);
	ComPtr<ID3D12PipelineState> pipelineState = m_pipelineStateManager.CreateCustomModelPipelineState(
	    pixelShader.data(), pixelShader.size(), useSkinning, useInstancing, blendMode);
	ID3D12PipelineState *result = pipelineState.Get();
	m_customModelPipelineStates.emplace(cacheKey, std::move(pipelineState));
	return result;

}

/// <summary>
/// FullscreenのPSOを初回だけ作り、以降はCacheから返す。
/// </summary>
/// <param name="material">対象Material</param>
/// <param name="decal">MaterialのAlpha / 加算合成で投影するか</param>
/// <param name="hdrTarget">投影のHDR / LDR出力形式</param>
/// <returns>Cacheが所有するPSO</returns>
ComPtr<ID3D12PipelineState> D3D12Renderer::ResolveFullscreenPipelineState(const RuntimeMaterialResource &material,
                                                           bool decal, bool hdrTarget) {

	if (!material.customShader) {

		if (CoreUtilities::ToLowerAscii(material.builtinShader) != "fullscreen") {

			throw std::invalid_argument("全画面効果の準備にはFullscreenまたは独自のPixelShaderが必要です。");

		}
		ComPtr<ID3D12PipelineState> pipeline;
		pipeline = m_pipelineStateManager.GetFullscreenPipelineState();
		return pipeline;

	}
	const std::string key = CoreUtilities::PathToUtf8(material.customShaderPath) +
	                        (decal ? ":decal:" + std::to_string(static_cast<int>(material.material.blendMode)) +
	                                     (hdrTarget ? ":hdr" : ":ldr")
	                               : ":opaque");
	const auto cached = m_customFullscreenPipelineStates.find(key);
	if (cached != m_customFullscreenPipelineStates.end()) {

		return cached->second;

	}
	ComPtr<ID3D12PipelineState> pipeline = m_pipelineStateManager.CreateCustomFullscreenPipelineState(
	    material.customPixelShader.data(), material.customPixelShader.size(), decal && hdrTarget,
	    decal ? material.material.blendMode : BlendMode::Opaque);
	m_customFullscreenPipelineStates.emplace(key, pipeline);
	return pipeline;

}

/// <summary>
/// 全画面効果の一覧を、Materialの今の定数とShaderから作り直す。
/// </summary>
void D3D12Renderer::RebuildPostProcessStack() {

	m_postProcess.clear();
	m_postProcess.reserve(m_postProcessMaterialIds.size());
	for (std::uint64_t materialId : m_postProcessMaterialIds) {

		const RuntimeMaterialResource &material = FindRuntimeMaterial(materialId);
		PostProcessRuntime runtime;
		runtime.constants = material.material.constants;
		runtime.pixelShader = material.customPixelShader;
		runtime.pipelineState = ResolveFullscreenPipelineState(material);
		m_postProcess.push_back(std::move(runtime));

	}

}

/// <summary>
/// Materialが全画面効果に使われていれば、一覧を作り直す。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void D3D12Renderer::RebuildPostProcessIfUsed(std::uint64_t materialId) {

	if (std::find(m_postProcessMaterialIds.begin(), m_postProcessMaterialIds.end(), materialId) !=
	    m_postProcessMaterialIds.end()) {

		RebuildPostProcessStack();

	}

}

/// <summary>
/// Runtime Spriteを検索する。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
/// <returns>検索したRuntime Spriteを返す。</returns>
RuntimeSprite &D3D12Renderer::FindRuntimeSprite(std::uint64_t spriteId) {

	const auto iterator = FindRuntimeEntry(m_runtimeSprites, spriteId, "Sprite");
	return *iterator;

}

/// <summary>
/// GPU Model再構築前にAnimation時刻などRuntime Playback状態を定義Mapへ退避する。
/// </summary>
void D3D12Renderer::CaptureModelRuntimeState() {

	// Animationの経過時間は毎Frame ModelInstance側で進むため、
	// Runtime IDでDefinitionへ戻してからGPU Resourceを破棄する。
	for (const ModelInstance &model : m_modelInstances) {

		auto definitionIterator = std::find_if(m_runtimeModelDefinitions.begin(), m_runtimeModelDefinitions.end(),
		                                       [&model](const RuntimeModelDefinition &definition) {

			                                       return definition.id == model.runtimeId;

		                                       });
		if (definitionIterator != m_runtimeModelDefinitions.end()) {

			definitionIterator->animationPlayback = model.animationPlayback;

		}

	}

}

/// <summary>
/// Modelの一覧が変わっていれば、GPUの頂点・Texture・描画の一覧を作り直す。
/// </summary>
void D3D12Renderer::RebuildModelResourcesIfNeeded() {

	// DirtyでないFrameはGPU待機を発生させず、そのまま描画を継続する。
	if (!m_modelResourcesDirty) {

		return;

	}
	CaptureModelRuntimeState();
	m_cascadedShadowMap.InvalidateStatic();
	WaitForGpu();
	// Modelの非同期Load完了時はModel / Instance用Bufferだけを作り直す。
	// Particle Vertex / Constant BufferはFrame Resourceとして使い続ける。
	UnmapConstantBuffers(false);
	m_modelPhysics.ReleaseModelPhysics();
	m_uploader.BeginBatch();
	CreateMeshBuffers(m_runtimeModelDefinitions);
	CreateDrawItemLists();
	CreateInstanceBuffers();
	CreateConstantBuffer();
	m_uploader.EndBatch();
	// 旧FrameのFenceは完了済みなので、現在のRuntime Resourceから参照されない
	// Path Textureを解放し、SRV Descriptor Slotを次回生成へ再利用する。
	CollectUnusedPathTexturesAfterGpuWait();
	m_modelPhysics.InitializeModelPhysics();
	m_modelResourcesDirty = false;

}

/// <summary>
/// Back BufferのRender Target Viewを作る。
/// </summary>
void D3D12Renderer::CreateRenderTargetViews() {

	D3D12_DESCRIPTOR_HEAP_DESC rtvHeapDesc{};
	rtvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_RTV;
	rtvHeapDesc.NumDescriptors = MaximumFrameBufferCount + 7;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateDescriptorHeap(&rtvHeapDesc, IID_PPV_ARGS(&m_rtvHeap)),
	                            "CreateDescriptorHeap RTV");

	m_rtvDescriptorSize = m_graphics.Device()->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_RTV);

	D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();

	for (UINT i = 0; i < m_frameBufferCount; ++i) {

		CoreUtilities::CheckHResult(m_swapChain->GetBuffer(i, IID_PPV_ARGS(&m_renderTargets[i])),
		                            "SwapChain GetBuffer");

		m_graphics.Device()->CreateRenderTargetView(m_renderTargets[i].Get(), nullptr, rtvHandle);
		rtvHandle.ptr += m_rtvDescriptorSize;

	}

}

/// <summary>
/// 場面を描くHDRの色の描画先を作る。
/// </summary>
void D3D12Renderer::CreateSceneColorTexture() {

	CreateScreenTarget(m_sceneColor, SceneColorRtvIndex, SceneColorSrvIndex,
	                   "CreateCommittedResource SceneColorTexture", SceneColorFormat, { 0.0f, 0.0f, 0.1f, 1.0f });

}

/// <summary>
/// Bloomの抜き出し・横のぼかし・縦のぼかしの描画先を作る。
/// </summary>
void D3D12Renderer::CreateBloomTextures() {

	CreateScreenTarget(m_bloomExtract, BloomExtractRtvIndex, BloomExtractSrvIndex,
	                   "CreateCommittedResource BloomExtractTexture", SceneColorFormat);

	CreateScreenTarget(m_bloomHorizontalBlur, BloomHorizontalBlurRtvIndex, BloomHorizontalBlurSrvIndex,
	                   "CreateCommittedResource BloomHorizontalBlurTexture", SceneColorFormat);

	CreateScreenTarget(m_bloomVerticalBlur, BloomVerticalBlurRtvIndex, BloomVerticalBlurSrvIndex,
	                   "CreateCommittedResource BloomVerticalBlurTexture", SceneColorFormat);

}

/// <summary>
/// 全画面効果を交互に描く2枚の描画先を作る。
/// </summary>
void D3D12Renderer::CreatePostProcessTextures() {

	CreateScreenTarget(m_postProcessFirst, PostProcessFirstRtvIndex, PostProcessFirstSrvIndex,
	                   "CreateCommittedResource PostProcessFirstTexture", ColorBufferFormat);

	CreateScreenTarget(m_postProcessSecond, PostProcessSecondRtvIndex, PostProcessSecondSrvIndex,
	                   "CreateCommittedResource PostProcessSecondTexture", ColorBufferFormat);

}

/// <summary>
/// SceneColorと同じHDR FormatのFog合成先を作る。
/// </summary>
void D3D12Renderer::CreateFogColorTexture() {

	CreateScreenTarget(m_fogColor, FogColorRtvIndex, FogColorSrvIndex,
	                   "CreateCommittedResource FogColorTexture", SceneColorFormat);

}

/// <summary>
/// 全画面効果の一覧を空にする。
/// </summary>
void D3D12Renderer::CreatePostProcessPipelines() {

	m_postProcess.clear();

}

/// <summary>
/// 画面と同じ大きさの描画先Textureを作り、RTVとSRVを決まった位置へ作る。
/// </summary>
/// <param name="target">作った描画先を受け取る組</param>
/// <param name="rtvIndex">RTV Heapの中の位置</param>
/// <param name="srvIndex">SRV Heapの中の位置</param>
/// <param name="createResourceLabel">作成に失敗した時の診断名</param>
/// <param name="format">Textureの形式</param>
/// <param name="clearColor">最適化されたClearの色（RGBA）</param>
void D3D12Renderer::CreateScreenTarget(ScreenTarget &target, UINT rtvIndex, UINT srvIndex, const char *createResourceLabel,
                                       DXGI_FORMAT format, const std::array<float, 4> &clearColor) {

	D3D12_HEAP_PROPERTIES heapProperties{};
	heapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
	heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	heapProperties.CreationNodeMask = 1;
	heapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC resourceDesc{};
	resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
	resourceDesc.Alignment = 0;
	resourceDesc.Width = m_clientWidth;
	resourceDesc.Height = m_clientHeight;
	resourceDesc.DepthOrArraySize = 1;
	resourceDesc.MipLevels = 1;
	resourceDesc.Format = format;
	resourceDesc.SampleDesc.Count = 1;
	resourceDesc.SampleDesc.Quality = 0;
	resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
	resourceDesc.Flags = D3D12_RESOURCE_FLAG_ALLOW_RENDER_TARGET;

	D3D12_CLEAR_VALUE clearValue{};
	clearValue.Format = format;
	for (size_t channel = 0; channel < clearColor.size(); ++channel) {

		clearValue.Color[channel] = clearColor[channel];

	}

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &resourceDesc,
	                                                              D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
	                                                              &clearValue, IID_PPV_ARGS(&target.texture)),
	                            createResourceLabel);

	target.rtv = m_rtvHeap->GetCPUDescriptorHandleForHeapStart();
	target.rtv.ptr += static_cast<SIZE_T>(rtvIndex) * m_rtvDescriptorSize;
	m_graphics.Device()->CreateRenderTargetView(target.texture.Get(), nullptr, target.rtv);

	D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
	srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
	srvDesc.Format = format;
	srvDesc.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
	srvDesc.Texture2D.MipLevels = 1;

	D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	srvCpuHandle.ptr += static_cast<SIZE_T>(srvIndex) * m_srvDescriptorSize;

	target.srv = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	target.srv.ptr += static_cast<UINT64>(srvIndex) * m_srvDescriptorSize;

	m_graphics.Device()->CreateShaderResourceView(target.texture.Get(), &srvDesc, srvCpuHandle);

}

/// <summary>
/// 場面の深度Bufferと、Decalを受ける面の深度の写しを作る。
/// </summary>
void D3D12Renderer::CreateDepthBuffer() {

	// DSVはDepthStencilViewのこと。
	// DepthBufferを描画時に使うためのViewを置くDescriptorHeapを作る。
	D3D12_DESCRIPTOR_HEAP_DESC dsvHeapDesc{};
	dsvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_DSV;
	dsvHeapDesc.NumDescriptors = 1;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateDescriptorHeap(&dsvHeapDesc, IID_PPV_ARGS(&m_dsvHeap)),
	                            "CreateDescriptorHeap DSV");

	// DepthBufferはGPUが深度を書き込むので、Default Heapに作る。
	D3D12_HEAP_PROPERTIES heapProperties{};
	heapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
	heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	heapProperties.CreationNodeMask = 1;
	heapProperties.VisibleNodeMask = 1;

	// DepthBufferは画面サイズと同じ2Dテクスチャとして作る。
	// RenderTargetではなくDepthStencilとして使うので、ALLOW_DEPTH_STENCILを指定する。
	D3D12_RESOURCE_DESC resourceDesc{};
	resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
	resourceDesc.Alignment = 0;
	resourceDesc.Width = m_clientWidth;
	resourceDesc.Height = m_clientHeight;
	resourceDesc.DepthOrArraySize = 1;
	resourceDesc.MipLevels = 1;
	resourceDesc.Format = DXGI_FORMAT_R32_TYPELESS;
	resourceDesc.SampleDesc.Count = 1;
	resourceDesc.SampleDesc.Quality = 0;
	resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
	resourceDesc.Flags = D3D12_RESOURCE_FLAG_ALLOW_DEPTH_STENCIL;

	// DepthBufferをクリアするときの値。
	// 深度は1.0でクリアして、これから描くものが手前なら通るようにする。
	D3D12_CLEAR_VALUE clearValue{};
	clearValue.Format = DepthBufferFormat;
	clearValue.DepthStencil.Depth = 1.0f;
	clearValue.DepthStencil.Stencil = 0;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &resourceDesc, D3D12_RESOURCE_STATE_DEPTH_WRITE,
	                                                              &clearValue, IID_PPV_ARGS(&m_depthBuffer)),
	                            "CreateCommittedResource DepthBuffer");

	// 作成したDepthBufferをDepthStencilとして見るためのViewを作る。
	D3D12_DEPTH_STENCIL_VIEW_DESC dsvDesc{};
	dsvDesc.Format = DepthBufferFormat;
	dsvDesc.ViewDimension = D3D12_DSV_DIMENSION_TEXTURE2D;

	m_graphics.Device()->CreateDepthStencilView(m_depthBuffer.Get(), &dsvDesc,
	                                 m_dsvHeap->GetCPUDescriptorHandleForHeapStart());
	D3D12_SHADER_RESOURCE_VIEW_DESC depthSrv{};
	depthSrv.Format = DXGI_FORMAT_R32_FLOAT;
	depthSrv.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
	depthSrv.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
	depthSrv.Texture2D.MipLevels = 1;
	auto depthCpu = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	depthCpu.ptr += static_cast<SIZE_T>(SceneDepthSrvIndex) * m_srvDescriptorSize;
	m_sceneDepthSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	m_sceneDepthSrvGpuHandle.ptr += static_cast<UINT64>(SceneDepthSrvIndex) * m_srvDescriptorSize;
	m_graphics.Device()->CreateShaderResourceView(m_depthBuffer.Get(), &depthSrv, depthCpu);
	// 後描画の投影が人物へ付かないよう、受信面の深度だけを同じ精度で保存する。
	resourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;
	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &resourceDesc,
	                                                              D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
	                                                              nullptr, IID_PPV_ARGS(&m_decalReceiverDepth)),
	                            "Create decal receiver depth");
	auto receiverCpu = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	receiverCpu.ptr += static_cast<SIZE_T>(DecalReceiverDepthSrvIndex) * m_srvDescriptorSize;
	m_decalReceiverDepthSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	m_decalReceiverDepthSrvGpuHandle.ptr += static_cast<UINT64>(DecalReceiverDepthSrvIndex) * m_srvDescriptorSize;
	m_graphics.Device()->CreateShaderResourceView(m_decalReceiverDepth.Get(), &depthSrv, receiverCpu);

}

/// <summary>
/// Back BufferごとのCommand Allocatorと、描画のCommand List・転送の準備を作る。
/// </summary>
void D3D12Renderer::CreateCommandObjects() {

	for (FrameContext &frameContext : m_frameContexts) {

		CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommandAllocator(D3D12_COMMAND_LIST_TYPE_DIRECT,
		                                                             IID_PPV_ARGS(&frameContext.commandAllocator)),
		                            "CreateCommandAllocator");

	}

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommandList(0, D3D12_COMMAND_LIST_TYPE_DIRECT,
	                                                        m_frameContexts[m_frameIndex].commandAllocator.Get(),
	                                                        nullptr, IID_PPV_ARGS(&m_commandList)),
	                            "CreateCommandList");

	CoreUtilities::CheckHResult(m_commandList->Close(), "CommandList Close");

	m_uploader.Create(m_graphics.Device(), m_graphics.Queue(), m_gpuFence);

}

/// <summary>
/// GPUの完了を待つFenceを作る。
/// </summary>
void D3D12Renderer::CreateFence() {

	m_gpuFence.Initialize(m_graphics.Device(), m_graphics.Queue(), *m_windowSystem);

}

/// <summary>
/// Shaderが読むTextureのViewのHeapを作る。
/// </summary>
void D3D12Renderer::CreateTextureDescriptorHeap() {

	D3D12_DESCRIPTOR_HEAP_DESC srvHeapDesc{};
	srvHeapDesc.Type = D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV;
	srvHeapDesc.NumDescriptors = MaxTextureCount;
	srvHeapDesc.Flags = D3D12_DESCRIPTOR_HEAP_FLAG_SHADER_VISIBLE;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateDescriptorHeap(&srvHeapDesc, IID_PPV_ARGS(&m_srvHeap)),
	                            "CreateDescriptorHeap SRV");

	m_srvDescriptorSize = m_graphics.Device()->GetDescriptorHandleIncrementSize(D3D12_DESCRIPTOR_HEAP_TYPE_CBV_SRV_UAV);

}

/// <summary>
/// 影の3段のMapと、それを読むViewを作る。
/// </summary>
void D3D12Renderer::CreateShadowMap() {

	auto srv = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	srv.ptr += static_cast<SIZE_T>(ShadowMapSrvIndex) * m_srvDescriptorSize;
	m_shadowMapSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	m_shadowMapSrvGpuHandle.ptr += static_cast<UINT64>(ShadowMapSrvIndex) * m_srvDescriptorSize;
	m_cascadedShadowMap.Initialize(m_graphics.Device(), m_shadowMapSize, srv);

}

/// <summary>
/// Texture Descriptor Indexを未使用Poolから確保する。
/// </summary>
/// <returns>確保したTexture Descriptor Indexを返す。</returns>
UINT D3D12Renderer::AllocateTextureDescriptorIndex() {

	if (const std::optional<UINT> textureIndex = m_textureSlots.TryAllocate(DecalReceiverDepthSrvIndex)) {

		return *textureIndex;

	}

	// 通常のSprite/Font生成中ならGPU完了を待って未参照Path Textureを回収する。
	// Model Resource Upload Batch中はRebuild開始時に既に回収済みなので、ここでQueueを待たない。
	if (!m_uploader.IsBatchActive()) {

		WaitForGpu();
		CollectUnusedPathTexturesAfterGpuWait();
		if (const std::optional<UINT> textureIndex = m_textureSlots.TryAllocate(DecalReceiverDepthSrvIndex)) {

			return *textureIndex;

		}

	}

	throw std::runtime_error("テクスチャのディスクリプターヒープがいっぱいです。");

}

/// <summary>
/// Textureの番号を空きへ戻す。既定の白・黒・平らな法線は戻さない。
/// </summary>
/// <param name="textureIndex">Textureの番号（SRV Heapの位置）</param>
void D3D12Renderer::ReleaseTextureDescriptorIndex(UINT textureIndex) {

	if (textureIndex == m_whiteTextureIndex || textureIndex == m_blackTextureIndex ||
	    textureIndex == m_flatNormalTextureIndex) {

		return;

	}

	// 呼出し側はFence完了後だけここへ到達するため、ResourceをResetして同じSRV Slotを再利用できる。
	m_textureSlots.Release(textureIndex);

}

/// <summary>
/// GPUを待った後に、どこからも使われていないPathのTextureを捨てる。
/// </summary>
void D3D12Renderer::CollectUnusedPathTexturesAfterGpuWait() {

	// Model再構築で確定したPathに加え、Model外で生存しているRuntime Resourceの参照を収集する。
	std::unordered_set<std::wstring> liveTextureKeys = m_modelTextureCacheKeys;
	if (!m_skyboxTextureCacheKey.empty()) {

		liveTextureKeys.insert(m_skyboxTextureCacheKey);

	}
	for (const RuntimeSprite &sprite : m_runtimeSprites) {

		if (!sprite.textureCacheKey.empty()) {

			liveTextureKeys.insert(sprite.textureCacheKey);

		}

	}
	for (const auto &particleTexture : m_particleTextureIndices) {

		liveTextureKeys.insert(particleTexture.first);

	}
	const auto includeMaterialPath = [&liveTextureKeys](const std::filesystem::path &path) {

		if (!path.empty()) {

			liveTextureKeys.insert(NormalizeTextureCacheKey(path));

		}

	};
	for (const RuntimeMaterialResource &runtimeMaterial : m_runtimeMaterials) {

		includeMaterialPath(runtimeMaterial.material.baseTexturePath);
		includeMaterialPath(runtimeMaterial.material.shadowTexturePath);
		includeMaterialPath(runtimeMaterial.material.specularTexturePath);
		includeMaterialPath(runtimeMaterial.material.emissionTexturePath);
		includeMaterialPath(runtimeMaterial.material.normalTexturePath);

	}

	// Cache Entryを消す前にDescriptor Slotを解放し、次のTexture生成で同じIndexを使えるようにする。
	for (const UINT textureIndex : m_textureSlots.TakeUnreferencedPaths(liveTextureKeys)) {

		ReleaseTextureDescriptorIndex(textureIndex);

	}

}

/// <summary>
/// PathのTextureを作る。同じPathは作り直さず同じ番号を返す。
/// </summary>
/// <param name="path">対象ResourceのPath</param>
/// <returns>生成したTexture From Fileを返す。</returns>
UINT D3D12Renderer::CreateTextureFromFile(const std::filesystem::path &path) {

	const std::wstring cacheKey = NormalizeTextureCacheKey(path);
	if (const std::optional<UINT> cachedTexture = m_textureSlots.FindPath(cacheKey)) {

		return *cachedTexture;

	}

	// WorkerでDecode済みならCPU Decodeを繰り返さず、GPU Resourceだけ初回生成する。
	if (const std::shared_ptr<const ImageData> preparedImage =
	        m_preparedAssets == nullptr ? nullptr : m_preparedAssets->FindImage(path)) {

		const UINT textureIndex = CreateTextureFromImage(*preparedImage);
		m_textureSlots.AddPath(cacheKey, textureIndex);
		return textureIndex;

	}

	const bool finishUploadBatch = !m_uploader.IsBatchActive();
	if (finishUploadBatch) {

		m_uploader.BeginBatch();

	}

	const auto infoStartTime = std::chrono::steady_clock::now();
	const ImageFileInfo imageInfo = ImageLoader::ReadImageFileInfo(path);
	m_textureDecodeTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - infoStartTime).count();

	const auto prepareStartTime = std::chrono::steady_clock::now();
	PreparedTextureUpload preparedUpload = PrepareTextureUpload(imageInfo.width, imageInfo.height);
	m_textureResourceTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - prepareStartTime).count();

	const auto decodeStartTime = std::chrono::steady_clock::now();
	try {

		ImageLoader::DecodeImageFile(path, imageInfo, preparedUpload.layout.Footprint.RowPitch,
		                             static_cast<size_t>(preparedUpload.uploadBufferSize),
		                             preparedUpload.mappedData);

	} catch (...) {

		UnmapPreparedTextureUpload(preparedUpload);
		throw;

	}
	m_textureDecodeTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - decodeStartTime).count();

	const auto finishStartTime = std::chrono::steady_clock::now();
	UnmapPreparedTextureUpload(preparedUpload);
	const UINT textureIndex = RecordPreparedTextureUpload(std::move(preparedUpload));
	m_textureResourceTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - finishStartTime).count();

	if (finishUploadBatch) {

		m_uploader.EndBatch();

	}

	m_textureSlots.AddPath(cacheKey, textureIndex);
	return textureIndex;

}

/// <summary>
/// Textureの無いMaterialが使う1画素の白を作る。
/// </summary>
/// <returns>生成したWhite Textureを返す。</returns>
UINT D3D12Renderer::CreateWhiteTexture() {

	ImageData image;
	image.width = 1;
	image.height = 1;
	image.pixels = {255, 255, 255, 255};

	return CreateTextureFromImage(image);

}

/// <summary>
/// 発光の無いMaterialが使う1画素の黒を作る。
/// </summary>
/// <returns>生成したBlack Textureを返す。</returns>
UINT D3D12Renderer::CreateBlackTexture() {

	ImageData image;
	image.width = 1;
	image.height = 1;
	image.pixels = {0, 0, 0, 255};

	return CreateTextureFromImage(image);

}

/// <summary>
/// 法線Mapの無いMaterialが使う平らな法線の1画素を作る。
/// </summary>
/// <returns>生成したFlat Normal Textureを返す。</returns>
UINT D3D12Renderer::CreateFlatNormalTexture() {

	ImageData image;
	image.width = 1;
	image.height = 1;
	image.pixels = {128, 128, 255, 255};

	return CreateTextureFromImage(image);

}

/// <summary>
/// 復号済みの画像（RGBA8）からGPUのTextureを作る。File経由と同じ準備・記録の手順を使い、転送元の行の間隔だけ合わせて写す。
/// 一括の転送の外から呼ばれた場合は、この呼出しの中で転送を完了させる。
/// </summary>
/// <param name="image">GPU Upload対象のDecode済みImage</param>
/// <returns>登録したTextureのDescriptor Index</returns>
UINT D3D12Renderer::CreateTextureFromImage(const ImageData &image) {

	const auto textureResourceStartTime = std::chrono::steady_clock::now();
	const bool finishUploadBatch = !m_uploader.IsBatchActive();
	if (finishUploadBatch) {

		m_uploader.BeginBatch();

	}
	PreparedTextureUpload preparedUpload = PrepareTextureUpload(image.width, image.height);
	const size_t sourceRowPitch = static_cast<size_t>(image.width) * 4;
	for (UINT y = 0; y < preparedUpload.rowCount; ++y) {

		std::memcpy(preparedUpload.mappedData + static_cast<size_t>(preparedUpload.layout.Footprint.RowPitch) * y,
		            image.pixels.data() + sourceRowPitch * y, sourceRowPitch);

	}
	UnmapPreparedTextureUpload(preparedUpload);
	const UINT textureIndex = RecordPreparedTextureUpload(std::move(preparedUpload));
	m_textureResourceTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - textureResourceStartTime).count();
	if (finishUploadBatch) {

		m_uploader.EndBatch();

	}
	return textureIndex;

}

/// <summary>
/// Texture Uploadを事前準備する。
/// </summary>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
/// <returns>準備したTexture Uploadを返す。</returns>
PreparedTextureUpload D3D12Renderer::PrepareTextureUpload(UINT width, UINT height) {

	if (width == 0 || height == 0) {

		throw std::runtime_error("テクスチャの大きさが0です。");

	}

	PreparedTextureUpload preparedUpload;

	D3D12_HEAP_PROPERTIES defaultHeapProperties{};
	defaultHeapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
	defaultHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	defaultHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	defaultHeapProperties.CreationNodeMask = 1;
	defaultHeapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC textureDesc{};
	textureDesc.Dimension = D3D12_RESOURCE_DIMENSION_TEXTURE2D;
	textureDesc.Alignment = 0;
	textureDesc.Width = width;
	textureDesc.Height = height;
	textureDesc.DepthOrArraySize = 1;
	textureDesc.MipLevels = 1;
	textureDesc.Format = ColorBufferFormat;
	textureDesc.SampleDesc.Count = 1;
	textureDesc.SampleDesc.Quality = 0;
	textureDesc.Layout = D3D12_TEXTURE_LAYOUT_UNKNOWN;
	textureDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&defaultHeapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &textureDesc, D3D12_RESOURCE_STATE_COPY_DEST,
	                                                              nullptr,
	                                                              IID_PPV_ARGS(&preparedUpload.texture.resource)),
	                            "CreateCommittedResource Texture");

	UINT64 rowSizeInBytes = 0;
	m_graphics.Device()->GetCopyableFootprints(&textureDesc, 0, 1, 0, &preparedUpload.layout, &preparedUpload.rowCount,
	                                &rowSizeInBytes, &preparedUpload.uploadBufferSize);
	if (preparedUpload.uploadBufferSize > std::numeric_limits<UINT>::max()) {

		throw std::runtime_error("テクスチャのアップロード用バッファがWICの容量を超えています。");

	}

	D3D12_HEAP_PROPERTIES uploadHeapProperties{};
	uploadHeapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
	uploadHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	uploadHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	uploadHeapProperties.CreationNodeMask = 1;
	uploadHeapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC uploadDesc{};
	uploadDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
	uploadDesc.Alignment = 0;
	uploadDesc.Width = preparedUpload.uploadBufferSize;
	uploadDesc.Height = 1;
	uploadDesc.DepthOrArraySize = 1;
	uploadDesc.MipLevels = 1;
	uploadDesc.Format = DXGI_FORMAT_UNKNOWN;
	uploadDesc.SampleDesc.Count = 1;
	uploadDesc.SampleDesc.Quality = 0;
	uploadDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
	uploadDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&uploadHeapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &uploadDesc, D3D12_RESOURCE_STATE_GENERIC_READ,
	                                                              nullptr,
	                                                              IID_PPV_ARGS(&preparedUpload.uploadResource)),
	                            "CreateCommittedResource TextureUpload");

	void *mappedData = nullptr;
	const D3D12_RANGE readRange{0, 0};
	CoreUtilities::CheckHResult(preparedUpload.uploadResource->Map(0, &readRange, &mappedData),
	                            "TextureUpload Map");
	preparedUpload.mappedData = static_cast<std::uint8_t *>(mappedData) + preparedUpload.layout.Offset;
	return preparedUpload;

}

/// <summary>
/// Prepared Texture UploadのMapped BufferをUnmapしてCPU Pointerを無効化する。
/// </summary>
/// <param name="preparedUpload">GPU Copyに必要なUpload Resourceと最終State</param>
void D3D12Renderer::UnmapPreparedTextureUpload(PreparedTextureUpload &preparedUpload) {

	if (preparedUpload.uploadResource == nullptr || preparedUpload.mappedData == nullptr) {

		return;

	}

	const SIZE_T writtenStart = static_cast<SIZE_T>(preparedUpload.layout.Offset);
	const SIZE_T writtenEnd = static_cast<SIZE_T>(preparedUpload.uploadBufferSize);
	const D3D12_RANGE writtenRange{writtenStart, writtenEnd};
	preparedUpload.uploadResource->Unmap(0, &writtenRange);
	preparedUpload.mappedData = nullptr;

}

/// <summary>
/// Prepared Image DataからTexture ResourceとCopy CommandをUpload Contextへ記録する。
/// </summary>
/// <param name="preparedUpload">GPU Copyに必要なUpload Resourceと最終State</param>
/// <returns>登録したTextureのDescriptor Indexを返す。</returns>
UINT D3D12Renderer::RecordPreparedTextureUpload(PreparedTextureUpload &&preparedUpload) {

	// 並列Decode済みUploadでも通常Textureと同じFree Slotを使用する。
	const UINT textureIndex = AllocateTextureDescriptorIndex();

	ID3D12GraphicsCommandList *uploadCommandList = m_uploader.CommandList();

	D3D12_TEXTURE_COPY_LOCATION sourceLocation{};
	sourceLocation.pResource = preparedUpload.uploadResource.Get();
	sourceLocation.Type = D3D12_TEXTURE_COPY_TYPE_PLACED_FOOTPRINT;
	sourceLocation.PlacedFootprint = preparedUpload.layout;

	D3D12_TEXTURE_COPY_LOCATION destinationLocation{};
	destinationLocation.pResource = preparedUpload.texture.resource.Get();
	destinationLocation.Type = D3D12_TEXTURE_COPY_TYPE_SUBRESOURCE_INDEX;
	destinationLocation.SubresourceIndex = 0;

	uploadCommandList->CopyTextureRegion(&destinationLocation, 0, 0, 0, &sourceLocation, nullptr);

	D3D12_RESOURCE_BARRIER barrier{};
	barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
	barrier.Transition.pResource = preparedUpload.texture.resource.Get();
	barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
	barrier.Transition.StateBefore = D3D12_RESOURCE_STATE_COPY_DEST;
	barrier.Transition.StateAfter = D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE;
	uploadCommandList->ResourceBarrier(1, &barrier);
	m_uploader.Keep(preparedUpload.uploadResource);

	D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
	srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
	srvDesc.Format = ColorBufferFormat;
	srvDesc.ViewDimension = D3D12_SRV_DIMENSION_TEXTURE2D;
	srvDesc.Texture2D.MipLevels = 1;

	D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	srvCpuHandle.ptr += static_cast<SIZE_T>(textureIndex) * m_srvDescriptorSize;

	preparedUpload.texture.srvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	preparedUpload.texture.srvGpuHandle.ptr += static_cast<UINT64>(textureIndex) * m_srvDescriptorSize;

	m_graphics.Device()->CreateShaderResourceView(preparedUpload.texture.resource.Get(), &srvDesc, srvCpuHandle);
	m_textureSlots.Store(textureIndex, std::move(preparedUpload.texture));
	return textureIndex;

}

namespace {

/// <summary>
/// Modelの頂点の入力（位置・色・法線・接線・UV）を作る。SkinningならBoneの番号とWeight、InstancingならWorld行列を後ろへ足す。
/// 並び順は頂点Shaderの入力の宣言と一致させる。
/// </summary>
/// <param name="skinned">Boneで変形する頂点ならtrue</param>
/// <param name="instanced">Instanceごとの行列を2本目のBufferから読むならtrue</param>
/// <returns>頂点の入力の並び</returns>
std::vector<D3D12_INPUT_ELEMENT_DESC> CreateModelInputElements(bool skinned, bool instanced) {

	std::vector<D3D12_INPUT_ELEMENT_DESC> elements = {
	    {"POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, position)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	    {"COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, color)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	    {"NORMAL", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, normal)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	    {"TANGENT", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, tangent)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	    {"TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(Vertex, texcoord)),
	     D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0}};
	if (skinned) {

		elements.push_back({"BONEINDICES", 0, DXGI_FORMAT_R32G32B32A32_UINT, 0,
		                    static_cast<UINT>(offsetof(Vertex, boneIndices)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA,
		                    0});
		elements.push_back({"BONEWEIGHTS", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0,
		                    static_cast<UINT>(offsetof(Vertex, boneWeights)), D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA,
		                    0});

	}
	// World行列は4行に分けて、Instanceごとに1つ進む入力として渡す。
	if (instanced) {

		for (UINT row = 0; row < 4; ++row) {

			elements.push_back({"INSTANCEWORLD", row, DXGI_FORMAT_R32G32B32A32_FLOAT, 1,
			                    static_cast<UINT>(offsetof(InstanceData, world) + sizeof(float) * 4 * row),
			                    D3D12_INPUT_CLASSIFICATION_PER_INSTANCE_DATA, 1});

		}

	}
	return elements;

}

/// <summary>
/// Particleの頂点の入力（位置・色・UV）を作る。
/// </summary>
/// <returns>頂点の入力の並び</returns>
std::vector<D3D12_INPUT_ELEMENT_DESC> CreateParticleInputElements() {

	return {{"POSITION", 0, DXGI_FORMAT_R32G32B32_FLOAT, 0, static_cast<UINT>(offsetof(ParticleVertex, position)),
	         D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	        {"COLOR", 0, DXGI_FORMAT_R32G32B32A32_FLOAT, 0, static_cast<UINT>(offsetof(ParticleVertex, color)),
	         D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0},
	        {"TEXCOORD", 0, DXGI_FORMAT_R32G32_FLOAT, 0, static_cast<UINT>(offsetof(ParticleVertex, texcoord)),
	         D3D12_INPUT_CLASSIFICATION_PER_VERTEX_DATA, 0}};

}

/// <summary>
/// t0からt6のTextureを1つずつ受け取る範囲を作る。
/// </summary>
/// <returns>Shaderの番号順のTextureの範囲</returns>
std::array<D3D12_DESCRIPTOR_RANGE, 7> CreateModelTextureRanges() {

	std::array<D3D12_DESCRIPTOR_RANGE, 7> ranges{};
	for (UINT rangeIndex = 0; rangeIndex < ranges.size(); ++rangeIndex) {

		ranges[rangeIndex].RangeType = D3D12_DESCRIPTOR_RANGE_TYPE_SRV;
		ranges[rangeIndex].NumDescriptors = 1;
		ranges[rangeIndex].BaseShaderRegister = rangeIndex;
		ranges[rangeIndex].RegisterSpace = 0;
		ranges[rangeIndex].OffsetInDescriptorsFromTableStart = D3D12_DESCRIPTOR_RANGE_OFFSET_APPEND;

	}
	return ranges;

}

/// <summary>
/// Modelの描画でShaderへ渡す定数とTextureの受け口（b0からb6、t0からt6）を作る。
/// </summary>
/// <param name="textureRanges">Textureの範囲。戻り値が指すので、Root Signatureを作り終えるまで生かす</param>
/// <returns>Root Parameterの番号順の受け口</returns>
std::array<D3D12_ROOT_PARAMETER, 14>
CreateModelRootParameters(const std::array<D3D12_DESCRIPTOR_RANGE, 7> &textureRanges) {

	std::array<D3D12_ROOT_PARAMETER, 14> rootParameters{};
	rootParameters[0].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
	rootParameters[0].Descriptor.ShaderRegister = 0;
	rootParameters[0].Descriptor.RegisterSpace = 0;
	rootParameters[0].ShaderVisibility = D3D12_SHADER_VISIBILITY_ALL;

	// PixelShaderへBase Texture用のSRVを渡す。
	rootParameters[1].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[1].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[1].DescriptorTable.pDescriptorRanges = &textureRanges[0];
	rootParameters[1].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// PixelShaderへShadow Texture用のSRVを渡す。
	rootParameters[2].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[2].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[2].DescriptorTable.pDescriptorRanges = &textureRanges[1];
	rootParameters[2].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// PixelShaderへSpecular Texture用のSRVを渡す。
	rootParameters[3].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[3].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[3].DescriptorTable.pDescriptorRanges = &textureRanges[2];
	rootParameters[3].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// PixelShaderへEmission Texture用のSRVを渡す。
	rootParameters[4].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[4].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[4].DescriptorTable.pDescriptorRanges = &textureRanges[3];
	rootParameters[4].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// PixelShaderへNormal Texture用のSRVを渡す。
	rootParameters[5].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[5].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[5].DescriptorTable.pDescriptorRanges = &textureRanges[4];
	rootParameters[5].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// PixelShaderへShadowMap用のSRVを渡す。
	rootParameters[6].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[6].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[6].DescriptorTable.pDescriptorRanges = &textureRanges[5];
	rootParameters[6].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// PixelShaderへMaterialの色や光沢パラメータを渡す。
	rootParameters[7].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
	rootParameters[7].Descriptor.ShaderRegister = 1;
	rootParameters[7].Descriptor.RegisterSpace = 0;
	rootParameters[7].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// VertexShaderへSkinning用のBone Matrix Paletteを渡す。
	rootParameters[8].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
	rootParameters[8].Descriptor.ShaderRegister = 2;
	rootParameters[8].Descriptor.RegisterSpace = 0;
	rootParameters[8].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;

	// VertexShaderへMorph Targetの頂点差分を渡す。
	rootParameters[9].ParameterType = D3D12_ROOT_PARAMETER_TYPE_DESCRIPTOR_TABLE;
	rootParameters[9].DescriptorTable.NumDescriptorRanges = 1;
	rootParameters[9].DescriptorTable.pDescriptorRanges = &textureRanges[6];
	rootParameters[9].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;

	// VertexShaderへ選択中のMorph TargetとWeightを渡す。
	rootParameters[10].ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS;
	rootParameters[10].Constants.ShaderRegister = 3;
	rootParameters[10].Constants.RegisterSpace = 0;
	rootParameters[10].Constants.Num32BitValues = static_cast<UINT>(sizeof(MorphConstants) / sizeof(UINT));
	rootParameters[10].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;
	// 投影とMaterialを同じPSで使えるよう、投影定数だけをb4へ分ける。
	rootParameters[11].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
	rootParameters[11].Descriptor.ShaderRegister = 4;
	rootParameters[11].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	// 全Draw共通の投影はb5、影を描く段番号だけはVertex用b6へ渡す。
	rootParameters[12].ParameterType = D3D12_ROOT_PARAMETER_TYPE_CBV;
	rootParameters[12].Descriptor.ShaderRegister = 5;
	rootParameters[12].ShaderVisibility = D3D12_SHADER_VISIBILITY_ALL;
	rootParameters[13].ParameterType = D3D12_ROOT_PARAMETER_TYPE_32BIT_CONSTANTS;
	rootParameters[13].Constants.ShaderRegister = 6;
	rootParameters[13].Constants.Num32BitValues = 1;
	rootParameters[13].ShaderVisibility = D3D12_SHADER_VISIBILITY_VERTEX;
	return rootParameters;

}

/// <summary>
/// Modelの描画に使うSampler（s0：点・繰り返し、s1：点・端で止める、s2：線形・端で止める、s3：影の比較）を作る。
/// </summary>
/// <returns>Shaderの番号順のSampler</returns>
std::array<D3D12_STATIC_SAMPLER_DESC, 4> CreateModelSamplers() {

	std::array<D3D12_STATIC_SAMPLER_DESC, 4> samplerDescs{};
	samplerDescs[0].Filter = D3D12_FILTER_MIN_MAG_MIP_POINT;
	samplerDescs[0].AddressU = D3D12_TEXTURE_ADDRESS_MODE_WRAP;
	samplerDescs[0].AddressV = D3D12_TEXTURE_ADDRESS_MODE_WRAP;
	samplerDescs[0].AddressW = D3D12_TEXTURE_ADDRESS_MODE_WRAP;
	samplerDescs[0].MipLODBias = 0.0f;
	samplerDescs[0].MaxAnisotropy = 1;
	samplerDescs[0].ComparisonFunc = D3D12_COMPARISON_FUNC_ALWAYS;
	samplerDescs[0].BorderColor = D3D12_STATIC_BORDER_COLOR_OPAQUE_WHITE;
	samplerDescs[0].MinLOD = 0.0f;
	samplerDescs[0].MaxLOD = D3D12_FLOAT32_MAX;
	samplerDescs[0].ShaderRegister = 0;
	samplerDescs[0].RegisterSpace = 0;
	samplerDescs[0].ShaderVisibility = D3D12_SHADER_VISIBILITY_PIXEL;

	samplerDescs[1] = samplerDescs[0];
	samplerDescs[1].AddressU = D3D12_TEXTURE_ADDRESS_MODE_CLAMP;
	samplerDescs[1].AddressV = D3D12_TEXTURE_ADDRESS_MODE_CLAMP;
	samplerDescs[1].AddressW = D3D12_TEXTURE_ADDRESS_MODE_CLAMP;
	samplerDescs[1].ShaderRegister = 1;

	samplerDescs[2] = samplerDescs[1];
	samplerDescs[2].Filter = D3D12_FILTER_MIN_MAG_MIP_LINEAR;
	samplerDescs[2].ShaderRegister = 2;
	samplerDescs[3] = samplerDescs[1];
	samplerDescs[3].Filter = D3D12_FILTER_COMPARISON_MIN_MAG_LINEAR_MIP_POINT;
	samplerDescs[3].ComparisonFunc = D3D12_COMPARISON_FUNC_LESS_EQUAL;
	samplerDescs[3].ShaderRegister = 3;
	return samplerDescs;

}

#ifdef _DEBUG
/// <summary>
/// Debug Layerが最後に記録したMessageを返す。記録が無ければ空文字を返す。
/// </summary>
/// <param name="device">Messageを記録したDevice</param>
/// <returns>最後のMessage</returns>
std::string GetLastInfoQueueMessage(ID3D12Device *device) {

	ComPtr<ID3D12InfoQueue> infoQueue;
	if (FAILED(device->QueryInterface(IID_PPV_ARGS(&infoQueue)))) {

		return {};

	}
	const UINT64 messageCount = infoQueue->GetNumStoredMessages();
	SIZE_T messageLength = 0;
	if (messageCount == 0 || FAILED(infoQueue->GetMessage(messageCount - 1, nullptr, &messageLength))) {

		return {};

	}
	std::vector<std::uint8_t> messageData(messageLength);
	D3D12_MESSAGE *message = reinterpret_cast<D3D12_MESSAGE *>(messageData.data());
	if (FAILED(infoQueue->GetMessage(messageCount - 1, message, &messageLength))) {

		return {};

	}
	return message->pDescription;

}
#endif

/// <summary>
/// 0からcount-1までの番号でtaskを別Threadで同時に実行し、全Threadの終了を待つ。
/// どれかが例外を投げた場合は、全Threadを待ってから、番号の小さい方の例外を投げ直す。
/// </summary>
/// <param name="count">実行する数</param>
/// <param name="task">番号を受け取る処理。異なる番号の処理は同じ物へ書き込まない</param>
void RunInParallel(size_t count, const std::function<void(size_t)> &task) {

	std::vector<std::exception_ptr> exceptions(count);
	std::vector<std::thread> threads;
	threads.reserve(count);
	const auto joinAll = [&threads]() {

		for (std::thread &thread : threads) {

			thread.join();

		}

	};
	try {

		for (size_t index = 0; index < count; ++index) {

			threads.emplace_back([&task, &exceptions, index]() {

				try {

					task(index);

				} catch (...) {

					exceptions[index] = std::current_exception();

				}

			});

		}

	} catch (...) {

		joinAll();
		throw;

	}
	joinAll();
	for (const std::exception_ptr &exception : exceptions) {

		if (exception) {

			std::rethrow_exception(exception);

		}

	}

}

/// <summary>
/// 先頭からcount個のBufferのうち、書き込みのために開いている物だけを閉じ、開いた先の記録を消す。
/// </summary>
/// <param name="buffers">BufferのResourceの並び</param>
/// <param name="mappedData">Bufferごとの開いた先。閉じた物はnullptrにする</param>
/// <param name="count">対象の数</param>
template <class Buffers, class MappedData> void UnmapOpenBuffers(Buffers &buffers, MappedData &mappedData, size_t count) {

	for (size_t index = 0; index < count; ++index) {

		if (buffers[index] != nullptr && mappedData[index] != nullptr) {

			buffers[index]->Unmap(0, nullptr);
			mappedData[index] = nullptr;

		}

	}

}

} // namespace

/// <summary>
/// Modelを描く準備として、Shaderを読み、Root Signatureと全Pipeline Stateを作り、描画範囲を画面全体にする。
/// </summary>
void D3D12Renderer::CreateMeshPipeline() {

	LoadBuiltinShaders();
	CreateModelRootSignature();

	// Pipeline Stateの管理側が入力の並びを複製するので、Initializeの間だけ生かせばよい。
	const std::vector<D3D12_INPUT_ELEMENT_DESC> inputElements = CreateModelInputElements(false, false);
	const std::vector<D3D12_INPUT_ELEMENT_DESC> instancedInputElements = CreateModelInputElements(false, true);
	const std::vector<D3D12_INPUT_ELEMENT_DESC> skinnedInputElements = CreateModelInputElements(true, false);
	const std::vector<D3D12_INPUT_ELEMENT_DESC> skinnedInstancedInputElements = CreateModelInputElements(true, true);
	const std::vector<D3D12_INPUT_ELEMENT_DESC> particleInputElements = CreateParticleInputElements();
	PipelineStateManager::BuildSettings pipelineSettings = CreatePipelineBuildSettings();
	pipelineSettings.inputElements = inputElements.data();
	pipelineSettings.inputElementCount = static_cast<UINT>(inputElements.size());
	pipelineSettings.instancedInputElements = instancedInputElements.data();
	pipelineSettings.instancedInputElementCount = static_cast<UINT>(instancedInputElements.size());
	pipelineSettings.skinnedInputElements = skinnedInputElements.data();
	pipelineSettings.skinnedInputElementCount = static_cast<UINT>(skinnedInputElements.size());
	pipelineSettings.skinnedInstancedInputElements = skinnedInstancedInputElements.data();
	pipelineSettings.skinnedInstancedInputElementCount = static_cast<UINT>(skinnedInstancedInputElements.size());
	pipelineSettings.particleInputElements = particleInputElements.data();
	pipelineSettings.particleInputElementCount = static_cast<UINT>(particleInputElements.size());
	m_pipelineStateManager.Initialize(m_graphics.Device(), pipelineSettings);
	ResetViewportToClient();

}

/// <summary>
/// ビルド時に作ったBuiltin ShaderのCSOをPackから読む。
/// </summary>
void D3D12Renderer::LoadBuiltinShaders() {

	m_vertexShader = FileLoader::LoadBinaryFile(L"Shaders/VertexShader.cso");
	m_instancedVertexShader = FileLoader::LoadBinaryFile(L"Shaders/InstancedVertexShader.cso");
	m_skinnedVertexShader = FileLoader::LoadBinaryFile(L"Shaders/SkinnedVertexShader.cso");
	m_skinnedInstancedVertexShader = FileLoader::LoadBinaryFile(L"Shaders/SkinnedInstancedVertexShader.cso");
	m_shadowVertexShader = FileLoader::LoadBinaryFile(L"Shaders/ShadowVertexShader.cso");
	m_shadowPixelShader = FileLoader::LoadBinaryFile(L"Shaders/ShadowPixelShader.cso");
	m_instancedShadowVertexShader = FileLoader::LoadBinaryFile(L"Shaders/InstancedShadowVertexShader.cso");
	m_skinnedShadowVertexShader = FileLoader::LoadBinaryFile(L"Shaders/SkinnedShadowVertexShader.cso");
	m_skinnedInstancedShadowVertexShader =
	    FileLoader::LoadBinaryFile(L"Shaders/SkinnedInstancedShadowVertexShader.cso");
	m_fullscreenVertexShader = FileLoader::LoadBinaryFile(L"Shaders/FullscreenVertexShader.cso");
	m_phongPixelShader = FileLoader::LoadBinaryFile(L"Shaders/PhongPixelShader.cso");
	m_normalPixelShader = FileLoader::LoadBinaryFile(L"Shaders/NormalPixelShader.cso");
	m_fullscreenPixelShader = FileLoader::LoadBinaryFile(L"Shaders/FullscreenPixelShader.cso");
	m_particleVertexShader = FileLoader::LoadBinaryFile(L"Shaders/ParticleVertexShader.cso");
	m_particlePixelShader = FileLoader::LoadBinaryFile(L"Shaders/ParticlePixelShader.cso");
	m_bloomExtractPixelShader = FileLoader::LoadBinaryFile(L"Shaders/BloomExtractPixelShader.cso");
	m_bloomBlurPixelShader = FileLoader::LoadBinaryFile(L"Shaders/BloomBlurPixelShader.cso");
	m_bloomCompositePixelShader = FileLoader::LoadBinaryFile(L"Shaders/BloomCompositePixelShader.cso");

}

/// <summary>
/// Modelの描画に使うRoot Signatureを作る。シリアライズに失敗した場合はDirectXの説明文を例外にする。
/// </summary>
void D3D12Renderer::CreateModelRootSignature() {

	const std::array<D3D12_DESCRIPTOR_RANGE, 7> textureRanges = CreateModelTextureRanges();
	const std::array<D3D12_ROOT_PARAMETER, 14> rootParameters = CreateModelRootParameters(textureRanges);
	const std::array<D3D12_STATIC_SAMPLER_DESC, 4> samplerDescs = CreateModelSamplers();
	D3D12_ROOT_SIGNATURE_DESC rootSignatureDesc{};
	rootSignatureDesc.NumParameters = static_cast<UINT>(rootParameters.size());
	rootSignatureDesc.pParameters = rootParameters.data();
	rootSignatureDesc.NumStaticSamplers = static_cast<UINT>(samplerDescs.size());
	rootSignatureDesc.pStaticSamplers = samplerDescs.data();
	rootSignatureDesc.Flags = D3D12_ROOT_SIGNATURE_FLAG_ALLOW_INPUT_ASSEMBLER_INPUT_LAYOUT;

	// Root SignatureはDescから直接作れないので、バイナリ形式へシリアライズしてから作る。
	ComPtr<ID3DBlob> rootSignatureBlob;
	ComPtr<ID3DBlob> errorBlob;
	const HRESULT serializeResult = D3D12SerializeRootSignature(&rootSignatureDesc, D3D_ROOT_SIGNATURE_VERSION_1,
	                                                            &rootSignatureBlob, &errorBlob);
	if (FAILED(serializeResult)) {

		if (errorBlob != nullptr) {

			throw std::runtime_error(static_cast<const char *>(errorBlob->GetBufferPointer()));

		}
		CoreUtilities::CheckHResult(serializeResult, "D3D12SerializeRootSignature");

	}

	const HRESULT createResult = m_graphics.Device()->CreateRootSignature(0, rootSignatureBlob->GetBufferPointer(),
	                                                           rootSignatureBlob->GetBufferSize(),
	                                                           IID_PPV_ARGS(&m_rootSignature));
	if (FAILED(createResult)) {

		std::stringstream errorStream;
		errorStream << "CreateRootSignatureに失敗しました。HRESULT: 0x" << std::hex << std::uppercase
		            << static_cast<unsigned long>(createResult);
#ifdef _DEBUG
		const std::string debugMessage = GetLastInfoQueueMessage(m_graphics.Device());
		if (!debugMessage.empty()) {

			errorStream << "\n" << debugMessage;

		}
#endif
		throw std::runtime_error(errorStream.str());

	}

}

/// <summary>
/// Pipeline Stateの管理へ渡す、Root Signature・Shader・Formatの設定を作る。頂点の入力は呼出し側で設定する。
/// </summary>
/// <returns>頂点の入力以外を設定した値</returns>
PipelineStateManager::BuildSettings D3D12Renderer::CreatePipelineBuildSettings() const {

	PipelineStateManager::BuildSettings settings{};
	settings.rootSignature = m_rootSignature.Get();
	settings.vertexShaderData = m_vertexShader.data();
	settings.vertexShaderSize = m_vertexShader.size();
	settings.instancedVertexShaderData = m_instancedVertexShader.data();
	settings.instancedVertexShaderSize = m_instancedVertexShader.size();
	settings.skinnedVertexShaderData = m_skinnedVertexShader.data();
	settings.skinnedVertexShaderSize = m_skinnedVertexShader.size();
	settings.skinnedInstancedVertexShaderData = m_skinnedInstancedVertexShader.data();
	settings.skinnedInstancedVertexShaderSize = m_skinnedInstancedVertexShader.size();
	settings.fullscreenVertexShaderData = m_fullscreenVertexShader.data();
	settings.fullscreenVertexShaderSize = m_fullscreenVertexShader.size();
	settings.shadowVertexShaderData = m_shadowVertexShader.data();
	settings.shadowPixelShaderData = m_shadowPixelShader.data();
	settings.shadowPixelShaderSize = m_shadowPixelShader.size();
	settings.shadowVertexShaderSize = m_shadowVertexShader.size();
	settings.instancedShadowVertexShaderData = m_instancedShadowVertexShader.data();
	settings.instancedShadowVertexShaderSize = m_instancedShadowVertexShader.size();
	settings.skinnedShadowVertexShaderData = m_skinnedShadowVertexShader.data();
	settings.skinnedShadowVertexShaderSize = m_skinnedShadowVertexShader.size();
	settings.skinnedInstancedShadowVertexShaderData = m_skinnedInstancedShadowVertexShader.data();
	settings.skinnedInstancedShadowVertexShaderSize = m_skinnedInstancedShadowVertexShader.size();
	settings.pixelShaderData = m_phongPixelShader.data();
	settings.pixelShaderSize = m_phongPixelShader.size();
	settings.normalPixelShaderData = m_normalPixelShader.data();
	settings.normalPixelShaderSize = m_normalPixelShader.size();
	settings.fullscreenPixelShaderData = m_fullscreenPixelShader.data();
	settings.fullscreenPixelShaderSize = m_fullscreenPixelShader.size();
	settings.particleVertexShaderData = m_particleVertexShader.data();
	settings.particleVertexShaderSize = m_particleVertexShader.size();
	settings.particlePixelShaderData = m_particlePixelShader.data();
	settings.particlePixelShaderSize = m_particlePixelShader.size();
	settings.bloomExtractPixelShaderData = m_bloomExtractPixelShader.data();
	settings.bloomExtractPixelShaderSize = m_bloomExtractPixelShader.size();
	settings.bloomBlurPixelShaderData = m_bloomBlurPixelShader.data();
	settings.bloomBlurPixelShaderSize = m_bloomBlurPixelShader.size();
	settings.bloomCompositePixelShaderData = m_bloomCompositePixelShader.data();
	settings.bloomCompositePixelShaderSize = m_bloomCompositePixelShader.size();
	settings.colorBufferFormat = ColorBufferFormat;
	settings.sceneColorFormat = SceneColorFormat;
	settings.depthBufferFormat = DepthBufferFormat;
	return settings;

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

/// <summary>
/// TextureのPathごとにGPUのTextureを用意し、cacheへ番号を書き込む。生成済みや準備済みのTextureは共有し、
/// 残りだけを決まった数ずつまとめて、別Threadで読み込んでから転送する。
/// </summary>
/// <param name="texturePaths">MaterialまたはModelから収集したLogical Texture Path一覧</param>
/// <param name="textureCache">共有GPU Texture Cache</param>
void D3D12Renderer::CreateModelTextureCache(const std::vector<std::filesystem::path> &texturePaths,
                                            std::unordered_map<std::wstring, UINT> &textureCache) {

	const std::vector<std::filesystem::path> pendingTexturePaths = ShareExistingTextures(texturePaths, textureCache);
	textureCache.reserve(textureCache.size() + pendingTexturePaths.size());
	for (size_t batchStart = 0; batchStart < pendingTexturePaths.size(); batchStart += ModelTextureDecodeBatchSize) {

		const size_t batchEnd = std::min(batchStart + ModelTextureDecodeBatchSize, pendingTexturePaths.size());
		UploadTextureBatch(std::span(pendingTexturePaths).subspan(batchStart, batchEnd - batchStart), textureCache);

	}

}

/// <summary>
/// 既にSpriteや過去のModelの再構築で作ったTexture、または準備済みの画像があるPathを、cacheへ登録する。
/// </summary>
/// <param name="texturePaths">TextureのPath</param>
/// <param name="textureCache">番号を書き込む先</param>
/// <returns>まだ読み込みと転送が必要なPath</returns>
std::vector<std::filesystem::path>
D3D12Renderer::ShareExistingTextures(const std::vector<std::filesystem::path> &texturePaths,
                                     std::unordered_map<std::wstring, UINT> &textureCache) {

	std::vector<std::filesystem::path> pendingTexturePaths;
	pendingTexturePaths.reserve(texturePaths.size());
	for (const std::filesystem::path &texturePath : texturePaths) {

		const std::wstring cacheKey = NormalizeTextureCacheKey(texturePath);
		if (textureCache.contains(cacheKey)) {

			continue;

		}
		if (const std::optional<UINT> sharedTexture = m_textureSlots.FindPath(cacheKey)) {

			textureCache.emplace(cacheKey, *sharedTexture);
			continue;

		}
		if (const std::shared_ptr<const ImageData> preparedImage =
		        m_preparedAssets == nullptr ? nullptr : m_preparedAssets->FindImage(texturePath)) {

			const UINT textureIndex = CreateTextureFromImage(*preparedImage);
			m_textureSlots.AddPath(cacheKey, textureIndex);
			textureCache.emplace(cacheKey, textureIndex);

		} else {

			pendingTexturePaths.push_back(texturePath);

		}

	}
	return pendingTexturePaths;

}

/// <summary>
/// 1回分のTextureを読み込んでGPUへ転送する。大きさの読み取り→転送元の領域の確保→復号→転送の記録の順に進める。
/// 読み取りと復号は別Threadで同時に行う。失敗した場合は、確保した転送元の領域を閉じてから例外を投げる。
/// </summary>
/// <param name="texturePaths">今回読み込むTextureのPath</param>
/// <param name="textureCache">番号を書き込む先</param>
void D3D12Renderer::UploadTextureBatch(std::span<const std::filesystem::path> texturePaths,
                                       std::unordered_map<std::wstring, UINT> &textureCache) {

	const size_t count = texturePaths.size();
	const auto infoStartTime = std::chrono::steady_clock::now();
	std::vector<ImageFileInfo> imageInfos(count);
	RunInParallel(count, [&](size_t index) { imageInfos[index] = ImageLoader::ReadImageFileInfo(texturePaths[index]); });
	m_textureDecodeTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - infoStartTime).count();

	const auto prepareStartTime = std::chrono::steady_clock::now();
	std::vector<PreparedTextureUpload> preparedUploads;
	preparedUploads.reserve(count);
	const auto unmapAll = [this, &preparedUploads]() {

		for (PreparedTextureUpload &preparedUpload : preparedUploads) {

			UnmapPreparedTextureUpload(preparedUpload);

		}

	};
	try {

		for (const ImageFileInfo &imageInfo : imageInfos) {

			preparedUploads.push_back(PrepareTextureUpload(imageInfo.width, imageInfo.height));

		}

	} catch (...) {

		unmapAll();
		throw;

	}
	m_textureResourceTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - prepareStartTime).count();

	const auto decodeStartTime = std::chrono::steady_clock::now();
	try {

		RunInParallel(count, [&](size_t index) {

			PreparedTextureUpload &preparedUpload = preparedUploads[index];
			ImageLoader::DecodeImageFile(texturePaths[index], imageInfos[index], preparedUpload.layout.Footprint.RowPitch,
			                             static_cast<size_t>(preparedUpload.uploadBufferSize), preparedUpload.mappedData);

		});

	} catch (...) {

		m_textureDecodeTimeMilliseconds +=
		    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - decodeStartTime).count();
		unmapAll();
		throw;

	}
	m_textureDecodeTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - decodeStartTime).count();

	const auto recordStartTime = std::chrono::steady_clock::now();
	for (size_t index = 0; index < preparedUploads.size(); ++index) {

		const std::wstring cacheKey = NormalizeTextureCacheKey(texturePaths[index]);
		UnmapPreparedTextureUpload(preparedUploads[index]);
		const UINT textureIndex = RecordPreparedTextureUpload(std::move(preparedUploads[index]));
		m_textureSlots.AddPath(cacheKey, textureIndex);
		textureCache.emplace(cacheKey, textureIndex);

	}
	m_uploader.Submit();
	m_textureResourceTimeMilliseconds +=
	    std::chrono::duration<float, std::milli>(std::chrono::steady_clock::now() - recordStartTime).count();

}

/// <summary>
/// Model設定のMaterialの上書きで使うTextureのPathを、重複なく集める。
/// </summary>
/// <param name="modelSettings">modelへ適用する設定</param>
/// <returns>収集したOverride Texture Pathsを返す。</returns>
std::vector<std::filesystem::path> D3D12Renderer::CollectOverrideTexturePaths(
    const std::vector<ModelLoadSettings> &modelSettings) {

	std::vector<std::filesystem::path> texturePaths;
	std::unordered_map<std::wstring, bool> collectedTexturePaths;
	const auto appendTexturePath = [&texturePaths,
	                                &collectedTexturePaths](const std::filesystem::path &texturePath) {

		if (texturePath.empty()) {

			return;

		}

		const std::wstring cacheKey = NormalizeTextureCacheKey(texturePath);
		if (collectedTexturePaths.emplace(cacheKey, true).second) {

			texturePaths.push_back(texturePath);

		}

	};

	for (const ModelLoadSettings &setting : modelSettings) {

		for (const auto &materialOverrideEntry : setting.materialOverrides) {

			const MaterialOverride &materialOverride = materialOverrideEntry.second;
			appendTexturePath(materialOverride.baseTexturePath);
			appendTexturePath(materialOverride.shadowTexturePath);
			appendTexturePath(materialOverride.specularTexturePath);
			appendTexturePath(materialOverride.emissionTexturePath);
			appendTexturePath(materialOverride.normalTexturePath);

		}

	}

	return texturePaths;

}

/// <summary>
/// Modelの定義から、頂点・Index・Morphの共有Buffer、Material、Sub Mesh、描画する個体を作り直す。
/// 読み込み→Texture→Modelごとの頂点の追加と個体の生成→GPUへの転送の順に進める。
/// </summary>
/// <param name="runtimeDefinitions">Runtime Model IDごとの状態定義Map</param>
void D3D12Renderer::CreateMeshBuffers(const std::vector<RuntimeModelDefinition> &runtimeDefinitions) {

	std::vector<ModelLoadSettings> modelSettings;
	modelSettings.reserve(runtimeDefinitions.size());
	for (const RuntimeModelDefinition &definition : runtimeDefinitions) {

		modelSettings.push_back(definition.settings);

	}

	std::unordered_map<std::wstring, UINT> textureCache;
	std::unordered_map<std::string, MeshData> importedModels = ImportModels(modelSettings, textureCache);
	EnsureFallbackTextures();
	MeshGeometry geometry = ReserveMeshGeometry(importedModels);
	m_modelInstances.clear();
	m_instancedModelGroups.clear();

	CreateModelTextureCache(CollectModelTexturePaths(modelSettings, importedModels), textureCache);
	m_modelTextureCacheKeys.clear();
	for (const auto &textureEntry : textureCache) {

		m_modelTextureCacheKeys.insert(textureEntry.first);

	}
	for (RuntimeMaterialResource &runtimeMaterial : m_runtimeMaterials) {

		AssignMaterialTextures(runtimeMaterial.material, textureCache);

	}

	// 同じFileのModelは頂点を一度だけ追加し、個体ごとに同じ範囲を参照する。
	std::unordered_map<std::string, LoadedModelInfo> loadedModels;
	loadedModels.reserve(importedModels.size());
	for (const ModelLoadSettings &setting : modelSettings) {

		ValidateModelPhysics(setting);
		auto loadedModelIterator = loadedModels.find(setting.modelKey);
		if (loadedModelIterator == loadedModels.end()) {

			LoadedModelInfo loadedModel =
			    AppendModelGeometry(setting, std::move(importedModels.at(setting.modelKey)), textureCache, geometry);
			loadedModelIterator = loadedModels.emplace(setting.modelKey, std::move(loadedModel)).first;

		}
		const LoadedModelInfo &loadedModel = loadedModelIterator->second;
		const auto runtimeDefinitionIterator =
		    std::find_if(runtimeDefinitions.begin(), runtimeDefinitions.end(),
		                 [&setting](const RuntimeModelDefinition &definition) { return definition.id == setting.runtimeId; });
		const RuntimeModelDefinition *runtimeDefinition =
		    runtimeDefinitionIterator != runtimeDefinitions.end() ? &*runtimeDefinitionIterator : nullptr;
		ModelInstance model = CreateModelInstance(setting, loadedModel, runtimeDefinition);
		if (setting.useInstancing) {

			if (setting.useSway) {

				throw std::runtime_error("揺れ物のボーン列とコライダーには、インスタンシングを使わないスキニングモデルが必要です。");

			}
			if (model.enabled || CanRetainDisabledInstance(model, loadedModel.localBounds)) {

				AddInstancedModelInstance(setting, model, loadedModel.localBounds);

			}

		} else {

			m_modelInstances.push_back(std::move(model));

		}

	}
	UploadMeshGeometry(std::move(geometry));

}

namespace {

/// <summary>
/// Fileの識別名が同じ設定を除き、最初に出てきた設定だけを順に並べる。
/// </summary>
/// <param name="modelSettings">読み込むModelの設定</param>
/// <returns>Fileの識別名ごとに1つの設定</returns>
std::vector<const ModelLoadSettings *> CollectUniqueModelSettings(const std::vector<ModelLoadSettings> &modelSettings) {

	std::unordered_set<std::string> modelKeys;
	modelKeys.reserve(modelSettings.size());
	std::vector<const ModelLoadSettings *> uniqueModelSettings;
	uniqueModelSettings.reserve(modelSettings.size());
	for (const ModelLoadSettings &setting : modelSettings) {

		if (modelKeys.insert(setting.modelKey).second) {

			uniqueModelSettings.push_back(&setting);

		}

	}
	return uniqueModelSettings;

}

}

/// <summary>
/// 1つのModelを読む。Worker Threadで準備済みならその写しを使う。別Threadから呼んでよい。
/// </summary>
/// <param name="setting">読むModelの設定</param>
/// <returns>読み込み結果</returns>
MeshData D3D12Renderer::ImportModel(const ModelLoadSettings &setting) const {

	if (const std::shared_ptr<const MeshData> preparedModel =
	        m_preparedAssets == nullptr ? nullptr : m_preparedAssets->FindModel(setting.modelKey)) {

		return *preparedModel;

	}
	return ModelLoader::LoadModel(setting);

}

/// <summary>
/// 同じFileのModelを一度だけ、別Threadで並列に読む。準備済みのModelがあればそれを使う。
/// 読み込みの間に、設定Fileで決まるTextureを先に準備する。どれかが失敗した場合は、全Threadの終了を待ってから例外を投げ直す。
/// </summary>
/// <param name="modelSettings">読み込むModelの設定。Fileの識別名が同じ物は一度だけ読む</param>
/// <param name="textureCache">先に準備したTextureを書き込む先</param>
/// <returns>Fileの識別名ごとの読み込み結果</returns>
std::unordered_map<std::string, MeshData>
D3D12Renderer::ImportModels(const std::vector<ModelLoadSettings> &modelSettings,
                            std::unordered_map<std::wstring, UINT> &textureCache) {

	const std::vector<const ModelLoadSettings *> uniqueModelSettings = CollectUniqueModelSettings(modelSettings);
	std::vector<MeshData> importedModelData(uniqueModelSettings.size());
	std::vector<float> modelImportTimes(uniqueModelSettings.size(), 0.0f);
	std::vector<std::exception_ptr> modelImportExceptions(uniqueModelSettings.size());
	std::vector<std::thread> modelImportThreads;
	modelImportThreads.reserve(uniqueModelSettings.size());
	const auto joinAll = [&modelImportThreads]() {

		for (std::thread &modelImportThread : modelImportThreads) {

			modelImportThread.join();

		}

	};
	// Modelごとに独立したAssimp::Importerを使うLoadModelを並列実行する。
	try {

		for (size_t modelIndex = 0; modelIndex < uniqueModelSettings.size(); ++modelIndex) {

			modelImportThreads.emplace_back([&, modelIndex]() {

				const auto modelImportStartTime = std::chrono::steady_clock::now();
				try {

					importedModelData[modelIndex] = ImportModel(*uniqueModelSettings[modelIndex]);

				} catch (...) {

					modelImportExceptions[modelIndex] = std::current_exception();

				}
				modelImportTimes[modelIndex] = std::chrono::duration<float, std::milli>(
				                                   std::chrono::steady_clock::now() - modelImportStartTime)
				                                   .count();

			});

		}
		// JSONから確定するTextureを、Assimpの読み込みと同時に準備する。
		CreateModelTextureCache(CollectOverrideTexturePaths(modelSettings), textureCache);

	} catch (...) {

		joinAll();
		throw;

	}
	joinAll();
	for (const std::exception_ptr &modelImportException : modelImportExceptions) {

		if (modelImportException) {

			std::rethrow_exception(modelImportException);

		}

	}
	m_modelImportTimeMilliseconds =
	    modelImportTimes.empty() ? 0.0f : *std::max_element(modelImportTimes.begin(), modelImportTimes.end());

	std::unordered_map<std::string, MeshData> importedModels;
	importedModels.reserve(uniqueModelSettings.size());
	for (size_t modelIndex = 0; modelIndex < uniqueModelSettings.size(); ++modelIndex) {

		importedModels.emplace(uniqueModelSettings[modelIndex]->modelKey, std::move(importedModelData[modelIndex]));

	}
	return importedModels;

}

/// <summary>
/// Textureの無いMaterialに使う白・黒・平らな法線のTextureを、まだ無ければ作る。Rendererが存在する間共有する。
/// </summary>
void D3D12Renderer::EnsureFallbackTextures() {

	if (m_whiteTextureIndex == InvalidTextureIndex) {

		m_whiteTextureIndex = CreateWhiteTexture();

	}
	if (m_blackTextureIndex == InvalidTextureIndex) {

		m_blackTextureIndex = CreateBlackTexture();

	}
	if (m_flatNormalTextureIndex == InvalidTextureIndex) {

		m_flatNormalTextureIndex = CreateFlatNormalTexture();

	}

}

/// <summary>
/// 全Modelの頂点・Index・Morphの合計数から領域を確保し、MaterialとSub Meshの一覧を空にして確保する。
/// </summary>
/// <param name="importedModels">読み込んだModel</param>
/// <returns>領域を確保した、空の共有の頂点・Index・Morph</returns>
MeshGeometry D3D12Renderer::ReserveMeshGeometry(const std::unordered_map<std::string, MeshData> &importedModels) {

	size_t totalVertexCount = 0;
	size_t totalIndexCount = 0;
	size_t totalMaterialCount = 0;
	size_t totalSubMeshCount = 0;
	size_t totalMorphVertexCount = 0;
	for (const auto &[modelKey, meshData] : importedModels) {

		(void)modelKey;
		totalVertexCount += meshData.vertices.size();
		totalIndexCount += meshData.indices.size();
		totalMaterialCount += meshData.materials.size();
		totalSubMeshCount += meshData.subMeshes.size();
		for (const MorphTargetSet &morphTargetSet : meshData.morphTargetSets) {

			for (const MorphTarget &morphTarget : morphTargetSet.targets) {

				totalMorphVertexCount += morphTarget.vertexDeltas.size();

			}

		}

	}
	MeshGeometry geometry;
	geometry.vertices.reserve(totalVertexCount);
	geometry.indices.reserve(totalIndexCount);
	geometry.morphVertexDeltas.reserve(totalMorphVertexCount);
	m_subMeshes.clear();
	m_subMeshes.reserve(totalSubMeshCount);
	m_materials.clear();
	m_materials.reserve(totalMaterialCount);
	return geometry;

}

/// <summary>
/// 読み込んだModelのMaterialと、実行時に作ったMaterialが使うTextureのPathを、重複を除いて集める。
/// </summary>
/// <param name="modelSettings">描画するModelの設定</param>
/// <param name="importedModels">読み込んだModel</param>
/// <returns>読み込む順のTextureのPath</returns>
std::vector<std::filesystem::path>
D3D12Renderer::CollectModelTexturePaths(const std::vector<ModelLoadSettings> &modelSettings,
                                        const std::unordered_map<std::string, MeshData> &importedModels) const {

	std::vector<std::filesystem::path> modelTexturePaths;
	std::unordered_set<std::wstring> collectedPaths;
	const auto appendMaterial = [&modelTexturePaths, &collectedPaths](const Material &material) {

		for (const std::filesystem::path *texturePath :
		     {&material.baseTexturePath, &material.shadowTexturePath, &material.specularTexturePath,
		      &material.emissionTexturePath, &material.normalTexturePath}) {

			if (!texturePath->empty() && collectedPaths.insert(NormalizeTextureCacheKey(*texturePath)).second) {

				modelTexturePaths.push_back(*texturePath);

			}

		}

	};
	std::unordered_set<std::string> collectedModels;
	for (const ModelLoadSettings &setting : modelSettings) {

		if (collectedModels.insert(setting.modelKey).second) {

			for (const Material &material : importedModels.at(setting.modelKey).materials) {

				appendMaterial(material);

			}

		}

	}
	for (const RuntimeMaterialResource &runtimeMaterial : m_runtimeMaterials) {

		appendMaterial(runtimeMaterial.material);

	}
	return modelTexturePaths;

}

/// <summary>
/// TextureのPathから準備済みのTextureの番号を返す。Pathが空ならfallbackを返す。
/// </summary>
/// <param name="textureCache">準備済みのTexture</param>
/// <param name="texturePath">MaterialのTextureのPath</param>
/// <param name="fallbackTextureIndex">Pathが空の時の番号</param>
/// <returns>描画に使うTextureの番号</returns>
UINT D3D12Renderer::ResolveModelTexture(const std::unordered_map<std::wstring, UINT> &textureCache,
                                        const std::filesystem::path &texturePath, UINT fallbackTextureIndex) {

	if (texturePath.empty()) {

		return fallbackTextureIndex;

	}
	const auto iterator = textureCache.find(NormalizeTextureCacheKey(texturePath));
	if (iterator == textureCache.end()) {

		throw std::runtime_error("事前復号済みのモデルテクスチャが見つかりません。");

	}
	return iterator->second;

}

/// <summary>
/// MaterialのTextureの番号を決める。影のTextureが無ければ基本のTextureを使い、他は白・黒・平らな法線で補う。
/// </summary>
/// <param name="material">番号を書き込むMaterial</param>
/// <param name="textureCache">準備済みのTexture</param>
void D3D12Renderer::AssignMaterialTextures(Material &material,
                                           const std::unordered_map<std::wstring, UINT> &textureCache) const {

	material.baseTextureIndex = ResolveModelTexture(textureCache, material.baseTexturePath, m_whiteTextureIndex);
	material.shadowTextureIndex = ResolveModelTexture(textureCache, material.shadowTexturePath, material.baseTextureIndex);
	material.specularTextureIndex = ResolveModelTexture(textureCache, material.specularTexturePath, m_whiteTextureIndex);
	material.emissionTextureIndex = ResolveModelTexture(textureCache, material.emissionTexturePath, m_blackTextureIndex);
	material.normalTextureIndex = ResolveModelTexture(textureCache, material.normalTexturePath, m_flatNormalTextureIndex);

}

/// <summary>
/// 物理の形が、描画する標準形状と合っているかを確かめる。箱は立方体、カプセルは標準のカプセルだけに付けられ、物体はInstancingできない。
/// </summary>
/// <param name="setting">確かめるModelの設定</param>
void D3D12Renderer::ValidateModelPhysics(const ModelLoadSettings &setting) {

	if (setting.physics.bodyType == PhysicsBodyType::None) {

		return;

	}
	if (setting.useInstancing) {

		throw std::runtime_error("PhysXの物体にはインスタンシングを使えません。");

	}
	if (setting.physics.shapeType == PhysicsShapeType::Box && setting.defaultModel != DefaultModelType::Cube) {

		throw std::runtime_error("PhysXの箱形の物体には標準の立方体が必要です。");

	}
	if (setting.physics.shapeType == PhysicsShapeType::Capsule && setting.defaultModel != DefaultModelType::Capsule) {

		throw std::runtime_error("PhysXのカプセル形の物体には標準のカプセルが必要です。");

	}

}

/// <summary>
/// 1つのModelの頂点・Index・Morphを共有の領域の末尾へ足し、MaterialとSub Meshを全体の一覧へ追加する。
/// Sub MeshのIndex・Material・Morphの位置は、共有の領域の中の位置へ直す。
/// </summary>
/// <param name="setting">Modelの設定</param>
/// <param name="meshData">読み込んだModel。所有を受け取る</param>
/// <param name="textureCache">準備済みのTexture</param>
/// <param name="geometry">追加する先の共有の領域</param>
/// <returns>個体が参照するSub Mesh・Material・Bone・Animationの範囲</returns>
LoadedModelInfo D3D12Renderer::AppendModelGeometry(const ModelLoadSettings &setting, MeshData &&meshData,
                                                   const std::unordered_map<std::wstring, UINT> &textureCache,
                                                   MeshGeometry &geometry) {

	const uint32_t baseVertex = static_cast<uint32_t>(geometry.vertices.size());
	const UINT baseIndex = static_cast<UINT>(geometry.indices.size());
	const UINT materialBase = static_cast<UINT>(m_materials.size());
	const UINT subMeshStart = static_cast<UINT>(m_subMeshes.size());
	geometry.vertices.insert(geometry.vertices.end(), meshData.vertices.begin(), meshData.vertices.end());
	for (const uint32_t index : meshData.indices) {

		geometry.indices.push_back(baseVertex + index);

	}
	for (Material &material : meshData.materials) {

		AssignMaterialTextures(material, textureCache);
		m_materials.push_back(std::move(material));

	}

	std::vector<UINT> morphTargetDataOffsets(meshData.morphTargetSets.size(), 0);
	for (size_t morphTargetSetIndex = 0; morphTargetSetIndex < meshData.morphTargetSets.size(); ++morphTargetSetIndex) {

		morphTargetDataOffsets[morphTargetSetIndex] = static_cast<UINT>(geometry.morphVertexDeltas.size());
		for (const MorphTarget &morphTarget : meshData.morphTargetSets[morphTargetSetIndex].targets) {

			geometry.morphVertexDeltas.insert(geometry.morphVertexDeltas.end(), morphTarget.vertexDeltas.begin(),
			                                  morphTarget.vertexDeltas.end());

		}

	}
	for (SubMesh subMesh : meshData.subMeshes) {

		subMesh.startIndex += baseIndex;
		subMesh.materialIndex += materialBase;
		if (subMesh.morphTargetSetIndex >= 0) {

			const size_t morphTargetSetIndex = static_cast<size_t>(subMesh.morphTargetSetIndex);
			const MorphTargetSet &morphTargetSet = meshData.morphTargetSets[morphTargetSetIndex];
			subMesh.morphTargetDataOffset = morphTargetDataOffsets[morphTargetSetIndex];
			subMesh.morphVertexOffset = baseVertex + morphTargetSet.vertexOffset;
			subMesh.morphVertexCount = morphTargetSet.vertexCount;
			for (const MorphTarget &morphTarget : morphTargetSet.targets) {

				subMesh.morphTargetNames.push_back(morphTarget.name);

			}

		}
		m_subMeshes.push_back(subMesh);

	}

	LoadedModelInfo loadedModel{};
	loadedModel.localBounds = InstanceVisibility::Measure(meshData.vertices);
	loadedModel.subMeshStart = subMeshStart;
	loadedModel.subMeshCount = static_cast<UINT>(m_subMeshes.size()) - subMeshStart;
	loadedModel.materialStart = materialBase;
	loadedModel.materialCount = static_cast<UINT>(meshData.materials.size());
	loadedModel.boneCount = static_cast<UINT>(meshData.bones.size());
	loadedModel.boundsMinY = meshData.boundsMinY;
	loadedModel.defaultModel = setting.defaultModel;
	loadedModel.useSkinning = setting.useSkinning;
	loadedModel.useMorphTargets = setting.useMorphTargets;
	loadedModel.bones = std::move(meshData.bones);
	loadedModel.skeletonNodes = std::move(meshData.skeletonNodes);
	loadedModel.animationClips = std::move(meshData.animationClips);
	loadedModel.morphTargetNames = std::move(meshData.morphTargetNames);
	loadedModel.rootInverseTransform = meshData.rootInverseTransform;
	loadedModel.normalizationTransform = meshData.normalizationTransform;
	return loadedModel;

}

/// <summary>
/// 設定と共有の範囲から、描画する個体を作る。実行時の状態（表示・Material・Animation・Morph）があれば、作り直す前の状態を引き継ぐ。
/// </summary>
/// <param name="setting">Modelの設定</param>
/// <param name="loadedModel">共有の範囲</param>
/// <param name="runtimeDefinition">実行時の状態。無ければnullptr</param>
/// <returns>描画する個体</returns>
ModelInstance D3D12Renderer::CreateModelInstance(const ModelLoadSettings &setting, const LoadedModelInfo &loadedModel,
                                                 const RuntimeModelDefinition *runtimeDefinition) {

	ModelInstance model;
	model.runtimeId = setting.runtimeId;
	model.name = setting.name;
	model.transform = setting.transform;
	model.physics = setting.physics;
	if (setting.useSway) {

		model.swayChainSettings = setting.swayChains;
		model.swayColliderSettings = setting.swayColliders;
		model.swayResetAnimations = setting.swayResetAnimations;

	}
	// File由来のModelは、最下点が置き場所に来るよう持ち上げる。
	if (loadedModel.defaultModel == DefaultModelType::None) {

		model.transform.position.y -= loadedModel.boundsMinY * setting.transform.scale.y;

	}
	model.subMeshStart = loadedModel.subMeshStart;
	model.subMeshCount = loadedModel.subMeshCount;
	model.materialStart = loadedModel.materialStart;
	model.materialCount = loadedModel.materialCount;
	if (runtimeDefinition != nullptr) {

		model.enabled = runtimeDefinition->enabled;
		model.visual = runtimeDefinition->visual;
		model.materialOverrides = runtimeDefinition->materialOverrides;
		for (size_t materialSlot = model.materialCount; materialSlot < model.materialOverrides.size(); ++materialSlot) {

			if (model.materialOverrides[materialSlot] != 0) {

				throw std::invalid_argument("モデルのマテリアルスロットが範囲外です: " + std::to_string(materialSlot));

			}

		}

	}
	model.boneCount = loadedModel.boneCount;
	model.useSkinning = loadedModel.useSkinning;
	model.useMorphTargets = loadedModel.useMorphTargets;
	model.bones = loadedModel.bones;
	model.skeletonNodes = loadedModel.skeletonNodes;
	model.animationClips = loadedModel.animationClips;
	ValidateSwayResetAnimations(model);
	if (runtimeDefinition != nullptr) {

		// Animationの再生時間・Loop・SpeedはRuntime IDに紐付く状態として、GPU Model Instance再生成後も引き継ぐ。
		model.animationPlayback = runtimeDefinition->animationPlayback;

	}
	if (!setting.initialAnimationName.empty()) {

		model.animationPlayback.activeClipIndex = FindAnimationClipIndex(model, setting.initialAnimationName);

	}
	model.morphTargetNames = loadedModel.morphTargetNames;
	if (runtimeDefinition != nullptr) {

		// MorphはTarget Indexではなく要求時の名前で保存しているため、Importし直したModelのTarget一覧へ再解決して同じ状態を復元する。
		for (const auto &request : runtimeDefinition->morphRequests) {

			ApplyMorphTargetRequest(model, request.first, request.second);

		}
		if (runtimeDefinition->independentMorphs) {

			ApplyIndependentMorphs(model, runtimeDefinition->morphRequests);

		}

	}
	model.rootInverseTransform = loadedModel.rootInverseTransform;
	model.normalizationTransform = loadedModel.normalizationTransform;
	return model;

}

/// <summary>
/// swayResetAnimationsの名前が、Modelに収録されたAnimationにあるかを確かめる。名前違いは再同期されないだけで気付きにくいため、読み込み時に検出する。
/// </summary>
/// <param name="model">確かめる個体</param>
void D3D12Renderer::ValidateSwayResetAnimations(const ModelInstance &model) {

	for (const std::string &resetAnimationName : model.swayResetAnimations) {

		const bool clipExists = std::any_of(
		    model.animationClips.begin(), model.animationClips.end(),
		    [&resetAnimationName](const AnimationClip &clip) { return MatchesAnimationClipName(clip.name, resetAnimationName); });
		if (!clipExists) {

			throw std::runtime_error("swayResetAnimationsに未登録のアニメーションがあります: " + resetAnimationName);

		}

	}

}

/// <summary>
/// 共有の頂点・IndexをGPUの静的Bufferへ送り、描画に使うViewを作る。Morphの差分も専用のBufferへ送る。
/// Modelが1つも無い時も描画の準備が成り立つよう、空の頂点を1つ置く。
/// </summary>
/// <param name="geometry">送る頂点・Index・Morph。所有を受け取る</param>
void D3D12Renderer::UploadMeshGeometry(MeshGeometry &&geometry) {

	if (geometry.vertices.empty()) {

		geometry.vertices.push_back(Vertex{});
		geometry.indices.push_back(0);

	}
	m_indexCount = static_cast<UINT>(geometry.indices.size());
	const UINT vertexBufferSize = static_cast<UINT>(geometry.vertices.size() * sizeof(Vertex));
	const UINT indexBufferSize = static_cast<UINT>(geometry.indices.size() * sizeof(uint32_t));

	CreateStaticBuffer(geometry.vertices.data(), vertexBufferSize, D3D12_RESOURCE_STATE_VERTEX_AND_CONSTANT_BUFFER,
	                   m_vertexBuffer, "VertexBuffer");
	m_vertexBufferView.BufferLocation = m_vertexBuffer->GetGPUVirtualAddress();
	m_vertexBufferView.SizeInBytes = vertexBufferSize;
	m_vertexBufferView.StrideInBytes = sizeof(Vertex);

	// Assimpから読み込むIndexに合わせて、uint32_tのIndexBufferにする。
	CreateStaticBuffer(geometry.indices.data(), indexBufferSize, D3D12_RESOURCE_STATE_INDEX_BUFFER, m_indexBuffer,
	                   "IndexBuffer");
	m_indexBufferView.BufferLocation = m_indexBuffer->GetGPUVirtualAddress();
	m_indexBufferView.SizeInBytes = indexBufferSize;
	m_indexBufferView.Format = DXGI_FORMAT_R32_UINT;
	CreateMorphTargetBuffer(std::move(geometry.morphVertexDeltas));

}

/// <summary>
/// 全ModelのMorphの差分を、Shaderが読むBufferへ送る。
/// </summary>
/// <param name="morphVertexDeltas">Morph Targetごとの頂点Position差分</param>
void D3D12Renderer::CreateMorphTargetBuffer(std::vector<MorphVertexDelta> morphVertexDeltas) {

	if (morphVertexDeltas.empty()) {

		morphVertexDeltas.push_back(MorphVertexDelta{});

	}

	const size_t bufferSize = morphVertexDeltas.size() * sizeof(MorphVertexDelta);
	if (bufferSize > std::numeric_limits<UINT>::max()) {

		throw std::runtime_error("モーフの対象バッファが大きすぎます。");

	}

	CreateStaticBuffer(morphVertexDeltas.data(), static_cast<UINT>(bufferSize),
	                   D3D12_RESOURCE_STATE_NON_PIXEL_SHADER_RESOURCE, m_morphTargetBuffer, "MorphTargetBuffer");

	D3D12_SHADER_RESOURCE_VIEW_DESC srvDesc{};
	srvDesc.Format = DXGI_FORMAT_UNKNOWN;
	srvDesc.ViewDimension = D3D12_SRV_DIMENSION_BUFFER;
	srvDesc.Shader4ComponentMapping = D3D12_DEFAULT_SHADER_4_COMPONENT_MAPPING;
	srvDesc.Buffer.FirstElement = 0;
	srvDesc.Buffer.NumElements = static_cast<UINT>(morphVertexDeltas.size());
	srvDesc.Buffer.StructureByteStride = sizeof(MorphVertexDelta);
	srvDesc.Buffer.Flags = D3D12_BUFFER_SRV_FLAG_NONE;

	D3D12_CPU_DESCRIPTOR_HANDLE srvCpuHandle = m_srvHeap->GetCPUDescriptorHandleForHeapStart();
	srvCpuHandle.ptr += static_cast<SIZE_T>(MorphTargetSrvIndex) * m_srvDescriptorSize;
	m_morphTargetSrvGpuHandle = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	m_morphTargetSrvGpuHandle.ptr += static_cast<UINT64>(MorphTargetSrvIndex) * m_srvDescriptorSize;
	m_graphics.Device()->CreateShaderResourceView(m_morphTargetBuffer.Get(), &srvDesc, srvCpuHandle);

}

/// <summary>
/// Sub Meshを、影・不透明・半透明の描く一覧へ振り分ける。
/// </summary>
void D3D12Renderer::CreateDrawItemLists() {

	m_shadowModelDrawItems.clear();
	m_opaqueModelDrawItems.clear();
	m_nonOpaqueModelDrawItems.clear();
	m_shadowInstancedDrawItems.clear();
	m_opaqueInstancedDrawItems.clear();
	m_nonOpaqueInstancedDrawItems.clear();

	for (UINT modelIndex = 0; modelIndex < m_modelInstances.size(); ++modelIndex) {

		const ModelInstance &model = m_modelInstances[modelIndex];
		for (UINT subMeshOffset = 0; subMeshOffset < model.subMeshCount; ++subMeshOffset) {

			const UINT subMeshIndex = model.subMeshStart + subMeshOffset;
			const SubMesh &subMesh = m_subMeshes[subMeshIndex];
			const Material &material = ResolveMaterial(model, subMesh);
			if (!material.visible) {

				continue;

			}

			if (material.blendMode == BlendMode::Opaque) {

				m_shadowModelDrawItems.push_back({modelIndex, subMeshIndex, 0.0f});
				m_opaqueModelDrawItems.push_back({modelIndex, subMeshIndex, 0.0f});

			} else {

				m_nonOpaqueModelDrawItems.push_back({modelIndex, subMeshIndex, 0.0f});

			}

		}

	}

	for (UINT groupIndex = 0; groupIndex < m_instancedModelGroups.size(); ++groupIndex) {

		InstancedModelGroup &group = m_instancedModelGroups[groupIndex];
		group.hasNonOpaqueSubMeshes = false;
		for (UINT subMeshOffset = 0; subMeshOffset < group.subMeshCount; ++subMeshOffset) {

			const UINT subMeshIndex = group.subMeshStart + subMeshOffset;
			const SubMesh &subMesh = m_subMeshes[subMeshIndex];
			const Material &material = ResolveMaterial(group, subMesh);
			if (!material.visible) {

				continue;

			}

			if (material.blendMode == BlendMode::Opaque) {

				m_shadowInstancedDrawItems.push_back({groupIndex, subMeshIndex});
				m_opaqueInstancedDrawItems.push_back({groupIndex, subMeshIndex});

			} else {

				group.hasNonOpaqueSubMeshes = true;
				m_nonOpaqueInstancedDrawItems.push_back({groupIndex, subMeshIndex});

			}

		}

	}

}

/// <summary>
/// 非表示でも固定Bufferへ残せる非変形の不透明個体かを判定する。
/// </summary>
/// <param name="model">生成対象の個体</param>
/// <param name="bounds">Import済みの固定境界</param>
/// <returns>可視範囲だけで表示を切り替えられる場合はtrue</returns>
bool D3D12Renderer::CanRetainDisabledInstance(const ModelInstance &model, const VisibilityBounds &bounds) const {

	if (!bounds.valid || model.useSkinning || model.useMorphTargets || !model.animationClips.empty()) {

		return false;

	}
	for (UINT offset = 0; offset < model.subMeshCount; ++offset) {

		const auto &material = ResolveMaterial<ModelInstance>(model, m_subMeshes[model.subMeshStart + offset]);
		if (material.visible && material.blendMode != BlendMode::Opaque) {

			return false;

		}

	}
	return true;

}

/// <summary>
/// Modelを、同じModel・Material・描き方の群へ加える。無ければ群を作る。
/// </summary>
/// <param name="setting">適用対象1件の設定値</param>
/// <param name="model">更新または描画対象Model</param>
/// <param name="bounds">Import後のMesh境界</param>
void D3D12Renderer::AddInstancedModelInstance(const ModelLoadSettings &setting, const ModelInstance &model,
                               const VisibilityBounds &bounds) {

	if (model.subMeshCount == 0) {

		return;

	}

	InstancedModelGroup *targetGroup = nullptr;
	for (InstancedModelGroup &group : m_instancedModelGroups) {

		if (group.modelKey == setting.modelKey && group.useSkinning == model.useSkinning &&
		    group.receivesDecals == model.visual.receivesDecals &&
		    group.materialOverrides == model.materialOverrides) {

			targetGroup = &group;
			break;

		}

	}

	if (targetGroup == nullptr) {

		InstancedModelGroup group;
		group.receivesDecals = model.visual.receivesDecals;
		group.localBounds = bounds;
		group.modelKey = setting.modelKey;
		group.subMeshStart = model.subMeshStart;
		group.subMeshCount = model.subMeshCount;
		group.materialStart = model.materialStart;
		group.materialCount = model.materialCount;
		group.materialOverrides = model.materialOverrides;
		group.useSkinning = model.useSkinning;
		group.useMorphTargets = model.useMorphTargets;
		group.bones = model.bones;
		group.skeletonNodes = model.skeletonNodes;
		group.animationClips = model.animationClips;
		group.animationPlayback = model.animationPlayback;
		group.morphTargetNames = model.morphTargetNames;
		group.morphPlayback = model.morphPlayback;
		group.rootInverseTransform = model.rootInverseTransform;
		group.normalizationTransform = model.normalizationTransform;
		m_instancedModelGroups.push_back(std::move(group));
		targetGroup = &m_instancedModelGroups.back();

	}

	InstanceData instanceData{};
	DirectX::XMStoreFloat4x4(&instanceData.world, CreateWorldMatrix(model.transform));
	targetGroup->instances.push_back(instanceData);
	targetGroup->drawInstances.push_back(instanceData);
	targetGroup->instanceIds.push_back(model.runtimeId);
	targetGroup->instanceEnabled.push_back(model.enabled ? 1 : 0);

}

/// <summary>
/// 全Instancingの群の、個体の行列のBufferを作る。
/// </summary>
void D3D12Renderer::CreateInstanceBuffers() {

	for (InstancedModelGroup &group : m_instancedModelGroups) {

		CreateInstanceBuffer(group);

	}

}

/// <summary>
/// 1つの群の、個体の行列のBufferを作る。
/// </summary>
/// <param name="group">同一描画条件でまとめたModel Instance Group</param>
void D3D12Renderer::CreateInstanceBuffer(InstancedModelGroup &group) {

	const UINT instanceBufferSize = static_cast<UINT>(group.instances.size() * sizeof(InstanceData));
	if (!group.hasNonOpaqueSubMeshes) {

		// 頂点が変形するModelは静止Meshの境界で除外しない。
		if (!group.useSkinning && !group.useMorphTargets && group.animationClips.empty()) {

			group.visibility.Prepare(group.localBounds, group.instances, group.instanceEnabled);

		}

		CreateStaticBuffer(group.instances.data(), instanceBufferSize,
		                   D3D12_RESOURCE_STATE_VERTEX_AND_CONSTANT_BUFFER, group.instanceBuffer, "InstanceBuffer");

		group.instanceBufferView.BufferLocation = group.instanceBuffer->GetGPUVirtualAddress();
		group.instanceBufferView.SizeInBytes = instanceBufferSize;
		group.instanceBufferView.StrideInBytes = sizeof(InstanceData);
		return;

	}

	D3D12_HEAP_PROPERTIES heapProperties{};
	heapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
	heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	heapProperties.CreationNodeMask = 1;
	heapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC resourceDesc{};
	resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
	resourceDesc.Alignment = 0;
	resourceDesc.Width = instanceBufferSize;
	resourceDesc.Height = 1;
	resourceDesc.DepthOrArraySize = 1;
	resourceDesc.MipLevels = 1;
	resourceDesc.Format = DXGI_FORMAT_UNKNOWN;
	resourceDesc.SampleDesc.Count = 1;
	resourceDesc.SampleDesc.Quality = 0;
	resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
	resourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

	for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

		CoreUtilities::CheckHResult(
		    m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE, &resourceDesc,
		                                      D3D12_RESOURCE_STATE_GENERIC_READ, nullptr,
		                                      IID_PPV_ARGS(&group.instanceBuffers[frameIndex])),
		    "CreateCommittedResource InstanceBuffer");

		void *mappedData = nullptr;
		CoreUtilities::CheckHResult(group.instanceBuffers[frameIndex]->Map(0, nullptr, &mappedData),
		                            "InstanceBuffer Map");
		group.instanceBufferMappedData[frameIndex] = static_cast<uint8_t *>(mappedData);
		std::memcpy(mappedData, group.instances.data(), instanceBufferSize);

		group.instanceBufferViews[frameIndex].BufferLocation =
		    group.instanceBuffers[frameIndex]->GetGPUVirtualAddress();
		group.instanceBufferViews[frameIndex].SizeInBytes = instanceBufferSize;
		group.instanceBufferViews[frameIndex].StrideInBytes = sizeof(InstanceData);

	}

}

/// <summary>
/// 描画するModelとInstancingの群ごとに、Back Bufferの数だけ定数Bufferを作って開いたままにする。
/// SkinningするModelはBoneの行列の定数Bufferも作る。GPU Instancingを使わない描画のために、群の個体ごとの定数Bufferも作る。
/// </summary>
void D3D12Renderer::CreateConstantBuffer() {

	// 定数Bufferの大きさは256バイト境界に合わせる必要がある。
	const UINT constantBufferSize = (sizeof(SceneConstantBuffer) + 255) & ~255;
	const UINT skinningConstantBufferSize = (sizeof(SkinningConstantBuffer) + 255) & ~255;
	for (ModelInstance &model : m_modelInstances) {

		CreateMappedUploadBuffers(constantBufferSize, model.constantBuffers, model.constantBufferMappedData, "ConstantBuffer");
		if (model.useSkinning) {

			CreateMappedUploadBuffers(skinningConstantBufferSize, model.skinningConstantBuffers,
			                          model.skinningConstantBufferMappedData, "Skinning ConstantBuffer");

		}

	}
	for (InstancedModelGroup &group : m_instancedModelGroups) {

		CreateMappedUploadBuffers(constantBufferSize, group.constantBuffers, group.constantBufferMappedData,
		                          "Instanced ConstantBuffer");
		if (group.useSkinning) {

			CreateMappedUploadBuffers(skinningConstantBufferSize, group.skinningConstantBuffers,
			                          group.skinningConstantBufferMappedData, "Instanced Skinning ConstantBuffer");

		}
		group.nonInstancedConstantBuffers.resize(group.instances.size());
		group.nonInstancedConstantBufferMappedData.resize(group.instances.size());
		for (size_t constantBufferIndex = 0; constantBufferIndex < group.nonInstancedConstantBuffers.size();
		     ++constantBufferIndex) {

			CreateMappedUploadBuffers(constantBufferSize, group.nonInstancedConstantBuffers[constantBufferIndex],
			                          group.nonInstancedConstantBufferMappedData[constantBufferIndex],
			                          "NonInstanced ConstantBuffer");

		}

	}

}

/// <summary>
/// CPUから毎Frame書き込むBufferを、Back Bufferの数だけUpload Heapへ作り、開いた先を記録する。
/// </summary>
/// <param name="size">1つのBufferのバイト数</param>
/// <param name="buffers">作ったBufferの書き込み先</param>
/// <param name="mappedData">開いた先の書き込み先</param>
/// <param name="label">失敗時のMessageに使う名前</param>
void D3D12Renderer::CreateMappedUploadBuffers(UINT size, std::vector<ComPtr<ID3D12Resource>> &buffers,
                                              std::vector<uint8_t *> &mappedData, const std::string &label) {

	D3D12_HEAP_PROPERTIES heapProperties{};
	heapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
	heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	heapProperties.CreationNodeMask = 1;
	heapProperties.VisibleNodeMask = 1;
	D3D12_RESOURCE_DESC resourceDesc{};
	resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
	resourceDesc.Width = size;
	resourceDesc.Height = 1;
	resourceDesc.DepthOrArraySize = 1;
	resourceDesc.MipLevels = 1;
	resourceDesc.Format = DXGI_FORMAT_UNKNOWN;
	resourceDesc.SampleDesc.Count = 1;
	resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
	resourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;
	buffers.resize(m_frameBufferCount);
	mappedData.resize(m_frameBufferCount, nullptr);
	for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

		CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE, &resourceDesc,
		                                                              D3D12_RESOURCE_STATE_GENERIC_READ, nullptr,
		                                                              IID_PPV_ARGS(&buffers[frameIndex])),
		                            "CreateCommittedResource " + label);
		void *mapped = nullptr;
		CoreUtilities::CheckHResult(buffers[frameIndex]->Map(0, nullptr, &mapped), label + " Map");
		mappedData[frameIndex] = static_cast<uint8_t *>(mapped);

	}

}

/// <summary>
/// Back Bufferごとの、粒の頂点と定数のBufferを作る。
/// </summary>
void D3D12Renderer::CreateParticleBuffers() {

	const UINT particleVertexBufferSize = sizeof(ParticleVertex) * ParticleVertexBufferMaxVertexCount;

	D3D12_HEAP_PROPERTIES heapProperties{};
	heapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
	heapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	heapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	heapProperties.CreationNodeMask = 1;
	heapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC vertexBufferDesc{};
	vertexBufferDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
	vertexBufferDesc.Alignment = 0;
	vertexBufferDesc.Width = particleVertexBufferSize;
	vertexBufferDesc.Height = 1;
	vertexBufferDesc.DepthOrArraySize = 1;
	vertexBufferDesc.MipLevels = 1;
	vertexBufferDesc.Format = DXGI_FORMAT_UNKNOWN;
	vertexBufferDesc.SampleDesc.Count = 1;
	vertexBufferDesc.SampleDesc.Quality = 0;
	vertexBufferDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
	vertexBufferDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

	for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

		CoreUtilities::CheckHResult(
		    m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE, &vertexBufferDesc,
		                                      D3D12_RESOURCE_STATE_GENERIC_READ, nullptr,
		                                      IID_PPV_ARGS(&m_particleVertexBuffers[frameIndex])),
		    "CreateCommittedResource ParticleVertexBuffer");

		void *mappedVertexData = nullptr;
		CoreUtilities::CheckHResult(m_particleVertexBuffers[frameIndex]->Map(0, nullptr, &mappedVertexData),
		                            "ParticleVertexBuffer Map");
		m_particleVertexMappedData[frameIndex] = static_cast<ParticleVertex *>(mappedVertexData);

		m_particleVertexBufferViews[frameIndex].BufferLocation =
		    m_particleVertexBuffers[frameIndex]->GetGPUVirtualAddress();
		m_particleVertexBufferViews[frameIndex].SizeInBytes = particleVertexBufferSize;
		m_particleVertexBufferViews[frameIndex].StrideInBytes = sizeof(ParticleVertex);

	}

	const UINT constantBufferSize = (sizeof(SceneConstantBuffer) + 255) & ~255;

	D3D12_RESOURCE_DESC constantBufferDesc = vertexBufferDesc;
	constantBufferDesc.Width = constantBufferSize;

	for (UINT frameIndex = 0; frameIndex < m_frameBufferCount; ++frameIndex) {

		CoreUtilities::CheckHResult(
		    m_graphics.Device()->CreateCommittedResource(&heapProperties, D3D12_HEAP_FLAG_NONE, &constantBufferDesc,
		                                      D3D12_RESOURCE_STATE_GENERIC_READ, nullptr,
		                                      IID_PPV_ARGS(&m_particleConstantBuffers[frameIndex])),
		    "CreateCommittedResource Particle ConstantBuffer");

		void *mappedConstantData = nullptr;
		CoreUtilities::CheckHResult(m_particleConstantBuffers[frameIndex]->Map(0, nullptr, &mappedConstantData),
		                            "Particle ConstantBuffer Map");
		m_particleConstantBufferMappedData[frameIndex] = static_cast<uint8_t *>(mappedConstantData);

	}

}

/// <summary>
/// 内容が変わらないBufferをGPUへ送り、指定の状態にする。
/// </summary>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
/// <param name="bufferSize">bufferのSize</param>
/// <param name="finalState">Upload完了後のD3D12 Resource State</param>
/// <param name="destinationBuffer">Copy先Buffer Resource</param>
/// <param name="debugName">対象を識別するdebug名</param>
void D3D12Renderer::CreateStaticBuffer(const void *sourceData, UINT bufferSize, D3D12_RESOURCE_STATES finalState,
                        ComPtr<ID3D12Resource> &destinationBuffer, const char *debugName) {

	if (bufferSize == 0) {

		return;

	}

	const bool finishUploadBatch = !m_uploader.IsBatchActive();
	if (finishUploadBatch) {

		m_uploader.BeginBatch();

	}

	D3D12_HEAP_PROPERTIES defaultHeapProperties{};
	defaultHeapProperties.Type = D3D12_HEAP_TYPE_DEFAULT;
	defaultHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	defaultHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	defaultHeapProperties.CreationNodeMask = 1;
	defaultHeapProperties.VisibleNodeMask = 1;

	D3D12_RESOURCE_DESC resourceDesc{};
	resourceDesc.Dimension = D3D12_RESOURCE_DIMENSION_BUFFER;
	resourceDesc.Alignment = 0;
	resourceDesc.Width = bufferSize;
	resourceDesc.Height = 1;
	resourceDesc.DepthOrArraySize = 1;
	resourceDesc.MipLevels = 1;
	resourceDesc.Format = DXGI_FORMAT_UNKNOWN;
	resourceDesc.SampleDesc.Count = 1;
	resourceDesc.SampleDesc.Quality = 0;
	resourceDesc.Layout = D3D12_TEXTURE_LAYOUT_ROW_MAJOR;
	resourceDesc.Flags = D3D12_RESOURCE_FLAG_NONE;

	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&defaultHeapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &resourceDesc, D3D12_RESOURCE_STATE_COPY_DEST,
	                                                              nullptr, IID_PPV_ARGS(&destinationBuffer)),
	                            debugName);

	D3D12_HEAP_PROPERTIES uploadHeapProperties{};
	uploadHeapProperties.Type = D3D12_HEAP_TYPE_UPLOAD;
	uploadHeapProperties.CPUPageProperty = D3D12_CPU_PAGE_PROPERTY_UNKNOWN;
	uploadHeapProperties.MemoryPoolPreference = D3D12_MEMORY_POOL_UNKNOWN;
	uploadHeapProperties.CreationNodeMask = 1;
	uploadHeapProperties.VisibleNodeMask = 1;

	ComPtr<ID3D12Resource> uploadBuffer;
	CoreUtilities::CheckHResult(m_graphics.Device()->CreateCommittedResource(&uploadHeapProperties, D3D12_HEAP_FLAG_NONE,
	                                                              &resourceDesc, D3D12_RESOURCE_STATE_GENERIC_READ,
	                                                              nullptr, IID_PPV_ARGS(&uploadBuffer)),
	                            "CreateCommittedResource StaticBufferUpload");

	void *mappedData = nullptr;
	CoreUtilities::CheckHResult(uploadBuffer->Map(0, nullptr, &mappedData), "StaticBufferUpload Map");
	std::memcpy(mappedData, sourceData, bufferSize);
	uploadBuffer->Unmap(0, nullptr);

	ID3D12GraphicsCommandList *uploadCommandList = m_uploader.CommandList();
	uploadCommandList->CopyBufferRegion(destinationBuffer.Get(), 0, uploadBuffer.Get(), 0, bufferSize);

	D3D12_RESOURCE_BARRIER barrier{};
	barrier.Type = D3D12_RESOURCE_BARRIER_TYPE_TRANSITION;
	barrier.Transition.pResource = destinationBuffer.Get();
	barrier.Transition.Subresource = D3D12_RESOURCE_BARRIER_ALL_SUBRESOURCES;
	barrier.Transition.StateBefore = D3D12_RESOURCE_STATE_COPY_DEST;
	barrier.Transition.StateAfter = finalState;
	uploadCommandList->ResourceBarrier(1, &barrier);
	m_uploader.Keep(uploadBuffer);

	if (finishUploadBatch) {

		m_uploader.EndBatch();

	}

}

/// <summary>
/// CameraのView行列を作る。
/// </summary>
/// <returns>生成したView Matrixを返す。</returns>
DirectX::XMMATRIX D3D12Renderer::CreateViewMatrix() const {

	// Cameraの位置、注視点、上方向からView行列を作る。
	// LookAtなので、eyeを動かしてもtargetを見続ける。
	const DirectX::XMVECTOR eye = DirectX::XMLoadFloat3(&m_camera.eye);
	const DirectX::XMVECTOR target = DirectX::XMLoadFloat3(&m_camera.target);
	const DirectX::XMVECTOR up = DirectX::XMLoadFloat3(&m_camera.up);

	return DirectX::XMMatrixLookAtLH(eye, target, up);

}

/// <summary>
/// Cameraの画角と描画領域の縦横比から投影行列を作る。
/// </summary>
/// <returns>生成したProjection Matrixを返す。</returns>
DirectX::XMMATRIX D3D12Renderer::CreateProjectionMatrix() const {

	// 画面の縦横比に合わせて透視投影行列を作る。
	const float aspectRatio = static_cast<float>(m_clientWidth) / static_cast<float>(m_clientHeight);

	return DirectX::XMMatrixPerspectiveFovLH(DirectX::XMConvertToRadians(m_camera.fovY), aspectRatio,
	                                         m_camera.nearZ, m_camera.farZ);

}

/// <summary>
/// SpriteとTextを、画面の上に描く頂点へ組み立てる。
/// </summary>
void D3D12Renderer::BuildScreenUi() {

	m_spriteRenderer.BeginFrame(static_cast<float>(m_clientWidth), static_cast<float>(m_clientHeight));

	for (const RuntimeSprite &runtimeSprite : m_runtimeSprites) {

		if (runtimeSprite.data.visible == 0) {

			continue;

		}
		SpriteDrawData sprite;
		sprite.textureIndex = runtimeSprite.textureIndex;
		sprite.position = {runtimeSprite.data.position[0], runtimeSprite.data.position[1]};
		sprite.size = {runtimeSprite.data.size[0], runtimeSprite.data.size[1]};
		sprite.color = {runtimeSprite.data.color[0], runtimeSprite.data.color[1], runtimeSprite.data.color[2],
		                runtimeSprite.data.color[3]};
		sprite.layer = runtimeSprite.data.layer;
		sprite.usesRadialFill = runtimeSprite.data.radialFillEnabled != 0;
		sprite.radialFill = runtimeSprite.data.radialFill;
		sprite.sliced = runtimeSprite.data.sliced != 0;
		sprite.textureSize = runtimeSprite.textureSize;
		sprite.sliceBorders = {runtimeSprite.data.sliceBorders[0], runtimeSprite.data.sliceBorders[1],
		                       runtimeSprite.data.sliceBorders[2], runtimeSprite.data.sliceBorders[3]};
		sprite.sliceScale = {runtimeSprite.data.sliceScale[0], runtimeSprite.data.sliceScale[1]};
		m_spriteRenderer.DrawSprite(sprite);

	}

	m_textResources.AppendDraws(m_spriteRenderer);

}

/// <summary>
/// 粒の頂点を、今のBack BufferのBufferへ書く。
/// </summary>
void D3D12Renderer::BuildParticleVertices() {

	if (m_particleVertexMappedData[m_frameIndex] == nullptr) {

		return;

	}

	m_particleVertexCount = 0;
	m_particleVertices.Clear();

	const DirectX::XMVECTOR eye = DirectX::XMLoadFloat3(&m_camera.eye);
	const DirectX::XMVECTOR target = DirectX::XMLoadFloat3(&m_camera.target);
	const DirectX::XMVECTOR cameraUp = DirectX::XMLoadFloat3(&m_camera.up);
	const DirectX::XMVECTOR forward = DirectX::XMVector3Normalize(DirectX::XMVectorSubtract(target, eye));
	const DirectX::XMVECTOR right = DirectX::XMVector3Normalize(DirectX::XMVector3Cross(cameraUp, forward));
	const DirectX::XMVECTOR up = DirectX::XMVector3Normalize(DirectX::XMVector3Cross(forward, right));

	if (m_particleEffectManager == nullptr) {

		return;

	}
	m_particleVertexCount = m_particleVertices.Build(m_particleEffectManager->GetDrawParticles(), forward, right, up,
	                                                 m_particleTrailEnabled, m_particleVertexMappedData[m_frameIndex],
	                                                 [this](const std::string &texture) { return ResolveParticleTextureIndex(texture); });
	BuildPhysicsDebugVertices();

}

/// <summary>
/// 物理のDebug表示の線を、粒子の頂点Bufferの続きへ書き込む。
/// </summary>
void D3D12Renderer::BuildPhysicsDebugVertices() {

	m_physicsDebugStartVertex = m_particleVertexCount;
	m_physicsDebugVertexCount = 0;
	if (m_physicsSystem == nullptr) {

		return;

	}
	const PhysicsDebugVertices built = m_physicsDebugLines.Build(*m_physicsSystem, m_physicsDebugDrawEnabled,
	                                                             m_particleVertexMappedData[m_frameIndex], m_particleVertexCount,
	                                                             ParticleVertexBufferMaxVertexCount);
	m_particleVertexCount = built.vertexCount;
	m_physicsDebugStartVertex = built.debugStartVertex;
	m_physicsDebugVertexCount = built.debugVertexCount;

}

/// <summary>
/// Particle Texture Indexを設定値や登録情報から解決する。
/// </summary>
/// <param name="textureName">MaterialまたはModelが参照するTexture名</param>
/// <returns>解決したParticle Texture Indexを返す。</returns>
UINT D3D12Renderer::ResolveParticleTextureIndex(const std::string &textureName) {

	if (textureName.empty()) {

		return m_whiteTextureIndex;

	}

	std::filesystem::path texturePath = std::filesystem::path(textureName);
	const std::wstring cacheKey = NormalizeTextureCacheKey(texturePath);
	const auto iterator = m_particleTextureIndices.find(cacheKey);
	if (iterator != m_particleTextureIndices.end()) {

		return iterator->second;

	}

	const UINT textureIndex = CreateTextureFromFile(texturePath);
	m_particleTextureIndices.emplace(cacheKey, textureIndex);

	return textureIndex;

}

/// <summary>
/// このFrameのCameraと影の投影を決め、描画する全Model・Instancingの群・Particleの定数Bufferへ書き込む。
/// </summary>
void D3D12Renderer::UpdateConstantBuffer() {

	const DirectX::XMMATRIX view = CreateViewMatrix();
	const DirectX::XMMATRIX projection = CreateProjectionMatrix();
	const DirectionalShadowSettings shadowSettings{

	    m_shadowViewDistance, m_shadowCameraSize, m_shadowCameraDistance, m_shadowCameraNearZ,  m_shadowCameraFarZ,
	    m_shadowMapSize,      m_shadowNearSplit,  m_shadowMiddleSplit,    m_shadowBlendFraction};
	const float aspect = static_cast<float>(m_clientWidth) / static_cast<float>(m_clientHeight);
	m_shadowFrame = DirectionalShadowProjection::Create(
	    m_camera, m_sceneLightManager.GetDirectionalLightDirection(), aspect, shadowSettings);
	for (ModelInstance &model : m_modelInstances) {

		if (model.enabled) {

			UpdateModelConstants(model, view, projection);

		}

	}
	for (InstancedModelGroup &group : m_instancedModelGroups) {

		UpdateInstancedGroupConstants(group, view, projection);

	}
	UpdateParticleConstants(view, projection);

}

/// <summary>
/// 1つの物を描くための場面の定数（変換・光源・影・法線Mapの有無）を作る。HLSLの行列の並びに合わせて転置する。
/// 既存Custom ShaderのScene定数の配置は変えず、影の投影の欄には遠景の行列を渡す。
/// </summary>
/// <param name="world">物のWorld行列</param>
/// <param name="view">CameraのView行列</param>
/// <param name="projection">Cameraの投影行列</param>
/// <returns>定数Bufferへ書く値</returns>
SceneConstantBuffer D3D12Renderer::CreateSceneConstants(const DirectX::XMMATRIX &world, const DirectX::XMMATRIX &view,
                                                        const DirectX::XMMATRIX &projection) const {

	const DirectX::XMMATRIX lightViewProjection = m_shadowFrame.projections.back();
	SceneConstantBuffer constantBuffer{};
	DirectX::XMStoreFloat4x4(&constantBuffer.worldViewProjection, DirectX::XMMatrixTranspose(world * view * projection));
	DirectX::XMStoreFloat4x4(&constantBuffer.lightWorldViewProjection,
	                         DirectX::XMMatrixTranspose(world * lightViewProjection));
	DirectX::XMStoreFloat4x4(&constantBuffer.viewProjection, DirectX::XMMatrixTranspose(view * projection));
	DirectX::XMStoreFloat4x4(&constantBuffer.lightViewProjection, DirectX::XMMatrixTranspose(lightViewProjection));
	DirectX::XMStoreFloat4x4(&constantBuffer.world, DirectX::XMMatrixTranspose(world));
	m_sceneLightManager.FillSceneConstants(constantBuffer, m_camera.eye);
	constantBuffer.lightDirection.w = m_shadowFrame.constants.biases.z;
	constantBuffer.lightParams.z = m_normalTextureEnabled ? 1.0f : 0.0f;
	constantBuffer.lightParams.w = m_directionalShadowStrength;
	return constantBuffer;

}

/// <summary>
/// 1つのModelの場面の定数と、Skinningする場合はBoneの行列を書き込む。姿勢を固定したModelは保存した行列を使う。
/// </summary>
/// <param name="model">書き込むModel</param>
/// <param name="view">CameraのView行列</param>
/// <param name="projection">Cameraの投影行列</param>
void D3D12Renderer::UpdateModelConstants(ModelInstance &model, const DirectX::XMMATRIX &view,
                                         const DirectX::XMMATRIX &projection) {

	const SceneConstantBuffer constantBuffer = CreateSceneConstants(CreateWorldMatrix(model.transform), view, projection);
	std::memcpy(model.constantBufferMappedData[m_frameIndex], &constantBuffer, sizeof(constantBuffer));
	if (!model.useSkinning || model.skinningConstantBufferMappedData[m_frameIndex] == nullptr) {

		return;

	}
	SkinningConstantBuffer skinningConstantBuffer{};
	if (model.visual.poseFrozen) {

		skinningConstantBuffer = model.visual.frozenPose;

	} else {

		BuildSkinningConstantBuffer(model, skinningConstantBuffer);

	}
	std::memcpy(model.skinningConstantBufferMappedData[m_frameIndex], &skinningConstantBuffer,
	            sizeof(skinningConstantBuffer));

}

/// <summary>
/// Instancingの群の見える個体を選び直し、群の定数・Boneの行列・半透明を含む群の奥からの並びを書き込む。
/// GPU Instancingを使わない設定では、個体ごとの定数も書き込む。
/// </summary>
/// <param name="group">書き込む群</param>
/// <param name="view">CameraのView行列</param>
/// <param name="projection">Cameraの投影行列</param>
void D3D12Renderer::UpdateInstancedGroupConstants(InstancedModelGroup &group, const DirectX::XMMATRIX &view,
                                                  const DirectX::XMMATRIX &projection) {

	if (group.visibility.IsPrepared()) {

		group.visibility.Update(view * projection, m_shadowFrame.projections);

	}
	// 個体のWorld行列はInstanceのBufferから読むので、群の定数のWorldは単位行列にする。
	const SceneConstantBuffer constantBuffer = CreateSceneConstants(DirectX::XMMatrixIdentity(), view, projection);
	std::memcpy(group.constantBufferMappedData[m_frameIndex], &constantBuffer, sizeof(constantBuffer));
	if (group.useSkinning && group.skinningConstantBufferMappedData[m_frameIndex] != nullptr) {

		SkinningConstantBuffer skinningConstantBuffer{};
		BuildSkinningConstantBuffer(group, skinningConstantBuffer);
		std::memcpy(group.skinningConstantBufferMappedData[m_frameIndex], &skinningConstantBuffer,
		            sizeof(skinningConstantBuffer));

	}
	if (group.hasNonOpaqueSubMeshes && group.instanceBufferMappedData[m_frameIndex] != nullptr) {

		SortInstancesBackToFront(group);
		std::memcpy(group.instanceBufferMappedData[m_frameIndex], group.drawInstances.data(),
		            group.drawInstances.size() * sizeof(InstanceData));

	}
	if (m_gpuInstancingEnabled) {

		return;

	}
	const std::vector<InstanceData> &nonInstancedDrawInstances =
	    group.hasNonOpaqueSubMeshes ? group.drawInstances : group.instances;
	for (size_t instanceIndex = 0; instanceIndex < nonInstancedDrawInstances.size(); ++instanceIndex) {

		const SceneConstantBuffer nonInstancedConstantBuffer = CreateSceneConstants(
		    DirectX::XMLoadFloat4x4(&nonInstancedDrawInstances[instanceIndex].world), view, projection);
		std::memcpy(group.nonInstancedConstantBufferMappedData[instanceIndex][m_frameIndex], &nonInstancedConstantBuffer,
		            sizeof(nonInstancedConstantBuffer));

	}

}

/// <summary>
/// 半透明を重ねて描けるよう、群の個体をCameraから遠い順に並べ直してdrawInstancesへ入れる。
/// </summary>
/// <param name="group">並べ直す群</param>
void D3D12Renderer::SortInstancesBackToFront(InstancedModelGroup &group) const {

	const DirectX::XMFLOAT3 eye = m_camera.eye;
	const auto distanceSquared = [&eye](const InstanceData &instance) {

		const float x = instance.world._41 - eye.x;
		const float y = instance.world._42 - eye.y;
		const float z = instance.world._43 - eye.z;
		return x * x + y * y + z * z;

	};
	group.drawInstances = group.instances;
	std::sort(group.drawInstances.begin(), group.drawInstances.end(),
	          [&distanceSquared](const InstanceData &left, const InstanceData &right) {
		          return distanceSquared(left) > distanceSquared(right);
	          });

}

/// <summary>
/// Particleの定数（CameraのView投影）を書き込む。粒の頂点はWorld座標なのでWorldは単位行列にする。
/// </summary>
/// <param name="view">CameraのView行列</param>
/// <param name="projection">Cameraの投影行列</param>
void D3D12Renderer::UpdateParticleConstants(const DirectX::XMMATRIX &view, const DirectX::XMMATRIX &projection) {

	if (m_particleConstantBufferMappedData[m_frameIndex] == nullptr) {

		return;

	}
	SceneConstantBuffer particleConstantBuffer{};
	DirectX::XMStoreFloat4x4(&particleConstantBuffer.worldViewProjection, DirectX::XMMatrixTranspose(view * projection));
	DirectX::XMStoreFloat4x4(&particleConstantBuffer.viewProjection, DirectX::XMMatrixTranspose(view * projection));
	DirectX::XMStoreFloat4x4(&particleConstantBuffer.world, DirectX::XMMatrixIdentity());
	std::memcpy(m_particleConstantBufferMappedData[m_frameIndex], &particleConstantBuffer, sizeof(particleConstantBuffer));

}

/// <summary>
/// Mapped Constant / Instance BufferをUnmapし、再生成可能な状態へ戻す。
/// </summary>
/// <param name="unmapParticleBuffers">Model再構築時にParticle用Mapped Bufferも解除する場合はtrue</param>
void D3D12Renderer::UnmapConstantBuffers(bool unmapParticleBuffers) {

	for (ModelInstance &model : m_modelInstances) {

		UnmapOpenBuffers(model.constantBuffers, model.constantBufferMappedData, model.constantBuffers.size());
		UnmapOpenBuffers(model.skinningConstantBuffers, model.skinningConstantBufferMappedData,
		                 model.skinningConstantBuffers.size());

	}
	for (InstancedModelGroup &group : m_instancedModelGroups) {

		UnmapOpenBuffers(group.instanceBuffers, group.instanceBufferMappedData, m_frameBufferCount);
		UnmapOpenBuffers(group.constantBuffers, group.constantBufferMappedData, group.constantBuffers.size());
		UnmapOpenBuffers(group.skinningConstantBuffers, group.skinningConstantBufferMappedData,
		                 group.skinningConstantBuffers.size());
		for (size_t constantBufferIndex = 0; constantBufferIndex < group.nonInstancedConstantBuffers.size();
		     ++constantBufferIndex) {

			UnmapOpenBuffers(group.nonInstancedConstantBuffers[constantBufferIndex],
			                 group.nonInstancedConstantBufferMappedData[constantBufferIndex],
			                 group.nonInstancedConstantBuffers[constantBufferIndex].size());

		}

	}
	if (unmapParticleBuffers) {

		UnmapOpenBuffers(m_particleVertexBuffers, m_particleVertexMappedData, m_frameBufferCount);
		UnmapOpenBuffers(m_particleConstantBuffers, m_particleConstantBufferMappedData, m_frameBufferCount);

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
