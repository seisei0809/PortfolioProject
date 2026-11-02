#include "pch.h"

#include "CoreRuntime.h"
#include "GameTypes.h"
#include "CoreUtilities.h"

/// <summary>
/// Core Runtimeを初期化する。
/// </summary>
/// <param name="settings">moveへ適用する設定Data</param>
CoreRuntime::CoreRuntime(CoreBuildSettings settings) : m_settings(std::move(settings)) {

}

/// <summary>
/// Core Runtimeを破棄する。
/// </summary>
CoreRuntime::~CoreRuntime() {

	try {

		if (m_initialized) {

			m_nativeRuntimeBackend.Shutdown();
			m_initialized = false;

		}

	} catch (...) {

	}
	AssetStore::Detach(m_assetPack);

}

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
void CoreRuntime::Initialize() {

	if (m_initialized) {

		throw std::runtime_error("Coreはすでに初期化されています。");

	}

	m_assetPack.Load(CoreUtilities::PathFromUtf8(m_settings.assetPackPath));
	AssetStore::Attach(m_assetPack);
	try {

		m_nativeRuntimeBackend.Initialize(m_settings);

	} catch (...) {

		AssetStore::Detach(m_assetPack);
		throw;

	}
	m_initialized = true;

}

/// <summary>
/// Eventsを処理する。
/// </summary>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool CoreRuntime::PumpEvents() {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}

	return m_nativeRuntimeBackend.PumpEvents();

}

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void CoreRuntime::Update(float deltaSeconds) {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	if (!std::isfinite(deltaSeconds) || deltaSeconds < 0.0f) {

		throw std::invalid_argument("deltaSecondsには0以上の有限値を指定してください。");

	}

	m_nativeRuntimeBackend.Update(deltaSeconds);

}

/// <summary>
/// Frameを開始する。
/// </summary>
void CoreRuntime::BeginFrame() {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	if (m_frameStarted) {

		throw std::runtime_error("EndFrameを呼ぶ前にBeginFrameが再び呼び出されました。");

	}

	m_nativeRuntimeBackend.BeginFrame();
	m_frameStarted = true;

}

/// <summary>
/// Frameを終了する。
/// </summary>
void CoreRuntime::EndFrame() {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	if (!m_frameStarted) {

		throw std::runtime_error("BeginFrameより前にEndFrameが呼び出されました。");

	}

	m_nativeRuntimeBackend.EndFrame();
	m_frameStarted = false;

}

/// <summary>
/// Window Modeを設定する。
/// </summary>
/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
void CoreRuntime::SetWindowMode(CoreWindowMode windowMode) {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}

	m_nativeRuntimeBackend.SetWindowMode(windowMode);

}

/// <summary>
/// Windowedの描画領域の大きさを変更し、SwapChainを同期する。
/// </summary>
/// <param name="width">Client領域の横幅</param>
/// <param name="height">Client領域の縦幅</param>
void CoreRuntime::SetWindowSize(std::uint32_t width, std::uint32_t height) {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	m_nativeRuntimeBackend.SetWindowSize(width, height);

}

/// <summary>
/// Client Sizeを取得する。
/// </summary>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
void CoreRuntime::GetClientSize(std::uint32_t &width, std::uint32_t &height) const {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}

	m_nativeRuntimeBackend.GetClientSize(width, height);

}

/// <summary>
/// Cursor Lock状態を設定する。
/// </summary>
/// <param name="locked">Window内へ固定して非表示にする場合はtrue</param>
void CoreRuntime::SetCursorLocked(bool locked) {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	m_nativeRuntimeBackend.SetCursorLocked(locked);

}

/// <summary>
/// Cursor Lock要求中か返す。
/// </summary>
/// <returns>Cursor Lock要求中ならtrue</returns>
bool CoreRuntime::IsCursorLocked() const {

	return m_initialized && m_nativeRuntimeBackend.IsCursorLocked();

}

/// <summary>
/// Debug UIが表示中か返す。
/// </summary>
/// <returns>表示中ならtrue</returns>
bool CoreRuntime::IsDebugUiVisible() const {

	return m_initialized && m_nativeRuntimeBackend.IsDebugUiVisible();

}

/// <summary>
/// 直近計測区間のFrames Per Secondを取得する。
/// </summary>
/// <returns>現在のFrames Per Secondを返す。</returns>
double CoreRuntime::GetFps() const {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	return m_nativeRuntimeBackend.GetFps();

}

/// <summary>
/// Cameraを設定する。
/// </summary>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
void CoreRuntime::SetCamera(const CoreCameraData &camera) {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	m_nativeRuntimeBackend.SetCamera(camera);

}

/// <summary>
/// Skyboxと距離Fogを描画担当へ配送する。
/// </summary>
/// <param name="environment">描画する環境設定</param>
void CoreRuntime::SetEnvironment(const CoreEnvironmentData &environment) {

	m_nativeRuntimeBackend.SetEnvironment(environment);

}

