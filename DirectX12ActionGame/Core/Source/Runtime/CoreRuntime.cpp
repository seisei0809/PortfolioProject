#include "pch.h"

#include "CoreRuntime.h"
#include "CoreUtilities.h"
#include "CrashReporter.h"
#include "EffekseerSystem.h"
#include "SceneTypes.h"
#include "InputManager.h"
#include "TimeManager.h"

namespace {

/// <summary>
/// 台本のCameraが届く前に使う既定のCameraを作る。
/// </summary>
/// <returns>既定のCamera Data</returns>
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
/// 起動設定を受け取る。初期化はInitializeで行う。
/// </summary>
/// <param name="settings">起動設定</param>
CoreRuntime::CoreRuntime(CoreBuildSettings settings) : m_settings(std::move(settings)), m_camera(CreateDefaultCamera()) {

}

/// <summary>
/// 初期化済みならサブシステムを終了し、AssetPackを外す。
/// </summary>
CoreRuntime::~CoreRuntime() {

	try {

		if (m_initialized) {

			ShutdownSubsystems();

		}

	} catch (...) {

	}
	AssetStore::Detach(m_assetPack);

}

/// <summary>
/// AssetPackを開き、Window・物理・音・描画・入力の順に初期化する。
/// </summary>
void CoreRuntime::Initialize() {

	if (m_initialized) {

		throw std::runtime_error("Coreはすでに初期化されています。");

	}

	// ネイティブ側の致命的なエラーを.NETより先に受け取り、exeの隣へ記録してダイアログを出す。
	CrashReporter::Install(CoreUtilities::Utf8ToWideString(m_settings.windowTitle));
	m_assetPack.Load(CoreUtilities::PathFromUtf8(m_settings.assetPackPath));
	AssetStore::Attach(m_assetPack);
	m_camera = CreateDefaultCamera();
	try {

		m_window.Initialize(m_settings);
		const HRESULT coInitializeResult = CoInitializeEx(nullptr, COINIT_MULTITHREADED);
		if (SUCCEEDED(coInitializeResult)) {

			m_comInitialized = true;

		} else if (coInitializeResult != RPC_E_CHANGED_MODE) {

			CoreUtilities::CheckHResult(coInitializeResult, "CoInitializeEx");

		}

		// 描画は物理世界（揺れ物のBody）と粒子の描画Dataを借りるので、先に用意する。
		m_physics.Initialize({m_settings.gravity[0], m_settings.gravity[1], m_settings.gravity[2]});
		m_audio.Initialize(m_camera, m_settings.dopplerFactor);
		m_particles.Configure(m_settings.particleInstanceCapacity, m_settings.particlesPerInstance);
		m_rendering.Configure(m_settings);
		m_rendering.BindDependencies(m_preparedAssets, m_physics.Physics(), m_particles);
		m_rendering.Initialize(m_window, m_audio.GetAudioDebugState().initializationTimeMilliseconds);
		m_rendering.SetCamera(m_camera);

		InputManager::Initialize();
		TimeManager::Reset();
		TimeManager::SetFixedDeltaTime(m_settings.physicsFixedDeltaSeconds);
		m_initialized = true;
		m_windowMode = CoreWindowMode_Windowed;
		if (m_settings.windowMode == CoreWindowMode_Fullscreen) {

			SetWindowMode(CoreWindowMode_Fullscreen);

		}

	} catch (...) {

		ShutdownSubsystems();
		AssetStore::Detach(m_assetPack);
		throw;

	}

}

/// <summary>
/// Windowのメッセージを処理し、入力を確定する。非Active・最小化中はFrameを休止する。
/// </summary>
/// <returns>このFrameを進めるならtrue</returns>
bool CoreRuntime::PumpEvents() {

	RequireInitialized();
	if (!m_window.WaitUntilActive()) {

		return false;

	}

	// C# Updateより先に、このFrameのKeyboard / Mouse / Gamepad状態を確定する。
	InputManager::Update(m_window.Handle());
	ResizeToClient();
	return true;

}

/// <summary>
/// 1Frame分、Animation→物理→粒子→Effekseer→音→Debug UIの順に進める。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void CoreRuntime::Update(float deltaSeconds) {

	RequireInitialized();
	if (!std::isfinite(deltaSeconds) || deltaSeconds < 0.0f) {

		throw std::invalid_argument("deltaSecondsには0以上の有限値を指定してください。");

	}

	TimeManager::Update(deltaSeconds);
	const double frameDeltaSeconds = TimeManager::DeltaTime();
	const float frameDelta = static_cast<float>(frameDeltaSeconds);
	m_fpsCounter.Update(frameDeltaSeconds);

	// 描画が持つAnimationと揺れ物の前処理を進めてから物理世界を1Step進め、結果を揺れ物へ戻す。
	m_rendering.AdvanceAnimations(frameDeltaSeconds);
	m_rendering.PreparePhysicsFrame();
	m_physics.UpdatePhysics(frameDeltaSeconds, TimeManager::FixedDeltaTime());
	m_rendering.ApplyPhysicsFrame();
	m_particles.Update(frameDelta);
	m_rendering.Effekseer().Update(frameDelta);
	m_audio.UpdateAudio(frameDelta);

