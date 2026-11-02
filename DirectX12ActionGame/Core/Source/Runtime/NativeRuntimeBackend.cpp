#include "pch.h"

#include "NativeRuntimeBackend.h"

#include "CoreBuildSettings.h"
#include "CoreUtilities.h"
#include "EffekseerSystem.h"
#include "FpsCounter.h"
#include "InputManager.h"
#include "NativeSubsystems.h"
#include "PreparedAssetCache.h"
#include "RenderingSystem.h"
#include "TimeManager.h"
#include "WindowSystem.h"

namespace {

/// <summary>
/// Default Cameraを生成する。
/// </summary>
/// <returns>生成したDefault Cameraを返す。</returns>
CoreCameraData CreateDefaultCamera() {

	CoreCameraData camera{};
	camera.position[0] = 0.0f;
	camera.position[1] = 1.4f;
	camera.position[2] = -2.5f;
	camera.forward[0] = 0.0f;
	camera.forward[1] = -0.5f;
	camera.forward[2] = 2.5f;
	camera.up[0] = 0.0f;
	camera.up[1] = 1.0f;
	camera.up[2] = 0.0f;
	camera.fovYDegrees = 50.0f;
	camera.nearZ = 0.1f;
	camera.farZ = 100.0f;
	return camera;

}

} // namespace

/// <summary>
/// Window、Rendering、Audio、Physics、ParticleのFrame順と生存期間を調停する。
/// </summary>
class NativeRuntimeBackend::Implementation {
public:
	// Prepared Assetsを保持する。
	PreparedAssetCache preparedAssets;
	// Native Subsystemsを保持する。
	NativeSubsystems nativeSubsystems;
	// Renderingを保持する。
	RenderingSystem rendering;
	// Fps Counterを保持する。
	FpsCounter fpsCounter;
	// Windowを保持する。
	WindowSystem window;
	// Cameraを保持する。
	CoreCameraData camera = CreateDefaultCamera();
	// Window Modeを保持する。
	CoreWindowMode windowMode = CoreWindowMode_Windowed;
	// Com Initializedかどうかを保持する。
	bool comInitialized = false;
	// Initializedかどうかを保持する。
	bool initialized = false;

};

/// <summary>
/// Native Runtime Backendを初期化する。
/// </summary>
NativeRuntimeBackend::NativeRuntimeBackend() : m_implementation(std::make_unique<Implementation>()) {

}

/// <summary>
/// Native Runtime Backendを破棄する。
/// </summary>
NativeRuntimeBackend::~NativeRuntimeBackend() {

	try {

		Shutdown();

	} catch (...) {

	}

}

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
/// <param name="settings">Initializeへ適用する設定Data</param>
void NativeRuntimeBackend::Initialize(const CoreBuildSettings &settings) {

	if (m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendはすでに初期化されています。");

	}

	m_implementation->camera = CreateDefaultCamera();
	m_implementation->window.Initialize(settings);

	const HRESULT coInitializeResult = CoInitializeEx(nullptr, COINIT_MULTITHREADED);
	if (SUCCEEDED(coInitializeResult)) {

		m_implementation->comInitialized = true;

	} else if (coInitializeResult != RPC_E_CHANGED_MODE) {

		m_implementation->window.Shutdown();
		CoreUtilities::CheckHResult(coInitializeResult, "CoInitializeEx");

	}

	try {

		const DirectX::XMFLOAT3 gravity = {settings.gravity[0], settings.gravity[1], settings.gravity[2]};
		m_implementation->nativeSubsystems.Initialize(gravity, m_implementation->camera);

		const NativeAudioDebugState audioDebugState = m_implementation->nativeSubsystems.GetAudioDebugState();
		m_implementation->rendering.Initialize(m_implementation->window, settings, m_implementation->preparedAssets,
		                                       m_implementation->nativeSubsystems.Physics(),
		                                       m_implementation->nativeSubsystems.Particles(),
		                                       audioDebugState.initializationTimeMilliseconds);
		m_implementation->rendering.SetCamera(m_implementation->camera);

		InputManager::Initialize();
		TimeManager::Reset();
		TimeManager::SetFixedDeltaTime(settings.physicsFixedDeltaSeconds);
		m_implementation->initialized = true;
		m_implementation->windowMode = CoreWindowMode_Windowed;

		if (settings.windowMode == CoreWindowMode_Fullscreen) {

			SetWindowMode(CoreWindowMode_Fullscreen);

		}

	} catch (...) {

		m_implementation->rendering.Shutdown();
		m_implementation->nativeSubsystems.Shutdown();
		InputManager::Shutdown();
		m_implementation->window.Shutdown();
		if (m_implementation->comInitialized) {

			CoUninitialize();
			m_implementation->comInitialized = false;

		}
		throw;

	}

}