/// <summary>
/// デカール一覧を描画担当へ配送する。
/// </summary>
/// <param name="decals">投影箱の一覧</param>
void CoreRuntime::SetDecals(const std::vector<DecalDrawData> &decals) {

	m_nativeRuntimeBackend.SetDecals(decals);

}

/// <summary>
/// Render Settingsを設定する。
/// </summary>
/// <param name="renderSettings">描画へ反映する設定Data</param>
void CoreRuntime::SetRenderSettings(const CoreRenderSettingsData &renderSettings) {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	m_nativeRuntimeBackend.SetRenderSettings(renderSettings);

}

/// <summary>
/// 指定Logical Pathが読み込み済みGameAssets.packに存在するか判定する。
/// </summary>
/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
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
/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
/// <returns>読み取ったAssetを返す。</returns>
AssetView CoreRuntime::ReadAsset(std::string_view logicalPath) const {

	return m_assetPack.Read(logicalPath);

}

/// <summary>
/// Model Assetを事前準備する。
/// </summary>
/// <param name="configPath">Model設定AssetのPath</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
void CoreRuntime::PrepareModelAsset(const std::filesystem::path &configPath, bool useSkinning, bool useMorphTargets) {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	m_nativeRuntimeBackend.PrepareModelAsset(configPath, useSkinning, useMorphTargets);

}

/// <summary>
/// Texture Assetを事前準備する。
/// </summary>
/// <param name="texturePath">Texture AssetのPath</param>
void CoreRuntime::PrepareTextureAsset(const std::filesystem::path &texturePath) {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	m_nativeRuntimeBackend.PrepareTextureAsset(texturePath);

}

/// <summary>
/// Audio Assetを事前準備する。
/// </summary>
/// <param name="audioPath">Audio AssetのPath</param>
/// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
void CoreRuntime::PrepareAudioAsset(const std::filesystem::path &audioPath, bool spatial) {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	m_nativeRuntimeBackend.PrepareAudioAsset(audioPath, spatial);

}

/// <summary>
/// Font Assetを事前準備する。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
void CoreRuntime::PrepareFontAsset(const CoreFontCreateData &fontData) {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	m_nativeRuntimeBackend.PrepareFontAsset(fontData);

}

/// <summary>
/// Key Downかどうかを確認する。
/// </summary>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool CoreRuntime::IsKeyDown(int virtualKey) const {

	return m_nativeRuntimeBackend.IsKeyDown(virtualKey);

}

/// <summary>
/// Key Pressedかどうかを確認する。
/// </summary>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool CoreRuntime::IsKeyPressed(int virtualKey) const {

	return m_nativeRuntimeBackend.IsKeyPressed(virtualKey);

}

/// <summary>
/// Key Releasedかどうかを確認する。
/// </summary>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <returns>このFrameで離された場合はtrue</returns>
bool CoreRuntime::IsKeyReleased(int virtualKey) const {

	return m_nativeRuntimeBackend.IsKeyReleased(virtualKey);

}

/// <summary>
/// Mouse Deltaを取得する。
/// </summary>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT2 CoreRuntime::GetMouseDelta() const {

	return m_nativeRuntimeBackend.GetMouseDelta();

}

/// <summary>
/// 指定Gamepad Slotの現在状態を取得する。
/// </summary>
/// <param name="gamepadIndex">0始まりのGamepad Slot</param>
/// <returns>指定SlotのGamepad状態を返す。</returns>
CoreGamepadState CoreRuntime::GetGamepadState(int gamepadIndex) const {

	return m_nativeRuntimeBackend.GetGamepadState(gamepadIndex);

}

/// <summary>
/// 接続中の全GamepadへRumbleを送る。
/// </summary>
/// <param name="lowFrequency">低周波モーターの強さ（0から1）</param>
/// <param name="highFrequency">高周波モーターの強さ（0から1）</param>
/// <param name="durationMilliseconds">Rumbleの持続時間（ミリ秒）</param>
void CoreRuntime::SetGamepadRumble(float lowFrequency, float highFrequency, std::uint32_t durationMilliseconds) {

	m_nativeRuntimeBackend.SetGamepadRumble(lowFrequency, highFrequency, durationMilliseconds);

}

/// <summary>
/// Modelを生成する。
/// </summary>
/// <param name="createData">createへ適用するData</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>生成したModelを返す。</returns>
std::uint64_t CoreRuntime::CreateModel(const CoreModelCreateData &createData, const Transform &transform) {

	return m_nativeRuntimeBackend.CreateModel(createData, transform);

}

/// <summary>
/// Modelを破棄する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void CoreRuntime::DestroyModel(std::uint64_t modelId) {

	m_nativeRuntimeBackend.DestroyModel(modelId);

}

