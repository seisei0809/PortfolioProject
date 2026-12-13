#pragma once

#include <cstdint>
#include <memory>
#include <string>

#include "CoreAPI.h"

namespace Seisei3D {

/// <summary>
/// 公開C++ APIからC ABI HandleをRAIIで所有するPImpl Wrapper。
/// </summary>
class Core final {
public:
	/// <summary>
	/// Coreを破棄する。
	/// </summary>
	CORE_API ~Core();
	/// <summary>
	/// Coreの所有権を移す。
	/// </summary>
	/// <param name="other">Move元のCore</param>
	CORE_API Core(Core&& other) noexcept;
	/// <summary>
	/// Coreの所有権を移して代入する。
	/// </summary>
	/// <param name="other">Move元のCore</param>
	/// <returns>Move代入後のCoreを返す。</returns>
	CORE_API Core& operator=(Core&& other) noexcept;
	/// <summary>
	/// CoreのCopyを禁止する。
	/// </summary>
	Core(const Core&) = delete;
	/// <summary>
	/// CoreのCopy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	Core& operator=(const Core&) = delete;
	/// <summary>
	/// Eventsを処理する。
	/// </summary>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	CORE_API bool PumpEvents();
	/// <summary>
	/// 1Frame分の状態を更新する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	CORE_API void Update(float deltaSeconds);
	/// <summary>
	/// Frameを開始する。
	/// </summary>
	CORE_API void BeginFrame();
	/// <summary>
	/// Frameを終了する。
	/// </summary>
	CORE_API void EndFrame();
	/// <summary>
	/// Window Modeを設定する。
	/// </summary>
	/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
	CORE_API void SetWindowMode(CoreWindowMode windowMode);
	/// <summary>
	/// Client Sizeを取得する。
	/// </summary>
	/// <param name="width">対象の横幅</param>
	/// <param name="height">対象の縦幅</param>
	CORE_API void GetClientSize(std::uint32_t& width, std::uint32_t& height) const;
	/// <summary>
	/// Cursor Lock状態を設定する。
	/// </summary>
	/// <param name="locked">Window内へ固定して非表示にする場合はtrue</param>
	CORE_API void SetCursorLocked(bool locked);
	/// <summary>
	/// Cursor Lock要求中か返す。
	/// </summary>
	/// <returns>Cursor Lock要求中ならtrue</returns>
	CORE_API bool IsCursorLocked() const;
	/// <summary>
	/// Debug UIが表示中か返す。
	/// </summary>
	/// <returns>表示中ならtrue</returns>
	CORE_API bool IsDebugUiVisible() const;
	/// <summary>
	/// 直近計測区間のFrames Per Secondを取得する。
	/// </summary>
	/// <returns>現在のFrames Per Secondを返す。</returns>
	CORE_API double GetFps() const;
	/// <summary>
	/// 描画と音の聞く位置に使うCameraを設定する。
	/// </summary>
	/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
	CORE_API void SetCamera(const CoreCameraData& camera);
	/// <summary>
	/// Skyboxと距離Fogの設定を反映する。
	/// </summary>
	/// <param name="environment">環境設定</param>
	CORE_API void SetEnvironment(const CoreEnvironmentData& environment);
	/// <summary>
	/// デカール一覧を同じCoreのMaterialと投影箱から設定する。
	/// </summary>
	/// <param name="decals">呼出し中に有効な配列</param>
	/// <param name="count">0〜128の要素数</param>
	CORE_API void SetDecals(const CoreDecalData* decals, std::uint32_t count);
	/// <summary>
	/// Render Settingsを設定する。
	/// </summary>
	/// <param name="renderSettings">描画へ反映する設定Data</param>
	CORE_API void SetRenderSettings(const CoreRenderSettingsData& renderSettings);

private:
	class Implementation;
	/// <summary>
	/// C ABI Handleを所有するPImplからCoreを構築する。
	/// </summary>
	/// <param name="implementation">PImplが所有する内部実装</param>
	explicit Core(std::unique_ptr<Implementation> implementation);

	// C APIのHandleと状態を隠して持つ実装。
	std::unique_ptr<Implementation> m_implementation;