/// <summary>
/// Eventsを処理し、非Active・最小化中はFrameを休止する。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool NativeRuntimeBackend::PumpEvents() {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}

	if (!m_implementation->window.WaitUntilActive()) {

		return false;

	}

	// C# Updateより先に、このFrameのKeyboard / Mouse / Gamepad状態を確定する。
	InputManager::Update(m_implementation->window.Handle());

	std::uint32_t clientWidth = 0;
	std::uint32_t clientHeight = 0;
	m_implementation->window.GetClientSize(clientWidth, clientHeight);
	if (clientWidth > 0 && clientHeight > 0) {

		m_implementation->rendering.Resize(clientWidth, clientHeight);

	}

	return true;

}

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void NativeRuntimeBackend::Update(float deltaSeconds) {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}

	TimeManager::Update(deltaSeconds);
	const double frameDeltaSeconds = TimeManager::DeltaTime();
	m_implementation->fpsCounter.Update(frameDeltaSeconds);

	// Renderingが所有するAnimation/Swayの前処理だけを先に進め、
	// Physics World自体のStepはNativeSubsystemsが所有する。
	m_implementation->rendering.UpdateAnimations(frameDeltaSeconds);
	m_implementation->rendering.PreparePhysicsFrame();
	m_implementation->nativeSubsystems.UpdatePhysics(frameDeltaSeconds, TimeManager::FixedDeltaTime());
	m_implementation->rendering.ApplyPhysicsFrame();
	m_implementation->nativeSubsystems.UpdateParticles(static_cast<float>(frameDeltaSeconds));
	m_implementation->rendering.Effekseer().Update(static_cast<float>(frameDeltaSeconds));
	m_implementation->nativeSubsystems.UpdateAudio(static_cast<float>(frameDeltaSeconds));

	const NativeAudioDebugState nativeAudioState = m_implementation->nativeSubsystems.GetAudioDebugState();
	RenderingAudioDebugData renderingAudioState;
	renderingAudioState.outputDeviceNames = nativeAudioState.outputDeviceNames;
	renderingAudioState.defaultOutputDeviceName = nativeAudioState.defaultOutputDeviceName;
	renderingAudioState.currentOutputDeviceName = nativeAudioState.currentOutputDeviceName;
	renderingAudioState.selectedOutputDeviceIndex = nativeAudioState.selectedOutputDeviceIndex;
	const int selectedAudioDeviceIndex = m_implementation->rendering.UpdateDebugUi(
	    frameDeltaSeconds, m_implementation->fpsCounter.Fps(), InputManager::IsKeyPressed(VK_F1), renderingAudioState);
	m_implementation->nativeSubsystems.SetSelectedAudioOutputDeviceIndex(selectedAudioDeviceIndex);

}

/// <summary>
/// Frameを開始する。
/// </summary>
void NativeRuntimeBackend::BeginFrame() {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}

	// Scene.Renderで同期された最新CameraをAudio Listenerにも同じFrameで使う。
	m_implementation->nativeSubsystems.UpdateAudioListener(m_implementation->camera, TimeManager::DeltaTime());
	m_implementation->rendering.BeginFrame();

}

/// <summary>
/// Frameを終了する。
/// </summary>
void NativeRuntimeBackend::EndFrame() {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}

	m_implementation->rendering.EndFrame();
	// BackBufferのClear/DrawとPresentが完了した最初のFrameで初めてWindowを表示する。
	m_implementation->window.ShowAfterFirstPresent();

}

/// <summary>
/// Window Modeを設定する。
/// </summary>
/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
void NativeRuntimeBackend::SetWindowMode(CoreWindowMode windowMode) {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}
	if (m_implementation->windowMode == windowMode) {

		return;

	}

	if (windowMode == CoreWindowMode_Fullscreen) {

		const bool exclusiveFullscreen = m_implementation->rendering.SetFullscreen(true);
		if (!exclusiveFullscreen) {

			m_implementation->window.EnterBorderlessFullscreen();

		}

	} else if (m_implementation->window.IsBorderlessFullscreen()) {

		m_implementation->window.ExitBorderlessFullscreen();

	} else {

		m_implementation->rendering.SetFullscreen(false);

	}

	// Fullscreen切替直後にSwapChainとClient Sizeを揃え、古いSizeでPresentしない。
	std::uint32_t clientWidth = 0;
	std::uint32_t clientHeight = 0;
	m_implementation->window.GetClientSize(clientWidth, clientHeight);
	if (clientWidth > 0 && clientHeight > 0) {

		m_implementation->rendering.Resize(clientWidth, clientHeight);

	}
	m_implementation->windowMode = windowMode;

}

/// <summary>
/// Windowedの描画領域の大きさを変更し、SwapChainを同期する。
/// </summary>
/// <param name="width">Client領域の横幅</param>
/// <param name="height">Client領域の縦幅</param>
void NativeRuntimeBackend::SetWindowSize(std::uint32_t width, std::uint32_t height) {

	if (!m_implementation->initialized || m_implementation->windowMode != CoreWindowMode_Windowed) {

		throw std::runtime_error("ウィンドウの大きさは初期化済みのウィンドウモードでのみ変更できます。");

	}
	m_implementation->window.SetWindowSize(width, height);
	m_implementation->rendering.Resize(width, height);

}

/// <summary>
/// Client Sizeを取得する。
/// </summary>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
void NativeRuntimeBackend::GetClientSize(std::uint32_t &width, std::uint32_t &height) const {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}
	m_implementation->window.GetClientSize(width, height);

}

/// <summary>
/// Cursor Lock状態を設定する。
/// </summary>
/// <param name="locked">Window内へ固定して非表示にする場合はtrue</param>
void NativeRuntimeBackend::SetCursorLocked(bool locked) {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}
	m_implementation->window.SetCursorLocked(locked);

}

/// <summary>
/// Cursor Lock要求中か返す。
/// </summary>
/// <returns>Cursor Lock要求中ならtrue</returns>
bool NativeRuntimeBackend::IsCursorLocked() const {

	return m_implementation->initialized && m_implementation->window.IsCursorLocked();

}

/// <summary>
/// Debug UIが表示中か返す。
/// </summary>
/// <returns>表示中ならtrue</returns>
bool NativeRuntimeBackend::IsDebugUiVisible() const {

	return m_implementation->initialized && m_implementation->rendering.IsDebugUiVisible();

}

/// <summary>
/// 直近計測区間のFrames Per Secondを取得する。
/// </summary>
/// <returns>現在のFrames Per Secondを返す。</returns>
double NativeRuntimeBackend::GetFps() const {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}
	return m_implementation->fpsCounter.Fps();

}

/// <summary>
/// Cameraを設定する。
/// </summary>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
void NativeRuntimeBackend::SetCamera(const CoreCameraData &camera) {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}
	m_implementation->camera = camera;
	m_implementation->rendering.SetCamera(camera);

}