/// <summary>
/// Model Transformを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void CoreRuntime::SetModelTransform(std::uint64_t modelId, const Transform &transform) {

	if (!m_initialized) {

		throw std::runtime_error("Coreは初期化されていません。");

	}
	m_nativeRuntimeBackend.SetModelTransform(modelId, transform);

}

/// <summary>
/// Model Materialを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void CoreRuntime::SetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot, std::uint64_t materialId) {

	m_nativeRuntimeBackend.SetModelMaterial(modelId, materialSlot, materialId);

}

/// <summary>
/// Model Materialを初期状態へ戻す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
void CoreRuntime::ResetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot) {

	m_nativeRuntimeBackend.ResetModelMaterial(modelId, materialSlot);

}

/// <summary>
/// Model Enabledを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void CoreRuntime::SetModelEnabled(std::uint64_t modelId, bool enabled) {

	m_nativeRuntimeBackend.SetModelEnabled(modelId, enabled);

}

/// <summary>
/// Model Animationを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="clipName">再生するAnimation Clip名</param>
/// <param name="restart">先頭から再開する場合はtrue</param>
void CoreRuntime::SetModelAnimation(std::uint64_t modelId, std::string_view clipName, bool restart) {

	m_nativeRuntimeBackend.SetModelAnimation(modelId, clipName, restart);

}

/// <summary>
/// Model Animation Playbackを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="loop">Loop再生する場合はtrue</param>
/// <param name="speed">再生または移動に使用するSpeed</param>
void CoreRuntime::SetModelAnimationPlayback(std::uint64_t modelId, bool loop, float speed) {

	m_nativeRuntimeBackend.SetModelAnimationPlayback(modelId, loop, speed);

}

/// <summary>
/// 現在Clipの指定秒へ移り、切替中の補間と揺れ物を再同期する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="seconds">0以上の有限秒。準備済みClipの終端を超える値は終端へ収める</param>
void CoreRuntime::SetModelAnimationTime(std::uint64_t modelId, float seconds) {

	m_nativeRuntimeBackend.SetModelAnimationTime(modelId, seconds);

}

/// <summary>
/// 再生中Clipの現在秒と全長を取得する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>現在秒と全長秒の組。繰返し時の現在秒はClip内へ戻る</returns>
std::pair<double, double> CoreRuntime::GetModelAnimationClock(std::uint64_t modelId) const {

	return m_nativeRuntimeBackend.GetModelAnimationClock(modelId);

}

/// <summary>
/// Model Animation Finishedかどうかを確認する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool CoreRuntime::IsModelAnimationFinished(std::uint64_t modelId) const {

	return m_nativeRuntimeBackend.IsModelAnimationFinished(modelId);

}

/// <summary>
/// 現在のAnimation時刻でのSkeleton NodeのModel空間位置を取得する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="nodeName">Skeleton Node名</param>
/// <param name="outPosition">見つかった場合のModel空間位置</param>
/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
bool CoreRuntime::TryGetModelNodePosition(std::uint64_t modelId, std::string_view nodeName,
                                          DirectX::XMFLOAT3 &outPosition) const {

	return m_nativeRuntimeBackend.TryGetModelNodePosition(modelId, nodeName, outPosition);

}

/// <summary>
/// Skeleton NodeのLocal回転へ、Animationの上から重ねる回転Offsetを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="nodeName">Skeleton Node名</param>
/// <param name="rotation">重ねる回転（Quaternion）</param>
/// <returns>Model Instanceが生成済みでNodeが見つかった場合はtrueを返す。</returns>
bool CoreRuntime::SetModelNodeRotationOffset(std::uint64_t modelId, std::string_view nodeName,
                                             const DirectX::XMFLOAT4 &rotation) {

	return m_nativeRuntimeBackend.SetModelNodeRotationOffset(modelId, nodeName, rotation);

}

/// <summary>
/// Animationの上から重ねた回転Offsetをすべて外す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void CoreRuntime::ClearModelNodeRotationOffsets(std::uint64_t modelId) {

	m_nativeRuntimeBackend.ClearModelNodeRotationOffsets(modelId);

}

/// <summary>
/// 次のClip切り替えから使うCrossfadeの秒数を設定する。0ならカットで切り替える。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="seconds">補間にかける秒数</param>
void CoreRuntime::SetModelAnimationCrossfade(std::uint64_t modelId, float seconds) {

	m_nativeRuntimeBackend.SetModelAnimationCrossfade(modelId, seconds);

}

/// <summary>
/// 同一Modelの表示Poseを複写し、AnimationとSwayを固定する。
/// </summary>
/// <param name="destinationId">固定表示先のRuntime ID</param>
/// <param name="sourceId">表示Poseの取得元Runtime ID</param>
void CoreRuntime::CopyModelPoseFrom(std::uint64_t destinationId, std::uint64_t sourceId) {

	m_nativeRuntimeBackend.CopyModelPoseFrom(destinationId, sourceId);

}

