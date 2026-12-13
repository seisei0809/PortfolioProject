#pragma once

#include <Core/CoreAPI.h>

#include "AssetPack.h"
#include "AudioService.h"
#include "CoreBuildSettings.h"
#include "FpsCounter.h"
#include "ParticleEffectSystem.h"
#include "PhysicsService.h"
#include "PreparedAssetCache.h"
#include "Renderer.h"
#include "WindowSystem.h"

/// <summary>
/// Coreの1つの実行単位。サブシステムを所有し、初期化と終了、1Frameの順番（入力→更新→描画）、
/// 複数のサブシステムにまたがる操作（Window・Camera）だけを行う。個々の操作はC APIの層が各サブシステムへ直接渡す。
/// </summary>
class CoreRuntime final {
public:
    /// <summary>
    /// 追加パネルが入力を使っているかを、既存の入力制御へ渡す。
    /// </summary>
    /// <param name="capture">入力をUIが使用しているか</param>
    void SetToolUiCapture(bool capture) {

        m_toolUiCapturesInput = capture;

    }

    /// <summary>
    /// ImGuiの項目を追加できる描画Frame内かを返す。
    /// </summary>
    /// <returns>UpdateからEndFrameまでの間ならtrue</returns>
    bool IsToolUiFrameOpen() const {

        return m_toolUiFrameOpen;

    }

	/// <summary>
	/// 起動設定を受け取る。初期化はInitializeで行う。
	/// </summary>
	/// <param name="settings">起動設定</param>
	explicit CoreRuntime(CoreBuildSettings settings);
	/// <summary>
	/// 初期化済みならサブシステムを終了し、AssetPackを外す。
	/// </summary>
	~CoreRuntime();
	/// <summary>
	/// サブシステムを二重に持たないよう、Copyを禁止する。
	/// </summary>
	CoreRuntime(const CoreRuntime &) = delete;
	/// <summary>
	/// サブシステムを二重に持たないよう、Copy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	CoreRuntime &operator=(const CoreRuntime &) = delete;
	/// <summary>
	/// AssetPackを開き、Window・物理・音・描画・入力の順に初期化する。
	/// </summary>
	void Initialize();
	/// <summary>
	/// Windowのメッセージを処理し、入力を確定する。非Active・最小化中はFrameを休止する。
	/// </summary>
	/// <returns>このFrameを進めるならtrue</returns>
	bool PumpEvents();
	/// <summary>
	/// 1Frame分、Animation→物理→粒子→Effekseer→音→Debug UIの順に進める。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void Update(float deltaSeconds);
	/// <summary>
	/// Listenerを今のCameraへ合わせ、描画のFrameを開始する。
	/// </summary>
	void BeginFrame();
	/// <summary>
	/// 描画のFrameを終え、最初のPresentの後にWindowを表示する。
	/// </summary>
	void EndFrame();
	/// <summary>
	/// WindowedとFullscreenを切り替え、SwapChainを新しい大きさへ合わせる。
	/// </summary>
	/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
	void SetWindowMode(CoreWindowMode windowMode);
	/// <summary>
	/// Windowedの描画領域の大きさを変更し、SwapChainを同期する。
	/// </summary>
	/// <param name="width">Client領域の横幅</param>
	/// <param name="height">Client領域の縦幅</param>
	void SetWindowSize(std::uint32_t width, std::uint32_t height);
	/// <summary>
	/// Client領域の大きさを取得する。
	/// </summary>
	/// <param name="width">横幅の出力先</param>
	/// <param name="height">縦幅の出力先</param>
	void GetClientSize(std::uint32_t &width, std::uint32_t &height) const;
	/// <summary>
	/// Cursor Lock状態を設定する。
	/// </summary>
	/// <param name="locked">Window内へ固定して非表示にする場合はtrue</param>
	void SetCursorLocked(bool locked);
	/// <summary>
	/// Cursor Lock要求中かを返す。
	/// </summary>
	/// <returns>Cursor Lock要求中ならtrue</returns>
	bool IsCursorLocked() const;
	/// <summary>
	/// Debug UIが表示中かを返す。
	/// </summary>
	/// <returns>表示中ならtrue</returns>
	bool IsDebugUiVisible() const;
	/// <summary>
	/// 直近計測区間のFrames Per Secondを取得する。
	/// </summary>
	/// <returns>現在のFrames Per Second</returns>
	double GetFps() const;
	/// <summary>
	/// 描画のCameraを設定し、次のBeginFrameでAudio Listenerにも使う。
	/// </summary>
	/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
	void SetCamera(const CoreCameraData &camera);
	/// <summary>
	/// AssetPackに指定Pathがあるかを返す。
	/// </summary>
	/// <param name="logicalPath">AssetPack内の正規化対象Logical Path</param>
	/// <returns>存在すればtrue</returns>
	bool AssetExists(std::string_view logicalPath) const;
	/// <summary>
	/// 指定フォルダ以下のPack内Pathを、名前順で取得する。
	/// </summary>
	/// <param name="directory">基準フォルダ。空ならPack全体</param>
	/// <returns>下位フォルダを含む正規化Path一覧</returns>
	std::vector<std::string> ListAssets(std::string_view directory) const;
	/// <summary>
	/// Assetを読み取る。
	/// </summary>
	/// <param name="logicalPath">AssetPack内の正規化対象Logical Path</param>
	/// <returns>読み取ったAsset</returns>
	AssetView ReadAsset(std::string_view logicalPath) const;
	/// <summary>
	/// Worker ThreadでModel AssetのCPU側Dataを準備する。
	/// </summary>
	/// <param name="configPath">Model設定AssetのPath</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
	void PrepareModelAsset(const std::filesystem::path &configPath, bool useSkinning, bool useMorphTargets);
	/// <summary>
	/// Worker ThreadでTexture AssetのCPU側Dataを準備する。
	/// </summary>
	/// <param name="texturePath">Texture AssetのPath</param>
	void PrepareTextureAsset(const std::filesystem::path &texturePath);
	/// <summary>
	/// Worker ThreadでFont AssetのCPU側Dataを準備する。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	void PrepareFontAsset(const CoreFontCreateData &fontData);
	/// <summary>
	/// 描画（Model・Material・Sprite・Text・Light・全画面効果・Effekseer）の操作先を返す。
	/// </summary>
	/// <returns>初期化済みの描画</returns>
	D3D12Renderer &Rendering();
	/// <summary>
	/// 音源と音声出力先の操作先を返す。
	/// </summary>
	/// <returns>初期化済みの音</returns>
	AudioService &Audio();
	/// <summary>
	/// Physics Bodyと物理のQueryの操作先を返す。
	/// </summary>
	/// <returns>初期化済みの物理</returns>
	PhysicsService &Physics();
	/// <summary>
	/// 自前Particleの操作先を返す。
	/// </summary>
	/// <returns>初期化済みのParticle</returns>
	ParticleEffectManager &Particles();

private:
    // 追加の調整パネルがマウスまたはキーの入力を使用しているか。
    bool m_toolUiCapturesInput = false;