/// <summary>
/// Skyboxと距離Fogを描画担当へ配送する。
/// </summary>
/// <param name="environment">描画する環境設定</param>
void NativeRuntimeBackend::SetEnvironment(const CoreEnvironmentData &environment) {

	m_implementation->rendering.SetEnvironment(environment);

}

/// <summary>
/// デカール一覧を描画担当へ配送する。
/// </summary>
/// <param name="decals">投影箱の一覧</param>
void NativeRuntimeBackend::SetDecals(const std::vector<DecalDrawData> &decals) {

	m_implementation->rendering.SetDecals(decals);

}

/// <summary>
/// Render Settingsを設定する。
/// </summary>
/// <param name="renderSettings">描画へ反映する設定Data</param>
void NativeRuntimeBackend::SetRenderSettings(const CoreRenderSettingsData &renderSettings) {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}
	m_implementation->rendering.SetRenderSettings(renderSettings);

}

/// <summary>
/// Model Assetを事前準備する。
/// </summary>
/// <param name="configPath">Model設定AssetのPath</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
void NativeRuntimeBackend::PrepareModelAsset(const std::filesystem::path &configPath, bool useSkinning,
                                             bool useMorphTargets) {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}
	m_implementation->preparedAssets.PrepareModel(configPath, useSkinning, useMorphTargets);

}

/// <summary>
/// Texture Assetを事前準備する。
/// </summary>
/// <param name="texturePath">Texture AssetのPath</param>
void NativeRuntimeBackend::PrepareTextureAsset(const std::filesystem::path &texturePath) {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}
	m_implementation->preparedAssets.PrepareTexture(texturePath);

}

/// <summary>
/// Audio Assetを事前準備する。
/// </summary>
/// <param name="audioPath">Audio AssetのPath</param>
/// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
void NativeRuntimeBackend::PrepareAudioAsset(const std::filesystem::path &audioPath, bool spatial) {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}
	m_implementation->nativeSubsystems.PrepareAudioAsset(audioPath, spatial);

}

/// <summary>
/// Font Assetを事前準備する。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
void NativeRuntimeBackend::PrepareFontAsset(const CoreFontCreateData &fontData) {

	if (!m_implementation->initialized) {

		throw std::runtime_error("NativeRuntimeBackendは初期化されていません。");

	}
	m_implementation->preparedAssets.PrepareFont(fontData);

}

/// <summary>
/// Key Downかどうかを確認する。
/// </summary>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool NativeRuntimeBackend::IsKeyDown(int virtualKey) const {

	return InputManager::IsKeyDown(virtualKey);

}

/// <summary>
/// Key Pressedかどうかを確認する。
/// </summary>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool NativeRuntimeBackend::IsKeyPressed(int virtualKey) const {

	return InputManager::IsKeyPressed(virtualKey);

}

/// <summary>
/// Key Releasedかどうかを確認する。
/// </summary>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <returns>このFrameで離された場合はtrue</returns>
bool NativeRuntimeBackend::IsKeyReleased(int virtualKey) const {

	return InputManager::IsKeyReleased(virtualKey);

}

/// <summary>
/// Mouse Deltaを取得する。
/// </summary>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT2 NativeRuntimeBackend::GetMouseDelta() const {

	return InputManager::GetMouseDelta();

}

/// <summary>
/// 指定Gamepad Slotの現在状態を取得する。
/// </summary>
/// <param name="gamepadIndex">0始まりのGamepad Slot</param>
/// <returns>指定SlotのGamepad状態を返す。</returns>
CoreGamepadState NativeRuntimeBackend::GetGamepadState(int gamepadIndex) const {

	return InputManager::GetGamepadState(gamepadIndex);

}

/// <summary>
/// 接続中の全GamepadへRumbleを送る。
/// </summary>
/// <param name="lowFrequency">低周波モーターの強さ（0から1）</param>
/// <param name="highFrequency">高周波モーターの強さ（0から1）</param>
/// <param name="durationMilliseconds">Rumbleの持続時間（ミリ秒）</param>
void NativeRuntimeBackend::SetGamepadRumble(float lowFrequency, float highFrequency,
                                            std::uint32_t durationMilliseconds) {

	InputManager::SetGamepadRumble(lowFrequency, highFrequency, durationMilliseconds);

}

/// <summary>
/// Modelを生成する。
/// </summary>
/// <param name="createData">createへ適用するData</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>生成したModelを返す。</returns>
std::uint64_t NativeRuntimeBackend::CreateModel(const CoreModelCreateData &createData, const Transform &transform) {

	return m_implementation->rendering.CreateModel(createData, transform);

}

/// <summary>
/// Modelを破棄する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void NativeRuntimeBackend::DestroyModel(std::uint64_t modelId) {

	m_implementation->rendering.DestroyModel(modelId);

}

/// <summary>
/// Model Transformを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void NativeRuntimeBackend::SetModelTransform(std::uint64_t modelId, const Transform &transform) {

	m_implementation->rendering.SetModelTransform(modelId, transform);

}

/// <summary>
/// Model Materialを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void NativeRuntimeBackend::SetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot,
                                            std::uint64_t materialId) {

	m_implementation->rendering.SetModelMaterial(modelId, materialSlot, materialId);

}

/// <summary>
/// Model Materialを初期状態へ戻す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
void NativeRuntimeBackend::ResetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot) {

	m_implementation->rendering.ResetModelMaterial(modelId, materialSlot);

}

/// <summary>
/// Model Enabledを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void NativeRuntimeBackend::SetModelEnabled(std::uint64_t modelId, bool enabled) {

	m_implementation->rendering.SetModelEnabled(modelId, enabled);

}

/// <summary>
/// Model Animationを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="clipName">再生するAnimation Clip名</param>
/// <param name="restart">先頭から再開する場合はtrue</param>
void NativeRuntimeBackend::SetModelAnimation(std::uint64_t modelId, std::string_view clipName, bool restart) {

	m_implementation->rendering.SetModelAnimation(modelId, clipName, restart);

}