/// <summary>
/// Instanceだけの色・Alpha・合成方法を設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="tint">RGB倍率とAlpha倍率</param>
/// <param name="blendMode">Instance固有の合成方法</param>
void CoreRuntime::SetModelTintOverride(std::uint64_t modelId, const DirectX::XMFLOAT4 &tint, CoreBlendMode blendMode) {

	m_nativeRuntimeBackend.SetModelTintOverride(modelId, tint, blendMode);

}

/// <summary>
/// 非Instanced Modelの描画層を設定する。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="renderLayer">Sceneまたは画面効果後</param>
void CoreRuntime::SetModelRenderLayer(std::uint64_t modelId, CoreRenderLayer renderLayer) {

	m_nativeRuntimeBackend.SetModelRenderLayer(modelId, renderLayer);

}

/// <summary>
/// 対象Modelのデカール受信を描画担当へ渡す。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="receivesDecals">投影を受けるか</param>
void CoreRuntime::SetModelReceivesDecals(std::uint64_t modelId, bool receivesDecals) {

	m_nativeRuntimeBackend.SetModelReceivesDecals(modelId, receivesDecals);

}

/// <summary>
/// 指定した元SlotをこのModel Instanceだけ非表示にする。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="slots">非表示にする元Slot名</param>
void CoreRuntime::SetModelHiddenSourceSlots(std::uint64_t modelId, const std::vector<std::string> &slots) {

	m_nativeRuntimeBackend.SetModelHiddenSourceSlots(modelId, slots);

}

/// <summary>
/// 非Instanced Modelの全SlotのMaterialを上書きする。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="materialId">共有Material ID。0で解除</param>
void CoreRuntime::SetModelMaterialForAllSlots(std::uint64_t modelId, std::uint64_t materialId) {

	m_nativeRuntimeBackend.SetModelMaterialForAllSlots(modelId, materialId);

}

/// <summary>
/// 独立したMorph Weightを置き換える。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <param name="requests">名前とWeight</param>
void CoreRuntime::SetModelMorphWeights(std::uint64_t modelId,
                                       const std::vector<std::pair<std::string, float>> &requests) {

	m_nativeRuntimeBackend.SetModelMorphWeights(modelId, requests);

}

/// <summary>
/// 読み込み済みModelのMorph名を取得する。
/// </summary>
/// <param name="modelId">対象Model ID</param>
/// <returns>改行区切りのUTF-8名</returns>
std::string CoreRuntime::GetModelMorphNames(std::uint64_t modelId) {

	return m_nativeRuntimeBackend.GetModelMorphNames(modelId);

}

/// <summary>
/// Model Morphを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="targetName">AnimationまたはMorphの対象名</param>
/// <param name="weight">Morph Targetへ適用するWeight</param>
void CoreRuntime::SetModelMorph(std::uint64_t modelId, std::string_view targetName, float weight) {

	m_nativeRuntimeBackend.SetModelMorph(modelId, targetName, weight);

}

/// <summary>
/// Model Morphsをクリアする。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
void CoreRuntime::ClearModelMorphs(std::uint64_t modelId) {

	m_nativeRuntimeBackend.ClearModelMorphs(modelId);

}

/// <summary>
/// Materialを生成する。
/// </summary>
/// <returns>生成したMaterialを返す。</returns>
std::uint64_t CoreRuntime::CreateMaterial() {

	return m_nativeRuntimeBackend.CreateMaterial();

}

/// <summary>
/// Materialを破棄する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void CoreRuntime::DestroyMaterial(std::uint64_t materialId) {

	m_nativeRuntimeBackend.DestroyMaterial(materialId);

}

/// <summary>
/// Material Builtin Shaderを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderName">BuiltinまたはCustom Shader名</param>
void CoreRuntime::SetMaterialBuiltinShader(std::uint64_t materialId, std::string_view shaderName) {

	m_nativeRuntimeBackend.SetMaterialBuiltinShader(materialId, shaderName);

}

/// <summary>
/// Material Custom Shaderを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderAssetPath">shaderAssetのLogical PathまたはFile Path</param>
void CoreRuntime::SetMaterialCustomShader(std::uint64_t materialId, std::string_view shaderAssetPath) {

	m_nativeRuntimeBackend.SetMaterialCustomShader(materialId, shaderAssetPath);

}

/// <summary>
/// Material Floatを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="parameterName">Material Parameter名</param>
/// <param name="value">Material float Parameterへ設定する値</param>
void CoreRuntime::SetMaterialFloat(std::uint64_t materialId, std::string_view parameterName, float value) {

	m_nativeRuntimeBackend.SetMaterialFloat(materialId, parameterName, value);

}

/// <summary>
/// Material Vector4を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="parameterName">Material Parameter名</param>
/// <param name="value">SetMaterialVector4へ適用する値</param>
void CoreRuntime::SetMaterialVector4(std::uint64_t materialId, std::string_view parameterName,
                                     const std::array<float, 4> &value) {

	m_nativeRuntimeBackend.SetMaterialVector4(materialId, parameterName, value);

}

