#include "pch.h"

#include "CoreRuntime.h"
#include "GameTypes.h"

/// <summary>
/// Core Runtimeを初期化する。
/// </summary>
/// <param name="settings">moveへ適用する設定Data</param>
CoreRuntime::CoreRuntime(CoreBuildSettings settings)
	: m_settings(std::move(settings)) {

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

	}
	catch (...) {

	}
	AssetStore::Detach(m_assetPack);

}

/// <summary>
/// 使用するResourceと初期状態を構築する。
/// </summary>
void CoreRuntime::Initialize() {

	if (m_initialized) {

		throw std::runtime_error("Core is already initialized.");

	}

	m_assetPack.Load(m_settings.assetPackPath);
	AssetStore::Attach(m_assetPack);
	try {

		m_nativeRuntimeBackend.Initialize(m_settings);

	}
	catch (...) {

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

		throw std::runtime_error("Core is not initialized.");

	}

	return m_nativeRuntimeBackend.PumpEvents();

}

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void CoreRuntime::Update(float deltaSeconds) {

	if (!m_initialized) {

		throw std::runtime_error("Core is not initialized.");

	}
	if (!std::isfinite(deltaSeconds) || deltaSeconds < 0.0f) {

		throw std::invalid_argument("deltaSeconds must be finite and non-negative.");

	}

	m_nativeRuntimeBackend.Update(deltaSeconds);

}

/// <summary>
/// Frameを開始する。
/// </summary>
void CoreRuntime::BeginFrame() {

	if (!m_initialized) {

		throw std::runtime_error("Core is not initialized.");

	}
	if (m_frameStarted) {

		throw std::runtime_error("BeginFrame was called twice without EndFrame.");

	}

	m_nativeRuntimeBackend.BeginFrame();
	m_frameStarted = true;

}

/// <summary>
/// Frameを終了する。
/// </summary>
void CoreRuntime::EndFrame() {

	if (!m_initialized) {

		throw std::runtime_error("Core is not initialized.");

	}
	if (!m_frameStarted) {

		throw std::runtime_error("EndFrame was called before BeginFrame.");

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

		throw std::runtime_error("Core is not initialized.");

	}

	m_nativeRuntimeBackend.SetWindowMode(windowMode);

}

/// <summary>
/// Client Sizeを取得する。
/// </summary>
/// <param name="width">対象の横幅</param>
/// <param name="height">対象の縦幅</param>
void CoreRuntime::GetClientSize(
	std::uint32_t& width,
	std::uint32_t& height) const{

	if (!m_initialized) {

		throw std::runtime_error("Core is not initialized.");

	}

	m_nativeRuntimeBackend.GetClientSize(width, height);

}

/// <summary>
/// 直近計測区間のFrames Per Secondを取得する。
/// </summary>
/// <returns>現在のFrames Per Secondを返す。</returns>
double CoreRuntime::GetFps() const{

	if (!m_initialized) {

		throw std::runtime_error("Core is not initialized.");

	}
	return m_nativeRuntimeBackend.GetFps();

}

/// <summary>
/// Cameraを設定する。
/// </summary>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
void CoreRuntime::SetCamera(const CoreCameraData& camera) {

	if (!m_initialized) {

		throw std::runtime_error("Core is not initialized.");

	}
	m_nativeRuntimeBackend.SetCamera(camera);

}

/// <summary>
/// Render Settingsを設定する。
/// </summary>
/// <param name="renderSettings">描画へ反映する設定Data</param>
void CoreRuntime::SetRenderSettings(const CoreRenderSettingsData& renderSettings) {

	if (!m_initialized) {

		throw std::runtime_error("Core is not initialized.");

	}
	m_nativeRuntimeBackend.SetRenderSettings(renderSettings);

}

/// <summary>
/// 指定Logical Pathが読み込み済みGameAssets.packに存在するか判定する。
/// </summary>
/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool CoreRuntime::AssetExists(std::string_view logicalPath) const{

	return m_assetPack.Contains(logicalPath);

}

/// <summary>
/// Assetを読み取る。
/// </summary>
/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
/// <returns>読み取ったAssetを返す。</returns>
AssetView CoreRuntime::ReadAsset(std::string_view logicalPath) const{

	return m_assetPack.Read(logicalPath);

}

/// <summary>
/// Model Assetを事前準備する。
/// </summary>
/// <param name="configPath">Model設定AssetのPath</param>
/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
void CoreRuntime::PrepareModelAsset(
	const std::filesystem::path& configPath,
	bool useSkinning,
	bool useMorphTargets) {

	if (!m_initialized) {

		throw std::runtime_error("Core is not initialized.");

	}
	m_nativeRuntimeBackend.PrepareModelAsset(configPath, useSkinning, useMorphTargets);

}