/// <summary>
/// Model Animation Playbackを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="loop">Loop再生する場合はtrue</param>
/// <param name="speed">再生または移動に使用するSpeed</param>
void NativeRuntimeBackend::SetModelAnimationPlayback(std::uint64_t modelId, bool loop, float speed) {

	m_implementation->rendering.SetModelAnimationPlayback(modelId, loop, speed);

}

/// <summary>
/// 現在Clipの指定秒へ移り、切替中の補間と揺れ物を再同期する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="seconds">0以上の有限秒。準備済みClipの終端を超える値は終端へ収める</param>
void NativeRuntimeBackend::SetModelAnimationTime(std::uint64_t modelId, float seconds) {

	m_implementation->rendering.SetModelAnimationTime(modelId, seconds);

}

/// <summary>
/// 再生中Clipの現在秒と全長を取得する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>現在秒と全長秒の組。繰返し時の現在秒はClip内へ戻る</returns>
std::pair<double, double> NativeRuntimeBackend::GetModelAnimationClock(std::uint64_t modelId) const {

	return m_implementation->rendering.GetModelAnimationClock(modelId);

}

/// <summary>
/// Model Animation Finishedかどうかを確認する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool NativeRuntimeBackend::IsModelAnimationFinished(std::uint64_t modelId) const {

	return m_implementation->rendering.IsModelAnimationFinished(modelId);

}

/// <summary>
/// 現在のAnimation時刻でのSkeleton NodeのModel空間位置を取得する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="nodeName">Skeleton Node名</param>
/// <param name="outPosition">見つかった場合のModel空間位置</param>
/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
bool NativeRuntimeBackend::TryGetModelNodePosition(std::uint64_t modelId, std::string_view nodeName,
                                                   DirectX::XMFLOAT3 &outPosition) const {

	return m_implementation->rendering.TryGetModelNodePosition(modelId, nodeName, outPosition);

}

/// <summary>
/// Skeleton NodeのLocal回転へ、Animationの上から重ねる回転Offsetを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="nodeName">Skeleton Node名</param>
/// <param name="rotation">重ねる回転（Quaternion）</param>
/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
bool NativeRuntimeBackend::SetModelNodeRotationOffset(std::uint64_t modelId, std::string_view nodeName,
                                                      const DirectX::XMFLOAT4 &rotation) {

	return m_implementation->rendering.SetModelNodeRotationOffset(modelId, nodeName, rotation);

}

/// <summary>
/// Animationの上から重ねた回転Offsetをすべて外す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void NativeRuntimeBackend::ClearModelNodeRotationOffsets(std::uint64_t modelId) {

	m_implementation->rendering.ClearModelNodeRotationOffsets(modelId);

}

/// <summary>
/// 次のClip切り替えから使うCrossfadeの秒数を設定する。0ならカットで切り替える。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="seconds">補間にかける秒数</param>
void NativeRuntimeBackend::SetModelAnimationCrossfade(std::uint64_t modelId, float seconds) {

	m_implementation->rendering.SetModelAnimationCrossfade(modelId, seconds);

}

/// <summary>
/// 同一Modelの表示Poseを複写し、AnimationとSwayを固定する。
/// </summary>
/// <param name="destinationId">固定表示先のRuntime ID</param>
/// <param name="sourceId">表示Poseの取得元Runtime ID</param>
void NativeRuntimeBackend::CopyModelPoseFrom(std::uint64_t destinationId, std::uint64_t sourceId) {

	m_implementation->rendering.CopyModelPoseFrom(destinationId, sourceId);

}

/// <summary>
/// Instanceだけの色・Alpha・合成方法を設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="tint">RGB倍率とAlpha倍率</param>
/// <param name="blendMode">Instance固有の合成方法</param>
void NativeRuntimeBackend::SetModelTintOverride(std::uint64_t modelId, const DirectX::XMFLOAT4 &tint,
                                                CoreBlendMode blendMode) {

	m_implementation->rendering.SetModelTintOverride(modelId, tint, blendMode);

}

/// <summary>
/// 非Instanced Modelの描画層を設定する。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="renderLayer">Sceneまたは画面効果後</param>
void NativeRuntimeBackend::SetModelRenderLayer(std::uint64_t modelId, CoreRenderLayer renderLayer) {

	m_implementation->rendering.SetModelRenderLayer(modelId, renderLayer);

}

/// <summary>
/// 対象Modelのデカール受信を描画担当へ渡す。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="receivesDecals">投影を受けるか</param>
void NativeRuntimeBackend::SetModelReceivesDecals(std::uint64_t modelId, bool receivesDecals) {

	m_implementation->rendering.SetModelReceivesDecals(modelId, receivesDecals);

}

/// <summary>
/// 指定した元SlotをこのModel Instanceだけ非表示にする。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="slots">非表示にする元Slot名</param>
void NativeRuntimeBackend::SetModelHiddenSourceSlots(std::uint64_t modelId, const std::vector<std::string> &slots) {

	m_implementation->rendering.SetModelHiddenSourceSlots(modelId, slots);

}

/// <summary>
/// 非Instanced Modelの全SlotのMaterialを上書きする。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="materialId">共有Material ID。0で解除</param>
void NativeRuntimeBackend::SetModelMaterialForAllSlots(std::uint64_t modelId, std::uint64_t materialId) {

	m_implementation->rendering.SetModelMaterialForAllSlots(modelId, materialId);

}

/// <summary>
/// 独立したMorph Weightを置き換える。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="requests">名前とWeight</param>
void NativeRuntimeBackend::SetModelMorphWeights(std::uint64_t modelId,
                                                const std::vector<std::pair<std::string, float>> &requests) {

	m_implementation->rendering.SetModelMorphWeights(modelId, requests);

}