/// <summary>
/// Material Textureを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="textureName">MaterialまたはModelが参照するTexture名</param>
/// <param name="texturePath">Texture AssetのPath</param>
void CoreRuntime::SetMaterialTexture(std::uint64_t materialId, std::string_view textureName,
                                     const std::filesystem::path &texturePath) {

	m_nativeRuntimeBackend.SetMaterialTexture(materialId, textureName, texturePath);

}

/// <summary>
/// Material Visibleを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="visible">描画対象にする場合はtrue</param>
void CoreRuntime::SetMaterialVisible(std::uint64_t materialId, bool visible) {

	m_nativeRuntimeBackend.SetMaterialVisible(materialId, visible);

}

/// <summary>
/// 元の合成方法とSlot名で演出の描画対象を制限する。
/// </summary>
/// <param name="materialId">対象MaterialのID</param>
/// <param name="opaqueOnly">元SlotがOpaqueの時だけ表示するか</param>
/// <param name="excludedSlots">除外する元Slot名</param>
void CoreRuntime::SetMaterialSurfaceSelection(std::uint64_t materialId, bool opaqueOnly,
                                              const std::vector<std::string> &excludedSlots) {

	m_nativeRuntimeBackend.SetMaterialSurfaceSelection(materialId, opaqueOnly, excludedSlots);

}

/// <summary>
/// Slotの元TextureとDiffuse色を演出Materialへ引き継ぐかを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="enabled">継承する場合はtrue</param>
void CoreRuntime::SetMaterialSurfaceInheritance(std::uint64_t materialId, bool enabled) {

	m_nativeRuntimeBackend.SetMaterialSurfaceInheritance(materialId, enabled);

}

/// <summary>
/// 描画用途に対応するPSOを再生前にCacheへ用意する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="useSkinning">SkinningのModel描画</param>
/// <param name="usage">Model・Fullscreen・Decalの準備用途</param>
void CoreRuntime::PrepareMaterial(std::uint64_t materialId, bool useSkinning, CoreMaterialUsage usage) {

	m_nativeRuntimeBackend.PrepareMaterial(materialId, useSkinning, usage);

}

/// <summary>
/// Materialの合成方法を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="blendMode">合成方法</param>
void CoreRuntime::SetMaterialBlendMode(std::uint64_t materialId, CoreBlendMode blendMode) {

	m_nativeRuntimeBackend.SetMaterialBlendMode(materialId, blendMode);

}

/// <summary>
/// Post Processをクリアする。
/// </summary>
void CoreRuntime::ClearPostProcess() {

	m_nativeRuntimeBackend.ClearPostProcess();

}

/// <summary>
/// Post Processを追加する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void CoreRuntime::AddPostProcess(std::uint64_t materialId) {

	m_nativeRuntimeBackend.AddPostProcess(materialId);

}

/// <summary>
/// Spriteを生成する。
/// </summary>
/// <param name="texturePath">Texture AssetのPath</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
/// <returns>生成したSpriteを返す。</returns>
std::uint64_t CoreRuntime::CreateSprite(const std::filesystem::path &texturePath, const CoreSpriteData &spriteData) {

	return m_nativeRuntimeBackend.CreateSprite(texturePath, spriteData);

}

/// <summary>
/// Sprite Dataを設定する。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
void CoreRuntime::SetSpriteData(std::uint64_t spriteId, const CoreSpriteData &spriteData) {

	m_nativeRuntimeBackend.SetSpriteData(spriteId, spriteData);

}

/// <summary>
/// Spriteを破棄する。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
void CoreRuntime::DestroySprite(std::uint64_t spriteId) {

	m_nativeRuntimeBackend.DestroySprite(spriteId);

}

/// <summary>
/// Font Resourceを生成する。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
/// <returns>生成したFont Resourceを返す。</returns>
std::uint64_t CoreRuntime::CreateFontResource(const CoreFontCreateData &fontData) {

	return m_nativeRuntimeBackend.CreateFontResource(fontData);

}

/// <summary>
/// Fontを破棄する。
/// </summary>
/// <param name="fontId">対象FontのRuntime ID</param>
void CoreRuntime::DestroyFont(std::uint64_t fontId) {

	m_nativeRuntimeBackend.DestroyFont(fontId);

}

/// <summary>
/// Textを生成する。
/// </summary>
/// <param name="fontId">対象FontのRuntime ID</param>
/// <param name="text">設定または変換する文字列</param>
/// <param name="textData">Textへ適用する描画Data</param>
/// <returns>生成したTextを返す。</returns>
std::uint64_t CoreRuntime::CreateText(std::uint64_t fontId, std::string_view text, const CoreTextData &textData) {

	return m_nativeRuntimeBackend.CreateText(fontId, text, textData);

}

