#include "pch.h"

#include <Core/Core.hpp>

namespace Seisei3D {

namespace {

// このWrapperが前提にするC APIの版。
constexpr std::uint32_t ExpectedCoreApiVersion = 42;

/// <summary>
/// Last Errorを読み取る。
/// </summary>
/// <returns>最後のCore Error Messageを返す。</returns>
std::string ReadLastError() {

	const std::uint32_t requiredSize = Core_GetLastError(nullptr, 0);
	if (requiredSize <= 1) {

		return "Coreの処理に失敗しました。";

	}

	std::string message(requiredSize, '\0');
	Core_GetLastError(message.data(), requiredSize);
	message.resize(requiredSize - 1);
	return message;

}

/// <summary>
/// CoreResultがSuccessでなければCore_GetLastErrorを取得してC++例外へ変換する。
/// </summary>
/// <param name="result">API呼出しの成功・失敗結果</param>
void CheckResult(CoreResult result) {

	if (result != CoreResult_Success) {

		throw std::runtime_error(ReadLastError());

	}

}

} // namespace

/// <summary>
/// 公開C++ APIからC ABI HandleをRAIIで所有するPImpl Wrapper。
/// </summary>
class Core::Implementation {
public:
	/// <summary>
	/// C APIのCoreの所有権を受け取る。
	/// </summary>
	/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
	explicit Implementation(CoreHandle coreHandle) : handle(coreHandle) {

	}
	/// <summary>
	/// Implementationを破棄する。
	/// </summary>
	~Implementation() {

		Core_Destroy(handle);

	}

	// 包んでいるCoreのHandle。
	CoreHandle handle = nullptr;

};

/// <summary>
/// C ABI Handleを所有するPImplからCoreを構築する。
/// </summary>
/// <param name="implementation">PImplが所有する内部実装</param>
Core::Core(std::unique_ptr<Implementation> implementation) : m_implementation(std::move(implementation)) {

}

/// <summary>
/// Coreを破棄する。
/// </summary>
Core::~Core() = default;
/// <summary>
/// Coreの所有権を移す。
/// </summary>
/// <param name="other">Move元のCore</param>
Core::Core(Core &&other) noexcept = default;
/// <summary>
/// Coreの所有権を移して代入する。
/// </summary>
/// <param name="other">Move元のCore</param>
/// <returns>Move代入後のCoreを返す。</returns>
Core &Core::operator=(Core &&other) noexcept = default;
/// <summary>
/// Eventsを処理する。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool Core::PumpEvents() {

	int32_t shouldContinue = 0;
	CheckResult(Core_PumpEvents(m_implementation->handle, &shouldContinue));
	return shouldContinue != 0;

}

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void Core::Update(float deltaSeconds) {

	CheckResult(Core_Update(m_implementation->handle, deltaSeconds));

}

/// <summary>
/// 1Frameの描画を始める。
/// </summary>
void Core::BeginFrame() {

	CheckResult(Core_BeginFrame(m_implementation->handle));

}

/// <summary>
/// 1Frameの描画を終えて表示する。
/// </summary>
void Core::EndFrame() {

	CheckResult(Core_EndFrame(m_implementation->handle));

}

/// <summary>
/// Window・枠なし全画面・全画面を切り替える。
/// </summary>
/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
void Core::SetWindowMode(CoreWindowMode windowMode) {

	CheckResult(Core_SetWindowMode(m_implementation->handle, windowMode));

}

/// <summary>
/// 描画領域の大きさを返す。
/// </summary>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
void Core::GetClientSize(std::uint32_t &width, std::uint32_t &height) const {

	CheckResult(Core_GetClientSize(m_implementation->handle, &width, &height));

}

/// <summary>
/// Cursor Lock状態を設定する。
/// </summary>
/// <param name="locked">Window内へ固定して非表示にする場合はtrue</param>
void Core::SetCursorLocked(bool locked) {

	CheckResult(Core_SetCursorLocked(m_implementation->handle, locked ? 1 : 0));

}

/// <summary>
/// Cursor Lock要求中か返す。
/// </summary>
/// <returns>Cursor Lock要求中ならtrue</returns>
bool Core::IsCursorLocked() const {

	int32_t locked = 0;
	CheckResult(Core_IsCursorLocked(m_implementation->handle, &locked));
	return locked != 0;

}

/// <summary>
/// Debug UIが表示中か返す。
/// </summary>
/// <returns>表示中ならtrue</returns>
bool Core::IsDebugUiVisible() const {

	int32_t visible = 0;
	CheckResult(Core_IsDebugUiVisible(m_implementation->handle, &visible));
	return visible != 0;

}