/// <summary>
/// 読み込み済みModelのMorph名を取得する。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <returns>改行区切りのUTF-8名</returns>
std::string NativeRuntimeBackend::GetModelMorphNames(std::uint64_t modelId) {

	return m_implementation->rendering.GetModelMorphNames(modelId);

}

/// <summary>
/// Model Morphを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="targetName">AnimationまたはMorphの対象名</param>
/// <param name="weight">Morph Targetへ適用するWeight</param>
void NativeRuntimeBackend::SetModelMorph(std::uint64_t modelId, std::string_view targetName, float weight) {

	m_implementation->rendering.SetModelMorph(modelId, targetName, weight);

}

/// <summary>
/// Model Morphsをクリアする。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void NativeRuntimeBackend::ClearModelMorphs(std::uint64_t modelId) {

	m_implementation->rendering.ClearModelMorphs(modelId);

}

/// <summary>
/// Materialを生成する。
/// </summary>
/// <returns>生成したMaterialを返す。</returns>
std::uint64_t NativeRuntimeBackend::CreateMaterial() {

	return m_implementation->rendering.CreateMaterial();

}

/// <summary>
/// Materialを破棄する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void NativeRuntimeBackend::DestroyMaterial(std::uint64_t materialId) {

	m_implementation->rendering.DestroyMaterial(materialId);

}

/// <summary>
/// Material Builtin Shaderを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderName">BuiltinまたはCustom Shader名</param>
void NativeRuntimeBackend::SetMaterialBuiltinShader(std::uint64_t materialId, std::string_view shaderName) {

	m_implementation->rendering.SetMaterialBuiltinShader(materialId, shaderName);

}

/// <summary>
/// Material Custom Shaderを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderAssetPath">shaderAssetのLogical PathまたはFile Path</param>
void NativeRuntimeBackend::SetMaterialCustomShader(std::uint64_t materialId, std::string_view shaderAssetPath) {

	m_implementation->rendering.SetMaterialCustomShader(materialId, shaderAssetPath);

}

/// <summary>
/// Material Floatを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="parameterName">Material Parameter名</param>
/// <param name="value">Material float Parameterへ設定する値</param>
void NativeRuntimeBackend::SetMaterialFloat(std::uint64_t materialId, std::string_view parameterName, float value) {

	m_implementation->rendering.SetMaterialFloat(materialId, parameterName, value);

}

/// <summary>
/// Material Vector4を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="parameterName">Material Parameter名</param>
/// <param name="value">SetMaterialVector4へ適用する値</param>
void NativeRuntimeBackend::SetMaterialVector4(std::uint64_t materialId, std::string_view parameterName,
                                              const std::array<float, 4> &value) {

	m_implementation->rendering.SetMaterialVector4(materialId, parameterName, value);

}

/// <summary>
/// Material Textureを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="textureName">MaterialまたはModelが参照するTexture名</param>
/// <param name="texturePath">Texture AssetのPath</param>
void NativeRuntimeBackend::SetMaterialTexture(std::uint64_t materialId, std::string_view textureName,
                                              const std::filesystem::path &texturePath) {

	m_implementation->rendering.SetMaterialTexture(materialId, textureName, texturePath);

}

/// <summary>
/// Material Visibleを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="visible">描画対象にする場合はtrue</param>
void NativeRuntimeBackend::SetMaterialVisible(std::uint64_t materialId, bool visible) {

	m_implementation->rendering.SetMaterialVisible(materialId, visible);

}

/// <summary>
/// 元の合成方法とSlot名で演出の描画対象を制限する。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="opaqueOnly">元SlotがOpaqueの時だけ表示するか</param>
/// <param name="excludedSlots">除外する元Slot名</param>
void NativeRuntimeBackend::SetMaterialSurfaceSelection(std::uint64_t materialId, bool opaqueOnly,
                                                       const std::vector<std::string> &excludedSlots) {

	m_implementation->rendering.SetMaterialSurfaceSelection(materialId, opaqueOnly, excludedSlots);

}

/// <summary>
/// Slotの元TextureとDiffuse色を演出Materialへ引き継ぐかを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="enabled">継承する場合はtrue</param>
void NativeRuntimeBackend::SetMaterialSurfaceInheritance(std::uint64_t materialId, bool enabled) {

	m_implementation->rendering.SetMaterialSurfaceInheritance(materialId, enabled);

}

/// <summary>
/// 描画用途に対応するPSOを再生前にCacheへ用意する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="useSkinning">SkinningのModel描画</param>
/// <param name="usage">Model・Fullscreen・Decalの準備用途</param>
void NativeRuntimeBackend::PrepareMaterial(std::uint64_t materialId, bool useSkinning, CoreMaterialUsage usage) {

	m_implementation->rendering.PrepareMaterial(materialId, useSkinning, usage);

}

/// <summary>
/// Materialの合成方法を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="blendMode">合成方法</param>
void NativeRuntimeBackend::SetMaterialBlendMode(std::uint64_t materialId, CoreBlendMode blendMode) {

	m_implementation->rendering.SetMaterialBlendMode(materialId, blendMode);

}

/// <summary>
/// Post Processをクリアする。
/// </summary>
void NativeRuntimeBackend::ClearPostProcess() {

	m_implementation->rendering.ClearPostProcess();

}

/// <summary>
/// Post Processを追加する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void NativeRuntimeBackend::AddPostProcess(std::uint64_t materialId) {

	m_implementation->rendering.AddPostProcess(materialId);

}

/// <summary>
/// Spriteを生成する。
/// </summary>
/// <param name="texturePath">Texture AssetのPath</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
/// <returns>生成したSpriteを返す。</returns>
std::uint64_t NativeRuntimeBackend::CreateSprite(const std::filesystem::path &texturePath,
                                                 const CoreSpriteData &spriteData) {

	return m_implementation->rendering.CreateSprite(texturePath, spriteData);

}