/// <summary>
/// Text Contentを設定する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
/// <param name="text">設定または変換する文字列</param>
void CoreRuntime::SetTextContent(std::uint64_t textId, std::string_view text) {

	m_nativeRuntimeBackend.SetTextContent(textId, text);

}

/// <summary>
/// Text Dataを設定する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
/// <param name="textData">Textへ適用する描画Data</param>
void CoreRuntime::SetTextData(std::uint64_t textId, const CoreTextData &textData) {

	m_nativeRuntimeBackend.SetTextData(textId, textData);

}

/// <summary>
/// Textを破棄する。
/// </summary>
/// <param name="textId">対象TextのRuntime ID</param>
void CoreRuntime::DestroyText(std::uint64_t textId) {

	m_nativeRuntimeBackend.DestroyText(textId);

}

/// <summary>
/// Audio Sourceを生成する。
/// </summary>
/// <param name="audioPath">Audio AssetのPath</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
/// <returns>生成したAudio Sourceを返す。</returns>
std::uint64_t CoreRuntime::CreateAudioSource(const std::filesystem::path &audioPath,
                                             const CoreAudioSourceData &sourceData) {

	return m_nativeRuntimeBackend.CreateAudioSource(audioPath, sourceData);

}

/// <summary>
/// Audio Source Dataを設定する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
void CoreRuntime::SetAudioSourceData(std::uint64_t audioSourceId, const CoreAudioSourceData &sourceData) {

	m_nativeRuntimeBackend.SetAudioSourceData(audioSourceId, sourceData);

}

/// <summary>
/// Audio Sourceを再生する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
void CoreRuntime::PlayAudioSource(std::uint64_t audioSourceId) {

	m_nativeRuntimeBackend.PlayAudioSource(audioSourceId);

}

/// <summary>
/// Audio Sourceを一時停止する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
void CoreRuntime::PauseAudioSource(std::uint64_t audioSourceId) {

	m_nativeRuntimeBackend.PauseAudioSource(audioSourceId);

}

/// <summary>
/// Audio Sourceを停止する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
void CoreRuntime::StopAudioSource(std::uint64_t audioSourceId) {

	m_nativeRuntimeBackend.StopAudioSource(audioSourceId);

}

/// <summary>
/// Audio Sourceを破棄する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
void CoreRuntime::DestroyAudioSource(std::uint64_t audioSourceId) {

	m_nativeRuntimeBackend.DestroyAudioSource(audioSourceId);

}

/// <summary>
/// Lightを生成する。
/// </summary>
/// <param name="lightData">Lightへ適用する描画Data</param>
/// <returns>生成したLightを返す。</returns>
std::uint64_t CoreRuntime::CreateLight(const CoreLightData &lightData) {

	return m_nativeRuntimeBackend.CreateLight(lightData);

}

/// <summary>
/// Light Dataを設定する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="lightData">Lightへ適用する描画Data</param>
void CoreRuntime::SetLightData(std::uint64_t lightId, const CoreLightData &lightData) {

	m_nativeRuntimeBackend.SetLightData(lightId, lightData);

}

/// <summary>
/// Light Enabledを設定する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void CoreRuntime::SetLightEnabled(std::uint64_t lightId, bool enabled) {

	m_nativeRuntimeBackend.SetLightEnabled(lightId, enabled);

}

/// <summary>
/// Lightを破棄する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
void CoreRuntime::DestroyLight(std::uint64_t lightId) {

	m_nativeRuntimeBackend.DestroyLight(lightId);

}

/// <summary>
/// Physics Bodyを生成する。
/// </summary>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
/// <returns>生成したPhysics Bodyを返す。</returns>
std::uint64_t CoreRuntime::CreatePhysicsBody(const Transform &transform, const CorePhysicsBodyData &bodyData) {

	return m_nativeRuntimeBackend.CreatePhysicsBody(transform, bodyData);

}

/// <summary>
/// Physics Body Transformを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void CoreRuntime::SetPhysicsBodyTransform(std::uint64_t bodyId, const Transform &transform) {

	m_nativeRuntimeBackend.SetPhysicsBodyTransform(bodyId, transform);

}

/// <summary>
/// Physics Body Dataを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
void CoreRuntime::SetPhysicsBodyData(std::uint64_t bodyId, const CorePhysicsBodyData &bodyData) {

	m_nativeRuntimeBackend.SetPhysicsBodyData(bodyId, bodyData);

}

/// <summary>
/// Physics Body Enabledを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="enabled">有効にする場合はtrue</param>
void CoreRuntime::SetPhysicsBodyEnabled(std::uint64_t bodyId, bool enabled) {

	m_nativeRuntimeBackend.SetPhysicsBodyEnabled(bodyId, enabled);

}

/// <summary>
/// Physics Body Kinematic Targetを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void CoreRuntime::SetPhysicsBodyKinematicTarget(std::uint64_t bodyId, const Transform &transform) {

	m_nativeRuntimeBackend.SetPhysicsBodyKinematicTarget(bodyId, transform);

}