    // Updateで始めたImGuiへ項目を追加できる間か。
    bool m_toolUiFrameOpen = false;

	/// <summary>
	/// 初期化前に操作されたら例外にする。
	/// </summary>
	void RequireInitialized() const;
	/// <summary>
	/// 今のClient領域の大きさへSwapChainを合わせる。大きさが0（最小化中）なら何もしない。
	/// </summary>
	void ResizeToClient();
	/// <summary>
	/// 描画・物理・音・入力・Window・COMの順に終了する。初期化途中の失敗でも呼べる。
	/// </summary>
	void ShutdownSubsystems();

	// 起動設定を保持する。
	CoreBuildSettings m_settings;
	// 読み込んだAsset Packを保持する。
	AssetPack m_assetPack;
	// Worker Threadで準備したCPU側のAsset Dataを保持する。
	PreparedAssetCache m_preparedAssets;
	// Physics Bodyと物理世界を保持する。描画のSway Bodyより後に終了する。
	PhysicsService m_physics;
	// 音源と音声機器を保持する。
	AudioService m_audio;
	// 自前Particleを保持する。
	ParticleEffectManager m_particles;
	// 描画を保持する。物理世界と粒子を借りるので、それらより後に宣言して先に破棄する。
	D3D12Renderer m_rendering;
	// Frames Per Secondの計測を保持する。
	FpsCounter m_fpsCounter;
	// WindowとMessageの処理。
	WindowSystem m_window;
	// 最後に設定されたCameraを保持する。BeginFrameでAudio Listenerへ渡す。
	CoreCameraData m_camera{};
	// 今のWindow Modeを保持する。
	CoreWindowMode m_windowMode = CoreWindowMode_Windowed;
	// このRuntimeがCOMを初期化したかを保持する。
	bool m_comInitialized = false;
	// 初期化済みかを保持する。
	bool m_initialized = false;
	// BeginFrameからEndFrameの間かを保持する。
	bool m_frameStarted = false;

};