/// <summary>
/// 直近計測区間のFrames Per Secondを取得する。
/// </summary>
/// <returns>現在のFrames Per Secondを返す。</returns>
double Core::GetFps() const {

	double fps = 0.0;
	CheckResult(Core_GetFps(m_implementation->handle, &fps));
	return fps;

}

/// <summary>
/// 描画と音の聞く位置に使うCameraの位置・向き・画角を設定する。
/// </summary>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
void Core::SetCamera(const CoreCameraData &camera) {

	CheckResult(Core_SetCamera(m_implementation->handle, &camera));

}

/// <summary>
/// Skyboxと距離Fogを公開C ABIへ配送する。
/// </summary>
/// <param name="environment">環境設定</param>
void Core::SetEnvironment(const CoreEnvironmentData &environment) {

	CheckResult(Core_SetEnvironment(m_implementation->handle, &environment));

}

/// <summary>
/// 公開C ABIへ投影箱の一覧を渡す。
/// </summary>
/// <param name="decals">Materialと投影設定の配列</param>
/// <param name="count">配列の要素数</param>
void Core::SetDecals(const CoreDecalData *decals, std::uint32_t count) {

	CheckResult(Core_SetDecals(m_implementation->handle, decals, count));

}

/// <summary>
/// 背景の色・Bloom・影・描画の方式を変える。
/// </summary>
/// <param name="renderSettings">描画へ反映する設定Data</param>
void Core::SetRenderSettings(const CoreRenderSettingsData &renderSettings) {

	CheckResult(Core_SetRenderSettings(m_implementation->handle, &renderSettings));

}

/// <summary>
/// Core生成前の設定を蓄積し、互換API Versionを確認してCore Runtimeを構築する。
/// </summary>
class CoreBuilder::Implementation {
public:
	/// <summary>
	/// C APIのCoreの所有権を受け取る。
	/// </summary>
	Implementation() {

		CheckResult(CoreBuilder_Create(&handle));

	}
	/// <summary>
	/// Implementationを破棄する。
	/// </summary>
	~Implementation() {

		CoreBuilder_Destroy(handle);

	}

	// 包んでいるCoreBuilderのHandle。
	CoreBuilderHandle handle = nullptr;

};

/// <summary>
/// C APIのCoreBuilderを作る。
/// </summary>
CoreBuilder::CoreBuilder() : m_implementation(std::make_unique<Implementation>()) {

}

/// <summary>
/// Core Builderを破棄する。
/// </summary>
CoreBuilder::~CoreBuilder() = default;
/// <summary>
/// Core Builderの所有権を移す。
/// </summary>
/// <param name="other">Move元のCoreBuilder</param>
CoreBuilder::CoreBuilder(CoreBuilder &&other) noexcept = default;
/// <summary>
/// Core Builderの所有権を移して代入する。
/// </summary>
/// <param name="other">Move元のCoreBuilder</param>
/// <returns>Move代入後のCoreBuilderを返す。</returns>
CoreBuilder &CoreBuilder::operator=(CoreBuilder &&other) noexcept = default;
/// <summary>
/// Windowの題名を指定する。
/// </summary>
/// <param name="titleUtf8">UTF-8で渡すWindow Title</param>
/// <returns>設定後の同じCoreBuilderを返す。</returns>
CoreBuilder &CoreBuilder::SetWindowTitle(const std::string &titleUtf8) {

	CheckResult(CoreBuilder_SetWindowTitle(m_implementation->handle, titleUtf8.c_str()));
	return *this;

}

/// <summary>
/// Window Iconに使うPack内PNGを指定する。空文字なら既定表示を使う。
/// </summary>
/// <param name="logicalPathUtf8">Pack内のPNG Path</param>
/// <returns>設定後の同じCoreBuilderを返す。</returns>
CoreBuilder &CoreBuilder::SetWindowIcon(const std::string &logicalPathUtf8) {

	CheckResult(CoreBuilder_SetWindowIcon(m_implementation->handle, logicalPathUtf8.c_str()));
	return *this;

}

/// <summary>
/// Windowの描画領域の大きさを指定する。
/// </summary>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
/// <returns>設定後の同じCoreBuilderを返す。</returns>
CoreBuilder &CoreBuilder::SetWindowSize(std::uint32_t width, std::uint32_t height) {

	CheckResult(CoreBuilder_SetWindowSize(m_implementation->handle, width, height));
	return *this;

}