/// <summary>
/// Dynamic Physics Bodyを初期状態へ戻す。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void CoreRuntime::ResetDynamicPhysicsBody(std::uint64_t bodyId, const Transform &transform) {

	m_nativeRuntimeBackend.ResetDynamicPhysicsBody(bodyId, transform);

}

/// <summary>
/// Physics Body Linear Velocityを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
void CoreRuntime::SetPhysicsBodyLinearVelocity(std::uint64_t bodyId, const DirectX::XMFLOAT3 &velocity) {

	m_nativeRuntimeBackend.SetPhysicsBodyLinearVelocity(bodyId, velocity);

}

/// <summary>
/// Physics Body Linear Velocityを取得する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>取得したPhysics Body Linear Velocityを返す。</returns>
DirectX::XMFLOAT3 CoreRuntime::GetPhysicsBodyLinearVelocity(std::uint64_t bodyId) const {

	return m_nativeRuntimeBackend.GetPhysicsBodyLinearVelocity(bodyId);

}

/// <summary>
/// Physics Body Impulseを追加する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="impulse">Dynamic Bodyへ加えるImpulse</param>
void CoreRuntime::AddPhysicsBodyImpulse(std::uint64_t bodyId, const DirectX::XMFLOAT3 &impulse) {

	m_nativeRuntimeBackend.AddPhysicsBodyImpulse(bodyId, impulse);

}

/// <summary>
/// Physics Body Transformを取得する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>取得したPhysics Body Transformを返す。</returns>
Transform CoreRuntime::GetPhysicsBodyTransform(std::uint64_t bodyId) const {

	return m_nativeRuntimeBackend.GetPhysicsBodyTransform(bodyId);

}

/// <summary>
/// Actorを維持して形状の寸法を更新する。
/// </summary>
/// <param name="bodyId">更新するBody</param>
/// <param name="size">正の有限な全寸法</param>
void CoreRuntime::ResizePhysicsBody(std::uint64_t bodyId, const DirectX::XMFLOAT3 &size) {

	m_nativeRuntimeBackend.ResizePhysicsBody(bodyId, size);

}

/// <summary>
/// 最新のPhysX形状を移動前から現在位置まで掃引する。
/// </summary>
/// <param name="triggerBodyId">移動するTrigger</param>
/// <param name="otherBodyId">検査するBody</param>
/// <param name="previousPosition">移動前の中心</param>
/// <param name="fraction">最初の接触割合</param>
/// <returns>接触した場合はtrue</returns>
bool CoreRuntime::SweepPhysicsBody(std::uint64_t triggerBodyId, std::uint64_t otherBodyId,
                                   const DirectX::XMFLOAT3 &previousPosition, float &fraction) const {

	return m_nativeRuntimeBackend.SweepPhysicsBody(triggerBodyId, otherBodyId, previousPosition, fraction);

}

/// <summary>
/// Physics Body Trigger Overlappingかどうかを確認する。
/// </summary>
/// <param name="triggerBodyId">操作対象triggerBodyのRuntime ID</param>
/// <param name="otherBodyId">操作対象otherBodyのRuntime ID</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool CoreRuntime::IsPhysicsBodyTriggerOverlapping(std::uint64_t triggerBodyId, std::uint64_t otherBodyId) const {

	return m_nativeRuntimeBackend.IsPhysicsBodyTriggerOverlapping(triggerBodyId, otherBodyId);

}

/// <summary>
/// PhysX SceneへRaycastする。
/// </summary>
/// <param name="raycastData">RayとCollision Filter設定</param>
/// <param name="outHit">Hit結果を書き込む出力先</param>
/// <returns>Hitした場合はtrueを返す。</returns>
bool CoreRuntime::RaycastPhysics(const CorePhysicsRaycastData &raycastData, CorePhysicsRaycastHit &outHit) const {

	return m_nativeRuntimeBackend.RaycastPhysics(raycastData, outHit);

}

/// <summary>
/// Physics Bodyを破棄する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
void CoreRuntime::DestroyPhysicsBody(std::uint64_t bodyId) {

	m_nativeRuntimeBackend.DestroyPhysicsBody(bodyId);

}

/// <summary>
/// Particle Effectを再生する。
/// </summary>
/// <param name="effectAssetPath">Particle Effect AssetのPath</param>
/// <param name="position">対象のPosition</param>
/// <returns>再生したParticle Effect InstanceのIDを返す。</returns>
int CoreRuntime::PlayParticleEffect(const std::filesystem::path &effectAssetPath, const DirectX::XMFLOAT3 &position) {

	return m_nativeRuntimeBackend.PlayParticleEffect(effectAssetPath, position);

}

/// <summary>
/// Particle Effect Positionを設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="position">対象のPosition</param>
void CoreRuntime::SetParticleEffectPosition(int effectHandle, const DirectX::XMFLOAT3 &position) {

	m_nativeRuntimeBackend.SetParticleEffectPosition(effectHandle, position);

}