	friend class CoreBuilder;

};

/// <summary>
/// Core生成前の設定を蓄積し、互換API Versionを確認してCore Runtimeを構築する。
/// </summary>
class CoreBuilder final {
public:
	/// <summary>
	/// Core Builderを初期化する。
	/// </summary>
	CORE_API CoreBuilder();
	/// <summary>
	/// Core Builderを破棄する。
	/// </summary>
	CORE_API ~CoreBuilder();
	/// <summary>
	/// Core Builderの所有権を移す。
	/// </summary>
	/// <param name="other">Move元のCoreBuilder</param>
	CORE_API CoreBuilder(CoreBuilder&& other) noexcept;
	/// <summary>
	/// Core Builderの所有権を移して代入する。
	/// </summary>
	/// <param name="other">Move元のCoreBuilder</param>
	/// <returns>Move代入後のCoreBuilderを返す。</returns>
	CORE_API CoreBuilder& operator=(CoreBuilder&& other) noexcept;
	/// <summary>
	/// Core BuilderのCopyを禁止する。
	/// </summary>
	CoreBuilder(const CoreBuilder&) = delete;
	/// <summary>
	/// Core BuilderのCopy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	CoreBuilder& operator=(const CoreBuilder&) = delete;
	/// <summary>
	/// Window Titleを設定する。
	/// </summary>
	/// <param name="titleUtf8">UTF-8で渡すWindow Title</param>
	/// <returns>設定後の同じCoreBuilderを返す。</returns>
	CORE_API CoreBuilder& SetWindowTitle(const std::string& titleUtf8);
	/// <summary>
	/// Window Iconに使うPack内PNGを指定する。空文字なら既定表示を使う。
	/// </summary>
	/// <param name="logicalPathUtf8">Pack内のPNG Path</param>
	/// <returns>設定後の同じCoreBuilderを返す。</returns>
	CORE_API CoreBuilder& SetWindowIcon(const std::string& logicalPathUtf8);
	/// <summary>
	/// Window Sizeを設定する。
	/// </summary>
	/// <param name="width">対象の横幅</param>
	/// <param name="height">対象の縦幅</param>
	/// <returns>設定後の同じCoreBuilderを返す。</returns>
	CORE_API CoreBuilder& SetWindowSize(std::uint32_t width, std::uint32_t height);
	/// <summary>
	/// Window Modeを設定する。
	/// </summary>
	/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
	/// <returns>設定後の同じCoreBuilderを返す。</returns>
	CORE_API CoreBuilder& SetWindowMode(CoreWindowMode windowMode);
	/// <summary>
	/// 垂直同期を待って表示するかを設定する。
	/// </summary>
	/// <param name="enabled">有効にする場合はtrue</param>
	/// <returns>設定後の同じCoreBuilderを返す。</returns>
	CORE_API CoreBuilder& SetVSync(bool enabled);
	/// <summary>
	/// Back Bufferの枚数を設定する。
	/// </summary>
	/// <param name="backBufferCount">backBufferの要素数</param>
	/// <returns>設定後の同じCoreBuilderを返す。</returns>
	CORE_API CoreBuilder& SetBackBufferCount(std::uint32_t backBufferCount);
	/// <summary>
	/// 影のTextureの解像度を設定する。
	/// </summary>
	/// <param name="shadowMapSize">shadowMapのSize</param>
	/// <returns>設定後の同じCoreBuilderを返す。</returns>
	CORE_API CoreBuilder& SetShadowMapSize(std::uint32_t shadowMapSize);
	/// <summary>
	/// Physics Settingsを設定する。
	/// </summary>
	/// <param name="gravityX">World GravityのX成分</param>
	/// <param name="gravityY">World GravityのY成分</param>
	/// <param name="gravityZ">World GravityのZ成分</param>
	/// <param name="fixedDeltaSeconds">Physics Simulationの固定更新間隔（秒）</param>
	/// <returns>設定後の同じCoreBuilderを返す。</returns>
	CORE_API CoreBuilder& SetPhysicsSettings(
		float gravityX,
		float gravityY,
		float gravityZ,
		float fixedDeltaSeconds);
	/// <summary>
	/// 音声の全体設定を設定する。
	/// </summary>
	/// <param name="dopplerFactor">音源・聞く位置の速さで音の高さを変える強さ。0で無効、1で現実と同じ強さ</param>
	/// <returns>設定後の同じCoreBuilderを返す。</returns>
	CORE_API CoreBuilder& SetAudioSettings(float dopplerFactor);
	/// <summary>
	/// Render Settingsを設定する。
	/// </summary>
	/// <param name="renderSettings">描画へ反映する設定Data</param>
	/// <returns>設定後の同じCoreBuilderを返す。</returns>
	CORE_API CoreBuilder& SetRenderSettings(const CoreRenderSettingsData& renderSettings);
	/// <summary>
	/// 読み込むPackのPathを設定する。
	/// </summary>
	/// <param name="assetPackPathUtf8">UTF-8で渡すassetPackのLogical Path</param>
	/// <returns>設定後の同じCoreBuilderを返す。</returns>
	CORE_API CoreBuilder& SetAssetPackPath(const std::string& assetPackPathUtf8);
	/// <summary>
	/// 現在の設定からCoreを構築する。
	/// </summary>
	/// <returns>構築したCoreを返す。</returns>
	CORE_API Core Build();

private:
	class Implementation;

	// C APIのHandleと設定を隠して持つ実装。
	std::unique_ptr<Implementation> m_implementation;

};

}
