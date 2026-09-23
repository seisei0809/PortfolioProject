#pragma once

#include "AssetPack.h"
#include "CoreBuildSettings.h"
#include "NativeRuntimeBackend.h"

/// <summary>
/// AssetPackを所有し、C ABIからNative Runtime BackendへEngine操作を配送する。
/// </summary>
class CoreRuntime final {
public:
	/// <summary>
	/// Core Runtimeを初期化する。
	/// </summary>
	/// <param name="settings">CoreRuntimeへ適用する設定Data</param>
	explicit CoreRuntime(CoreBuildSettings settings);
	/// <summary>
	/// Core Runtimeを破棄する。
	/// </summary>
	~CoreRuntime();
	/// <summary>
	/// Core RuntimeのCopyを禁止する。
	/// </summary>
	CoreRuntime(const CoreRuntime&) = delete;
	/// <summary>
	/// Core RuntimeのCopy代入を禁止する。
	/// </summary>
	/// <returns>この関数はdeleteされており呼び出せない。</returns>
	CoreRuntime& operator=(const CoreRuntime&) = delete;
	/// <summary>
	/// 使用するResourceと初期状態を構築する。
	/// </summary>
	void Initialize();
	/// <summary>
	/// Eventsを処理する。
	/// </summary>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool PumpEvents();
	/// <summary>
	/// 1Frame分の状態を更新する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void Update(float deltaSeconds);
	/// <summary>
	/// Frameを開始する。
	/// </summary>
	void BeginFrame();
	/// <summary>
	/// Frameを終了する。
	/// </summary>
	void EndFrame();
	/// <summary>
	/// Window Modeを設定する。
	/// </summary>
	/// <param name="windowMode">切り替えるWindowed / Fullscreen Mode</param>
	void SetWindowMode(CoreWindowMode windowMode);
	/// <summary>
	/// Client Sizeを取得する。
	/// </summary>
	/// <param name="width">対象の横幅</param>
	/// <param name="height">対象の縦幅</param>
	void GetClientSize(std::uint32_t& width, std::uint32_t& height) const;
	/// <summary>
	/// 直近計測区間のFrames Per Secondを取得する。
	/// </summary>
	/// <returns>現在のFrames Per Secondを返す。</returns>
	double GetFps() const;
	/// <summary>
	/// Cameraを設定する。
	/// </summary>
	/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
	void SetCamera(const CoreCameraData& camera);
	/// <summary>
	/// Render Settingsを設定する。
	/// </summary>
	/// <param name="renderSettings">描画へ反映する設定Data</param>
	void SetRenderSettings(const CoreRenderSettingsData& renderSettings);
	/// <summary>
	/// 指定Logical Pathが読み込み済みGameAssets.packに存在するか判定する。
	/// </summary>
	/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool AssetExists(std::string_view logicalPath) const;
	/// <summary>
	/// Assetを読み取る。
	/// </summary>
	/// <param name="logicalPath">AssetPack内で参照する正規化対象Logical Path</param>
	/// <returns>読み取ったAssetを返す。</returns>
	AssetView ReadAsset(std::string_view logicalPath) const;
	/// <summary>
	/// Model Assetを事前準備する。
	/// </summary>
	/// <param name="configPath">Model設定AssetのPath</param>
	/// <param name="useSkinning">Skinning機能を有効にする場合はtrue</param>
	/// <param name="useMorphTargets">MorphTargets機能を有効にする場合はtrue</param>
	void PrepareModelAsset(
		const std::filesystem::path& configPath,
		bool useSkinning,
		bool useMorphTargets);
	/// <summary>
	/// Texture Assetを事前準備する。
	/// </summary>
	/// <param name="texturePath">Texture AssetのPath</param>
	void PrepareTextureAsset(const std::filesystem::path& texturePath);
	/// <summary>
	/// Audio Assetを事前準備する。
	/// </summary>
	/// <param name="audioPath">Audio AssetのPath</param>
	/// <param name="spatial">3D距離減衰を有効にする場合はtrue</param>
	void PrepareAudioAsset(const std::filesystem::path& audioPath, bool spatial);
	/// <summary>
	/// Font Assetを事前準備する。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	void PrepareFontAsset(const CoreFontCreateData& fontData);
	/// <summary>
	/// Key Downかどうかを確認する。
	/// </summary>
	/// <param name="virtualKey">Win32 Virtual-Key Code</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsKeyDown(int virtualKey) const;
	/// <summary>
	/// Key Pressedかどうかを確認する。
	/// </summary>
	/// <param name="virtualKey">Win32 Virtual-Key Code</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsKeyPressed(int virtualKey) const;
	/// <summary>
	/// Mouse Deltaを取得する。
	/// </summary>
	/// <returns>現在状態から求めたベクトル値を返す。</returns>
	DirectX::XMFLOAT2 GetMouseDelta() const;
	/// <summary>
	/// Modelを生成する。
	/// </summary>
	/// <param name="createData">createへ適用するData</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <returns>生成したModelを返す。</returns>
	std::uint64_t CreateModel(
		const CoreModelCreateData& createData,
		const Transform& transform);
	/// <summary>
	/// Modelを破棄する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	void DestroyModel(std::uint64_t modelId);
	/// <summary>
	/// Model Transformを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	void SetModelTransform(std::uint64_t modelId, const Transform& transform);
		/// <summary>
		/// Model Materialを設定する。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <param name="materialSlot">0始まりのModel Material Slot</param>
		/// <param name="materialId">対象MaterialのRuntime ID</param>
		void SetModelMaterial(
			std::uint64_t modelId,
			std::uint32_t materialSlot,
			std::uint64_t materialId);
		/// <summary>
		/// Model Materialを初期状態へ戻す。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <param name="materialSlot">0始まりのModel Material Slot</param>
		void ResetModelMaterial(std::uint64_t modelId, std::uint32_t materialSlot);
		/// <summary>
		/// Model Enabledを設定する。
		/// </summary>
		/// <param name="modelId">対象ModelのRuntime ID</param>
		/// <param name="enabled">有効にする場合はtrue</param>
		void SetModelEnabled(std::uint64_t modelId, bool enabled);
	/// <summary>
	/// Model Animationを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="clipName">再生するAnimation Clip名</param>
	/// <param name="restart">先頭から再開する場合はtrue</param>
	void SetModelAnimation(
		std::uint64_t modelId,
		std::string_view clipName,
		bool restart);
	/// <summary>
	/// Model Animation Playbackを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="loop">Loop再生する場合はtrue</param>
	/// <param name="speed">再生または移動に使用するSpeed</param>
	void SetModelAnimationPlayback(std::uint64_t modelId, bool loop, float speed);
	/// <summary>
	/// Model Animation Finishedかどうかを確認する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsModelAnimationFinished(std::uint64_t modelId) const;
	/// <summary>
	/// Model Morphを設定する。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	/// <param name="targetName">AnimationまたはMorphの対象名</param>
	/// <param name="weight">Morph Targetへ適用するWeight</param>
	void SetModelMorph(
		std::uint64_t modelId,
		std::string_view targetName,
		float weight);
	/// <summary>
	/// Model Morphsをクリアする。
	/// </summary>
	/// <param name="modelId">対象ModelのRuntime ID</param>
	void ClearModelMorphs(std::uint64_t modelId);
	/// <summary>
	/// Materialを生成する。
	/// </summary>
	/// <returns>生成したMaterialを返す。</returns>
	std::uint64_t CreateMaterial();
	/// <summary>
	/// Materialを破棄する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	void DestroyMaterial(std::uint64_t materialId);
	/// <summary>
	/// Material Builtin Shaderを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="shaderName">BuiltinまたはCustom Shader名</param>
	void SetMaterialBuiltinShader(std::uint64_t materialId, std::string_view shaderName);
	/// <summary>
	/// Material Custom Shaderを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="shaderAssetPath">shaderAssetのLogical PathまたはFile Path</param>
	void SetMaterialCustomShader(std::uint64_t materialId, std::string_view shaderAssetPath);
	/// <summary>
	/// Material Floatを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="parameterName">Material Parameter名</param>
	/// <param name="value">Material float Parameterへ設定する値</param>
	void SetMaterialFloat(
		std::uint64_t materialId,
		std::string_view parameterName,
		float value);
	/// <summary>
	/// Material Vector4を設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="parameterName">Material Parameter名</param>
	/// <param name="value">SetMaterialVector4へ適用する値</param>
	void SetMaterialVector4(
		std::uint64_t materialId,
		std::string_view parameterName,
		const std::array<float, 4>& value);
	/// <summary>
	/// Material Textureを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="textureName">MaterialまたはModelが参照するTexture名</param>
	/// <param name="texturePath">Texture AssetのPath</param>
	void SetMaterialTexture(
		std::uint64_t materialId,
		std::string_view textureName,
		const std::filesystem::path& texturePath);
	/// <summary>
	/// Material Visibleを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="visible">描画対象にする場合はtrue</param>
	void SetMaterialVisible(std::uint64_t materialId, bool visible);
	/// <summary>
	/// Material Blend Modeを設定する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	/// <param name="blendMode">適用するOpaque / Transparent Blend Mode</param>
	void SetMaterialBlendMode(std::uint64_t materialId, CoreBlendMode blendMode);
	/// <summary>
	/// Post Processをクリアする。
	/// </summary>
	void ClearPostProcess();
	/// <summary>
	/// Post Processを追加する。
	/// </summary>
	/// <param name="materialId">対象MaterialのRuntime ID</param>
	void AddPostProcess(std::uint64_t materialId);
	/// <summary>
	/// Spriteを生成する。
	/// </summary>
	/// <param name="texturePath">Texture AssetのPath</param>
	/// <param name="spriteData">Spriteへ適用する描画Data</param>
	/// <returns>生成したSpriteを返す。</returns>
	std::uint64_t CreateSprite(
		const std::filesystem::path& texturePath,
		const CoreSpriteData& spriteData);
	/// <summary>
	/// Sprite Dataを設定する。
	/// </summary>
	/// <param name="spriteId">対象SpriteのRuntime ID</param>
	/// <param name="spriteData">Spriteへ適用する描画Data</param>
	void SetSpriteData(std::uint64_t spriteId, const CoreSpriteData& spriteData);
	/// <summary>
	/// Spriteを破棄する。
	/// </summary>
	/// <param name="spriteId">対象SpriteのRuntime ID</param>
	void DestroySprite(std::uint64_t spriteId);
	/// <summary>
	/// Font Resourceを生成する。
	/// </summary>
	/// <param name="fontData">Font生成に使用する設定Data</param>
	/// <returns>生成したFont Resourceを返す。</returns>
	std::uint64_t CreateFontResource(const CoreFontCreateData& fontData);
	/// <summary>
	/// Fontを破棄する。
	/// </summary>
	/// <param name="fontId">対象FontのRuntime ID</param>
	void DestroyFont(std::uint64_t fontId);
	/// <summary>
	/// Textを生成する。
	/// </summary>
	/// <param name="fontId">対象FontのRuntime ID</param>
	/// <param name="text">設定または変換する文字列</param>
	/// <param name="textData">Textへ適用する描画Data</param>
	/// <returns>生成したTextを返す。</returns>
	std::uint64_t CreateText(
		std::uint64_t fontId,
		std::string_view text,
		const CoreTextData& textData);
	/// <summary>
	/// Text Contentを設定する。
	/// </summary>
	/// <param name="textId">対象TextのRuntime ID</param>
	/// <param name="text">設定または変換する文字列</param>
	void SetTextContent(std::uint64_t textId, std::string_view text);
	/// <summary>
	/// Text Dataを設定する。
	/// </summary>
	/// <param name="textId">対象TextのRuntime ID</param>
	/// <param name="textData">Textへ適用する描画Data</param>
	void SetTextData(std::uint64_t textId, const CoreTextData& textData);
	/// <summary>
	/// Textを破棄する。
	/// </summary>
	/// <param name="textId">対象TextのRuntime ID</param>
	void DestroyText(std::uint64_t textId);
	/// <summary>
	/// Audio Sourceを生成する。
	/// </summary>
	/// <param name="audioPath">Audio AssetのPath</param>
	/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
	/// <returns>生成したAudio Sourceを返す。</returns>
	std::uint64_t CreateAudioSource(
		const std::filesystem::path& audioPath,
		const CoreAudioSourceData& sourceData);
	/// <summary>
	/// Audio Source Dataを設定する。
	/// </summary>
	/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
	/// <param name="sourceData">Audio Sourceへ適用する再生Data</param>
	void SetAudioSourceData(
		std::uint64_t audioSourceId,
		const CoreAudioSourceData& sourceData);
	/// <summary>
	/// Audio Sourceを再生する。
	/// </summary>
	/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
	void PlayAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// Audio Sourceを一時停止する。
	/// </summary>
	/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
	void PauseAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// Audio Sourceを停止する。
	/// </summary>
	/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
	void StopAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// Audio Sourceを破棄する。
	/// </summary>
	/// <param name="audioSourceId">操作対象audioSourceのRuntime ID</param>
	void DestroyAudioSource(std::uint64_t audioSourceId);
	/// <summary>
	/// Lightを生成する。
	/// </summary>
	/// <param name="lightData">Lightへ適用する描画Data</param>
	/// <returns>生成したLightを返す。</returns>
	std::uint64_t CreateLight(const CoreLightData& lightData);
		/// <summary>
		/// Light Dataを設定する。
		/// </summary>
		/// <param name="lightId">対象LightのRuntime ID</param>
		/// <param name="lightData">Lightへ適用する描画Data</param>
		void SetLightData(std::uint64_t lightId, const CoreLightData& lightData);
		/// <summary>
		/// Light Enabledを設定する。
		/// </summary>
		/// <param name="lightId">対象LightのRuntime ID</param>
		/// <param name="enabled">有効にする場合はtrue</param>
		void SetLightEnabled(std::uint64_t lightId, bool enabled);
	/// <summary>
	/// Lightを破棄する。
	/// </summary>
	/// <param name="lightId">対象LightのRuntime ID</param>
	void DestroyLight(std::uint64_t lightId);
	/// <summary>
	/// Physics Bodyを生成する。
	/// </summary>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
	/// <returns>生成したPhysics Bodyを返す。</returns>
	std::uint64_t CreatePhysicsBody(
		const Transform& transform,
		const CorePhysicsBodyData& bodyData);
		/// <summary>
		/// Physics Body Transformを設定する。
		/// </summary>
		/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
		/// <param name="transform">対象Objectへ適用するTransform</param>
		void SetPhysicsBodyTransform(
			std::uint64_t bodyId,
			const Transform& transform);
		/// <summary>
		/// Physics Body Dataを設定する。
		/// </summary>
		/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
		/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
		void SetPhysicsBodyData(std::uint64_t bodyId, const CorePhysicsBodyData& bodyData);
		/// <summary>
		/// Physics Body Enabledを設定する。
		/// </summary>
		/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
		/// <param name="enabled">有効にする場合はtrue</param>
		void SetPhysicsBodyEnabled(std::uint64_t bodyId, bool enabled);
	/// <summary>
	/// Physics Body Kinematic Targetを設定する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	void SetPhysicsBodyKinematicTarget(
		std::uint64_t bodyId,
		const Transform& transform);
	/// <summary>
	/// Dynamic Physics Bodyを初期状態へ戻す。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="transform">対象Objectへ適用するTransform</param>
	void ResetDynamicPhysicsBody(
		std::uint64_t bodyId,
		const Transform& transform);
	/// <summary>
	/// Physics Body Linear Velocityを設定する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="velocity">PhysicsまたはAudioへ適用する速度</param>
	void SetPhysicsBodyLinearVelocity(
		std::uint64_t bodyId,
		const DirectX::XMFLOAT3& velocity);
	/// <summary>
	/// Physics Body Linear Velocityを取得する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <returns>取得したPhysics Body Linear Velocityを返す。</returns>
	DirectX::XMFLOAT3 GetPhysicsBodyLinearVelocity(std::uint64_t bodyId) const;
	/// <summary>
	/// Physics Body Impulseを追加する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <param name="impulse">Dynamic Bodyへ加えるImpulse</param>
	void AddPhysicsBodyImpulse(
		std::uint64_t bodyId,
		const DirectX::XMFLOAT3& impulse);
	/// <summary>
	/// Physics Body Transformを取得する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	/// <returns>取得したPhysics Body Transformを返す。</returns>
	Transform GetPhysicsBodyTransform(std::uint64_t bodyId) const;
	/// <summary>
	/// Physics Body Trigger Overlappingかどうかを確認する。
	/// </summary>
	/// <param name="triggerBodyId">操作対象triggerBodyのRuntime ID</param>
	/// <param name="otherBodyId">操作対象otherBodyのRuntime ID</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsPhysicsBodyTriggerOverlapping(
		std::uint64_t triggerBodyId,
		std::uint64_t otherBodyId) const;
	/// <summary>
	/// Physics Bodyを破棄する。
	/// </summary>
	/// <param name="bodyId">対象Physics BodyのRuntime ID</param>
	void DestroyPhysicsBody(std::uint64_t bodyId);
	/// <summary>
	/// Particle Effectを再生する。
	/// </summary>
	/// <param name="effectAssetPath">Particle Effect AssetのPath</param>
	/// <param name="position">対象のPosition</param>
	/// <returns>再生したParticle Effect InstanceのIDを返す。</returns>
	int PlayParticleEffect(
		const std::filesystem::path& effectAssetPath,
		const DirectX::XMFLOAT3& position);
	/// <summary>
	/// Particle Effect Positionを設定する。
	/// </summary>
	/// <param name="effectHandle">対象Particle EffectのHandle</param>
	/// <param name="position">対象のPosition</param>
	void SetParticleEffectPosition(
		int effectHandle,
		const DirectX::XMFLOAT3& position);
	/// <summary>
	/// Particle Effect Flagを設定する。
	/// </summary>
	/// <param name="effectHandle">対象Particle EffectのHandle</param>
	/// <param name="flagName">Particle State Machineへ渡すFlag名</param>
	/// <param name="value">Particle Flagへ設定するbool値</param>
	void SetParticleEffectFlag(
		int effectHandle,
		std::string_view flagName,
		bool value);
	/// <summary>
	/// Particle Effect Playingかどうかを確認する。
	/// </summary>
	/// <param name="effectHandle">対象Particle EffectのHandle</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	bool IsParticleEffectPlaying(int effectHandle) const;
	/// <summary>
	/// Particle Effectを停止する。
	/// </summary>
	/// <param name="effectHandle">対象Particle EffectのHandle</param>
	void StopParticleEffect(int effectHandle);

private:
	// Settingsを保持する。
	CoreBuildSettings m_settings;
	// Asset Packを保持する。
	AssetPack m_assetPack;
	// Native Runtime Backendを保持する。
	NativeRuntimeBackend m_nativeRuntimeBackend;
	// Initializedかどうかを保持する。
	bool m_initialized = false;
	// Frame Startedかどうかを保持する。
	bool m_frameStarted = false;

};