/// <summary>
/// Particle Effectの広がりと粒の大きさへ掛ける倍率を設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="scale">倍率</param>
void CoreRuntime::SetParticleEffectScale(int effectHandle, float scale) {

	m_nativeRuntimeBackend.SetParticleEffectScale(effectHandle, scale);

}

/// <summary>
/// Instance位置を中心にParticle本体とTrailを回転する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="rotation">X・Y・ZのEuler角、度</param>
void CoreRuntime::SetParticleEffectRotation(int effectHandle, const DirectX::XMFLOAT3 &rotation) {

	m_nativeRuntimeBackend.SetParticleEffectRotation(effectHandle, rotation);

}

/// <summary>
/// Particle Effect Instance単位の時間倍率を設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="timeScale">時間倍率</param>
void CoreRuntime::SetParticleEffectTimeScale(int effectHandle, float timeScale) {

	m_nativeRuntimeBackend.SetParticleEffectTimeScale(effectHandle, timeScale);

}

/// <summary>
/// Particle Effect Flagを設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="flagName">Particle State Machineへ渡すFlag名</param>
/// <param name="value">Particle Flagへ設定するbool値</param>
void CoreRuntime::SetParticleEffectFlag(int effectHandle, std::string_view flagName, bool value) {

	m_nativeRuntimeBackend.SetParticleEffectFlag(effectHandle, flagName, value);

}

/// <summary>
/// Particle Effect Playingかどうかを確認する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool CoreRuntime::IsParticleEffectPlaying(int effectHandle) const {

	return m_nativeRuntimeBackend.IsParticleEffectPlaying(effectHandle);

}

/// <summary>
/// Particle Effectを停止する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
void CoreRuntime::StopParticleEffect(int effectHandle) {

	m_nativeRuntimeBackend.StopParticleEffect(effectHandle);

}

/// <summary>
/// Effekseer Systemを参照する。所有権はRenderingSystemに残る。
/// </summary>
/// <returns>Effekseer Systemへの参照</returns>
EffekseerSystem &CoreRuntime::Effekseer() {

	return m_nativeRuntimeBackend.Effekseer();

}

/// <summary>
/// Client領域を基準にしたマウス位置を取得する。
/// </summary>
/// <returns>左上基準のPixel位置。非Focus時は負値</returns>
DirectX::XMFLOAT2 CoreRuntime::GetMousePosition() const {

	return m_nativeRuntimeBackend.GetMousePosition();

}

/// <summary>
/// 物理Slotの機器情報を取得する。
/// </summary>
/// <param name="gamepadIndex">物理Slot</param>
/// <returns>機器情報</returns>
CoreGamepadInfo CoreRuntime::GetGamepadInfo(int gamepadIndex) const {

	return m_nativeRuntimeBackend.GetGamepadInfo(gamepadIndex);

}

/// <summary>
/// 使用機器の識別子を保存する。
/// </summary>
/// <param name="identity">UTF-8識別子。空ならKeyboard/Mouse</param>
void CoreRuntime::SelectGamepad(const std::string &identity) {

	m_nativeRuntimeBackend.SelectGamepad(identity);

}

/// <summary>
/// 選択した機器の現在のSlotを取得する。
/// </summary>
/// <returns>未接続なら-1</returns>
int CoreRuntime::GetSelectedGamepadIndex() const {

	return m_nativeRuntimeBackend.GetSelectedGamepadIndex();

}

/// <summary>
/// 垂直同期を描画のPresent設定へ反映する。
/// </summary>
/// <param name="enabled">有効ならtrue</param>
void CoreRuntime::SetVSync(bool enabled) {

	m_nativeRuntimeBackend.SetVSync(enabled);

}

/// <summary>
/// 現在の垂直同期の設定を取得する。
/// </summary>
/// <returns>有効ならtrue</returns>
bool CoreRuntime::GetVSync() const {

	return m_nativeRuntimeBackend.GetVSync();

}

/// <summary>
/// 現在接続中の音声出力先を列挙する。
/// </summary>
/// <returns>切替先として受け付けるUTF-8名の一覧</returns>
std::vector<std::string> CoreRuntime::GetAudioOutputDevices() {

	return m_nativeRuntimeBackend.GetAudioOutputDevices();

}

/// <summary>
/// 実際に使用中の音声出力先を取得する。
/// </summary>
/// <returns>使用中のUTF-8名</returns>
std::string CoreRuntime::GetCurrentAudioOutputDevice() const {

	return m_nativeRuntimeBackend.GetCurrentAudioOutputDevice();

}

/// <summary>
/// 既存の音源と再生状態を保って音声出力先を切り替える。
/// </summary>
/// <param name="deviceName">列挙された名前。空ならシステム既定</param>
void CoreRuntime::SetAudioOutputDevice(const std::string &deviceName) {

	m_nativeRuntimeBackend.SetAudioOutputDevice(deviceName);

}