/// <summary>
/// Texture Assetを事前準備する。
/// </summary>
/// <param name="texturePath">Texture AssetのPath</param>
void CoreRuntime::PrepareTextureAsset(const std::filesystem::path& texturePath) {

	if (!m_initialized) {

		throw std::runtime_error("Core is not initialized.");

	}
	m_nativeRuntimeBackend.PrepareTextureAsset(texturePath);

}

/// <summary>
/// Audio Assetを事前準備する。
/// </summary>
/// <param name="audioPath">Audio AssetのPath</param>
/// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
void CoreRuntime::PrepareAudioAsset(
	const std::filesystem::path& audioPath,
	bool spatial) {

	if (!m_initialized) {

		throw std::runtime_error("Core is not initialized.");

	}
	m_nativeRuntimeBackend.PrepareAudioAsset(audioPath, spatial);

}

/// <summary>
/// Font Assetを事前準備する。
/// </summary>
/// <param name="fontData">Font生成に使用する設定Data</param>
void CoreRuntime::PrepareFontAsset(const CoreFontCreateData& fontData) {

	if (!m_initialized) {

		throw std::runtime_error("Core is not initialized.");

	}
	m_nativeRuntimeBackend.PrepareFontAsset(fontData);

}

/// <summary>
/// Key Downかどうかを確認する。
/// </summary>
/// <param name="virtualKey">Win32 Virtual-Key Code</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool CoreRuntime::IsKeyDown(int virtualKey) const{

	return m_nativeRuntimeBackend.IsKeyDown(virtualKey);

}

/// <summary>
/// Key Pressedかどうかを確認する。
/// </summary>
/// <param name="virtualKey">Win32 Virtual-Key Code</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool CoreRuntime::IsKeyPressed(int virtualKey) const{

	return m_nativeRuntimeBackend.IsKeyPressed(virtualKey);

}

/// <summary>
/// Mouse Deltaを取得する。
/// </summary>
/// <returns>現在状態から求めたベクトル値を返す。</returns>
DirectX::XMFLOAT2 CoreRuntime::GetMouseDelta() const{

	return m_nativeRuntimeBackend.GetMouseDelta();

}