/// <summary>
/// Window・枠なし全画面・全画面を切り替える。
/// </summary>
/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
/// <returns>設定後の同じCoreBuilderを返す。</returns>
CoreBuilder &CoreBuilder::SetWindowMode(CoreWindowMode windowMode) {

	CheckResult(CoreBuilder_SetWindowMode(m_implementation->handle, windowMode));
	return *this;

}

/// <summary>
/// 垂直同期を待って表示するかを指定する。
/// </summary>
/// <param name="enabled">有効にする場合はtrue</param>
/// <returns>設定後の同じCoreBuilderを返す。</returns>
CoreBuilder &CoreBuilder::SetVSync(bool enabled) {

	CheckResult(CoreBuilder_SetVSync(m_implementation->handle, enabled ? 1 : 0));
	return *this;

}

/// <summary>
/// Back Bufferの数を指定する。
/// </summary>
/// <param name="backBufferCount">backBufferの要素数</param>
/// <returns>設定後の同じCoreBuilderを返す。</returns>
CoreBuilder &CoreBuilder::SetBackBufferCount(std::uint32_t backBufferCount) {

	CheckResult(CoreBuilder_SetBackBufferCount(m_implementation->handle, backBufferCount));
	return *this;

}

/// <summary>
/// 影のMapの1辺の大きさを指定する。
/// </summary>
/// <param name="shadowMapSize">shadowMapのSize</param>
/// <returns>設定後の同じCoreBuilderを返す。</returns>
CoreBuilder &CoreBuilder::SetShadowMapSize(std::uint32_t shadowMapSize) {

	CheckResult(CoreBuilder_SetShadowMapSize(m_implementation->handle, shadowMapSize));
	return *this;

}

/// <summary>
/// 重力と物理の時間刻みを指定する。
/// </summary>
/// <param name="gravityX">World GravityのX成分</param>
/// <param name="gravityY">World GravityのY成分</param>
/// <param name="gravityZ">World GravityのZ成分</param>
/// <param name="fixedDeltaSeconds">Physics Simulationの固定更新間隔（秒）</param>
/// <returns>設定後の同じCoreBuilderを返す。</returns>
CoreBuilder &CoreBuilder::SetPhysicsSettings(float gravityX, float gravityY, float gravityZ, float fixedDeltaSeconds) {

	CheckResult(
	    CoreBuilder_SetPhysicsSettings(m_implementation->handle, gravityX, gravityY, gravityZ, fixedDeltaSeconds));
	return *this;

}

/// <summary>
/// 音声の全体設定を指定する。
/// </summary>
/// <param name="dopplerFactor">音源・聞く位置の速さで音の高さを変える強さ。0で無効、1で現実と同じ強さ</param>
/// <returns>設定後の同じCoreBuilderを返す。</returns>
CoreBuilder &CoreBuilder::SetAudioSettings(float dopplerFactor) {

	CheckResult(CoreBuilder_SetAudioSettings(m_implementation->handle, dopplerFactor));
	return *this;

}

/// <summary>
/// 起動時の背景の色・Bloom・影・描画の方式を指定する。
/// </summary>
/// <param name="renderSettings">描画へ反映する設定Data</param>
/// <returns>設定後の同じCoreBuilderを返す。</returns>
CoreBuilder &CoreBuilder::SetRenderSettings(const CoreRenderSettingsData &renderSettings) {

	CheckResult(CoreBuilder_SetRenderSettings(m_implementation->handle, &renderSettings));
	return *this;

}

/// <summary>
/// 読み込むAsset PackのPathを指定する。
/// </summary>
/// <param name="assetPackPathUtf8">UTF-8で渡すassetPackのLogical Path</param>
/// <returns>設定後の同じCoreBuilderを返す。</returns>
CoreBuilder &CoreBuilder::SetAssetPackPath(const std::string &assetPackPathUtf8) {

	CheckResult(CoreBuilder_SetAssetPackPath(m_implementation->handle, assetPackPathUtf8.c_str()));
	return *this;

}

/// <summary>
/// 現在の設定からCoreを構築する。
/// </summary>
/// <returns>構築したCoreを返す。</returns>
Core CoreBuilder::Build() {

	CoreHandle coreHandle = nullptr;
	CheckResult(CoreBuilder_Build(m_implementation->handle, ExpectedCoreApiVersion, &coreHandle));
	return Core(std::make_unique<Core::Implementation>(coreHandle));

}

} // namespace Seisei3D