	// Debug UIで選んだ音声出力先を、音へ反映する。
	const AudioDebugState audioState = m_audio.GetAudioDebugState();
	RenderingAudioDebugData renderingAudioState;
	renderingAudioState.outputDeviceNames = audioState.outputDeviceNames;
	renderingAudioState.defaultOutputDeviceName = audioState.defaultOutputDeviceName;
	renderingAudioState.currentOutputDeviceName = audioState.currentOutputDeviceName;
	renderingAudioState.selectedOutputDeviceIndex = audioState.selectedOutputDeviceIndex;
	const int selectedAudioDeviceIndex = m_rendering.UpdateDebugUi(frameDeltaSeconds, m_fpsCounter.Fps(),
	                                                               InputManager::IsKeyPressed(VK_F1), renderingAudioState);
	m_audio.SetSelectedAudioOutputDeviceIndex(selectedAudioDeviceIndex);
    m_toolUiFrameOpen = true;

}

/// <summary>
/// Listenerを今のCameraへ合わせ、描画のFrameを開始する。
/// </summary>
void CoreRuntime::BeginFrame() {

	RequireInitialized();
	if (m_frameStarted) {

		throw std::runtime_error("EndFrameを呼ぶ前にBeginFrameが再び呼び出されました。");

	}

	// Scene.Renderで同期された最新CameraをAudio Listenerにも同じFrameで使う。
	m_audio.UpdateAudioListener(m_camera, TimeManager::DeltaTime());
	m_rendering.BeginExternalFrame();
	m_frameStarted = true;

}

/// <summary>
/// 描画のFrameを終え、最初のPresentの後にWindowを表示する。
/// </summary>
void CoreRuntime::EndFrame() {

    m_toolUiFrameOpen = false;

	RequireInitialized();
	if (!m_frameStarted) {

		throw std::runtime_error("BeginFrameより前にEndFrameが呼び出されました。");

	}

	m_rendering.EndExternalFrame();
	// BackBufferのClear/DrawとPresentが完了した最初のFrameで初めてWindowを表示する。
	m_window.ShowAfterFirstPresent();
	m_frameStarted = false;

}

/// <summary>
/// WindowedとFullscreenを切り替え、SwapChainを新しい大きさへ合わせる。
/// </summary>
/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
void CoreRuntime::SetWindowMode(CoreWindowMode windowMode) {

	RequireInitialized();
	if (m_windowMode == windowMode) {

		return;

	}

	// 排他Fullscreenに入れなければ、枠なしWindowで画面を覆う。
	if (windowMode == CoreWindowMode_Fullscreen) {

		if (!m_rendering.SetFullscreen(true)) {

			m_window.EnterBorderlessFullscreen();

		}

	} else if (m_window.IsBorderlessFullscreen()) {

		m_window.ExitBorderlessFullscreen();

	} else {

		m_rendering.SetFullscreen(false);

	}

	// 切替直後にSwapChainとClient Sizeを揃え、古いSizeでPresentしない。
	ResizeToClient();
	m_windowMode = windowMode;

}

/// <summary>
/// Windowedの描画領域の大きさを変更し、SwapChainを同期する。
/// </summary>
/// <param name="width">Client領域の横幅</param>
/// <param name="height">Client領域の縦幅</param>
void CoreRuntime::SetWindowSize(std::uint32_t width, std::uint32_t height) {

	if (!m_initialized || m_windowMode != CoreWindowMode_Windowed) {

		throw std::runtime_error("ウィンドウの大きさは初期化済みのウィンドウモードでのみ変更できます。");

	}
	m_window.SetWindowSize(width, height);
	m_rendering.Resize(width, height);

}

/// <summary>
/// Client領域の大きさを取得する。
/// </summary>
/// <param name="width">横幅の出力先</param>
/// <param name="height">縦幅の出力先</param>
void CoreRuntime::GetClientSize(std::uint32_t &width, std::uint32_t &height) const {

	RequireInitialized();
	m_window.GetClientSize(width, height);

}

/// <summary>
/// Cursor Lock状態を設定する。
/// </summary>
/// <param name="locked">Window内へ固定して非表示にする場合はtrue</param>
void CoreRuntime::SetCursorLocked(bool locked) {

	RequireInitialized();
	m_window.SetCursorLocked(locked);

}

/// <summary>
/// Cursor Lock要求中かを返す。
/// </summary>
/// <returns>Cursor Lock要求中ならtrue</returns>
bool CoreRuntime::IsCursorLocked() const {

	return m_initialized && m_window.IsCursorLocked();

}

/// <summary>
/// Debug UIが表示中かを返す。
/// </summary>
/// <returns>表示中ならtrue</returns>
bool CoreRuntime::IsDebugUiVisible() const {

	return m_initialized && (m_toolUiCapturesInput || m_rendering.IsDebugUiVisible());

}

/// <summary>
/// 直近計測区間のFrames Per Secondを取得する。
/// </summary>
/// <returns>現在のFrames Per Second</returns>
double CoreRuntime::GetFps() const {

	RequireInitialized();
	return m_fpsCounter.Fps();

}