/// <summary>
/// Modelを生成する。
/// </summary>
/// <param name="createData">createへ適用するData</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
/// <returns>生成したModelを返す。</returns>
std::uint64_t CoreRuntime::CreateModel(
	const CoreModelCreateData& createData,
	const Transform& transform) {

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
void CoreRuntime::SetModelTransform(
	std::uint64_t modelId,
	const Transform& transform) {

	if (!m_initialized) {

		throw std::runtime_error("Core is not initialized.");

	}
	m_nativeRuntimeBackend.SetModelTransform(modelId, transform);

}


/// <summary>
/// Model Materialを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
/// <param name="materialId">対象MaterialのRuntime ID</param>
void CoreRuntime::SetModelMaterial(
	std::uint64_t modelId,
	std::uint32_t materialSlot,
	std::uint64_t materialId) {

	m_nativeRuntimeBackend.SetModelMaterial(modelId, materialSlot, materialId);

}

/// <summary>
/// Model Materialを初期状態へ戻す。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="materialSlot">0始まりのModel Material Slot</param>
void CoreRuntime::ResetModelMaterial(
	std::uint64_t modelId,
	std::uint32_t materialSlot) {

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
void CoreRuntime::SetModelAnimation(
	std::uint64_t modelId,
	std::string_view clipName,
	bool restart) {

	m_nativeRuntimeBackend.SetModelAnimation(modelId, clipName, restart);

}

/// <summary>
/// Model Animation Playbackを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="loop">Loop再生する場合はtrue</param>
/// <param name="speed">再生または移動に使用するSpeed</param>
void CoreRuntime::SetModelAnimationPlayback(
	std::uint64_t modelId,
	bool loop,
	float speed) {

	m_nativeRuntimeBackend.SetModelAnimationPlayback(modelId, loop, speed);

}

/// <summary>
/// Model Animation Finishedかどうかを確認する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool CoreRuntime::IsModelAnimationFinished(std::uint64_t modelId) const{

	return m_nativeRuntimeBackend.IsModelAnimationFinished(modelId);

}

/// <summary>
/// Model Morphを設定する。
/// </summary>
/// <param name="modelId">対象ModelのRuntime ID</param>
/// <param name="targetName">AnimationまたはMorphの対象名</param>
/// <param name="weight">Morph Targetへ適用するWeight</param>
void CoreRuntime::SetModelMorph(
	std::uint64_t modelId,
	std::string_view targetName,
	float weight) {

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
void CoreRuntime::SetMaterialBuiltinShader(
	std::uint64_t materialId,
	std::string_view shaderName) {

	m_nativeRuntimeBackend.SetMaterialBuiltinShader(materialId, shaderName);

}

/// <summary>
/// Material Custom Shaderを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="shaderAssetPath">shaderAssetのLogical PathまたはFile Path</param>
void CoreRuntime::SetMaterialCustomShader(
	std::uint64_t materialId,
	std::string_view shaderAssetPath) {

	m_nativeRuntimeBackend.SetMaterialCustomShader(materialId, shaderAssetPath);

}

/// <summary>
/// Material Floatを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="parameterName">Material Parameter名</param>
/// <param name="value">Material float Parameterへ設定する値</param>
void CoreRuntime::SetMaterialFloat(
	std::uint64_t materialId,
	std::string_view parameterName,
	float value) {

	m_nativeRuntimeBackend.SetMaterialFloat(materialId, parameterName, value);

}

/// <summary>
/// Material Vector4を設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="parameterName">Material Parameter名</param>
/// <param name="value">SetMaterialVector4へ適用する値</param>
void CoreRuntime::SetMaterialVector4(
	std::uint64_t materialId,
	std::string_view parameterName,
	const std::array<float, 4>& value) {

	m_nativeRuntimeBackend.SetMaterialVector4(materialId, parameterName, value);

}

/// <summary>
/// Material Textureを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="textureName">MaterialまたはModelが参照するTexture名</param>
/// <param name="texturePath">Texture AssetのPath</param>
void CoreRuntime::SetMaterialTexture(
	std::uint64_t materialId,
	std::string_view textureName,
	const std::filesystem::path& texturePath) {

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
/// Material Blend Modeを設定する。
/// </summary>
/// <param name="materialId">対象MaterialのRuntime ID</param>
/// <param name="blendMode">適用するOpaque / Transparent Blend Mode</param>
void CoreRuntime::SetMaterialBlendMode(
	std::uint64_t materialId,
	CoreBlendMode blendMode) {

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
std::uint64_t CoreRuntime::CreateSprite(
	const std::filesystem::path& texturePath,
	const CoreSpriteData& spriteData) {

	return m_nativeRuntimeBackend.CreateSprite(texturePath, spriteData);

}

/// <summary>
/// Sprite Dataを設定する。
/// </summary>
/// <param name="spriteId">対象SpriteのRuntime ID</param>
/// <param name="spriteData">Spriteへ適用する描画Data</param>
void CoreRuntime::SetSpriteData(
	std::uint64_t spriteId,
	const CoreSpriteData& spriteData) {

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
std::uint64_t CoreRuntime::CreateFontResource(const CoreFontCreateData& fontData) {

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
std::uint64_t CoreRuntime::CreateText(
	std::uint64_t fontId,
	std::string_view text,
	const CoreTextData& textData) {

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
void CoreRuntime::SetTextData(
	std::uint64_t textId,
	const CoreTextData& textData) {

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
std::uint64_t CoreRuntime::CreateAudioSource(
	const std::filesystem::path& audioPath,
	const CoreAudioSourceData& sourceData) {

	return m_nativeRuntimeBackend.CreateAudioSource(audioPath, sourceData);

}

/// <summary>
/// Audio Source Dataを設定する。
/// </summary>
/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
void CoreRuntime::SetAudioSourceData(
	std::uint64_t audioSourceId,
	const CoreAudioSourceData& sourceData) {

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
std::uint64_t CoreRuntime::CreateLight(const CoreLightData& lightData) {

	return m_nativeRuntimeBackend.CreateLight(lightData);

}

/// <summary>
/// Light Dataを設定する。
/// </summary>
/// <param name="lightId">対象LightのRuntime ID</param>
/// <param name="lightData">Lightへ適用する描画Data</param>
void CoreRuntime::SetLightData(
	std::uint64_t lightId,
	const CoreLightData& lightData) {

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
std::uint64_t CoreRuntime::CreatePhysicsBody(
	const Transform& transform,
	const CorePhysicsBodyData& bodyData) {

	return m_nativeRuntimeBackend.CreatePhysicsBody(transform, bodyData);

}

/// <summary>
/// Physics Body Transformを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void CoreRuntime::SetPhysicsBodyTransform(
	std::uint64_t bodyId,
	const Transform& transform) {

	m_nativeRuntimeBackend.SetPhysicsBodyTransform(bodyId, transform);

}

/// <summary>
/// Physics Body Dataを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
void CoreRuntime::SetPhysicsBodyData(
	std::uint64_t bodyId,
	const CorePhysicsBodyData& bodyData) {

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
void CoreRuntime::SetPhysicsBodyKinematicTarget(
	std::uint64_t bodyId,
	const Transform& transform) {

	m_nativeRuntimeBackend.SetPhysicsBodyKinematicTarget(bodyId, transform);

}

/// <summary>
/// Dynamic Physics Bodyを初期状態へ戻す。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="transform">対象Objectへ適用するTransform</param>
void CoreRuntime::ResetDynamicPhysicsBody(
	std::uint64_t bodyId,
	const Transform& transform) {

	m_nativeRuntimeBackend.ResetDynamicPhysicsBody(bodyId, transform);

}

/// <summary>
/// Physics Body Linear Velocityを設定する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
void CoreRuntime::SetPhysicsBodyLinearVelocity(
	std::uint64_t bodyId,
	const DirectX::XMFLOAT3& velocity) {

	m_nativeRuntimeBackend.SetPhysicsBodyLinearVelocity(bodyId, velocity);

}

/// <summary>
/// Physics Body Linear Velocityを取得する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>取得したPhysics Body Linear Velocityを返す。</returns>
DirectX::XMFLOAT3 CoreRuntime::GetPhysicsBodyLinearVelocity(std::uint64_t bodyId) const{

	return m_nativeRuntimeBackend.GetPhysicsBodyLinearVelocity(bodyId);

}

/// <summary>
/// Physics Body Impulseを追加する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <param name="impulse">Dynamic Bodyへ加えるImpulse</param>
void CoreRuntime::AddPhysicsBodyImpulse(
	std::uint64_t bodyId,
	const DirectX::XMFLOAT3& impulse) {

	m_nativeRuntimeBackend.AddPhysicsBodyImpulse(bodyId, impulse);

}

/// <summary>
/// Physics Body Transformを取得する。
/// </summary>
/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
/// <returns>取得したPhysics Body Transformを返す。</returns>
Transform CoreRuntime::GetPhysicsBodyTransform(std::uint64_t bodyId) const{

	return m_nativeRuntimeBackend.GetPhysicsBodyTransform(bodyId);

}

/// <summary>
/// Physics Body Trigger Overlappingかどうかを確認する。
/// </summary>
/// <param name="triggerBodyId">操作対象triggerBodyのRuntime ID</param>
/// <param name="otherBodyId">操作対象otherBodyのRuntime ID</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool CoreRuntime::IsPhysicsBodyTriggerOverlapping(
	std::uint64_t triggerBodyId,
	std::uint64_t otherBodyId) const{

	return m_nativeRuntimeBackend.IsPhysicsBodyTriggerOverlapping(
		triggerBodyId,
		otherBodyId);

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
int CoreRuntime::PlayParticleEffect(
	const std::filesystem::path& effectAssetPath,
	const DirectX::XMFLOAT3& position) {

	return m_nativeRuntimeBackend.PlayParticleEffect(effectAssetPath, position);

}

/// <summary>
/// Particle Effect Positionを設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="position">対象のPosition</param>
void CoreRuntime::SetParticleEffectPosition(
	int effectHandle,
	const DirectX::XMFLOAT3& position) {

	m_nativeRuntimeBackend.SetParticleEffectPosition(effectHandle, position);

}

/// <summary>
/// Particle Effect Flagを設定する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <param name="flagName">Particle State Machineへ渡すFlag名</param>
/// <param name="value">Particle Flagへ設定するbool値</param>
void CoreRuntime::SetParticleEffectFlag(
	int effectHandle,
	std::string_view flagName,
	bool value) {

	m_nativeRuntimeBackend.SetParticleEffectFlag(effectHandle, flagName, value);

}

/// <summary>
/// Particle Effect Playingかどうかを確認する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
/// <returns>条件を満たす場合はtrueを返す。</returns>
bool CoreRuntime::IsParticleEffectPlaying(int effectHandle) const{

	return m_nativeRuntimeBackend.IsParticleEffectPlaying(effectHandle);

}

/// <summary>
/// Particle Effectを停止する。
/// </summary>
/// <param name="effectHandle">対象Particle EffectのHandle</param>
void CoreRuntime::StopParticleEffect(int effectHandle) {

	m_nativeRuntimeBackend.StopParticleEffect(effectHandle);

}