/// <summary>
/// Sprite Dataを設定する。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
void NativeRuntimeBackend::SetSpriteData(std::uint64_t spriteId, const CoreSpriteData &spriteData) {

	m_implementation->rendering.SetSpriteData(spriteId, spriteData);

}

/// <summary>
/// Spriteを破棄する。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
void NativeRuntimeBackend::DestroySprite(std::uint64_t spriteId) {

	m_implementation->rendering.DestroySprite(spriteId);

}

/// <summary>
/// Font Resourceを生成する。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
/// <returns>生成したFont Resourceを返す。</returns>
std::uint64_t NativeRuntimeBackend::CreateFontResource(const CoreFontCreateData &fontData) {

	return m_implementation->rendering.CreateFontResource(fontData);

}

/// <summary>
/// Fontを破棄する。
/// </summary>
/// <param name="fontId">対象FontのRuntime ID</param>
void NativeRuntimeBackend::DestroyFont(std::uint64_t fontId) {

	m_implementation->rendering.DestroyFont(fontId);

}

/// <summary>
/// Textを生成する。
/// </summary>
/// <param name="fontId">対象FontのRuntime ID</param>
/// <param name="text">設定または変換する文字列</param>
/// <param name="textData">Textへ適用する描画Data</param>
/// <returns>生成したTextを返す。</returns>
std::uint64_t NativeRuntimeBackend::CreateText(std::uint64_t fontId, std::string_view text,
                                               const CoreTextData &textData) {

	return m_implementation->rendering.CreateText(fontId, text, textData);

}

/// <summary>
/// Text Contentを設定する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
/// <param name="text">設定または変換する文字列</param>
void NativeRuntimeBackend::SetTextContent(std::uint64_t textId, std::string_view text) {

	m_implementation->rendering.SetTextContent(textId, text);

}

/// <summary>
/// Text Dataを設定する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
/// <param name="textData">Textへ適用する描画Data</param>
void NativeRuntimeBackend::SetTextData(std::uint64_t textId, const CoreTextData &textData) {

	m_implementation->rendering.SetTextData(textId, textData);

}

/// <summary>
/// Textを破棄する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
void NativeRuntimeBackend::DestroyText(std::uint64_t textId) {

	m_implementation->rendering.DestroyText(textId);

}

/// <summary>
/// Audio Sourceを生成する。
/// </summary>
/// <param name="audioPath">Audio AssetのPath</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
/// <returns>生成したAudio Sourceを返す。</returns>
std::uint64_t NativeRuntimeBackend::CreateAudioSource(const std::filesystem::path &audioPath,
                                                      const CoreAudioSourceData &sourceData) {

	return m_implementation->nativeSubsystems.CreateAudioSource(audioPath, sourceData);

}

/// <summary>
/// Audio Source Dataを設定する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
void NativeRuntimeBackend::SetAudioSourceData(std::uint64_t audioSourceId, const CoreAudioSourceData &sourceData) {

	m_implementation->nativeSubsystems.SetAudioSourceData(audioSourceId, sourceData);

}

/// <summary>
/// Audio Sourceを再生する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
void NativeRuntimeBackend::PlayAudioSource(std::uint64_t audioSourceId) {

	m_implementation->nativeSubsystems.PlayAudioSource(audioSourceId);

}

/// <summary>
/// Audio Sourceを一時停止する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
void NativeRuntimeBackend::PauseAudioSource(std::uint64_t audioSourceId) {

	m_implementation->nativeSubsystems.PauseAudioSource(audioSourceId);

}

/// <summary>
/// Audio Sourceを停止する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
void NativeRuntimeBackend::StopAudioSource(std::uint64_t audioSourceId) {

	m_implementation->nativeSubsystems.StopAudioSource(audioSourceId);

}

/// <summary>
/// Audio Sourceを破棄する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
void NativeRuntimeBackend::DestroyAudioSource(std::uint64_t audioSourceId) {

	m_implementation->nativeSubsystems.DestroyAudioSource(audioSourceId);

}

/// <summary>
/// Lightを生成する。
/// </summary>
/// <param name="lightData">Lightへ適用する描画Data</param>
/// <returns>生成したLightを返す。</returns>
std::uint64_t NativeRuntimeBackend::CreateLight(const CoreLightData &lightData) {

	return m_implementation->rendering.CreateLight(lightData);

}

/// <summary>
/// Light Dataを設定する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="lightData">Lightへ適用する描画Data</param>
void NativeRuntimeBackend::SetLightData(std::uint64_t lightId, const CoreLightData &lightData) {

	m_implementation->rendering.SetLightData(lightId, lightData);

}

/// <summary>
/// Light Enabledを設定する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void NativeRuntimeBackend::SetLightEnabled(std::uint64_t lightId, bool enabled) {

	m_implementation->rendering.SetLightEnabled(lightId, enabled);

}

/// <summary>
/// Lightを破棄する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
void NativeRuntimeBackend::DestroyLight(std::uint64_t lightId) {

	m_implementation->rendering.DestroyLight(lightId);

}

/// <summary>
/// Physics Bodyを生成する。
/// </summary>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
/// <returns>生成したPhysics Bodyを返す。</returns>
std::uint64_t NativeRuntimeBackend::CreatePhysicsBody(const Transform &transform, const CorePhysicsBodyData &bodyData) {

	return m_implementation->nativeSubsystems.CreatePhysicsBody(transform, bodyData);

}

/// <summary>
/// Physics Body Transformを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void NativeRuntimeBackend::SetPhysicsBodyTransform(std::uint64_t bodyId, const Transform &transform) {

	m_implementation->nativeSubsystems.SetPhysicsBodyTransform(bodyId, transform);

}

/// <summary>
/// Physics Body Dataを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
void NativeRuntimeBackend::SetPhysicsBodyData(std::uint64_t bodyId, const CorePhysicsBodyData &bodyData) {

	m_implementation->nativeSubsystems.SetPhysicsBodyData(bodyId, bodyData);

}