/// <summary>
/// 描画のCameraを設定し、次のBeginFrameでAudio Listenerにも使う。
/// </summary>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
void CoreRuntime::SetCamera(const CoreCameraData &camera) {

	RequireInitialized();
	m_camera = camera;
	m_rendering.SetCamera(camera);

}

/// <summary>
/// AssetPackに指定Pathがあるかを返す。
/// </summary>
/// <param name="logicalPath">AssetPack内の正規化対象Logical Path</param>
/// <returns>存在すればtrue</returns>
bool CoreRuntime::AssetExists(std::string_view logicalPath) const {

	return m_assetPack.Contains(logicalPath);

}

/// <summary>
/// 指定フォルダ以下のPack内Pathを、名前順で取得する。
/// </summary>
/// <param name="directory">基準フォルダ。空ならPack全体</param>
/// <returns>下位フォルダを含む正規化Path一覧</returns>
std::vector<std::string> CoreRuntime::ListAssets(std::string_view directory) const {

	return m_assetPack.ListFiles(directory);

}

/// <summary>
/// Assetを読み取る。
/// </summary>
/// <param name="logicalPath">AssetPack内の正規化対象Logical Path</param>
/// <returns>読み取ったAsset</returns>
AssetView CoreRuntime::ReadAsset(std::string_view logicalPath) const {

	return m_assetPack.Read(logicalPath);

}

/// <summary>
/// Worker ThreadでModel AssetのCPU側Dataを準備する。
/// </summary>
/// <param name="configPath">Model設定AssetのPath</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
void CoreRuntime::PrepareModelAsset(const std::filesystem::path &configPath, bool useSkinning, bool useMorphTargets) {

	RequireInitialized();
	m_preparedAssets.PrepareModel(configPath, useSkinning, useMorphTargets);

}

/// <summary>
/// Worker ThreadでTexture AssetのCPU側Dataを準備する。
/// </summary>
/// <param name="texturePath">Texture AssetのPath</param>
void CoreRuntime::PrepareTextureAsset(const std::filesystem::path &texturePath) {

	RequireInitialized();
	m_preparedAssets.PrepareTexture(texturePath);

}

/// <summary>
/// Worker ThreadでFont AssetのCPU側Dataを準備する。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
void CoreRuntime::PrepareFontAsset(const CoreFontCreateData &fontData) {

	RequireInitialized();
	m_preparedAssets.PrepareFont(fontData);

}

/// <summary>
/// 描画（Model・Material・Sprite・Text・Light・全画面効果・Effekseer）の操作先を返す。
/// </summary>
/// <returns>初期化済みの描画</returns>
D3D12Renderer &CoreRuntime::Rendering() {

	RequireInitialized();
	return m_rendering;

}

/// <summary>
/// 音源と音声出力先の操作先を返す。
/// </summary>
/// <returns>初期化済みの音</returns>
AudioService &CoreRuntime::Audio() {

	RequireInitialized();
	return m_audio;

}

/// <summary>
/// Physics Bodyと物理のQueryの操作先を返す。
/// </summary>
/// <returns>初期化済みの物理</returns>
PhysicsService &CoreRuntime::Physics() {

	RequireInitialized();
	return m_physics;

}

/// <summary>
/// 自前Particleの操作先を返す。
/// </summary>
/// <returns>初期化済みのParticle</returns>
ParticleEffectManager &CoreRuntime::Particles() {

	RequireInitialized();
	return m_particles;

}

/// <summary>
/// 初期化前に操作されたら例外にする。
/// </summary>
void CoreRuntime::RequireInitialized() const {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}

}

/// <summary>
/// 今のClient領域の大きさへSwapChainを合わせる。大きさが0（最小化中）なら何もしない。
/// </summary>
void CoreRuntime::ResizeToClient() {

	std::uint32_t clientWidth = 0;
	std::uint32_t clientHeight = 0;
	m_window.GetClientSize(clientWidth, clientHeight);
	if (clientWidth > 0 && clientHeight > 0) {

		m_rendering.Resize(clientWidth, clientHeight);

	}

}

/// <summary>
/// 描画・物理・音・入力・Window・COMの順に終了する。初期化途中の失敗でも呼べる。
/// </summary>
void CoreRuntime::ShutdownSubsystems() {

	// Fullscreenのまま終えると、OSの画面モードが戻らないことがある。
	if (m_initialized && m_windowMode == CoreWindowMode_Fullscreen) {

		if (m_window.IsBorderlessFullscreen()) {

			m_window.ExitBorderlessFullscreen();

		} else {

			m_rendering.SetFullscreen(false);

		}

	}

	// 描画が作った揺れ物のPhysics Bodyを先に解放してから、物理世界を終了する。
	m_rendering.Shutdown();
	m_physics.Shutdown();
	m_audio.Shutdown();
	InputManager::Shutdown();
	m_window.Shutdown();
	if (m_comInitialized) {

		CoUninitialize();
		m_comInitialized = false;

	}

	m_initialized = false;
	m_frameStarted = false;
	m_windowMode = CoreWindowMode_Windowed;

}