/// <summary>
/// Physics Body Enabledを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void NativeRuntimeBackend::SetPhysicsBodyEnabled(std::uint64_t bodyId, bool enabled) {

	m_implementation->nativeSubsystems.SetPhysicsBodyEnabled(bodyId, enabled);

}

/// <summary>
/// Physics Body Kinematic Targetを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void NativeRuntimeBackend::SetPhysicsBodyKinematicTarget(std::uint64_t bodyId, const Transform &transform) {

	m_implementation->nativeSubsystems.SetPhysicsBodyKinematicTarget(bodyId, transform);

}

/// <summary>
/// Dynamic Physics Bodyを初期状態へ戻す。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void NativeRuntimeBackend::ResetDynamicPhysicsBody(std::uint64_t bodyId, const Transform &transform) {

	m_implementation->nativeSubsystems.ResetDynamicPhysicsBody(bodyId, transform);

}

/// <summary>
/// Physics Body Linear Velocityを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
void NativeRuntimeBackend::SetPhysicsBodyLinearVelocity(std::uint64_t bodyId, const DirectX::XMFLOAT3 &velocity) {

	m_implementation->nativeSubsystems.SetPhysicsBodyLinearVelocity(bodyId, velocity);

}

/// <summary>
/// Physics Body Linear Velocityを取得する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>取得したPhysics Body Linear Velocityを返す。</returns>
DirectX::XMFLOAT3 NativeRuntimeBackend::GetPhysicsBodyLinearVelocity(std::uint64_t bodyId) const {

	return m_implementation->nativeSubsystems.GetPhysicsBodyLinearVelocity(bodyId);

}

/// <summary>
/// Physics Body Impulseを追加する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="impulse">Dynamic Bodyへ加えるImpulse</param>
void NativeRuntimeBackend::AddPhysicsBodyImpulse(std::uint64_t bodyId, const DirectX::XMFLOAT3 &impulse) {

	m_implementation->nativeSubsystems.AddPhysicsBodyImpulse(bodyId, impulse);

}

/// <summary>
/// Physics Body Transformを取得する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>取得したPhysics Body Transformを返す。</returns>
Transform NativeRuntimeBackend::GetPhysicsBodyTransform(std::uint64_t bodyId) const {

	return m_implementation->nativeSubsystems.GetPhysicsBodyTransform(bodyId);

}

/// <summary>
/// Actorを維持して形状の寸法を更新する。
/// </summary>
/// <param name="bodyId">更新するBody</param>
/// <param name="size">正の有限な全寸法</param>
void NativeRuntimeBackend::ResizePhysicsBody(std::uint64_t bodyId, const DirectX::XMFLOAT3 &size) {

	m_implementation->nativeSubsystems.ResizePhysicsBody(bodyId, size);

}

/// <summary>
/// 最新のPhysX形状を移動前から現在位置まで掃引する。
/// </summary>
/// <param name="triggerBodyId">移動するTrigger</param>
/// <param name="otherBodyId">検査するBody</param>
/// <param name="previousPosition">移動前の中心</param>
/// <param name="fraction">最初の接触割合</param>
/// <returns>接触した場合はtrue</returns>
bool NativeRuntimeBackend::SweepPhysicsBody(std::uint64_t triggerBodyId, std::uint64_t otherBodyId,
                                            const DirectX::XMFLOAT3 &previousPosition, float &fraction) const {

	return m_implementation->nativeSubsystems.SweepPhysicsBody(triggerBodyId, otherBodyId, previousPosition, fraction);

}

/// <summary>
/// Physics Body Trigger Overlappingかどうかを確認する。
/// </summary>
/// <param name="triggerBodyId">操作対象triggerBodyのRuntime ID</param>
/// <param name="otherBodyId">操作対象otherBodyのRuntime ID</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool NativeRuntimeBackend::IsPhysicsBodyTriggerOverlapping(std::uint64_t triggerBodyId,
                                                           std::uint64_t otherBodyId) const {

	return m_implementation->nativeSubsystems.IsPhysicsBodyTriggerOverlapping(triggerBodyId, otherBodyId);

}

/// <summary>
/// PhysX SceneへRaycastする。
/// </summary>
/// <param name="raycastData">RayとCollision Filter設定</param>
/// <param name="outHit">Hit結果を書き込む出力先</param>
/// <returns>Hitした場合はtrueを返す。</returns>
bool NativeRuntimeBackend::RaycastPhysics(const CorePhysicsRaycastData &raycastData,
                                          CorePhysicsRaycastHit &outHit) const {

	return m_implementation->nativeSubsystems.RaycastPhysics(raycastData, outHit);

}

/// <summary>
/// Physics Bodyを破棄する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
void NativeRuntimeBackend::DestroyPhysicsBody(std::uint64_t bodyId) {

	m_implementation->nativeSubsystems.DestroyPhysicsBody(bodyId);

}

/// <summary>
/// Particle Effectを再生する。
/// </summary>
/// <param name="effectAssetPath">Particle Effect AssetのPath</param>
/// <param name="position">対象のPosition</param>
/// <returns>再生したParticle Effect InstanceのIDを返す。</returns>
int NativeRuntimeBackend::PlayParticleEffect(const std::filesystem::path &effectAssetPath,
                                             const DirectX::XMFLOAT3 &position) {

	return m_implementation->nativeSubsystems.PlayParticleEffect(effectAssetPath, position);

}

/// <summary>
/// Particle Effect Positionを設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="position">対象のPosition</param>
void NativeRuntimeBackend::SetParticleEffectPosition(int effectHandle, const DirectX::XMFLOAT3 &position) {

	m_implementation->nativeSubsystems.SetParticleEffectPosition(effectHandle, position);

}

/// <summary>
/// Particle Effectの広がりと粒の大きさへ掛ける倍率を設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="scale">倍率</param>
void NativeRuntimeBackend::SetParticleEffectScale(int effectHandle, float scale) {

	m_implementation->nativeSubsystems.SetParticleEffectScale(effectHandle, scale);

}

/// <summary>
/// Instance位置を中心にParticle本体とTrailを回転する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="rotation">X・Y・ZのEuler角、度</param>
void NativeRuntimeBackend::SetParticleEffectRotation(int effectHandle, const DirectX::XMFLOAT3 &rotation) {

	m_implementation->nativeSubsystems.SetParticleEffectRotation(effectHandle, rotation);

}

/// <summary>
/// Particle Effect Instance単位の時間倍率を設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="timeScale">時間倍率</param>
void NativeRuntimeBackend::SetParticleEffectTimeScale(int effectHandle, float timeScale) {

	m_implementation->nativeSubsystems.SetParticleEffectTimeScale(effectHandle, timeScale);

}

/// <summary>
/// Particle Effect Flagを設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="flagName">Particle State Machineへ渡すFlag名</param>
/// <param name="value">Particle Flagへ設定するbool値</param>
void NativeRuntimeBackend::SetParticleEffectFlag(int effectHandle, std::string_view flagName, bool value) {

	m_implementation->nativeSubsystems.SetParticleEffectFlag(effectHandle, flagName, value);

}

/// <summary>
/// Particle Effect Playingかどうかを確認する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool NativeRuntimeBackend::IsParticleEffectPlaying(int effectHandle) const {

	return m_implementation->nativeSubsystems.IsParticleEffectPlaying(effectHandle);

}

/// <summary>
/// Particle Effectを停止する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
void NativeRuntimeBackend::StopParticleEffect(int effectHandle) {

	m_implementation->nativeSubsystems.StopParticleEffect(effectHandle);

}

/// <summary>
/// Effekseer Systemを参照する。所有権はRenderingSystemに残る。
/// </summary>
/// <returns>Effekseer Systemへの参照</returns>
EffekseerSystem &NativeRuntimeBackend::Effekseer() {

	return m_implementation->rendering.Effekseer();

}

/// <summary>
/// 所有するResourceを終了処理して解放する。
/// </summary>
void NativeRuntimeBackend::Shutdown() {

	if (!m_implementation->initialized) {

		return;

	}

	if (m_implementation->windowMode == CoreWindowMode_Fullscreen) {

		if (m_implementation->window.IsBorderlessFullscreen()) {

			m_implementation->window.ExitBorderlessFullscreen();

		} else {

			m_implementation->rendering.SetFullscreen(false);

		}

	}

	// Rendererが作成したModel/Sway Physics Bodyを先に解放してから、
	// Physics WorldそのものをNativeSubsystems側で終了する。
	m_implementation->rendering.Shutdown();
	m_implementation->nativeSubsystems.Shutdown();
	InputManager::Shutdown();
	m_implementation->window.Shutdown();

	if (m_implementation->comInitialized) {

		CoUninitialize();
		m_implementation->comInitialized = false;

	}

	m_implementation->initialized = false;
	m_implementation->windowMode = CoreWindowMode_Windowed;

}

/// <summary>
/// Client領域を基準にしたマウス位置を取得する。
/// </summary>
/// <returns>左上基準のPixel位置。非Focus時は負値</returns>
DirectX::XMFLOAT2 NativeRuntimeBackend::GetMousePosition() const {

	return InputManager::GetMousePosition();

}

/// <summary>
/// 物理Slotの機器情報を取得する。
/// </summary>
/// <param name="gamepadIndex">物理Slot</param>
/// <returns>機器情報</returns>
CoreGamepadInfo NativeRuntimeBackend::GetGamepadInfo(int gamepadIndex) const {

	return InputManager::GetGamepadInfo(gamepadIndex);

}

/// <summary>
/// 使用機器の識別子を保存する。
/// </summary>
/// <param name="identity">UTF-8識別子。空ならKeyboard/Mouse</param>
void NativeRuntimeBackend::SelectGamepad(const std::string &identity) {

	InputManager::SelectGamepad(identity);

}

/// <summary>
/// 選択した機器の現在のSlotを取得する。
/// </summary>
/// <returns>未接続なら-1</returns>
int NativeRuntimeBackend::GetSelectedGamepadIndex() const {

	return InputManager::GetSelectedGamepadIndex();

}

/// <summary>
/// 垂直同期を描画のPresent設定へ反映する。
/// </summary>
/// <param name="enabled">有効ならtrue</param>
void NativeRuntimeBackend::SetVSync(bool enabled) {

	m_implementation->rendering.SetVSync(enabled);

}

/// <summary>
/// 現在の垂直同期の設定を取得する。
/// </summary>
/// <returns>有効ならtrue</returns>
bool NativeRuntimeBackend::GetVSync() const {

	return m_implementation->rendering.GetVSync();

}

/// <summary>
/// 現在接続中の音声出力先を列挙する。
/// </summary>
/// <returns>切替先として受け付けるUTF-8名の一覧</returns>
std::vector<std::string> NativeRuntimeBackend::GetAudioOutputDevices() {

	return m_implementation->nativeSubsystems.GetAudioOutputDevices();

}

/// <summary>
/// 実際に使用中の音声出力先を取得する。
/// </summary>
/// <returns>使用中のUTF-8名</returns>
std::string NativeRuntimeBackend::GetCurrentAudioOutputDevice() const {

	return m_implementation->nativeSubsystems.GetCurrentAudioOutputDevice();

}

/// <summary>
/// 既存の音源と再生状態を保って音声出力先を切り替える。
/// </summary>
/// <param name="deviceName">列挙された名前。空ならシステム既定</param>
void NativeRuntimeBackend::SetAudioOutputDevice(const std::string &deviceName) {

	m_implementation->nativeSubsystems.SetAudioOutputDevice(deviceName);

}
